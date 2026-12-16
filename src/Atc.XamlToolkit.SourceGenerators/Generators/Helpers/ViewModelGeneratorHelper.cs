// ReSharper disable InvertIf
namespace Atc.XamlToolkit.SourceGenerators.Generators.Helpers;

/// <summary>
/// Predicate, transform, and shared symbol utilities for <see cref="ViewModelGenerator"/>.
/// Lives apart from the generator class so the generator only carries the main flow
/// (Initialize / Execute / ExecuteINotifyPropertyChanged). Diagnostic-only pipelines live
/// in <see cref="ViewModelDiagnosticHelper"/>.
/// </summary>
internal static class ViewModelGeneratorHelper
{
    /// <summary>
    /// Gets the model of a class that carries <c>[ObservableProperty]</c>, <c>[RelayCommand]</c> or
    /// <c>[NotifyOnCultureChange]</c> (transform phase).
    /// </summary>
    /// <param name="classSymbol">The class.</param>
    /// <param name="compilation">The compilation.</param>
    /// <param name="cancellationToken">The token the generator driver cancels when the run is no longer needed.</param>
    /// <returns>A <see cref="ViewModelToGenerate"/> object if valid; otherwise, null.</returns>
    /// <remarks>
    /// Uses <c>CheckBaseClasses</c> to ensure the ViewModel inherits from a valid base class.
    /// This check is necessary to correctly identify ViewModels even if their base class is
    /// defined in another file.
    ///
    /// The valid base classes are:
    /// <list type="bullet">
    /// <item><description>ViewModelBase</description></item>
    /// <item><description>MainWindowViewModelBase</description></item>
    /// <item><description>ViewModelDialogBase</description></item>
    /// <item><description>ObservableObject</description></item>
    /// </list>
    /// </remarks>
    [SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK.")]
    public static ViewModelToGenerate? GetSemanticTarget(
        INamedTypeSymbol classSymbol,
        Compilation compilation,
        CancellationToken cancellationToken)
    {
        // A class that ObservableDtoViewModelGenerator emits is owned by that generator,
        // which also emits its [ObservableProperty] and [RelayCommand] members. When it emits
        // nothing for the class (no base class, or a DTO without properties), they stay here.
        if (ObservableDtoViewModelGeneratorHelper.EmitsClass(compilation, classSymbol, cancellationToken))
        {
            return null;
        }

        var (hasAnyBase, inheritFromViewModel) = classSymbol.CheckBaseClasses();

        // [INotifyPropertyChanged] on the class or a base class gives it RaisePropertyChanged
        // via the INPC pipeline, so it qualifies as a valid base for [ObservableProperty] etc.
        // even without ObservableObject / ViewModelBase inheritance.
        if (!hasAnyBase && !ClassOrBaseClassHasINotifyPropertyChangedAttribute(classSymbol))
        {
            return null;
        }

        var allObservableProperties = new List<ObservablePropertyToGenerate>();
        var allRelayCommands = new List<RelayCommandToGenerate>();
        var allComputedProperties = new List<ComputedPropertyToGenerate>();

        // The symbol covers every partial declaration of the class, so one inspection is enough.
        var result = ViewModelInspector.Inspect(
            compilation,
            classSymbol,
            inheritFromViewModel,
            cancellationToken);

        if (result.FoundAnythingToGenerate)
        {
            result.ApplyCommandsAndProperties(
                allObservableProperties,
                allRelayCommands,
                allComputedProperties);
        }

        // Without any command types there are no commands to generate (AtcXamlToolkit0026); a project
        // without a platform package gets the portable ones of the core package.
        if (compilation.LacksRelayCommandTypes())
        {
            allRelayCommands.Clear();
        }

        cancellationToken.ThrowIfCancellationRequested();
        var cultureChange = CultureChangeInspector.Inspect(compilation, classSymbol);

        // A class whose only command is left out for a base class's member keeps its model, which reports it
        // (AtcXamlToolkit0038) and generates nothing.
        if (allObservableProperties.Count == 0 &&
            allRelayCommands.Count == 0 &&
            cultureChange is null &&
            (result.InheritedCommands.Count == 0 || compilation.LacksRelayCommandTypes()))
        {
            return null;
        }

        ComputedPropertyInspector.LinkToObservableProperties(allObservableProperties, allComputedProperties);

        cancellationToken.ThrowIfCancellationRequested();

        // Only AutoSetIsBusy code uses the view model's IUiDispatcher.
        var autoSetIsBusyCommands = allRelayCommands.FindAll(x => x.AutoSetIsBusy);
        var uiDispatcherMember = autoSetIsBusyCommands.Count > 0
            ? UiDispatcherMemberInspector.Inspect(
                classSymbol,
                compilation,
                autoSetIsBusyCommands.SelectMany(x => x.ParameterNames))
            : UiDispatcherMemberInspectorResult.None;

        return new ViewModelToGenerate(
            NamespaceName: classSymbol.GetNamespaceName(),
            ClassName: classSymbol.Name,
            ClassAccessModifier: classSymbol.GetAccessModifier(),
            XamlPlatform: compilation.GetXamlPlatform(),
            PropertiesToGenerate: new EquatableArray<ObservablePropertyToGenerate>(allObservableProperties.ToArray()),
            RelayCommandsToGenerate: new EquatableArray<RelayCommandToGenerate>(allRelayCommands.ToArray()))
        {
            TypeParameterList = classSymbol.GetTypeParameterList(),
            ContainingTypeDeclarations = classSymbol.GetContainingTypeDeclarations(),
            HintName = classSymbol.GetHintName(),
            UiDispatcherMemberAccess = uiDispatcherMember.MemberAccess,
            UsesPortableRelayCommands = compilation.UsesPortableRelayCommands(),
            RaiseWithCachedArgs = PropertyChangedRaiseInspector.UsesCachedArgs(classSymbol),
            ConflictingUiDispatcherMemberNames = uiDispatcherMember.ConflictingMemberNames,
            ClassLocation = uiDispatcherMember.ConflictingMemberNames.IsEmpty
                ? null
                : DiagnosticLocation.From(classSymbol.Locations[0]),
            DuplicateCommands = new EquatableArray<DuplicateCommandToReport>(result.DuplicateCommands.ToArray()),

            // Without command types no command is generated, so none hides anything.
            InheritedCommands = compilation.LacksRelayCommandTypes()
                ? EquatableArray<InheritedCommandToReport>.Empty
                : new EquatableArray<InheritedCommandToReport>(result.InheritedCommands.ToArray()),
            DisposeCommands = allRelayCommands.Count > 0
                ? result.DisposeCommands
                : null,
            CultureChange = cultureChange,
            BaseList = cultureChange is { OverridesBase: false }
                ? QualifiedNames.ICultureChangeListener
                : string.Empty,
        };
    }

    /// <summary>
    /// Transform for the <c>[INotifyPropertyChanged]</c> emission pipeline: the model used by the INPC
    /// code-emission step.
    /// </summary>
    /// <param name="classSymbol">A class that carries <c>[INotifyPropertyChanged]</c>.</param>
    /// <param name="cancellationToken">The token the generator driver cancels when the run is no longer needed.</param>
    /// <returns>The model for the INPC code-emission step, or <c>null</c> when the attribute does not apply.</returns>
    public static INotifyPropertyChangedTarget? GetINotifyPropertyChangedTarget(
        INamedTypeSymbol classSymbol,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Nothing is generated where the attribute cannot apply; AtcXamlToolkit0017 tells why.
        if (GetINotifyPropertyChangedNotApplied(classSymbol) is { GeneratesNothing: true })
        {
            return null;
        }

        return new INotifyPropertyChangedTarget(
            NamespaceName: classSymbol.GetNamespaceName(),
            ClassName: classSymbol.Name,
            AccessModifier: classSymbol.GetAccessModifier())
        {
            TypeParameterList = classSymbol.GetTypeParameterList(),
            ContainingTypeDeclarations = classSymbol.GetContainingTypeDeclarations(),
            HintName = classSymbol.GetHintName(),
            IsSealed = classSymbol.IsSealed,
            GenerateDocumentation = FrameworkElementInspectorHelper.HasGenerateDocumentationDefaultAttribute(classSymbol),
            HidingMembers = GetHidingMembers(classSymbol),
            FollowsCulture = CultureChangeInspector.FollowsCulture(classSymbol),
            DeclaresOnPropertyChangedWithArgs = classSymbol
                .GetMembers(NameConstants.OnPropertyChanged)
                .OfType<IMethodSymbol>()
                .Any(TakesPropertyChangedEventArgs),
        };
    }

    /// <summary>
    /// The generated members that hide a member of a base class, which implements the interface
    /// by hand: the PropertyChanged event hides any member of that name, a method hides the
    /// members of that name that are not methods and the methods with its signature.
    /// </summary>
    private static EquatableArray<string> GetHidingMembers(
        INamedTypeSymbol classSymbol)
    {
        var hidingMembers = new List<string>();

        if (HidesABaseMember(classSymbol, NameConstants.PropertyChanged, hasTheSignature: null))
        {
            hidingMembers.Add(NameConstants.PropertyChanged);
        }

        foreach (var name in new[] { NameConstants.RaisePropertyChanged, NameConstants.OnPropertyChanged })
        {
            if (HidesABaseMember(classSymbol, name, TakesAPropertyName))
            {
                hidingMembers.Add(name);
            }
        }

        if (HidesABaseMember(classSymbol, NameConstants.OnPropertyChanged, TakesPropertyChangedEventArgs))
        {
            hidingMembers.Add(NameConstants.OnPropertyChangedWithArgs);
        }

        if (HidesABaseMember(classSymbol, NameConstants.Set, IsSetMethod))
        {
            hidingMembers.Add(NameConstants.Set);
        }

        return new EquatableArray<string>(hidingMembers.ToArray());
    }

    private static bool HidesABaseMember(
        INamedTypeSymbol classSymbol,
        string name,
        Func<IMethodSymbol, bool>? hasTheSignature)
    {
        for (var baseType = classSymbol.BaseType; baseType is not null; baseType = baseType.BaseType)
        {
            foreach (var member in baseType.GetMembers(name))
            {
                if (!member.IsVisibleToDerivedClass(classSymbol.ContainingAssembly))
                {
                    continue;
                }

                if (hasTheSignature is null ||
                    member is not IMethodSymbol method ||
                    hasTheSignature(method))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// RaisePropertyChanged(string) and OnPropertyChanged(string).
    /// </summary>
    /// <param name="method">The method whose signature is checked.</param>
    /// <returns>True when the method is not generic and takes a single string parameter, passed by value; otherwise, false.</returns>
    internal static bool TakesAPropertyName(IMethodSymbol method)
        => method.Arity == 0 &&
           method.Parameters.Length == 1 &&
           IsPropertyNameParameter(method.Parameters[0]);

    /// <summary>
    /// OnPropertyChanged(PropertyChangedEventArgs).
    /// </summary>
    private static bool TakesPropertyChangedEventArgs(IMethodSymbol method)
        => method.Arity == 0 &&
           method.Parameters.Length == 1 &&
           method.Parameters[0].RefKind == RefKind.None &&
           method.Parameters[0].Type.Name == nameof(System.ComponentModel.PropertyChangedEventArgs);

    /// <summary>
    /// Set&lt;T&gt;(ref T, T, string).
    /// </summary>
    private static bool IsSetMethod(IMethodSymbol method)
        => method.Arity == 1 &&
           method.Parameters.Length == 3 &&
           method.Parameters[0].RefKind != RefKind.None &&
           SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, method.TypeParameters[0]) &&
           method.Parameters[1].RefKind == RefKind.None &&
           SymbolEqualityComparer.Default.Equals(method.Parameters[1].Type, method.TypeParameters[0]) &&
           IsPropertyNameParameter(method.Parameters[2]);

    private static bool IsPropertyNameParameter(IParameterSymbol parameter)
        => parameter.RefKind == RefKind.None &&
           parameter.Type.SpecialType == SpecialType.System_String;

    /// <summary>
    /// Symbol-level check for the <c>[INotifyPropertyChanged]</c> attribute. Used during the
    /// main semantic transform when we already have an <see cref="INamedTypeSymbol"/> in hand.
    /// </summary>
    /// <param name="classSymbol">The class symbol to inspect.</param>
    /// <returns>True when the class carries an <c>[INotifyPropertyChanged]</c> attribute.</returns>
    public static bool ClassHasINotifyPropertyChangedAttribute(
        INamedTypeSymbol classSymbol)
    {
        foreach (var attribute in classSymbol.GetAttributes())
        {
            if (attribute.GetToolkitAttributeName()
                is NameConstants.INotifyPropertyChanged
                or NameConstants.INotifyPropertyChangedAttribute)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Tells whether the class or one of its base classes carries <c>[INotifyPropertyChanged]</c>,
    /// so it has the generated <c>RaisePropertyChanged</c>.
    /// </summary>
    /// <param name="classSymbol">The class symbol to inspect.</param>
    /// <returns>True when the class or a base class carries the attribute.</returns>
    public static bool ClassOrBaseClassHasINotifyPropertyChangedAttribute(
        INamedTypeSymbol classSymbol)
    {
        for (var type = classSymbol; type is not null; type = type.BaseType)
        {
            if (ClassHasINotifyPropertyChangedAttribute(type))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Tells whether generated properties of the class can raise <c>PropertyChanged</c>: the class
    /// inherits a toolkit base class, or it or a base class carries <c>[INotifyPropertyChanged]</c>.
    /// </summary>
    /// <param name="classSymbol">The class symbol to inspect.</param>
    /// <returns>True when the class can raise PropertyChanged.</returns>
    public static bool CanRaisePropertyChanged(INamedTypeSymbol classSymbol)
        => classSymbol.CheckBaseClasses().HasAnyBase ||
           ClassOrBaseClassHasINotifyPropertyChangedAttribute(classSymbol);

    /// <summary>
    /// Tells whether one of the generators makes the commands of the class's <c>[RelayCommand]</c>
    /// methods: <see cref="ObservableDtoViewModelGenerator"/> for a DTO view model it emits,
    /// <see cref="ViewModelGenerator"/> for a class that can raise <c>PropertyChanged</c>, and
    /// <see cref="FrameworkElementGenerator"/> for a control, a window, a behavior or a helper.
    /// The same checks decide it in each generator.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="classSymbol">The class.</param>
    /// <returns>True when a generator makes the commands; otherwise, false.</returns>
    public static bool GeneratesCommandsFor(
        Compilation compilation,
        INamedTypeSymbol classSymbol)
        => ObservableDtoViewModelGeneratorHelper.EmitsClass(compilation, classSymbol) ||
           CanRaisePropertyChanged(classSymbol) ||
           (!PropertyTemplateInspector.IsTemplate(classSymbol) &&
            classSymbol.HasAnythingAroundFrameworkElement());

    /// <summary>
    /// Tells why <c>[INotifyPropertyChanged]</c> does not apply to the class as written, for
    /// <c>AtcXamlToolkit0017</c>, and whether nothing is generated for it then.
    /// </summary>
    /// <param name="classSymbol">The class that carries the attribute.</param>
    /// <returns>The reason and whether nothing is generated, or null when the attribute applies.</returns>
    public static (string Reason, bool GeneratesNothing)? GetINotifyPropertyChangedNotApplied(
        INamedTypeSymbol classSymbol)
    {
        if (classSymbol.IsRecord)
        {
            return ("it is a record, and the attribute supports classes only, so nothing is generated for it", true);
        }

        if (classSymbol.IsStatic)
        {
            return ("a static class cannot implement INotifyPropertyChanged, so nothing is generated for the attribute", true);
        }

        if (classSymbol.BaseType is not { SpecialType: not SpecialType.System_Object } baseType)
        {
            return null;
        }

        // These base classes have PropertyChanged, RaisePropertyChanged, OnPropertyChanged and Set.
        if (classSymbol.CheckBaseClasses().HasAnyBase ||
            ClassOrBaseClassHasINotifyPropertyChangedAttribute(baseType))
        {
            return ($"its base class '{baseType.Name}' already implements INotifyPropertyChanged, so nothing is generated for the attribute: the class uses the base's PropertyChanged, RaisePropertyChanged, OnPropertyChanged and Set", true);
        }

        // A base class that implements the interface in its own way may lack the members the
        // class calls, so the class keeps getting them.
        if (baseType.AllInterfaces.Any(x => x.ToFullyQualifiedTypeName() == QualifiedNames.INotifyPropertyChanged))
        {
            return ($"its base class '{baseType.Name}' already implements INotifyPropertyChanged, and the generated PropertyChanged event hides the base's, so the changes the base raises do not reach subscribers", false);
        }

        return null;
    }

    /// <summary>
    /// Returns true when the field or property carries an <c>[ObservableProperty]</c> attribute. Shared by
    /// the main semantic flow and several diagnostic pipelines that need to know which fields
    /// will produce a generated property, and which partial properties a generated implementation.
    /// </summary>
    /// <param name="memberSymbol">The field or property symbol to inspect.</param>
    /// <returns>True when the member carries an <c>[ObservableProperty]</c> attribute.</returns>
    public static bool HasObservablePropertyAttribute(ISymbol memberSymbol)
    {
        foreach (var attribute in memberSymbol.GetAttributes())
        {
            if (attribute.GetToolkitAttributeName()
                is NameConstants.ObservableProperty
                or NameConstants.ObservablePropertyAttribute)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Tells whether the generated setter of an <c>[ObservableProperty]</c> member validates the new value: the member
    /// has <c>[NotifyDataErrorInfo]</c>, or its class or a base class has it, the class can validate, and the member has
    /// a validation attribute. A member without one is left out there: <c>ValidateProperty</c> would find nothing to
    /// check and clear the errors code set with <c>AddError</c>. The generator and the partial-property refactoring
    /// both ask this.
    /// </summary>
    /// <param name="memberSymbol">The <c>[ObservableProperty]</c> field or partial property.</param>
    /// <returns>True when the setter calls <c>ValidateProperty</c>.</returns>
    public static bool ValidatesOnChange(ISymbol memberSymbol)
    {
        var attributes = memberSymbol.GetAttributes();
        if (attributes.Any(static x => x.IsAttribute(AttributeMetadataNames.NotifyDataErrorInfo)))
        {
            return true;
        }

        return memberSymbol.ContainingType is { } classSymbol &&
               attributes.Any(static x => IsValidationAttribute(x.AttributeClass)) &&
               CanValidate(classSymbol) &&
               ClassOrBaseClassHasNotifyDataErrorInfo(classSymbol);
    }

    /// <summary>
    /// Tells whether the class has the <c>ValidateProperty</c> a validating setter calls: it derives from
    /// <c>ObservableValidator</c>, or a toolkit base class that does.
    /// </summary>
    /// <param name="classSymbol">The class symbol to inspect.</param>
    /// <returns>True when the class can validate.</returns>
    public static bool CanValidate(INamedTypeSymbol classSymbol)
        => classSymbol.InheritsFrom(
            NameConstants.ObservableValidator,
            NameConstants.ViewModelBase,
            NameConstants.MainWindowViewModelBase,
            NameConstants.ViewModelDialogBase);

    private static bool ClassOrBaseClassHasNotifyDataErrorInfo(
        INamedTypeSymbol classSymbol)
    {
        for (var type = classSymbol; type is not null; type = type.BaseType)
        {
            if (type.GetAttributes().Any(static x => x.IsAttribute(AttributeMetadataNames.NotifyDataErrorInfo)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsValidationAttribute(INamedTypeSymbol? attributeClass)
    {
        for (var type = attributeClass; type is { TypeKind: not TypeKind.Error }; type = type.BaseType)
        {
            if (AttributeMetadataNames.Is(type, "System.ComponentModel.DataAnnotations.ValidationAttribute"))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Gets the framework-element property attribute on a field or property, without the Attribute suffix:
    /// <c>DependencyProperty</c>, <c>StyledProperty</c>, <c>AttachedProperty</c> or <c>DirectProperty</c>. FrameworkElementGenerator
    /// generates such a member, so ViewModelGenerator leaves out an <c>[ObservableProperty]</c> beside it.
    /// </summary>
    /// <param name="memberSymbol">The field or property symbol to inspect.</param>
    /// <returns>The attribute name, or <c>null</c> when the member carries none of them.</returns>
    public static string? GetFrameworkElementPropertyAttributeName(
        ISymbol memberSymbol)
    {
        foreach (var attribute in memberSymbol.GetAttributes())
        {
            switch (attribute.GetToolkitAttributeName())
            {
                case NameConstants.DependencyProperty or NameConstants.DependencyPropertyAttribute:
                    return NameConstants.DependencyProperty;
                case NameConstants.StyledProperty or NameConstants.StyledPropertyAttribute:
                    return NameConstants.StyledProperty;
                case NameConstants.AttachedProperty or NameConstants.AttachedPropertyAttribute:
                    return NameConstants.AttachedProperty;
                case NameConstants.DirectProperty or NameConstants.DirectPropertyAttribute:
                    return NameConstants.DirectProperty;
            }
        }

        return null;
    }

    /// <summary>
    /// The name of the property generated from an <c>[ObservableProperty]</c> field: the explicit name when it has
    /// one, else the field's name, without its prefix and with an upper-case first letter. A name that is empty or
    /// only white space is no name. <c>ObservablePropertyInspector</c> and the diagnostics both use it.
    /// </summary>
    /// <param name="fieldName">The field's name.</param>
    /// <param name="explicitName">The attribute's <c>Name</c> argument, or <see langword="null"/>.</param>
    /// <returns>The property name.</returns>
    public static string GetPropertyName(
        string fieldName,
        string? explicitName)
        => (string.IsNullOrWhiteSpace(explicitName) ? fieldName : explicitName!)
            .RemovePrefixFromField()
            .EnsureFirstCharacterToUpper();

    /// <summary>
    /// The name of the command generated from a <c>[RelayCommand]</c> method: the explicit name when it has one,
    /// else the method's name, with an upper-case first letter, without a <c>Handler</c> suffix and with a
    /// <c>Command</c> suffix, and with an <c>X</c> added when that is the method's own name. A name that is empty or
    /// only white space is no name, and one that gives no C# identifier is not used (<c>AtcXamlToolkit0036</c>).
    /// <c>RelayCommandInspector</c> and the diagnostics both use it.
    /// </summary>
    /// <param name="methodName">The method's name.</param>
    /// <param name="explicitName">The attribute's <c>Name</c> argument, or <see langword="null"/>.</param>
    /// <returns>The command property name.</returns>
    public static string GetCommandName(
        string methodName,
        string? explicitName)
        => IsUsableCommandName(explicitName)
            ? ToCommandName(methodName, explicitName!)
            : ToCommandName(methodName, methodName);

    /// <summary>
    /// Tells whether a <c>[RelayCommand]</c> name gives a command name that is a C# identifier, such as not
    /// <c>"Save item"</c> or <c>"2Save"</c>. A name that is empty or only white space is no name, and not usable.
    /// </summary>
    /// <param name="explicitName">The attribute's <c>Name</c> argument, or <see langword="null"/>.</param>
    /// <returns>True when the command is named after it.</returns>
    public static bool IsUsableCommandName(string? explicitName)
        => !string.IsNullOrWhiteSpace(explicitName) &&
           SyntaxFacts.IsValidIdentifier(ToCommandName(methodName: string.Empty, explicitName!));

    private static string ToCommandName(
        string methodName,
        string name)
    {
        var commandName = name.EnsureFirstCharacterToUpper();

        if (commandName.EndsWith(NameConstants.Handler, StringComparison.Ordinal))
        {
            commandName = commandName.Substring(0, commandName.Length - NameConstants.Handler.Length);
        }

        if (!commandName.EndsWith(NameConstants.Command, StringComparison.Ordinal))
        {
            commandName += NameConstants.Command;
        }

        if (commandName == methodName)
        {
            commandName += "X";
        }

        return commandName;
    }

    /// <summary>
    /// The name of the property generated from an <c>[ObservableProperty]</c> field, read the way
    /// <c>ObservablePropertyInspector</c> reads it. See <see cref="GetPropertyName"/>.
    /// </summary>
    /// <param name="fieldSymbol">The <c>[ObservableProperty]</c>-decorated field to derive the property name from.</param>
    /// <returns>The PascalCase property name the generator will emit for the given field.</returns>
    public static string GetGeneratedPropertyName(IFieldSymbol fieldSymbol)
    {
        foreach (var attribute in fieldSymbol.GetAttributes())
        {
            if (attribute.GetToolkitAttributeName() is not (
                NameConstants.ObservableProperty
                or NameConstants.ObservablePropertyAttribute))
            {
                continue;
            }

            // The name is read as ObservablePropertyInspector reads it, also while the attribute is not resolved.
            return GetPropertyName(fieldSymbol.Name, ObservablePropertyOptions.Read(attribute).PropertyName);
        }

        return GetPropertyName(fieldSymbol.Name, explicitName: null);
    }

    /// <summary>
    /// Returns true when the method carries a <c>[RelayCommand]</c> attribute.
    /// </summary>
    /// <param name="methodSymbol">The method symbol to inspect.</param>
    /// <returns>True when the method carries a <c>[RelayCommand]</c> attribute.</returns>
    public static bool MethodHasRelayCommandAttribute(
        IMethodSymbol methodSymbol)
    {
        foreach (var attribute in methodSymbol.GetAttributes())
        {
            if (attribute.GetToolkitAttributeName()
                is NameConstants.RelayCommand
                or NameConstants.RelayCommandAttribute)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The name of the command generated from a <c>[RelayCommand]</c> method, read the way
    /// <c>RelayCommandInspector</c> reads it. See <see cref="GetCommandName"/>.
    /// </summary>
    /// <param name="methodSymbol">The <c>[RelayCommand]</c>-decorated method to derive the command name from.</param>
    /// <returns>The PascalCase command property name the generator will emit for the given method.</returns>
    public static string GetGeneratedCommandName(IMethodSymbol methodSymbol)
    {
        foreach (var attribute in methodSymbol.GetAttributes())
        {
            if (attribute.GetToolkitAttributeName() is not (
                NameConstants.RelayCommand
                or NameConstants.RelayCommandAttribute))
            {
                continue;
            }

            // The name is read as RelayCommandInspector reads it.
            return GetCommandName(methodSymbol.Name, RelayCommandOptions.Read(attribute).CommandName);
        }

        return GetCommandName(methodSymbol.Name, explicitName: null);
    }

    /// <summary>
    /// Pulls a string identifier out of an attribute argument that is either a
    /// literal (<c>"Foo"</c>) or a <c>nameof(Foo)</c> expression. Returns null
    /// for any other shape.
    /// </summary>
    /// <param name="argument">The attribute-argument syntax to inspect.</param>
    /// <returns>The literal value or <c>nameof</c>-target identifier; otherwise <c>null</c>.</returns>
    public static string? ExtractAttributeStringArgument(
        AttributeArgumentSyntax argument)
    {
        if (argument.Expression is LiteralExpressionSyntax literal &&
            literal.IsKind(SyntaxKind.StringLiteralExpression))
        {
            return literal.Token.ValueText;
        }

        if (argument.Expression is not InvocationExpressionSyntax invocation)
        {
            return null;
        }

        if (invocation.Expression is not IdentifierNameSyntax invokedName ||
            invokedName.Identifier.Text != "nameof" ||
            invocation.ArgumentList.Arguments.Count != 1)
        {
            return null;
        }

        return invocation.ArgumentList.Arguments[0].Expression is IdentifierNameSyntax id
            ? id.Identifier.Text
            : null;
    }
}