namespace Atc.XamlToolkit.SourceGenerators.CodeFixers.Refactorings;

/// <summary>
/// Writes the partial property that takes the place of an <c>[ObservableProperty]</c> field, with the field's trivia,
/// attributes, type and initializer as written.
/// </summary>
internal static class PartialPropertyDeclarations
{
    /// <summary>
    /// The partial property declaration: <c>public partial T Name { get; set; } = value;</c>.
    /// </summary>
    /// <param name="field">The field declaration, with one variable.</param>
    /// <param name="shape">What the property looks like.</param>
    /// <returns>The property declaration.</returns>
    public static PropertyDeclarationSyntax Create(
        FieldDeclarationSyntax field,
        PartialPropertyShape shape)
    {
        var variable = field.Declaration.Variables[0];
        var firstToken = field.Modifiers.Count > 0
            ? field.Modifiers[0]
            : field.Declaration.Type.GetFirstToken();

        var accessorList = CreateAccessorList(shape.SetterAccessModifier);
        var property = SyntaxFactory.PropertyDeclaration(
            CreateAttributeLists(field.AttributeLists, shape),
            CreateModifiers(firstToken.LeadingTrivia, shape.IsRequired),
            field.Declaration.Type.WithoutLeadingTrivia().WithTrailingTrivia(SyntaxFactory.Space),
            explicitInterfaceSpecifier: null,
            SyntaxFactory.Identifier(default, shape.PropertyName, SyntaxFactory.TriviaList(SyntaxFactory.Space)),
            accessorList);

        if (variable.Initializer is not { } initializer)
        {
            return property.WithAccessorList(
                accessorList.WithCloseBraceToken(
                    accessorList.CloseBraceToken.WithTrailingTrivia(field.SemicolonToken.TrailingTrivia)));
        }

        return property
            .WithAccessorList(accessorList.WithCloseBraceToken(accessorList.CloseBraceToken.WithTrailingTrivia(SyntaxFactory.Space)))
            .WithInitializer(initializer.WithoutLeadingTrivia())
            .WithSemicolonToken(field.SemicolonToken);
    }

    /// <summary>
    /// The partial property declaration of a <c>[DependencyProperty]</c> or <c>[StyledProperty]</c> field:
    /// <c>internal new partial T Name { get; private set; }</c>, with the field's attribute without the options the
    /// declaration states.
    /// </summary>
    /// <param name="field">The field declaration, with one variable, one attribute and no initializer.</param>
    /// <param name="shape">What the property looks like.</param>
    /// <returns>The property declaration.</returns>
    public static PropertyDeclarationSyntax Create(
        FieldDeclarationSyntax field,
        DependencyPropertyShape shape)
    {
        var space = SyntaxFactory.TriviaList(SyntaxFactory.Space);
        var firstToken = field.Modifiers.Count > 0
            ? field.Modifiers[0]
            : field.Declaration.Type.GetFirstToken();
        var modifiers = ParseModifiers(shape.AccessModifier).ToList();

        if (shape.IsNew)
        {
            modifiers.Add(SyntaxFactory.Token(default, SyntaxKind.NewKeyword, space));
        }

        modifiers.Add(SyntaxFactory.Token(default, SyntaxKind.PartialKeyword, space));
        modifiers[0] = modifiers[0].WithLeadingTrivia(firstToken.LeadingTrivia);

        var semicolon = SyntaxFactory.Token(default, SyntaxKind.SemicolonToken, space);
        var accessors = new List<AccessorDeclarationSyntax>
        {
            SyntaxFactory.AccessorDeclaration(SyntaxKind.GetAccessorDeclaration).WithSemicolonToken(semicolon),
        };

        if (shape.SetterKeyword is { } setterKeyword)
        {
            accessors.Add(
                SyntaxFactory.AccessorDeclaration(SyntaxKind.SetAccessorDeclaration)
                    .WithModifiers(SyntaxFactory.TokenList(ParseModifiers(setterKeyword.Substring(0, setterKeyword.Length - "set".Length))))
                    .WithSemicolonToken(semicolon));
        }

        var list = field.AttributeLists[0];
        var attributeList = list.WithAttributes(
            SyntaxFactory.SingletonSeparatedList(WithoutFieldOptions(list.Attributes[0], shape.ArgumentIndexesToRemove)));

        return SyntaxFactory.PropertyDeclaration(
            SyntaxFactory.SingletonList(attributeList),
            SyntaxFactory.TokenList(modifiers),
            field.Declaration.Type.WithoutLeadingTrivia().WithTrailingTrivia(SyntaxFactory.Space),
            explicitInterfaceSpecifier: null,
            SyntaxFactory.Identifier(default, shape.PropertyName, space),
            SyntaxFactory.AccessorList(
                SyntaxFactory.Token(default, SyntaxKind.OpenBraceToken, space),
                SyntaxFactory.List(accessors),
                SyntaxFactory.Token(SyntaxKind.CloseBraceToken).WithTrailingTrivia(field.SemicolonToken.TrailingTrivia)));
    }

    private static IEnumerable<SyntaxToken> ParseModifiers(string modifiers)
        => SyntaxFactory
            .ParseTokens(modifiers)
            .Where(x => !x.IsKind(SyntaxKind.EndOfFileToken))
            .Select(x => x.WithLeadingTrivia().WithTrailingTrivia(SyntaxFactory.Space));

    private static SyntaxTokenList CreateModifiers(
        SyntaxTriviaList leadingTrivia,
        bool isRequired)
    {
        var space = SyntaxFactory.TriviaList(SyntaxFactory.Space);
        var modifiers = new List<SyntaxToken>
        {
            SyntaxFactory.Token(leadingTrivia, SyntaxKind.PublicKeyword, space),
        };

        if (isRequired)
        {
            modifiers.Add(SyntaxFactory.Token(default, SyntaxKind.RequiredKeyword, space));
        }

        modifiers.Add(SyntaxFactory.Token(default, SyntaxKind.PartialKeyword, space));
        return SyntaxFactory.TokenList(modifiers);
    }

    private static AccessorListSyntax CreateAccessorList(
        string setterAccessModifier)
    {
        var space = SyntaxFactory.TriviaList(SyntaxFactory.Space);
        var semicolon = SyntaxFactory.Token(default, SyntaxKind.SemicolonToken, space);
        var setterModifiers = SyntaxFactory
            .ParseTokens(setterAccessModifier)
            .Where(x => !x.IsKind(SyntaxKind.EndOfFileToken))
            .Select(x => x.WithLeadingTrivia().WithTrailingTrivia(SyntaxFactory.Space));

        return SyntaxFactory.AccessorList(
            SyntaxFactory.Token(default, SyntaxKind.OpenBraceToken, space),
            SyntaxFactory.List(
            [
                SyntaxFactory.AccessorDeclaration(SyntaxKind.GetAccessorDeclaration).WithSemicolonToken(semicolon),
                SyntaxFactory.AccessorDeclaration(SyntaxKind.SetAccessorDeclaration)
                    .WithModifiers(SyntaxFactory.TokenList(setterModifiers))
                    .WithSemicolonToken(semicolon),
            ]),
            SyntaxFactory.Token(SyntaxKind.CloseBraceToken));
    }

    /// <summary>
    /// The field's attribute lists for the property: the <c>[ObservableProperty]</c> without the options only a field
    /// may have, and an attribute not valid on a property in a list for the backing field (<c>[field: ...]</c>).
    /// </summary>
    private static SyntaxList<AttributeListSyntax> CreateAttributeLists(
        SyntaxList<AttributeListSyntax> attributeLists,
        PartialPropertyShape shape)
    {
        var result = new List<AttributeListSyntax>();

        for (var listIndex = 0; listIndex < attributeLists.Count; listIndex++)
        {
            var list = attributeLists[listIndex];
            var propertyAttributes = new List<AttributeSyntax>();
            var fieldAttributes = new List<AttributeSyntax>();

            for (var index = 0; index < list.Attributes.Count; index++)
            {
                var attribute = listIndex == shape.AttributeListIndex && index == shape.AttributeIndex
                    ? WithoutFieldOptions(list.Attributes[index], shape.ArgumentIndexesToRemove)
                    : list.Attributes[index];

                (shape.FieldOnlyAttributes.Contains((listIndex, index)) ? fieldAttributes : propertyAttributes).Add(attribute);
            }

            if (fieldAttributes.Count == 0)
            {
                result.Add(list.WithAttributes(SyntaxFactory.SeparatedList(propertyAttributes, list.Attributes.GetSeparators())));
            }
            else if (propertyAttributes.Count == 0)
            {
                result.Add(list.WithTarget(FieldTarget()));
            }
            else
            {
                result.AddRange(Split(list, propertyAttributes, fieldAttributes));
            }
        }

        return SyntaxFactory.List(result);
    }

    /// <summary>
    /// A list of attributes for the property and one for the backing field after it, on a line of its own when the
    /// list was on one.
    /// </summary>
    private static IEnumerable<AttributeListSyntax> Split(
        AttributeListSyntax list,
        IReadOnlyList<AttributeSyntax> propertyAttributes,
        IReadOnlyList<AttributeSyntax> fieldAttributes)
    {
        var endsTheLine = list.GetTrailingTrivia().Any(x => x.IsKind(SyntaxKind.EndOfLineTrivia));
        var leadingTrivia = list.GetLeadingTrivia();
        var indentation = leadingTrivia.Count > 0 ? leadingTrivia[leadingTrivia.Count - 1] : default;

        yield return list.WithAttributes(Separated(propertyAttributes));
        yield return SyntaxFactory
            .AttributeList(FieldTarget(), Separated(fieldAttributes))
            .WithLeadingTrivia(endsTheLine && indentation.IsKind(SyntaxKind.WhitespaceTrivia) ? SyntaxFactory.TriviaList(indentation) : default)
            .WithTrailingTrivia(list.GetTrailingTrivia());
    }

    private static SeparatedSyntaxList<AttributeSyntax> Separated(
        IReadOnlyList<AttributeSyntax> attributes)
        => SyntaxFactory.SeparatedList(
            attributes,
            Enumerable.Repeat(
                SyntaxFactory.Token(default, SyntaxKind.CommaToken, SyntaxFactory.TriviaList(SyntaxFactory.Space)),
                attributes.Count - 1));

    private static AttributeTargetSpecifierSyntax FieldTarget()
        => SyntaxFactory.AttributeTargetSpecifier(
            SyntaxFactory.Token(SyntaxKind.FieldKeyword),
            SyntaxFactory.Token(default, SyntaxKind.ColonToken, SyntaxFactory.TriviaList(SyntaxFactory.Space)));

    private static AttributeSyntax WithoutFieldOptions(
        AttributeSyntax attribute,
        IReadOnlyList<int> argumentIndexesToRemove)
    {
        if (argumentIndexesToRemove.Count == 0 ||
            attribute.ArgumentList is not { } argumentList)
        {
            return attribute;
        }

        if (argumentIndexesToRemove.Count == argumentList.Arguments.Count)
        {
            return attribute.WithArgumentList(null);
        }

        var argumentsToRemove = argumentIndexesToRemove.Select(x => argumentList.Arguments[x]);
        return attribute.WithArgumentList(argumentList.RemoveNodes(argumentsToRemove, SyntaxRemoveOptions.KeepNoTrivia));
    }
}