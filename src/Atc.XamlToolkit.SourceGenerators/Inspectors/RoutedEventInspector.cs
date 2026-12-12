namespace Atc.XamlToolkit.SourceGenerators.Inspectors;

internal static class RoutedEventInspector
{
    public static List<RoutedEventToGenerate> Inspect(
        INamedTypeSymbol classSymbol,
        ImmutableArray<ISymbol> memberSymbols,
        ICollection<DuplicateMemberToReport>? duplicates = null,
        Func<string, (string Name, string Owner)?>? findClash = null)
    {
        duplicates ??= new List<DuplicateMemberToReport>();
        var candidates = GetCandidates(classSymbol, memberSymbols);

        if (findClash is not null)
        {
            candidates = DuplicateMemberHelper.LeaveOutNamesOfEarlierKinds(
                classSymbol,
                candidates,
                x => x.Name,
                findClash,
                "Rename the field.",
                duplicates);
        }

        return DuplicateMemberHelper.KeepFirstOfEachName(
            classSymbol,
            candidates,
            x => x.Name,
            "Rename one of the fields.",
            duplicates);
    }

    private static List<(IFieldSymbol Field, RoutedEventToGenerate Member)> GetCandidates(
        INamedTypeSymbol classSymbol,
        ImmutableArray<ISymbol> memberSymbols)
    {
        var candidates = new List<(IFieldSymbol Field, RoutedEventToGenerate Member)>();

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

            if (fieldSymbol.Name.EndsWith(NameConstants.Event, StringComparison.Ordinal))
            {
                continue;
            }

            if (!fieldSymbol.Type.ToString().Contains("RoutedEvent"))
            {
                continue;
            }

            var fieldSymbolAttributes = fieldSymbol.GetAttributes();

            var fieldPropertyAttribute = fieldSymbolAttributes
                .FirstOrDefault(x => x.GetToolkitAttributeName()
                    is NameConstants.RoutedEventAttribute
                    or NameConstants.RoutedEvent);

            if (fieldPropertyAttribute is null)
            {
                continue;
            }

            var found = new List<RoutedEventToGenerate>();

            AppendRoutedEventToGenerate(
                classSymbol,
                fieldSymbol,
                fieldPropertyAttribute,
                found);

            candidates.AddRange(found.Select(x => (fieldSymbol, x)));
        }

        return candidates;
    }

    private static readonly SymbolDisplayFormat ClosedHandlerTypeFormat = SymbolDisplayFormat
        .FullyQualifiedFormat
        .AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    // An attribute argument cannot use a type parameter, so a routed event in a generic
    // property template names its handler as an unbound generic type, for example
    // typeof(RoutedPropertyChangedEventHandler<>). It is closed with the type arguments
    // the template is used with.
    private static string? GetHandlerTypeClosedByTemplate(
        IFieldSymbol fieldSymbol,
        AttributeData fieldPropertyAttribute)
    {
        if (fieldSymbol.ContainingType is not { IsGenericType: true } templateType)
        {
            return null;
        }

        foreach (var namedArgument in fieldPropertyAttribute.NamedArguments)
        {
            if (namedArgument.Key == NameConstants.HandlerType &&
                namedArgument.Value.Value is INamedTypeSymbol { IsUnboundGenericType: true } handlerType &&
                handlerType.Arity == templateType.TypeArguments.Length)
            {
                return handlerType
                    .OriginalDefinition
                    .Construct(templateType.TypeArguments, templateType.TypeArgumentNullableAnnotations)
                    .ToDisplayString(ClosedHandlerTypeFormat);
            }
        }

        return null;
    }

    [SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK.")]
    private static void AppendRoutedEventToGenerate(
        INamedTypeSymbol classSymbol,
        IFieldSymbol fieldSymbol,
        AttributeData fieldPropertyAttribute,
        List<RoutedEventToGenerate> routedEventToGenerate)
    {
        var propertyName = fieldSymbol
            .Name
            .RemovePrefixFromField()
            .EnsureFirstCharacterToUpper();

        var fieldArgumentValues = fieldPropertyAttribute.ExtractConstructorArgumentValues();

        var routingStrategy = "Bubble";
        var handlerTypeName = QualifiedNames.WpfRoutedEventHandler;

        if (fieldArgumentValues.Count > 0)
        {
            // The value is null when the attribute says '= null'
            var routingStrategyValue = (fieldArgumentValues.First().Value ?? string.Empty).Replace(NameConstants.RoutingStrategy + ".", string.Empty);
            routingStrategy = routingStrategyValue switch
            {
                "0" => "Tunnel",
                "1" => "Bubble",
                "2" => "Direct",
                _ => routingStrategy,
            };

            if (fieldArgumentValues.TryGetValue(NameConstants.HandlerType, out var handlerTypeNameValue) &&
                handlerTypeNameValue is not null)
            {
                handlerTypeName = handlerTypeNameValue.ExtractInnerContent();
            }
        }

        // With the type itself at hand its name is taken from it: cutting the type out of
        // the text 'typeof(...)' goes wrong for a type that has parentheses, such as a tuple.
        var handlerTypeSymbol = GetHandlerTypeSymbol(fieldPropertyAttribute);
        if (handlerTypeSymbol is { IsUnboundGenericType: false, TypeKind: not TypeKind.Error })
        {
            handlerTypeName = handlerTypeSymbol.ToFullyQualifiedTypeName();
        }

        handlerTypeName = GetHandlerTypeClosedByTemplate(fieldSymbol, fieldPropertyAttribute) ?? handlerTypeName;

        // A handler type that is still an unbound generic (typeof(X<>)) cannot be the type of
        // an event. It is only closed in a generic property template with as many type
        // parameters.
        var hasUnboundHandlerType = handlerTypeName.Contains("<>") || handlerTypeName.Contains("<,");
        if (hasUnboundHandlerType)
        {
            handlerTypeName = QualifiedNames.WpfRoutedEventHandler;
        }

        var documentationComments = fieldSymbol.ExtractDocumentationComments();

        var routedEvent =
            new RoutedEventToGenerate(
                OwnerType: classSymbol.Name + classSymbol.GetTypeParameterList(),
                Name: propertyName,
                RoutingStrategy: routingStrategy,
                HandlerTypeName: handlerTypeName)
            {
                DocumentationComments = new EquatableArray<string>(documentationComments?.ToArray() ?? []),
                IsOwnerTypeStatic = classSymbol.IsStatic,
                IsOwnerTypeSealed = classSymbol.IsSealed,
                AddOwnerOf = fieldPropertyAttribute.ExtractAddOwnerOf(),
                GenerateRaiseMethod = IsOptionSet(fieldArgumentValues, NameConstants.GenerateRaiseMethod, defaultValue: false),
                HandlerArgsAreNotRoutedEventArgs = HasEventArgsThatAreNotRoutedEventArgs(handlerTypeSymbol),
                GenerateHandlerMethods = IsOptionSet(fieldArgumentValues, NameConstants.GenerateHandlerMethods, defaultValue: true),
                RaiseMethodAccessModifier = GetRaiseMethodAccessModifier(classSymbol, fieldPropertyAttribute),
                GenerateDocumentation = ResolveGenerateDocumentation(classSymbol, fieldArgumentValues),
            };

        NoteRaiseMethodThatCannotBeGenerated(ref routedEvent);
        NoteOptionsWithoutEffect(ref routedEvent);

        if (hasUnboundHandlerType)
        {
            routedEvent = routedEvent with
            {
                IgnoredOptions = new EquatableArray<IgnoredOption>(
                    routedEvent.IgnoredOptions
                        .Append(new IgnoredOption(NameConstants.HandlerType, "an unbound generic handler type is only closed in a generic property template with as many type parameters; RoutedEventHandler is used"))
                        .ToArray()),
            };
        }

        routedEvent = routedEvent with
        {
            DiagnosticLocation = routedEvent.IgnoredOptions.IsEmpty
                ? null
                : DiagnosticLocation.From(fieldPropertyAttribute),
        };

        routedEventToGenerate.Add(routedEvent);
    }

    private static INamedTypeSymbol? GetHandlerTypeSymbol(
        AttributeData fieldPropertyAttribute)
    {
        foreach (var namedArgument in fieldPropertyAttribute.NamedArguments)
        {
            if (namedArgument.Key == NameConstants.HandlerType)
            {
                return namedArgument.Value.Value as INamedTypeSymbol;
            }
        }

        return null;
    }

    // EventHandler<TArgs> can be the handler of a routed event, but only event args that
    // derive from RoutedEventArgs can be raised with RaiseEvent.
    private static bool HasEventArgsThatAreNotRoutedEventArgs(
        INamedTypeSymbol? handlerTypeSymbol)
    {
        if (handlerTypeSymbol is not { Name: "EventHandler", TypeArguments.Length: 1 } ||
            handlerTypeSymbol.TypeArguments[0] is not { TypeKind: not TypeKind.Error } argsType)
        {
            return false;
        }

        for (var type = argsType; type is not null; type = type.BaseType)
        {
            if (type.Name == "RoutedEventArgs")
            {
                return false;
            }
        }

        return true;
    }

    private static void NoteOptionsWithoutEffect(
        ref RoutedEventToGenerate routedEvent)
    {
        var ignoredOptions = new List<IgnoredOption>(routedEvent.IgnoredOptions);

        if (routedEvent is { RaiseMethodAccessModifier: not null, GenerateRaiseMethod: false })
        {
            ignoredOptions.Add(new IgnoredOption(NameConstants.RaiseMethodAccessModifier, "no Raise method is generated without GenerateRaiseMethod = true"));
        }

        if (!routedEvent.IsOwnerTypeStatic &&
            !routedEvent.GenerateHandlerMethods)
        {
            ignoredOptions.Add(new IgnoredOption(NameConstants.GenerateHandlerMethods, "handler methods are only generated in a static class; this class gets an event"));
        }

        if (ignoredOptions.Count != routedEvent.IgnoredOptions.Count)
        {
            routedEvent = routedEvent with { IgnoredOptions = new EquatableArray<IgnoredOption>(ignoredOptions.ToArray()) };
        }
    }

    private static bool IsOptionSet(
        IDictionary<string, string?> fieldArgumentValues,
        string name,
        bool defaultValue)
        => fieldArgumentValues.TryGetValue(name, out var value) &&
           bool.TryParse(value, out var result)
            ? result
            : defaultValue;

    // An explicit per-attribute value wins; otherwise the assembly-level
    // [GenerateDocumentationDefault] decides.
    private static bool ResolveGenerateDocumentation(
        INamedTypeSymbol classSymbol,
        IDictionary<string, string?> fieldArgumentValues)
        => fieldArgumentValues.TryGetValue(NameConstants.GenerateDocumentation, out var value) &&
           bool.TryParse(value, out var generateDocumentation)
            ? generateDocumentation
            : FrameworkElementInspectorHelper.HasGenerateDocumentationDefaultAttribute(classSymbol);

    // Public reads as an empty modifier, so look at whether the option was stated at all.
    private static string? GetRaiseMethodAccessModifier(
        INamedTypeSymbol classSymbol,
        AttributeData fieldPropertyAttribute)
    {
        if (fieldPropertyAttribute.ExtractEnumArgumentName(NameConstants.RaiseMethodAccessModifier) is null)
        {
            return null;
        }

        var modifier = fieldPropertyAttribute.ExtractAccessModifier(NameConstants.RaiseMethodAccessModifier);
        return modifier.Length == 0 ? "public" : classSymbol.NarrowAccessModifier(modifier);
    }

    private static void NoteRaiseMethodThatCannotBeGenerated(
        ref RoutedEventToGenerate routedEvent)
    {
        if (!routedEvent.GenerateRaiseMethod || routedEvent.CanGenerateRaiseMethod)
        {
            return;
        }

        var reason = routedEvent.IsOwnerTypeStatic
            ? "a static class cannot raise an event; raise it on the element with RaiseEvent"
            : "the event args of the handler type cannot be created without guessing; only RoutedEventHandler, RoutedPropertyChangedEventHandler<T> and EventHandler<TArgs> are supported";

        routedEvent = routedEvent with { IgnoredOptions = new EquatableArray<IgnoredOption>([new IgnoredOption(NameConstants.GenerateRaiseMethod, reason)]) };
    }
}