namespace Atc.XamlToolkit.SourceGenerators.Inspectors.Helpers;

/// <summary>
/// Keeps one member of each generated name, so that a property or a routed event is not
/// generated twice.
/// </summary>
internal static class DuplicateMemberHelper
{
    /// <summary>
    /// Keeps the first field of each generated name: the class's own fields come first, in
    /// the order they are declared, then the fields of the property templates, in the order
    /// the templates are listed. The fields left out are added to <paramref name="duplicates"/>.
    /// </summary>
    /// <typeparam name="T">What is generated from a field.</typeparam>
    /// <param name="classSymbol">The class the members are generated in.</param>
    /// <param name="candidates">The fields, with what each generates, in the order of the members.</param>
    /// <param name="getName">Gets the name a field generates.</param>
    /// <param name="renameAdvice">How to give one of two fields of the class another name.</param>
    /// <param name="duplicates">Receives the fields that are left out.</param>
    /// <returns>What the fields kept generate, in the order of the members.</returns>
    public static List<T> KeepFirstOfEachName<T>(
        INamedTypeSymbol classSymbol,
        IReadOnlyList<(ISymbol Symbol, T Member)> candidates,
        Func<T, string> getName,
        string renameAdvice,
        ICollection<DuplicateMemberToReport> duplicates)
    {
        var indexes = Enumerable.Range(0, candidates.Count).ToList();
        var ownFirst = indexes
            .Where(i => IsOwn(classSymbol, candidates[i].Symbol))
            .Concat(indexes.Where(i => !IsOwn(classSymbol, candidates[i].Symbol)));

        var winners = new Dictionary<string, ISymbol>(StringComparer.Ordinal);
        var kept = new HashSet<int>();

        foreach (var index in ownFirst)
        {
            var (field, member) = candidates[index];
            var name = getName(member);

            if (winners.TryGetValue(name, out var winner))
            {
                duplicates.Add(CreateDuplicate(classSymbol, name, field, Describe(classSymbol, winner), renameAdvice));
                continue;
            }

            winners.Add(name, field);
            kept.Add(index);
        }

        return indexes
            .Where(kept.Contains)
            .Select(i => candidates[i].Member)
            .ToList();
    }

    /// <summary>
    /// Leaves out the fields that would generate a property an attribute on the class
    /// declares already, and adds them to <paramref name="duplicates"/>.
    /// </summary>
    /// <typeparam name="T">What is generated from a field.</typeparam>
    /// <param name="classSymbol">The class the members are generated in.</param>
    /// <param name="candidates">The fields, with what each generates.</param>
    /// <param name="getName">Gets the name a field generates.</param>
    /// <param name="namesOfTheClass">The names of the properties the attributes on the class declare.</param>
    /// <param name="duplicates">Receives the fields that are left out.</param>
    /// <param name="winnerText">What generates the names, for the message.</param>
    /// <param name="renameAdvice">What to do, for the message.</param>
    /// <returns>The fields kept, in their order.</returns>
    public static List<(ISymbol Symbol, T Member)> LeaveOutNamesOfTheClass<T>(
        INamedTypeSymbol classSymbol,
        IReadOnlyList<(ISymbol Symbol, T Member)> candidates,
        Func<T, string> getName,
        ISet<string> namesOfTheClass,
        ICollection<DuplicateMemberToReport> duplicates,
        string winnerText = "an attribute on the class",
        string renameAdvice = "Remove the field, or the attribute.")
    {
        var kept = new List<(ISymbol Symbol, T Member)>();

        foreach (var candidate in candidates)
        {
            var name = getName(candidate.Member);
            if (!namesOfTheClass.Contains(name))
            {
                kept.Add(candidate);
                continue;
            }

            duplicates.Add(CreateDuplicate(
                classSymbol,
                name,
                candidate.Symbol,
                winnerText,
                renameAdvice));
        }

        return kept;
    }

    /// <summary>
    /// Leaves out the fields that would generate a name a member of an earlier kind generates
    /// already (an attached property before a dependency or styled property, either before a
    /// routed event), and adds them to <paramref name="duplicates"/>.
    /// </summary>
    /// <typeparam name="T">What is generated from a field.</typeparam>
    /// <param name="classSymbol">The class the members are generated in.</param>
    /// <param name="candidates">The fields, with what each generates.</param>
    /// <param name="getName">Gets the name a field generates.</param>
    /// <param name="findClash">Finds the name a member of an earlier kind generates already, and that member.</param>
    /// <param name="renameAdvice">How to give the field another name.</param>
    /// <param name="duplicates">Receives the fields that are left out.</param>
    /// <returns>The fields kept, in their order.</returns>
    public static List<(ISymbol Symbol, T Member)> LeaveOutNamesOfEarlierKinds<T>(
        INamedTypeSymbol classSymbol,
        IReadOnlyList<(ISymbol Symbol, T Member)> candidates,
        Func<T, string> getName,
        Func<string, (string Name, string Owner)?> findClash,
        string renameAdvice,
        ICollection<DuplicateMemberToReport> duplicates)
    {
        var kept = new List<(ISymbol Symbol, T Member)>();

        foreach (var candidate in candidates)
        {
            var memberName = getName(candidate.Member);
            if (findClash(memberName) is not { } clash)
            {
                kept.Add(candidate);
                continue;
            }

            duplicates.Add(CreateDuplicate(
                classSymbol,
                clash.Name,
                candidate.Symbol,
                clash.Owner,
                renameAdvice,
                memberName));
        }

        return kept;
    }

    private static bool IsOwn(
        INamedTypeSymbol classSymbol,
        ISymbol field)
        => SymbolEqualityComparer.Default.Equals(field.ContainingType, classSymbol);

    /// <summary>
    /// The name reported is the one generated twice; a template's member is left out by the name
    /// of the member, which differs when the clash is on, for example, its identifier field.
    /// </summary>
    private static DuplicateMemberToReport CreateDuplicate(
        INamedTypeSymbol classSymbol,
        string name,
        ISymbol field,
        string winnerText,
        string renameAdvice,
        string? memberName = null)
    {
        if (IsOwn(classSymbol, field))
        {
            return new DuplicateMemberToReport(
                name,
                $"{Describe(classSymbol, field)} is left out, because {winnerText} generates it already. {renameAdvice}",
                field.Locations.FirstOrDefault() is { } location ? DiagnosticLocation.From(location) : null);
        }

        // A template is shared by other classes, so the fix is in the class that uses it.
        return new DuplicateMemberToReport(
            name,
            $"{Describe(classSymbol, field)} is left out, because {winnerText} generates it already. Leave it out with Exclude = [\"{memberName ?? name}\"].",
            GetTemplateAttributeLocation(classSymbol, field.ContainingType));
    }

    private static string Describe(
        INamedTypeSymbol classSymbol,
        ISymbol member)
        => IsOwn(classSymbol, member)
            ? $"the {DescribeKind(member)} '{member.Name}'"
            : $"the {DescribeKind(member)} '{member.Name}' of the template '{member.ContainingType.Name}'";

    private static string DescribeKind(ISymbol member)
        => member is IPropertySymbol ? "partial property" : "field";

    /// <summary>
    /// The [UseDependencyPropertyTemplate] attribute that names the template. When it is
    /// listed twice, the second time is the one whose members are left out.
    /// </summary>
    private static DiagnosticLocation? GetTemplateAttributeLocation(
        INamedTypeSymbol classSymbol,
        INamedTypeSymbol templateType)
        => classSymbol
            .GetAttributes()
            .Where(x => x.GetToolkitAttributeName()
                            is NameConstants.UseDependencyPropertyTemplateAttribute
                            or NameConstants.UseDependencyPropertyTemplate &&
                        x.ConstructorArguments.Length > 0 &&
                        SymbolEqualityComparer.Default.Equals(x.ConstructorArguments[0].Value as ISymbol, templateType))
            .Select(DiagnosticLocation.From)
            .LastOrDefault();
}