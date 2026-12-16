namespace Atc.XamlToolkit.SourceGenerators.Analyzers;

/// <summary>
/// What a reference to the field of an <c>[ObservableProperty]</c> does: how it writes the field, whether the object is
/// under construction, and whether the code runs in the property's setter. The analyzer of <c>AtcXamlToolkit0033</c>
/// and the code fixes tell references apart with it.
/// </summary>
internal static class ObservablePropertyFieldReferences
{
    /// <summary>
    /// An assignment of any kind, an increment or decrement, a ref or out argument, or an element of a deconstruction:
    /// of the field, or of a field or property of it when it is a struct, which changes the field in place
    /// (margin.Left = 4). A method called on a struct field is not looked at: whether it changes the struct is not known.
    /// </summary>
    /// <param name="fieldReference">The reference to the field.</param>
    /// <returns>How the reference writes the field; <see cref="FieldWrite.None"/> for a read.</returns>
    public static FieldWrite GetWrite(IFieldReferenceOperation fieldReference)
    {
        IOperation target = fieldReference;
        while (target.Type is { IsValueType: true } &&
               target.Parent is IMemberReferenceOperation member and (IFieldReferenceOperation or IPropertyReferenceOperation) &&
               ReferenceEquals(member.Instance, target))
        {
            target = member;
        }

        var write = ReferenceEquals(target, fieldReference)
            ? FieldWrite.Value
            : FieldWrite.InPlace;

        IOperation operation = target;
        while (operation.Parent is ITupleOperation tuple)
        {
            operation = tuple;
        }

        if (!ReferenceEquals(operation, target))
        {
            var isDeconstructedInto = operation.Parent is IDeconstructionAssignmentOperation deconstruction &&
                                      ReferenceEquals(deconstruction.Target, operation);
            return isDeconstructedInto ? write : FieldWrite.None;
        }

        return target.Parent switch
        {
            IAssignmentOperation assignment when ReferenceEquals(assignment.Target, target) => write,
            IIncrementOrDecrementOperation increment when ReferenceEquals(increment.Target, target) => write,
            IArgumentOperation { Parameter.RefKind: RefKind.Ref or RefKind.Out } => FieldWrite.InPlace,
            _ => FieldWrite.None,
        };
    }

    /// <summary>
    /// The partial hooks of the property (<c>On{Name}Changing</c>, <c>On{Name}Changed</c>) and the methods its
    /// callbacks name run in its setter: setting the property there would run the setter again, and without end when
    /// the value changes each time (<c>count = count + 1</c>).
    /// </summary>
    /// <param name="containingSymbol">The member the code is in.</param>
    /// <param name="containingType">The class of the field.</param>
    /// <param name="propertyName">The name of the generated property.</param>
    /// <param name="attribute">The <c>[ObservableProperty]</c> of the field.</param>
    /// <returns>True when the member runs in the setter of the property.</returns>
    public static bool RunsInTheSetter(
        ISymbol containingSymbol,
        INamedTypeSymbol containingType,
        string propertyName,
        AttributeData attribute)
    {
        var options = ObservablePropertyOptions.Read(attribute);
        return RunsInTheSetter(containingSymbol, containingType, propertyName, options.BeforeChangedCallback, options.AfterChangedCallback);
    }

    /// <summary>
    /// The partial hooks of the property and the methods its callbacks name run in its setter, as
    /// <see cref="RunsInTheSetter(ISymbol, INamedTypeSymbol, string, AttributeData)"/> says; here with the callbacks
    /// read already, such as the <c>PropertyChangedCallback</c> of a <c>[DirectProperty]</c>, which runs in
    /// <c>SetAndRaise</c>.
    /// </summary>
    /// <param name="containingSymbol">The member the code is in.</param>
    /// <param name="containingType">The class of the field.</param>
    /// <param name="propertyName">The name of the generated property.</param>
    /// <param name="firstCallback">A callback of the property, or <see langword="null"/>.</param>
    /// <param name="secondCallback">Another callback of the property, or <see langword="null"/>.</param>
    /// <returns>True when the member runs in the setter of the property.</returns>
    public static bool RunsInTheSetter(
        ISymbol containingSymbol,
        INamedTypeSymbol containingType,
        string propertyName,
        string? firstCallback,
        string? secondCallback)
    {
        if (containingSymbol is not IMethodSymbol method ||
            !SymbolEqualityComparer.Default.Equals(method.ContainingType, containingType))
        {
            return false;
        }

        if (method.PartialDefinitionPart is not null &&
            (string.Equals(method.Name, $"On{propertyName}Changing", StringComparison.Ordinal) ||
             string.Equals(method.Name, $"On{propertyName}Changed", StringComparison.Ordinal)))
        {
            return true;
        }

        return NamesTheMethod(firstCallback, method.Name) ||
               NamesTheMethod(secondCallback, method.Name);
    }

    /// <summary>
    /// The field is passed by <c>ref</c> to <c>AvaloniaObject.SetAndRaise</c>, which sets it and raises the change:
    /// what the generated setter of a <c>[DirectProperty]</c> does, so code may do it too.
    /// </summary>
    /// <param name="fieldReference">The reference to the field.</param>
    /// <returns>True when the reference is the <c>ref</c> argument of <c>SetAndRaise</c>.</returns>
    public static bool IsPassedToSetAndRaise(
        IFieldReferenceOperation fieldReference)
        => fieldReference.Parent is IArgumentOperation { Parameter.RefKind: RefKind.Ref, Parent: IInvocationOperation invocation } &&
           string.Equals(invocation.TargetMethod.Name, NameConstants.SetAndRaise, StringComparison.Ordinal) &&
           invocation.TargetMethod.ContainingType is
           {
               Name: NameConstants.AvaloniaObject,
               ContainingNamespace: { Name: NameConstants.Avalonia, ContainingNamespace.IsGlobalNamespace: true },
           };

    /// <summary>
    /// The callback, a method name, <c>nameof</c> of one or statements, names the method: the generator calls a
    /// name written alone, so any identifier of the method's name counts.
    /// </summary>
    private static bool NamesTheMethod(
        string? callback,
        string methodName)
        => callback is not null &&
           SyntaxFactory
               .ParseTokens(callback)
               .Any(x => x.IsKind(SyntaxKind.IdentifierToken) &&
                         string.Equals(x.ValueText, methodName, StringComparison.Ordinal));

    /// <summary>
    /// No binding or subscriber sees an object in its constructor or its object initializer yet, so there is nothing
    /// to notify. A lambda or a local function in a constructor runs later, and another instance is not under
    /// construction.
    /// </summary>
    /// <param name="fieldReference">The reference to the field.</param>
    /// <param name="containingSymbol">The member the reference is in.</param>
    /// <returns>True when the reference is to the field of an object its constructor or object initializer makes.</returns>
    public static bool IsOnAnObjectUnderConstruction(
        IFieldReferenceOperation fieldReference,
        ISymbol containingSymbol)
    {
        if (fieldReference.Instance is IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ImplicitReceiver })
        {
            return true;
        }

        if (containingSymbol is not IMethodSymbol { MethodKind: MethodKind.Constructor } ||
            fieldReference.Instance is not IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance })
        {
            return false;
        }

        for (var parent = fieldReference.Parent; parent is not null; parent = parent.Parent)
        {
            if (parent is IAnonymousFunctionOperation or ILocalFunctionOperation)
            {
                return false;
            }
        }

        return true;
    }
}