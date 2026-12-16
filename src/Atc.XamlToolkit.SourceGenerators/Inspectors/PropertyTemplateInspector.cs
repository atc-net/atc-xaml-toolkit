namespace Atc.XamlToolkit.SourceGenerators.Inspectors;

/// <summary>
/// Finds the members a class takes over from the property templates it uses with
/// <c>[UseDependencyPropertyTemplate]</c>.
/// </summary>
internal static class PropertyTemplateInspector
{
    public static bool IsTemplate(INamedTypeSymbol classSymbol)
        => classSymbol.GetAttributes().Any(x => x.GetToolkitAttributeName()
            is NameConstants.DependencyPropertyTemplateAttribute
            or NameConstants.DependencyPropertyTemplate);

    /// <summary>
    /// Gets the attributed fields of every template the class uses. For a generic template
    /// they are the fields of the constructed type, so their types have the type arguments
    /// filled in.
    /// </summary>
    /// <param name="classSymbol">The class that uses the templates.</param>
    /// <param name="unusableTemplates">Receives the name of each template that cannot be applied.</param>
    /// <returns>The fields, in the order the templates are listed and the fields are declared.</returns>
    public static ImmutableArray<ISymbol> GetTemplateMembers(
        INamedTypeSymbol classSymbol,
        List<UnusableTemplateToReport> unusableTemplates)
        => GetTemplateMembers(classSymbol, unusableTemplates, documentationValues: null, ignoredOptions: null);

    /// <summary>
    /// Gets the attributed fields of every template the class uses, and the documentation
    /// values stated for them.
    /// </summary>
    /// <param name="classSymbol">The class that uses the templates.</param>
    /// <param name="unusableTemplates">Receives the name of each template that cannot be applied.</param>
    /// <param name="documentationValues">Receives, per generated member name, the values for the placeholders in its documentation.</param>
    /// <param name="ignoredOptions">Receives each name in Exclude that is not a member of its template.</param>
    /// <returns>The fields, in the order the templates are listed and the fields are declared.</returns>
    public static ImmutableArray<ISymbol> GetTemplateMembers(
        INamedTypeSymbol classSymbol,
        List<UnusableTemplateToReport> unusableTemplates,
        Dictionary<string, string[]>? documentationValues,
        ICollection<IgnoredOptionToReport>? ignoredOptions)
    {
        var result = ImmutableArray.CreateBuilder<ISymbol>();

        // A member the class declares itself is generated instead of a template's, so the
        // documentation values of the template are not used for it.
        var ownNames = new HashSet<string>(
            classSymbol
                .GetMembers()
                .Where(GeneratesAMember)
                .Select(GetGeneratedName),
            StringComparer.Ordinal);

        foreach (var attribute in classSymbol.GetAttributes())
        {
            if (attribute.GetToolkitAttributeName()
                    is not (NameConstants.UseDependencyPropertyTemplateAttribute
                    or NameConstants.UseDependencyPropertyTemplate) ||
                attribute.ConstructorArguments.Length == 0 ||
                attribute.ConstructorArguments[0].Value is not INamedTypeSymbol templateType)
            {
                continue;
            }

            var members = templateType
                .GetMembers()
                .Where(x => x is IFieldSymbol { IsImplicitlyDeclared: false } && x.GetAttributes().Length > 0)
                .ToList();

            // A template in another assembly shows no fields: private members are not
            // part of what the compiler lets a referencing project see.
            if (!IsTemplate(templateType.OriginalDefinition) || members.Count == 0)
            {
                unusableTemplates.Add(new UnusableTemplateToReport(templateType.Name, DiagnosticLocation.From(attribute)));
                continue;
            }

            var excludedNames = GetExcludedNames(attribute);
            var appliedMembers = members.Where(x => !excludedNames.Contains(GetGeneratedName(x))).ToList();
            result.AddRange(appliedMembers);
            AddExcludedNamesThatAreNotMembers(attribute, templateType, members, ignoredOptions);

            var values = GetStringArray(attribute, NameConstants.DocumentationValues);
            if (documentationValues is not null && values.Length > 0)
            {
                foreach (var member in appliedMembers)
                {
                    // Of two templates with the same member, the first one's is generated.
                    var name = GetGeneratedName(member);
                    if (!ownNames.Contains(name) && !documentationValues.ContainsKey(name))
                    {
                        documentationValues[name] = values;
                    }
                }
            }
        }

        return result.ToImmutable();
    }

    /// <summary>
    /// A name in Exclude that no field of the template generates leaves nothing out.
    /// </summary>
    private static void AddExcludedNamesThatAreNotMembers(
        AttributeData attribute,
        INamedTypeSymbol templateType,
        List<ISymbol> members,
        ICollection<IgnoredOptionToReport>? ignoredOptions)
    {
        if (ignoredOptions is null)
        {
            return;
        }

        var memberNames = members
            .Where(HasMemberAttribute)
            .Select(GetGeneratedName)
            .ToList();

        foreach (var excludedName in GetStringArray(attribute, NameConstants.Exclude))
        {
            if (memberNames.Contains(GetGeneratedName(excludedName), StringComparer.Ordinal))
            {
                continue;
            }

            var reason = memberNames.Count == 0
                ? $"the template has no member '{excludedName}'."
                : $"the template has no member '{excludedName}'. Its members are {string.Join(", ", memberNames.Select(x => $"'{x}'"))}.";

            ignoredOptions.Add(new IgnoredOptionToReport(
                NameConstants.Exclude,
                templateType.Name,
                reason,
                DiagnosticLocation.From(attribute)));
        }
    }

    private static HashSet<string> GetExcludedNames(AttributeData attribute)
        => new(
            GetStringArray(attribute, NameConstants.Exclude).Select(GetGeneratedName),
            StringComparer.Ordinal);

    private static string[] GetStringArray(
        AttributeData attribute,
        string argumentName)
    {
        var result = new List<string>();

        foreach (var namedArgument in attribute.NamedArguments)
        {
            if (namedArgument.Key != argumentName ||
                namedArgument.Value.Kind != TypedConstantKind.Array ||
                namedArgument.Value.IsNull)
            {
                continue;
            }

            // A null element keeps its place, so the values after it keep their index
            foreach (var value in namedArgument.Value.Values)
            {
                result.Add(value.Value as string ?? string.Empty);
            }
        }

        return result.ToArray();
    }

    /// <summary>
    /// Replaces the placeholders <c>{0}</c>, <c>{1}</c>, ... in documentation comments.
    /// Other braces, such as the type parameters in a <c>cref</c>, are left alone.
    /// </summary>
    /// <param name="documentationComments">The documentation comment lines.</param>
    /// <param name="values">The values, by placeholder index.</param>
    /// <returns>The lines with the placeholders filled in.</returns>
    public static EquatableArray<string> FillPlaceholders(
        EquatableArray<string> documentationComments,
        string[] values)
    {
        var result = new string[documentationComments.Count];
        var index = 0;

        foreach (var comment in documentationComments)
        {
            var line = comment;

            for (var i = 0; i < values.Length; i++)
            {
                // The value is text in an XML comment
                var text = values[i]
                    .Replace("&", "&amp;")
                    .Replace("<", "&lt;")
                    .Replace(">", "&gt;");

                line = line.Replace("{" + i.ToString(CultureInfo.InvariantCulture) + "}", text);
            }

            result[index++] = line;
        }

        return new EquatableArray<string>(result);
    }

    /// <summary>
    /// A field a property or a routed event is generated from: private, not upper case, with
    /// one of the attributes, as the inspectors take them.
    /// </summary>
    private static bool GeneratesAMember(ISymbol member)
        => member is IFieldSymbol { IsImplicitlyDeclared: false, DeclaredAccessibility: Accessibility.Private } field &&
           !char.IsUpper(field.Name[0]) &&
           HasMemberAttribute(field);

    /// <summary>
    /// A field with one of the attributes a property or a routed event is generated from.
    /// </summary>
    private static bool HasMemberAttribute(ISymbol member)
        => member.GetAttributes().Any(x => x.GetToolkitAttributeName()
            is NameConstants.DependencyPropertyAttribute or NameConstants.DependencyProperty
            or NameConstants.StyledPropertyAttribute or NameConstants.StyledProperty
            or NameConstants.AttachedPropertyAttribute or NameConstants.AttachedProperty
            or NameConstants.RoutedEventAttribute or NameConstants.RoutedEvent);

    /// <summary>
    /// The name of the member generated from a template field: the PropertyName its
    /// attribute states, otherwise the name derived from the field.
    /// </summary>
    private static string GetGeneratedName(ISymbol member)
    {
        foreach (var attribute in member.GetAttributes())
        {
            if (AttributeArguments.Of(attribute).GetString(NameConstants.PropertyName) is { } propertyName &&
                SyntaxFacts.IsValidIdentifier(propertyName) &&
                SyntaxFacts.GetKeywordKind(propertyName) == SyntaxKind.None)
            {
                return propertyName;
            }
        }

        return GetGeneratedName(member.Name);
    }

    /// <summary>
    /// The name of the property or event generated from a field: no leading underscore,
    /// first letter in upper case.
    /// </summary>
    private static string GetGeneratedName(string fieldName)
        => fieldName.TrimStart('_').EnsureFirstCharacterToUpper();
}