// ReSharper disable ForeachCanBePartlyConvertedToQueryUsingAnotherGetEnumerator
namespace Atc.XamlToolkit.SourceGenerators.Inspectors;

internal static class ObservablePropertyInspector
{
    public static List<ObservablePropertyToGenerate> Inspect(
        Compilation compilation,
        INamedTypeSymbol classSymbol,
        ImmutableArray<ISymbol> memberSymbols,
        bool inheritFromViewModel)
    {
        var result = new List<ObservablePropertyToGenerate>();

        // Project-level default for the GenerateDocumentation flag, opted in via
        // [assembly: GenerateDocumentationDefault]. When present, fields that
        // don't set the flag explicitly still emit the default summary.
        var generateDocumentationDefault = HasGenerateDocumentationDefaultAttribute(classSymbol);

        foreach (var memberSymbol in memberSymbols)
        {
            if (!IsCandidate(memberSymbol))
            {
                continue;
            }

            var memberAttributes = memberSymbol.GetAttributes();

            var observablePropertyAttribute = memberAttributes
                .FirstOrDefault(x => x.GetToolkitAttributeName()
                    is NameConstants.ObservablePropertyAttribute
                    or NameConstants.ObservableProperty);

            // FrameworkElementGenerator generates a member that is also a dependency, styled or attached property;
            // ViewModelDiagnosticHelper reports the [ObservableProperty] beside it.
            if (observablePropertyAttribute is null ||
                ViewModelGeneratorHelper.GetFrameworkElementPropertyAttributeName(memberSymbol) is not null)
            {
                continue;
            }

            AppendPropertyToGenerate(
                compilation,
                classSymbol,
                memberSymbol,
                memberAttributes,
                observablePropertyAttribute,
                inheritFromViewModel,
                generateDocumentationDefault,
                result);
        }

        return result;
    }

    /// <summary>
    /// A private field with a lower-case first letter, or the definition of a partial property. A partial
    /// property the generator cannot implement is reported by ViewModelDiagnosticHelper.
    /// </summary>
    private static bool IsCandidate(ISymbol memberSymbol)
        => memberSymbol switch
        {
            IFieldSymbol fieldSymbol => fieldSymbol.DeclaredAccessibility == Accessibility.Private &&
                                        !char.IsUpper(fieldSymbol.Name[0]),
            IPropertySymbol propertySymbol => propertySymbol.IsPartialDefinition,
            _ => false,
        };

    private static bool HasGenerateDocumentationDefaultAttribute(
        INamedTypeSymbol classSymbol)
    {
        var assemblySymbol = classSymbol.ContainingAssembly;
        if (assemblySymbol is null)
        {
            return false;
        }

        foreach (var attribute in assemblySymbol.GetAttributes())
        {
            if (attribute.GetToolkitAttributeName()
                is NameConstants.GenerateDocumentationDefault
                or NameConstants.GenerateDocumentationDefaultAttribute)
            {
                return true;
            }
        }

        return false;
    }

    [SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK.")]
    private static void AppendPropertyToGenerate(
        Compilation compilation,
        INamedTypeSymbol classSymbol,
        ISymbol memberSymbol,
        ImmutableArray<AttributeData> memberAttributes,
        AttributeData observablePropertyAttribute,
        bool inheritFromViewModel,
        bool generateDocumentationDefault,
        List<ObservablePropertyToGenerate> propertiesToGenerate)
    {
        // A partial property the generator cannot implement (implemented by the user, static, an indexer,
        // without get or set, written before C# 14) gets nothing; ViewModelDiagnosticHelper reports it.
        PropertyDeclarationSyntax? partialPropertyDeclaration = null;
        if (memberSymbol is IPropertySymbol partialPropertySymbol &&
            (!partialPropertySymbol.IsImplementablePartialDefinition() ||
             (partialPropertyDeclaration = partialPropertySymbol.GetDeclarationThatCanUseFieldKeyword()) is null))
        {
            return;
        }

        var memberType = memberSymbol is IPropertySymbol propertySymbol
            ? propertySymbol.Type
            : ((IFieldSymbol)memberSymbol).Type;

        var options = ObservablePropertyOptions.Read(observablePropertyAttribute);

        var propertyNamesToInvalidate = options.DependentPropertyNames?.ToList();

        var commandNamesToInvalidate = options.DependentCommandNames?.ToArray();

        // BroadcastOnChange calls Broadcast: without one it is ignored, and reported as AtcXamlToolkit0013.
        var broadcastOnChange = options.BroadcastOnChange &&
                                classSymbol.CanBroadcast(memberType);

        // UseIsDirty sets the IsDirty property of ViewModelBase; another class has none to set.
        var useIsDirty = inheritFromViewModel && options.UseIsDirty == true;

        // Resolve GenerateDocumentation with three-state semantics:
        //   - explicit per-property `= true`  → on
        //   - explicit per-property `= false` → off (overrides assembly default)
        //   - not specified                   → fall back to assembly-level default
        var generateDocumentation = options.GenerateDocumentation ?? generateDocumentationDefault;

        foreach (var attr in memberAttributes)
        {
            if (attr.GetToolkitAttributeName()
                is not NameConstants.NotifyPropertyChangedForAttribute
                and not NameConstants.NotifyPropertyChangedFor)
            {
                continue;
            }

            propertyNamesToInvalidate ??= [];

            foreach (var name in ObservablePropertyOptions.ReadNotifyNames(attr))
            {
                if (!propertyNamesToInvalidate.Contains(name, StringComparer.Ordinal))
                {
                    propertyNamesToInvalidate.Add(name);
                }
            }
        }

        // [NotifyCanExecuteChangedFor("FooCommand")] — companion attribute that
        // augments the existing DependentCommandNames list.
        List<string>? extraCommandNames = null;

        foreach (var attr in memberAttributes)
        {
            if (attr.GetToolkitAttributeName()
                is not NameConstants.NotifyCanExecuteChangedForAttribute
                and not NameConstants.NotifyCanExecuteChangedFor)
            {
                continue;
            }

            extraCommandNames ??= [];

            foreach (var name in ObservablePropertyOptions.ReadNotifyNames(attr))
            {
                if (!extraCommandNames.Contains(name, StringComparer.Ordinal))
                {
                    extraCommandNames.Add(name);
                }
            }
        }

        if (extraCommandNames is not null)
        {
            commandNamesToInvalidate = commandNamesToInvalidate is null
                ? extraCommandNames.ToArray()
                : commandNamesToInvalidate.Concat(extraCommandNames).Distinct(StringComparer.Ordinal).ToArray();
        }

        // [NotifyDataErrorInfo] — companion attribute that opts the setter
        // into inline validation. The generator emits a ValidateProperty(...)
        // call after the value is stored in the setter.
        var validatesOnChange = false;

        foreach (var attr in memberAttributes)
        {
            if (attr.GetToolkitAttributeName()
                is NameConstants.NotifyDataErrorInfoAttribute
                or NameConstants.NotifyDataErrorInfo)
            {
                validatesOnChange = true;
                break;
            }
        }

        var requiredNamespaces = new SortedSet<string>(StringComparer.Ordinal);

        var propertyToGenerate = partialPropertyDeclaration is not null
            ? CreateForPartialProperty(compilation, (IPropertySymbol)memberSymbol, memberAttributes, partialPropertyDeclaration, generateDocumentation)
            : CreateForField((IFieldSymbol)memberSymbol, memberAttributes, options, generateDocumentation, requiredNamespaces);

        // The callbacks are copied as written, so they may need the usings of the member's file.
        var usingDirectives = new SortedSet<string>(StringComparer.Ordinal);
        CopiedTextImportsInspector.AddImportsFor(
            compilation,
            observablePropertyAttribute,
            classSymbol,
            memberSymbol.ContainingType,
            [options.BeforeChangedCallback, options.AfterChangedCallback],
            requiredNamespaces,
            usingDirectives);

        propertiesToGenerate.Add(
            propertyToGenerate with
            {
                PropertyNamesToInvalidate = new EquatableArray<string>(propertyNamesToInvalidate?.ToArray() ?? []),
                CommandNamesToInvalidate = new EquatableArray<string>(commandNamesToInvalidate ?? []),
                BeforeChangedCallback = options.BeforeChangedCallback,
                AfterChangedCallback = options.AfterChangedCallback,
                BroadcastOnChange = broadcastOnChange,
                UseIsDirty = useIsDirty,
                GeneratePartialHooks = options.GeneratePartialHooks,
                OldValueIsNullable = options.GeneratePartialHooks && memberType.CanTakeNullableAnnotation(),
                ValidatesOnChange = validatesOnChange,
                UseEqualityComparer = !memberType.SupportsEqualityOperator(),
                RequiredNamespaces = new EquatableArray<string>(requiredNamespaces.ToArray()),
                UsingDirectives = new EquatableArray<string>(usingDirectives.ToArray()),
            });
    }

    /// <summary>
    /// A property named after the field, with the field's attributes and documentation copied to it.
    /// </summary>
    private static ObservablePropertyToGenerate CreateForField(
        IFieldSymbol fieldSymbol,
        ImmutableArray<AttributeData> fieldAttributes,
        ObservablePropertyOptions options,
        bool generateDocumentation,
        ISet<string> requiredNamespaces)
    {
        // A field named 'value' would be hidden by the setter's implicit parameter.
        var backingFieldName = fieldSymbol.Name == "value"
            ? "this.value"
            : fieldSymbol.Name.EscapeKeyword();

        // The diagnostics name the property with the same method.
        var propertyName = ViewModelGeneratorHelper.GetPropertyName(fieldSymbol.Name, options.PropertyName);

        var customAttributes = fieldSymbol.ExtractCustomAttributes(requiredNamespaces);

        // The namespaces of every attribute of the field are imported, also of those written
        // with global:: names: callback text copied as written may rely on them.
        if (customAttributes is not null)
        {
            foreach (var attr in fieldAttributes)
            {
                attr.AddRequiredNamespacesTo(requiredNamespaces);
            }
        }

        var documentationComments = fieldSymbol.ExtractDocumentationComments();

        return new ObservablePropertyToGenerate(
            propertyName,
            fieldSymbol.Type.ToFullyQualifiedTypeName(),
            backingFieldName,
            fieldSymbol.IsReadOnly)
        {
            IsRequired = options.IsRequired,
            GenerateDocumentation = generateDocumentation,
            SetterAccessModifier = fieldSymbol.ContainingType.NarrowAccessModifier(options.SetterAccessModifier),
            CustomAttributes = new EquatableArray<string>(customAttributes?.ToArray() ?? []),
            DocumentationComments = new EquatableArray<string>(documentationComments?.ToArray() ?? []),
        };
    }

    /// <summary>
    /// The implementation of a partial property: the declaration's name, type and modifiers, and the
    /// accessibility of each accessor, as the compiler requires them to match. The compiler gives the
    /// implementation the declaration's attributes and documentation, so neither is copied.
    /// </summary>
    private static ObservablePropertyToGenerate CreateForPartialProperty(
        Compilation compilation,
        IPropertySymbol propertySymbol,
        ImmutableArray<AttributeData> propertyAttributes,
        PropertyDeclarationSyntax declaration,
        bool generateDocumentation)
        => new(
            propertySymbol.Name,
            propertySymbol.Type.ToFullyQualifiedTypeName(),
            "field",
            IsReadOnly: false)
        {
            PartialPropertyModifiers = declaration.GetModifiersWithoutPartial(),
            GetterAccessModifier = declaration.GetAccessorModifiers(SyntaxKind.GetAccessorDeclaration),
            SetterAccessModifier = declaration.GetAccessorModifiers(SyntaxKind.SetAccessorDeclaration),
            GenerateDocumentation = generateDocumentation && propertySymbol.ExtractPropertyDocumentationComments() is null,
            RaisesByName = propertyAttributes.Any(IsObsoleteOrExperimental),

            // Read at the type: a #nullable directive may stand between the attributes and the type.
            NullableAnnotationsDisabled = !compilation
                .GetSemanticModel(declaration.SyntaxTree)
                .GetNullableContext(declaration.Type.SpanStart)
                .AnnotationsEnabled(),
        };

    private static bool IsObsoleteOrExperimental(AttributeData attribute)
        => attribute.AttributeClass is { } attributeClass &&
           (AttributeMetadataNames.Is(attributeClass, "System.ObsoleteAttribute") ||
            AttributeMetadataNames.Is(attributeClass, "System.Diagnostics.CodeAnalysis.ExperimentalAttribute"));
}