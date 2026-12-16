// ReSharper disable InvertIf
namespace Atc.XamlToolkit.SourceGenerators.Inspectors;

internal static class ObservableDtoViewModelInspector
{
    [SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK.")]
    internal static ObservableDtoViewModelInspectorResult Inspect(
        Compilation compilation,
        INamedTypeSymbol viewModelClassSymbol,
        bool inheritFromViewModel,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var attribute = viewModelClassSymbol
            .GetAttributes()
            .FirstOrDefault(attr => attr.GetToolkitAttributeName()
                is NameConstants.ObservableDtoViewModelAttribute
                or NameConstants.ObservableDtoViewModel);

        if (attribute is null)
        {
            return new ObservableDtoViewModelInspectorResult(
                dtoTypeName: null,
                isDtoRecord: false,
                hasCustomToString: false,
                useIsDirty: true,
                enableValidationOnPropertyChanged: false,
                enableValidationOnInit: false,
                properties: null,
                methods: null,
                customProperties: null,
                customCommands: null,
                computedProperties: null);
        }

        var options = ObservableDtoViewModelOptions.Read(attribute);

        INamedTypeSymbol? dtoTypeSymbol = null;

        // The bound typeof argument is the type symbol
        if (attribute.ConstructorArguments.Length > 0)
        {
            var firstArg = attribute.ConstructorArguments[0];
            if (firstArg is { Kind: TypedConstantKind.Type, Value: INamedTypeSymbol namedType })
            {
                dtoTypeSymbol = namedType;
            }
            else if (firstArg.Value is INamedTypeSymbol namedTypeSymbol)
            {
                dtoTypeSymbol = namedTypeSymbol;
            }
        }

        // The attribute does not resolve, as in the IDE while a using directive is missing: look the type up by name
        dtoTypeSymbol ??= LookupTypeInCompilation(compilation, options.WrittenDtoTypeName);

        if (dtoTypeSymbol is null)
        {
            return new ObservableDtoViewModelInspectorResult(
                dtoTypeName: null,
                isDtoRecord: false,
                hasCustomToString: false,
                useIsDirty: true,
                enableValidationOnPropertyChanged: false,
                enableValidationOnInit: false,
                properties: null,
                methods: null,
                customProperties: null,
                customCommands: null,
                computedProperties: null);
        }

        // UseIsDirty sets the IsDirty property of ViewModelBase; another class has none to set.
        var useIsDirty = inheritFromViewModel && (options.UseIsDirty ?? true);
        var enableValidationOnPropertyChanged = options.EnableValidationOnPropertyChanged;
        var enableValidationOnInit = options.EnableValidationOnInit;
        var ignorePropertyNames = options.IgnorePropertyNames.ToList();
        var ignoreMethodNames = options.IgnoreMethodNames.ToList();

        var dtoTypeName = dtoTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var isRecord = dtoTypeSymbol.IsRecord;
        var hasCustomToString = HasCustomToString(dtoTypeSymbol);
        var membersNotWrapped = new List<DtoMemberNotWrapped>();
        var properties = dtoTypeSymbol.ExtractProperties(ignorePropertyNames, viewModelClassSymbol.ContainingAssembly, membersNotWrapped, viewModelClassSymbol);

        // Counted before a property is left out: a DTO whose properties are all left out
        // still gets the constructor and InnerModel that the user's code calls. Only the DTO's
        // own properties count, as before inherited ones were wrapped.
        var hasDtoProperties = properties.Exists(p => !p.IsInherited) || membersNotWrapped.Count > 0;
        var methods = dtoTypeSymbol.ExtractMethods(ignoreMethodNames);

        // Inspect for custom ObservableProperty and RelayCommand attributes
        var viewModelInspectorResult = ViewModelInspector.Inspect(
            compilation,
            viewModelClassSymbol,
            inheritFromViewModel,
            cancellationToken);

        ObservableDtoViewModelInspectorHelper.RemoveMembersWithTakenNames(
            viewModelClassSymbol,
            viewModelInspectorResult,
            properties,
            methods,
            membersNotWrapped);

        var ignoredOptions = ObservableDtoViewModelInspectorHelper.GetIgnoredValidationOptions(
            viewModelClassSymbol,
            attribute,
            enableValidationOnPropertyChanged,
            enableValidationOnInit);

        if (ignoredOptions.Count > 0)
        {
            enableValidationOnPropertyChanged = false;
            enableValidationOnInit = false;
        }

        if (ObservableDtoViewModelInspectorHelper.GetIgnoredUseIsDirtyOption(attribute, inheritFromViewModel) is { } ignoredUseIsDirty)
        {
            ignoredOptions.Add(ignoredUseIsDirty);
        }

        // Link computed properties to both DTO properties and custom observable properties
        var allProperties = new List<ObservablePropertyToGenerate>();

        if (properties is not null)
        {
            foreach (var property in properties)
            {
                allProperties.Add(new ObservablePropertyToGenerate(
                    property.Name,
                    property.Type,
                    BackingFieldName: string.Empty,
                    IsReadOnly: false));
            }
        }

        if (viewModelInspectorResult.PropertiesToGenerate is not null)
        {
            allProperties.AddRange(viewModelInspectorResult.PropertiesToGenerate);
        }

        var computedProperties = ComputedPropertyInspector.Inspect(
            viewModelClassSymbol,
            viewModelClassSymbol.GetMembers(),
            allProperties);

        // Link computed properties to custom observable properties only
        ComputedPropertyInspector.LinkToObservableProperties(
            viewModelInspectorResult.PropertiesToGenerate,
            computedProperties);

        return new ObservableDtoViewModelInspectorResult(
            dtoTypeName,
            isRecord,
            hasCustomToString,
            useIsDirty,
            enableValidationOnPropertyChanged,
            enableValidationOnInit,
            properties,
            methods,
            viewModelInspectorResult.PropertiesToGenerate,
            viewModelInspectorResult.RelayCommandsToGenerate,
            computedProperties)
        {
            HasDtoProperties = hasDtoProperties,
            IsDtoValueType = dtoTypeSymbol.IsValueType,

            // Only kept when there is something to report, so that moving the class within its
            // file does not change the model.
            AttributeLocation = membersNotWrapped.Count > 0
                ? DiagnosticLocation.From(attribute)
                : null,
            MembersNotWrapped = membersNotWrapped,
            IgnoredOptions = ignoredOptions,
            DuplicateCommands = viewModelInspectorResult.DuplicateCommands,
            InheritedCommands = viewModelInspectorResult.InheritedCommands,
            DisposeCommands = viewModelInspectorResult.DisposeCommands,
        };
    }

    private static INamedTypeSymbol? LookupTypeInCompilation(
        Compilation compilation,
        string? typeName)
    {
        if (string.IsNullOrWhiteSpace(typeName))
        {
            return null;
        }

        // Try to get the type symbol from the compilation
        // First try as fully qualified name
        var typeSymbol = compilation.GetTypeByMetadataName(typeName!);
        if (typeSymbol is not null)
        {
            return typeSymbol;
        }

        // Use the indexed GetSymbolsWithName API instead of scanning all syntax trees.
        // This is significantly faster for large projects as it uses the compiler's
        // internal name index rather than walking every syntax node.
        var candidateName = typeName!;
        foreach (var symbol in compilation.GetSymbolsWithName(candidateName, SymbolFilter.Type))
        {
            if (symbol is INamedTypeSymbol namedType)
            {
                return namedType;
            }
        }

        return null;
    }

    private static bool HasCustomToString(INamedTypeSymbol typeSymbol)
    {
        // Check if the type has a ToString method override
        var toStringMethod = typeSymbol
            .GetMembers("ToString")
            .OfType<IMethodSymbol>()
            .FirstOrDefault(m => m.Parameters.Length == 0 &&
                                m.ReturnType.SpecialType == SpecialType.System_String);

        if (toStringMethod is null)
        {
            return false;
        }

        // If the method is NOT declared in the current type (inherited), it's not custom
        if (!SymbolEqualityComparer.Default.Equals(toStringMethod.ContainingType, typeSymbol))
        {
            return false;
        }

        // Check if the method is explicitly declared (not compiler-generated, e.g., records)
        return !toStringMethod.IsCompilerGenerated();
    }
}