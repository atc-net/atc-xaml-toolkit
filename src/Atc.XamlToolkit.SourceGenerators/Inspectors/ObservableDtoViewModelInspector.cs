// ReSharper disable InvertIf
namespace Atc.XamlToolkit.SourceGenerators.Inspectors;

internal static class ObservableDtoViewModelInspector
{
    [SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK.")]
    internal static ObservableDtoViewModelInspectorResult Inspect(
        Compilation compilation,
        INamedTypeSymbol viewModelClassSymbol,
        bool inheritFromViewModel)
    {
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

        INamedTypeSymbol? dtoTypeSymbol = null;

        // Try runtime mode first: ConstructorArguments will have the actual INamedTypeSymbol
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

        // If runtime mode didn't work (unit test scenario), try syntax mode
        dtoTypeSymbol ??= ExtractDtoTypeFromSyntax(compilation, attribute);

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

        var useIsDirty = attribute.ExtractUseIsDirtyValue(inheritFromViewModel, defaultValue: true);
        var enableValidationOnPropertyChanged = ExtractEnableValidationOnPropertyChangedValue(attribute);
        var enableValidationOnInit = ExtractEnableValidationOnInitValue(attribute);
        var ignorePropertyNames = ExtractIgnorePropertyNamesValue(attribute);
        var ignoreMethodNames = ExtractIgnoreMethodNamesValue(attribute);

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
            viewModelClassSymbol,
            inheritFromViewModel);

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
        };
    }

    private static INamedTypeSymbol? ExtractDtoTypeFromSyntax(
        Compilation compilation,
        AttributeData attribute)
    {
        var argumentValues = attribute.ExtractConstructorArgumentValues();
        if (!argumentValues.TryGetValue(NameConstants.DtoType, out var typeofValue) &&
            !argumentValues.TryGetValue(NameConstants.Name, out typeofValue))
        {
            return null;
        }

        var typeName = ExtractTypeNameFromTypeofExpression(typeofValue);
        return !string.IsNullOrWhiteSpace(typeName)
            ? LookupTypeInCompilation(compilation, typeName)
            : null;
    }

    private static string? ExtractTypeNameFromTypeofExpression(
        string? typeofValue)
    {
        if (string.IsNullOrWhiteSpace(typeofValue))
        {
            return null;
        }

        // Handle "typeof(Person)" format
        if (typeofValue!.StartsWith("typeof(", StringComparison.Ordinal) &&
            typeofValue.EndsWith(")", StringComparison.Ordinal))
        {
            return typeofValue
                .Substring(7, typeofValue.Length - 8)
                .Trim();
        }

        // If it's just "Person", return as-is
        return typeofValue;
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

    private static List<string> ExtractIgnorePropertyNamesValue(
        AttributeData attribute)
    {
        // Try runtime mode first
        var ignorePropertyNamesArg = attribute.NamedArguments.FirstOrDefault(na => na.Key == NameConstants.IgnorePropertyNames);
        if (ignorePropertyNamesArg is { Key: NameConstants.IgnorePropertyNames, Value.Kind: TypedConstantKind.Array })
        {
            // IgnorePropertyNames = null is an array constant without values.
            return ignorePropertyNamesArg.Value.IsNull
                ? []
                : ignorePropertyNamesArg.Value.Values
                    .Where(v => v.Value is string)
                    .Select(v => (string)v.Value!)
                    .ToList();
        }

        // Fall back to syntax mode (unit test scenario)
        var argumentValues = attribute.ExtractConstructorArgumentValues();
        if (argumentValues.TryGetValue(NameConstants.IgnorePropertyNames, out var ignorePropertyNamesValue) &&
            ignorePropertyNamesValue is not null)
        {
            // Parse array syntax like "[nameof(Person.Age)]" or "[\"Age\"]"
            return ParseArrayString(ignorePropertyNamesValue);
        }

        return [];
    }

    private static List<string> ExtractIgnoreMethodNamesValue(
        AttributeData attribute)
    {
        // Try runtime mode first
        var ignoreMethodNamesArg = attribute.NamedArguments.FirstOrDefault(na => na.Key == NameConstants.IgnoreMethodNames);
        if (ignoreMethodNamesArg is { Key: NameConstants.IgnoreMethodNames, Value.Kind: TypedConstantKind.Array })
        {
            // IgnoreMethodNames = null is an array constant without values.
            return ignoreMethodNamesArg.Value.IsNull
                ? []
                : ignoreMethodNamesArg.Value.Values
                    .Where(v => v.Value is string)
                    .Select(v => (string)v.Value!)
                    .ToList();
        }

        // Fall back to syntax mode (unit test scenario)
        var argumentValues = attribute.ExtractConstructorArgumentValues();
        if (argumentValues.TryGetValue(NameConstants.IgnoreMethodNames, out var ignoreMethodNamesValue) &&
            ignoreMethodNamesValue is not null)
        {
            // Parse array syntax like "[nameof(Person.GetFullName)]" or "[\"GetFullName\"]"
            return ParseArrayString(ignoreMethodNamesValue);
        }

        return [];
    }

    private static bool ExtractEnableValidationOnPropertyChangedValue(
        AttributeData attribute)
    {
        // Try runtime mode first
        var namedArg = attribute.NamedArguments.FirstOrDefault(na => na.Key == NameConstants.EnableValidationOnPropertyChanged);
        if (namedArg is { Key: NameConstants.EnableValidationOnPropertyChanged, Value.Kind: TypedConstantKind.Primitive })
        {
            return namedArg.Value.Value is bool boolValue && boolValue;
        }

        // Fall back to syntax mode (unit test scenario)
        var argumentValues = attribute.ExtractConstructorArgumentValues();
        if (argumentValues.TryGetValue(NameConstants.EnableValidationOnPropertyChanged, out var value) &&
            value is not null)
        {
            return bool.TryParse(value, out var boolValue) && boolValue;
        }

        return false;
    }

    private static bool ExtractEnableValidationOnInitValue(
        AttributeData attribute)
    {
        // Try runtime mode first
        var namedArg = attribute.NamedArguments.FirstOrDefault(na => na.Key == NameConstants.EnableValidationOnInit);
        if (namedArg is { Key: NameConstants.EnableValidationOnInit, Value.Kind: TypedConstantKind.Primitive })
        {
            return namedArg.Value.Value is bool boolValue && boolValue;
        }

        // Fall back to syntax mode (unit test scenario)
        var argumentValues = attribute.ExtractConstructorArgumentValues();
        if (argumentValues.TryGetValue(NameConstants.EnableValidationOnInit, out var value) &&
            value is not null)
        {
            return bool.TryParse(value, out var boolValue) && boolValue;
        }

        return false;
    }

    private static List<string> ParseArrayString(string arrayString)
    {
        if (string.IsNullOrWhiteSpace(arrayString))
        {
            return [];
        }

        var result = new List<string>();

        // Remove brackets and split by comma
        var cleaned = arrayString.Trim('[', ']', ' ');
        if (string.IsNullOrWhiteSpace(cleaned))
        {
            return [];
        }

        var parts = cleaned.Split(',');
        foreach (var part in parts)
        {
            var trimmed = part.Trim();

            // Handle nameof(Type.Property) or nameof(Type.Method)
            if (trimmed.StartsWith("nameof(", StringComparison.Ordinal) &&
                trimmed.EndsWith(")", StringComparison.Ordinal))
            {
                var nameofContent = trimmed.Substring(7, trimmed.Length - 8);

                // Extract the last part after the dot
                var lastDot = nameofContent.LastIndexOf('.');
                var propertyName = lastDot >= 0
                    ? nameofContent.Substring(lastDot + 1)
                    : nameofContent;
                result.Add(propertyName.Trim());
            }

            // Handle direct string literals like "Age" or "GetFullName"
            else if (trimmed.StartsWith("\"", StringComparison.Ordinal) &&
                     trimmed.EndsWith("\"", StringComparison.Ordinal))
            {
                result.Add(trimmed.Trim('"'));
            }
            else
            {
                // Just add as-is if no special format
                result.Add(trimmed);
            }
        }

        return result;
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