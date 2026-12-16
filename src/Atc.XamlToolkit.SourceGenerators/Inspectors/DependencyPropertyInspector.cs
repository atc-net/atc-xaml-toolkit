namespace Atc.XamlToolkit.SourceGenerators.Inspectors;

internal static class DependencyPropertyInspector<T>
    where T : BaseFrameworkElementPropertyToGenerate
{
    public static List<T> Inspect(
        Compilation compilation,
        XamlPlatform xamlPlatform,
        INamedTypeSymbol classSymbol,
        ImmutableArray<ISymbol> memberSymbols,
        string primaryAttributeName,
        string secondaryAttributeName,
        ICollection<DuplicateMemberToReport>? duplicates = null,
        Func<string, (string Name, string Owner)?>? findClash = null)
    {
        duplicates ??= new List<DuplicateMemberToReport>();

        // A partial property is declared, so it has to be implemented: an attribute on the class or a field that
        // would generate the same name is left out instead.
        var partialProperties = InspectFromPartialProperties(compilation, xamlPlatform, classSymbol, memberSymbols, primaryAttributeName, secondaryAttributeName);
        var partialPropertyNames = new HashSet<string>(partialProperties.Select(x => x.Member.Name), StringComparer.Ordinal);

        var properties = InspectFromClass(compilation, xamlPlatform, classSymbol, primaryAttributeName, secondaryAttributeName, duplicates, findClash, partialPropertyNames);

        // A field named like a property of an attribute on the class, or like a partial property, is left out.
        var fields = DuplicateMemberHelper.LeaveOutNamesOfTheClass(
            classSymbol,
            InspectFromFields(compilation, xamlPlatform, classSymbol, memberSymbols, primaryAttributeName, secondaryAttributeName),
            x => x.Name,
            new HashSet<string>(properties.Select(x => x.Name), StringComparer.Ordinal),
            duplicates);

        fields = DuplicateMemberHelper.LeaveOutNamesOfTheClass(
            classSymbol,
            fields,
            x => x.Name,
            partialPropertyNames,
            duplicates,
            "a partial property of that name",
            "Remove the field, or the partial property.");

        // A partial property is never left out for a member of an earlier kind: FrameworkElementInspector leaves the
        // other member out instead.
        if (findClash is not null)
        {
            fields = DuplicateMemberHelper.LeaveOutNamesOfEarlierKinds(
                classSymbol,
                fields,
                x => x.Name,
                findClash,
                "Rename the field, or give it another PropertyName.",
                duplicates);
        }

        properties.AddRange(partialProperties.Select(x => x.Member));
        properties.AddRange(
            DuplicateMemberHelper.KeepFirstOfEachName(
                classSymbol,
                fields,
                x => x.Name,
                "Rename one of the fields, or give one of them another PropertyName.",
                duplicates));

        return properties;
    }

    private static List<T> InspectFromClass(
        Compilation compilation,
        XamlPlatform xamlPlatform,
        INamedTypeSymbol classSymbol,
        string primaryAttributeName,
        string secondaryAttributeName,
        ICollection<DuplicateMemberToReport> duplicates,
        Func<string, (string Name, string Owner)?>? findClash,
        ISet<string> partialPropertyNames)
    {
        var properties = new List<T>();

        var propertyAttributes = classSymbol
            .GetAttributes()
            .Where(x =>
                x.GetToolkitAttributeName() == primaryAttributeName ||
                x.GetToolkitAttributeName() == secondaryAttributeName);

        // One at a time, so that a second attribute for the same property can be pointed at.
        foreach (var propertyAttribute in propertyAttributes)
        {
            var inspected = FrameworkElementInspectorHelper.InspectPropertyAttributes<T>(
                compilation,
                classSymbol,
                [propertyAttribute],
                xamlPlatform);

            foreach (var property in inspected)
            {
                if (partialPropertyNames.Contains(property.Name))
                {
                    duplicates.Add(new DuplicateMemberToReport(
                        property.Name,
                        $"the attribute is left out, because the partial property '{property.Name}' is declared in the class. Remove one of them.",
                        DiagnosticLocation.From(propertyAttribute)));
                    continue;
                }

                if (properties.Exists(x => x.Name == property.Name))
                {
                    duplicates.Add(new DuplicateMemberToReport(
                        property.Name,
                        "the attribute is left out, because an attribute before it on the class generates it already. Remove one of them.",
                        DiagnosticLocation.From(propertyAttribute)));
                    continue;
                }

                if (findClash?.Invoke(property.Name) is { } clash)
                {
                    duplicates.Add(new DuplicateMemberToReport(
                        clash.Name,
                        $"the attribute is left out, because {clash.Owner} generates it already. Remove one of them, or give one of them another name.",
                        DiagnosticLocation.From(propertyAttribute)));
                    continue;
                }

                properties.Add(property);
            }
        }

        return properties;
    }

    /// <summary>
    /// The partial properties the class declares. A property template carries fields only, and an attached property has
    /// accessor methods instead of a property.
    /// </summary>
    private static List<(ISymbol Symbol, T Member)> InspectFromPartialProperties(
        Compilation compilation,
        XamlPlatform xamlPlatform,
        INamedTypeSymbol classSymbol,
        ImmutableArray<ISymbol> memberSymbols,
        string primaryAttributeName,
        string secondaryAttributeName)
    {
        var properties = new List<(ISymbol Symbol, T Member)>();

        if (typeof(T) != typeof(DependencyPropertyToGenerate))
        {
            return properties;
        }

        foreach (var memberSymbol in memberSymbols)
        {
            if (FrameworkElementInspectorHelper.GetImplementedPartialProperty(memberSymbol, classSymbol, primaryAttributeName, secondaryAttributeName)
                is not var (propertySymbol, declaration, propertyAttribute) ||
                (primaryAttributeName == NameConstants.DirectPropertyAttribute &&
                 FrameworkElementInspectorHelper.HasOtherPropertyAttributeThanDirectProperty(propertySymbol)))
            {
                continue;
            }

            var propertyToGenerate = FrameworkElementInspectorHelper.InspectPartialPropertyAttribute(
                compilation,
                xamlPlatform,
                classSymbol,
                propertySymbol,
                declaration,
                propertyAttribute);

            properties.Add((propertySymbol, (T)(object)propertyToGenerate));
        }

        return properties;
    }

    private static List<(ISymbol Symbol, T Member)> InspectFromFields(
        Compilation compilation,
        XamlPlatform xamlPlatform,
        INamedTypeSymbol classSymbol,
        ImmutableArray<ISymbol> memberSymbols,
        string primaryAttributeName,
        string secondaryAttributeName)
    {
        var properties = new List<(ISymbol Symbol, T Member)>();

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

            if (primaryAttributeName == NameConstants.DirectPropertyAttribute &&
                !CanKeepADirectPropertyValue(fieldSymbol, classSymbol))
            {
                continue;
            }

            var fieldAttributes = fieldSymbol.GetAttributes();
            var fieldPropertyAttribute = fieldAttributes
                .FirstOrDefault(x =>
                    x.GetToolkitAttributeName() == primaryAttributeName ||
                    x.GetToolkitAttributeName() == secondaryAttributeName);

            if (fieldPropertyAttribute is null)
            {
                continue;
            }

            var propertyToGenerate = FrameworkElementInspectorHelper.InspectPropertyAttribute<T>(
                compilation,
                xamlPlatform,
                classSymbol,
                fieldSymbol,
                fieldPropertyAttribute);

            properties.Add((fieldSymbol, propertyToGenerate));
        }

        return properties;
    }

    /// <summary>
    /// A direct property keeps its value in the field, which the generated setter passes by reference to
    /// <c>SetAndRaise</c>: a field of the class itself, of an instance, that is neither <c>readonly</c> nor
    /// <c>volatile</c>, and that carries no other property attribute. AtcXamlToolkit0013 says why another is left out.
    /// </summary>
    private static bool CanKeepADirectPropertyValue(
        IFieldSymbol fieldSymbol,
        INamedTypeSymbol classSymbol)
        => fieldSymbol is { IsStatic: false, IsReadOnly: false, IsVolatile: false } &&
           SymbolEqualityComparer.Default.Equals(fieldSymbol.ContainingType, classSymbol) &&
           !FrameworkElementInspectorHelper.HasOtherPropertyAttributeThanDirectProperty(fieldSymbol);
}