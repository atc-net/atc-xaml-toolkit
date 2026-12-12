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
            if (memberSymbol is not IFieldSymbol fieldSymbol)
            {
                continue;
            }

            if (fieldSymbol.DeclaredAccessibility != Accessibility.Private)
            {
                continue;
            }

            if (char.IsUpper(fieldSymbol.Name[0]))
            {
                continue;
            }

            var fieldSymbolAttributes = fieldSymbol.GetAttributes();

            var fieldPropertyAttribute = fieldSymbolAttributes
                .FirstOrDefault(x => x.GetToolkitAttributeName()
                    is NameConstants.ObservablePropertyAttribute
                    or NameConstants.ObservableProperty);

            if (fieldPropertyAttribute is null)
            {
                continue;
            }

            AppendPropertyToGenerate(
                compilation,
                classSymbol,
                fieldSymbol,
                fieldSymbolAttributes,
                fieldPropertyAttribute,
                inheritFromViewModel,
                generateDocumentationDefault,
                result);
        }

        return result;
    }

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
        IFieldSymbol fieldSymbol,
        ImmutableArray<AttributeData> fieldSymbolAttributes,
        AttributeData fieldPropertyAttribute,
        bool inheritFromViewModel,
        bool generateDocumentationDefault,
        List<ObservablePropertyToGenerate> propertiesToGenerate)
    {
        // A field named 'value' would be hidden by the setter's implicit parameter.
        var backingFieldName = fieldSymbol.Name == "value"
            ? "this.value"
            : fieldSymbol.Name.EscapeKeyword();
        var propertyType = fieldSymbol.Type.ToFullyQualifiedTypeName();

        var options = ObservablePropertyOptions.Read(fieldPropertyAttribute);

        // The diagnostics name the property with the same method.
        var propertyName = ViewModelGeneratorHelper.GetPropertyName(fieldSymbol.Name, options.PropertyName);

        var propertyNamesToInvalidate = options.DependentPropertyNames?.ToList();

        var commandNamesToInvalidate = options.DependentCommandNames?.ToArray();

        // BroadcastOnChange calls Broadcast: without one it is ignored, and reported as AtcXamlToolkit0013.
        var broadcastOnChange = options.BroadcastOnChange &&
                                classSymbol.CanBroadcast(fieldSymbol.Type);

        // UseIsDirty sets the IsDirty property of ViewModelBase; another class has none to set.
        var useIsDirty = inheritFromViewModel && options.UseIsDirty == true;

        // Resolve GenerateDocumentation with three-state semantics:
        //   - explicit per-property `= true`  → on
        //   - explicit per-property `= false` → off (overrides assembly default)
        //   - not specified                   → fall back to assembly-level default
        var generateDocumentation = options.GenerateDocumentation ?? generateDocumentationDefault;

        foreach (var attr in fieldSymbolAttributes)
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

        foreach (var attr in fieldSymbolAttributes)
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
        // call after the field assignment in the setter.
        var validatesOnChange = false;

        foreach (var attr in fieldSymbolAttributes)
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
        var customAttributes = fieldSymbol.ExtractCustomAttributes(requiredNamespaces);

        // The namespaces of every attribute of the field are imported, also of those written
        // with global:: names: callback text copied as written may rely on them.
        if (customAttributes is not null)
        {
            foreach (var attr in fieldSymbolAttributes)
            {
                attr.AddRequiredNamespacesTo(requiredNamespaces);
            }
        }

        // The callbacks are copied as written, so they may need the usings of the field's file.
        var usingDirectives = new SortedSet<string>(StringComparer.Ordinal);
        CopiedTextImportsInspector.AddImportsFor(
            compilation,
            fieldPropertyAttribute,
            classSymbol,
            fieldSymbol.ContainingType,
            [options.BeforeChangedCallback, options.AfterChangedCallback],
            requiredNamespaces,
            usingDirectives);

        var documentationComments = fieldSymbol.ExtractDocumentationComments();

        propertiesToGenerate.Add(
            new ObservablePropertyToGenerate(
                propertyName,
                propertyType,
                backingFieldName,
                fieldSymbol.IsReadOnly)
            {
                PropertyNamesToInvalidate = new EquatableArray<string>(propertyNamesToInvalidate?.ToArray() ?? []),
                CommandNamesToInvalidate = new EquatableArray<string>(commandNamesToInvalidate ?? []),
                BeforeChangedCallback = options.BeforeChangedCallback,
                AfterChangedCallback = options.AfterChangedCallback,
                BroadcastOnChange = broadcastOnChange,
                UseIsDirty = useIsDirty,
                IsRequired = options.IsRequired,
                GeneratePartialHooks = options.GeneratePartialHooks,
                GenerateDocumentation = generateDocumentation,
                ValidatesOnChange = validatesOnChange,
                UseEqualityComparer = !fieldSymbol.Type.SupportsEqualityOperator(),
                SetterAccessModifier = fieldSymbol.ContainingType.NarrowAccessModifier(options.SetterAccessModifier),
                CustomAttributes = new EquatableArray<string>(customAttributes?.ToArray() ?? []),
                RequiredNamespaces = new EquatableArray<string>(requiredNamespaces.ToArray()),
                UsingDirectives = new EquatableArray<string>(usingDirectives.ToArray()),
                DocumentationComments = new EquatableArray<string>(documentationComments?.ToArray() ?? []),
            });
    }
}