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

        var properties = InspectFromClass(compilation, xamlPlatform, classSymbol, primaryAttributeName, secondaryAttributeName, duplicates, findClash);

        // A field named like a property of an attribute on the class is left out.
        var fields = DuplicateMemberHelper.LeaveOutNamesOfTheClass(
            classSymbol,
            InspectFromFields(compilation, xamlPlatform, classSymbol, memberSymbols, primaryAttributeName, secondaryAttributeName),
            x => x.Name,
            new HashSet<string>(properties.Select(x => x.Name), StringComparer.Ordinal),
            duplicates);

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
        Func<string, (string Name, string Owner)?>? findClash)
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

    private static List<(IFieldSymbol Field, T Member)> InspectFromFields(
        Compilation compilation,
        XamlPlatform xamlPlatform,
        INamedTypeSymbol classSymbol,
        ImmutableArray<ISymbol> memberSymbols,
        string primaryAttributeName,
        string secondaryAttributeName)
    {
        var properties = new List<(IFieldSymbol Field, T Member)>();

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
}