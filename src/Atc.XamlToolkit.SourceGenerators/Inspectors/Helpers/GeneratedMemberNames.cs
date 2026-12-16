namespace Atc.XamlToolkit.SourceGenerators.Inspectors.Helpers;

/// <summary>
/// The members the generators add are not in the compilation they look at: a property for a field, a command for
/// a method or a name, a property field, a routed event, a property for a member of a DTO or a property template.
/// A name is taken as one of them when the type has the attributed member or the attribute it would be made from.
/// </summary>
/// <remarks>
/// It errs on the side of a member: any attribute on a member with the field name counts. A type from a reference
/// has its generated members compiled in, so only source types are looked at.
/// </remarks>
internal static class GeneratedMemberNames
{
    /// <summary>
    /// The generators name a member after the field, method or attribute it is made from, with one of these.
    /// </summary>
    private static readonly string[] GeneratedSuffixes = ["CancelCommand", "Command", "PropertyKey", "Property", "Event"];

    private static readonly string[] GeneratedPrefixes = ["Cancel", "Raise"];

    /// <summary>
    /// Tells whether a generator adds a member with the name to the type.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="name">The name.</param>
    /// <returns><see langword="true"/> when the type has what a member with the name is made from.</returns>
    public static bool NamesAGeneratedMember(
        INamedTypeSymbol type,
        string name)
        => NamesAMemberMadeFromItsOwnMembers(type, name) ||
           NamesAMemberMadeFromATypeArgument(type, name);

    private static bool NamesAMemberMadeFromItsOwnMembers(
        INamedTypeSymbol type,
        string name)
    {
        if (type.DeclaringSyntaxReferences.IsEmpty)
        {
            return false;
        }

        foreach (var baseName in GetBaseNames(name))
        {
            var fieldName = char.ToLowerInvariant(baseName[0]) + baseName.Substring(1);

            if (HasAttributedMember(type, fieldName) ||
                HasAttributedMember(type, "_" + fieldName) ||
                (baseName.Length != name.Length && HasAttributedMember(type, baseName)) ||
                HasAttributeNaming(type, baseName) ||
                type.GetMembers().Any(x => HasAttributeNaming(x, baseName)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// [ObservableDtoViewModel(typeof(Person))] adds the members of the DTO it does not ignore, and
    /// [UseDependencyPropertyTemplate(typeof(Template))] the members made from the template's fields.
    /// </summary>
    private static bool NamesAMemberMadeFromATypeArgument(
        INamedTypeSymbol type,
        string name)
    {
        if (type.DeclaringSyntaxReferences.IsEmpty)
        {
            return false;
        }

        foreach (var attribute in type.GetAttributes())
        {
            switch (attribute.GetToolkitAttributeName())
            {
                case NameConstants.ObservableDtoViewModel or NameConstants.ObservableDtoViewModelAttribute:
                    var options = ObservableDtoViewModelOptions.Read(attribute);
                    if (options.IgnorePropertyNames.Contains(name, StringComparer.Ordinal) ||
                        options.IgnoreMethodNames.Contains(name, StringComparer.Ordinal))
                    {
                        continue;
                    }

                    break;
                case NameConstants.UseDependencyPropertyTemplate or NameConstants.UseDependencyPropertyTemplateAttribute:
                    break;
                default:
                    continue;
            }

            foreach (var argument in attribute.ConstructorArguments)
            {
                if (argument is { Kind: TypedConstantKind.Type, Value: INamedTypeSymbol argumentType } &&
                    !SymbolEqualityComparer.Default.Equals(argumentType, type) &&
                    (!argumentType.GetMembers(name).IsEmpty ||
                     NamesAMemberMadeFromItsOwnMembers(argumentType, name)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static IEnumerable<string> GetBaseNames(string name)
    {
        yield return name;

        foreach (var suffix in GeneratedSuffixes)
        {
            if (name.Length > suffix.Length &&
                name.EndsWith(suffix, StringComparison.Ordinal))
            {
                yield return name.Substring(0, name.Length - suffix.Length);
            }
        }

        foreach (var prefix in GeneratedPrefixes)
        {
            if (name.Length > prefix.Length &&
                name.StartsWith(prefix, StringComparison.Ordinal))
            {
                yield return name.Substring(prefix.Length);
            }
        }
    }

    private static bool HasAttributedMember(
        INamedTypeSymbol type,
        string memberName)
        => type.GetMembers(memberName).Any(x => !x.GetAttributes().IsEmpty);

    /// <summary>
    /// [RelayCommand("Load")], [StyledProperty&lt;string&gt;("Title")] and the like name what they generate.
    /// </summary>
    private static bool HasAttributeNaming(
        ISymbol symbol,
        string name)
        => symbol.GetAttributes().Any(x =>
            x.ConstructorArguments.Length > 0 &&
            x.ConstructorArguments[0].Kind == TypedConstantKind.Primitive &&
            x.ConstructorArguments[0].Value is string attributeName &&
            attributeName == name);
}