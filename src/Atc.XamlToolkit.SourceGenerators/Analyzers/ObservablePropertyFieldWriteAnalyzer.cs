namespace Atc.XamlToolkit.SourceGenerators.Analyzers;

/// <summary>
/// Reports a write to the field of an <c>[ObservableProperty]</c> outside a constructor (<c>AtcXamlToolkit0033</c>):
/// it skips the generated setter, so nothing is notified, marked dirty, broadcast or validated.
/// </summary>
/// <remarks>
/// An analyzer runs on the compilation with the generated files in it, and the generated setter writes the field, so
/// generated code is not analyzed. The setter does not exist when the generator leaves the field out (a class it does
/// not handle, or one it reports), and then the field is not reported either.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ObservablePropertyFieldWriteAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        [DiagnosticFactory.ObservablePropertyFieldWrittenDescriptor];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        // The generated setter writes the field, and so does the callback text copied into it.
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(static startContext =>
        {
            // Without the toolkit's attribute there is nothing to report, as with an attribute that does not resolve.
            if (startContext.Compilation.GetTypeByMetadataName(AttributeMetadataNames.ObservableProperty) is not { } attributeType)
            {
                return;
            }

            startContext.RegisterOperationAction(
                operationContext => AnalyzeFieldReference(operationContext, attributeType),
                OperationKind.FieldReference);
        });
    }

    private static void AnalyzeFieldReference(
        OperationAnalysisContext context,
        INamedTypeSymbol attributeType)
    {
        var fieldReference = (IFieldReferenceOperation)context.Operation;
        var fieldSymbol = fieldReference.Field.OriginalDefinition;

        // This runs for every field reference, and most are reads, so the shape is checked before the attributes.
        if (fieldSymbol.IsStatic ||
            !IsWrite(fieldReference) ||
            IsOnAnObjectUnderConstruction(fieldReference, context.ContainingSymbol) ||
            !HasAttribute(fieldSymbol, attributeType) ||
            ViewModelGeneratorHelper.GetFrameworkElementPropertyAttributeName(fieldSymbol) is not null)
        {
            return;
        }

        var propertyName = ViewModelGeneratorHelper.GetGeneratedPropertyName(fieldSymbol);
        if (!HasInstanceProperty(fieldSymbol.ContainingType, propertyName))
        {
            return;
        }

        context.ReportDiagnostic(
            DiagnosticFactory.CreateObservablePropertyFieldWritten(
                fieldSymbol.Name,
                propertyName,
                fieldReference.Syntax.GetLocation()));
    }

    /// <summary>
    /// An assignment of any kind, an increment or decrement, a ref or out argument, or an element of a deconstruction:
    /// of the field, or of a field or property of it when it is a struct, which changes the field in place
    /// (margin.Left = 4). A method called on a struct field is not looked at: whether it changes the struct is not known.
    /// </summary>
    private static bool IsWrite(IFieldReferenceOperation fieldReference)
    {
        IOperation target = fieldReference;
        while (target.Type is { IsValueType: true } &&
               target.Parent is IMemberReferenceOperation member and (IFieldReferenceOperation or IPropertyReferenceOperation) &&
               ReferenceEquals(member.Instance, target))
        {
            target = member;
        }

        IOperation operation = target;
        while (operation.Parent is ITupleOperation tuple)
        {
            operation = tuple;
        }

        if (!ReferenceEquals(operation, target))
        {
            return operation.Parent is IDeconstructionAssignmentOperation deconstruction &&
                   ReferenceEquals(deconstruction.Target, operation);
        }

        return target.Parent switch
        {
            IAssignmentOperation assignment => ReferenceEquals(assignment.Target, target),
            IIncrementOrDecrementOperation increment => ReferenceEquals(increment.Target, target),
            IArgumentOperation { Parameter.RefKind: RefKind.Ref or RefKind.Out } => true,
            _ => false,
        };
    }

    /// <summary>
    /// No binding or subscriber sees an object in its constructor or its object initializer yet, so there is nothing
    /// to notify. A lambda or a local function in a constructor runs later, and another instance is not under
    /// construction.
    /// </summary>
    private static bool IsOnAnObjectUnderConstruction(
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

    private static bool HasAttribute(
        IFieldSymbol fieldSymbol,
        INamedTypeSymbol attributeType)
    {
        foreach (var attribute in fieldSymbol.GetAttributes())
        {
            if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, attributeType))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasInstanceProperty(
        INamedTypeSymbol typeSymbol,
        string propertyName)
    {
        foreach (var member in typeSymbol.GetMembers(propertyName))
        {
            if (member is IPropertySymbol { IsStatic: false })
            {
                return true;
            }
        }

        return false;
    }
}