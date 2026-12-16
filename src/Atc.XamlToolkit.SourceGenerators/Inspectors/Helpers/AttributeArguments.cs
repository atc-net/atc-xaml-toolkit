namespace Atc.XamlToolkit.SourceGenerators.Inspectors.Helpers;

/// <summary>
/// The arguments of one attribute application, read the same way whether or not the compiler could bind them.
/// </summary>
/// <remarks>
/// An argument the compiler bound is read from its constant. An argument it could not bind is read from its
/// syntax: a value whose name does not resolve yet, and every argument of an attribute that does not resolve,
/// as in the IDE while a using directive is missing (the generators match attributes by simple name).
/// Values are raw: a string is its content, not its literal.
/// </remarks>
internal sealed class AttributeArguments
{
    /// <summary>
    /// Indexed by the value of Atc.XamlToolkit.PropertyAccessModifier.
    /// </summary>
    private static readonly string[] AccessModifiers =
    [
        string.Empty,
        "internal",
        "protected",
        "protected internal",
        "private protected",
        "private",
    ];

    private readonly AttributeData attributeData;
    private List<AttributeArgumentSyntax>? syntaxArguments;

    private AttributeArguments(AttributeData attributeData)
        => this.attributeData = attributeData;

    /// <summary>
    /// Gets the arguments of an attribute application.
    /// </summary>
    /// <param name="attributeData">The attribute data.</param>
    /// <returns>The arguments.</returns>
    public static AttributeArguments Of(AttributeData attributeData)
        => new(attributeData ?? throw new ArgumentNullException(nameof(attributeData)));

    private List<AttributeArgumentSyntax> SyntaxArguments
        => syntaxArguments ??= attributeData.ApplicationSyntaxReference?.GetSyntax() is AttributeSyntax { ArgumentList: { } argumentList }
            ? argumentList.Arguments.ToList()
            : [];

    /// <summary>
    /// Whether the named argument is written, also when it is written as <c>null</c>.
    /// </summary>
    /// <param name="name">The name of the argument.</param>
    /// <returns><c>true</c> when the argument is written.</returns>
    public bool IsSet(string name)
        => TryGetConstant(name, out _) ||
           FindExpression(name) is not null;

    /// <summary>
    /// Gets the bound constant of a named argument.
    /// </summary>
    /// <param name="name">The name of the argument.</param>
    /// <param name="constant">The constant.</param>
    /// <returns><c>false</c> when the argument is not written, or the compiler could not bind it.</returns>
    public bool TryGetConstant(
        string name,
        out TypedConstant constant)
    {
        foreach (var namedArgument in attributeData.NamedArguments)
        {
            if (namedArgument.Key == name &&
                namedArgument.Value.Kind != TypedConstantKind.Error)
            {
                constant = namedArgument.Value;
                return true;
            }
        }

        constant = default;
        return false;
    }

    /// <summary>
    /// Finds the expression a named argument is written with.
    /// </summary>
    /// <param name="name">The name of the argument.</param>
    /// <returns>The expression; <c>null</c> when the argument is not written.</returns>
    public ExpressionSyntax? FindExpression(string name)
    {
        foreach (var argument in SyntaxArguments)
        {
            if (argument.NameEquals?.Name.Identifier.ValueText == name)
            {
                return argument.Expression;
            }
        }

        return null;
    }

    /// <summary>
    /// Gets a named <c>bool</c> argument.
    /// </summary>
    /// <param name="name">The name of the argument.</param>
    /// <returns>The value; <c>null</c> when the argument is not written or is not <c>true</c> or <c>false</c>.</returns>
    public bool? GetBool(string name)
    {
        if (TryGetConstant(name, out var constant))
        {
            return constant.Value as bool?;
        }

        return FindExpression(name) switch
        {
            LiteralExpressionSyntax literal when literal.IsKind(SyntaxKind.TrueLiteralExpression) => true,
            LiteralExpressionSyntax literal when literal.IsKind(SyntaxKind.FalseLiteralExpression) => false,
            _ => null,
        };
    }

    /// <summary>
    /// Gets a named <c>string</c> argument: the content of a string, or the name a <c>nameof</c> gives.
    /// </summary>
    /// <param name="name">The name of the argument.</param>
    /// <returns>The string; <c>null</c> when the argument is not written, is <c>null</c>, or is not known.</returns>
    public string? GetString(string name)
    {
        if (TryGetConstant(name, out var constant))
        {
            return constant.Value as string;
        }

        return FindExpression(name) is { } expression
            ? GetStringValue(expression)
            : null;
    }

    /// <summary>
    /// Gets a named <c>string[]</c> argument. Elements that are <c>null</c> or not known are left out.
    /// </summary>
    /// <param name="name">The name of the argument.</param>
    /// <returns>The strings; <c>null</c> when the argument is not written or is <c>null</c>.</returns>
    public IReadOnlyList<string>? GetStrings(string name)
    {
        if (TryGetConstant(name, out var constant))
        {
            return constant is { Kind: TypedConstantKind.Array, IsNull: false }
                ? constant.Values
                    .Select(x => x.Value as string)
                    .OfType<string>()
                    .ToList()
                : null;
        }

        if (FindExpression(name) is not { } expression ||
            expression.IsKind(SyntaxKind.NullLiteralExpression))
        {
            return null;
        }

        return GetElementExpressions(expression)
            .Select(GetStringValue)
            .OfType<string>()
            .ToList();
    }

    /// <summary>
    /// Gets the name of the member of a named enum argument.
    /// </summary>
    /// <param name="name">The name of the argument.</param>
    /// <returns>The name of the enum member, as written when the value is not a member; <c>null</c> when the argument is not written.</returns>
    public string? GetEnumMemberName(string name)
    {
        if (TryGetConstant(name, out var constant) &&
            GetEnumMemberName(constant) is { } memberName)
        {
            return memberName;
        }

        return FindExpression(name) is { } expression
            ? GetLastSegment(expression.ToString())
            : null;
    }

    /// <summary>
    /// Gets a named <c>PropertyAccessModifier</c> argument as a C# modifier.
    /// </summary>
    /// <param name="name">The name of the argument.</param>
    /// <returns>The modifier, e.g. <c>private</c>; empty for public, and when the argument is not written.</returns>
    public string GetAccessModifier(string name)
    {
        if (TryGetConstant(name, out var constant) &&
            constant.Value is int value &&
            value >= 0 &&
            value < AccessModifiers.Length)
        {
            return AccessModifiers[value];
        }

        if (FindExpression(name) is not { } expression)
        {
            return string.Empty;
        }

        return GetLastSegment(expression.ToString()) switch
        {
            "Internal" => AccessModifiers[1],
            "Protected" => AccessModifiers[2],
            "ProtectedInternal" => AccessModifiers[3],
            "PrivateProtected" => AccessModifiers[4],
            "Private" => AccessModifiers[5],
            _ => string.Empty,
        };
    }

    /// <summary>
    /// Gets the type of a named <c>typeof(...)</c> argument.
    /// </summary>
    /// <param name="name">The name of the argument.</param>
    /// <returns>The type as the generated code writes it, as written when it does not bind; <c>null</c> when the argument is not written.</returns>
    public string? GetTypeName(string name)
    {
        if (TryGetConstant(name, out var constant) &&
            constant.Value is ITypeSymbol typeSymbol)
        {
            return typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        }

        return (FindExpression(name) as TypeOfExpressionSyntax)?.Type.ToString();
    }

    /// <summary>
    /// Gets the text a named argument is written with, such as an enum value or flags.
    /// </summary>
    /// <param name="name">The name of the argument.</param>
    /// <returns>The text; <c>null</c> when the argument is not written.</returns>
    public string? GetText(string name)
        => FindExpression(name)?.ToString();

    /// <summary>
    /// Gets the first constructor argument as a string: the content of a string, or the name a
    /// <c>nameof</c> gives.
    /// </summary>
    /// <returns>The string; <c>null</c> when there is none, it is <c>null</c>, or it is not known.</returns>
    public string? GetConstructorString()
    {
        if (TryGetConstructorConstant(out var constant))
        {
            return constant.Value as string;
        }

        return GetPositionalExpressions().FirstOrDefault() is { } expression
            ? GetStringValue(expression)
            : null;
    }

    /// <summary>
    /// Gets the name of the member of the first constructor argument, an enum value.
    /// </summary>
    /// <returns>The name of the enum member, as written when the value is not a member; <c>null</c> when there is none.</returns>
    public string? GetConstructorEnumMemberName()
    {
        if (TryGetConstructorConstant(out var constant) &&
            GetEnumMemberName(constant) is { } memberName)
        {
            return memberName;
        }

        return GetPositionalExpressions().FirstOrDefault() is { } expression
            ? GetLastSegment(expression.ToString())
            : null;
    }

    /// <summary>
    /// Gets the type a <c>typeof</c> in the first constructor argument names, as written, when the compiler
    /// could not bind the argument.
    /// </summary>
    /// <returns>The name of the type; <c>null</c> when the argument is bound, or is not a <c>typeof</c>.</returns>
    public string? GetConstructorTypeOfName()
        => TryGetConstructorConstant(out _)
            ? null
            : (GetPositionalExpressions().FirstOrDefault() as TypeOfExpressionSyntax)?.Type.ToString();

    /// <summary>
    /// Gets the strings of a <c>params string[]</c> constructor. Values that are <c>null</c> or not known
    /// are left out.
    /// </summary>
    /// <returns>The strings.</returns>
    public IReadOnlyList<string> GetConstructorStrings()
    {
        if (attributeData.ConstructorArguments.Length > 0 &&
            attributeData.ConstructorArguments.All(x => x.Kind != TypedConstantKind.Error))
        {
            return attributeData.ConstructorArguments
                .SelectMany(x => x.Kind == TypedConstantKind.Array
                    ? x.IsNull ? [] : x.Values
                    : [x])
                .Select(x => x.Value as string)
                .OfType<string>()
                .ToList();
        }

        return GetPositionalExpressions()
            .SelectMany(GetElementExpressions)
            .Select(GetStringValue)
            .OfType<string>()
            .ToList();
    }

    /// <summary>
    /// Gets the elements of an array written as <c>[a, b]</c>, <c>new[] { a, b }</c> or
    /// <c>new object[] { a, b }</c>. A <c>null</c> array has none; any other expression is its only element.
    /// </summary>
    /// <param name="arrayExpression">The expression of the array.</param>
    /// <returns>The expressions of the elements.</returns>
    public static IEnumerable<ExpressionSyntax> GetElementExpressions(
        ExpressionSyntax arrayExpression)
        => arrayExpression switch
        {
            LiteralExpressionSyntax literalExpression when literalExpression.IsKind(SyntaxKind.NullLiteralExpression) => [],
            CollectionExpressionSyntax collectionExpression => collectionExpression.Elements
                .OfType<ExpressionElementSyntax>()
                .Select(x => x.Expression),
            ArrayCreationExpressionSyntax { Initializer: { } initializer } => initializer.Expressions,
            ImplicitArrayCreationExpressionSyntax implicitArrayCreation => implicitArrayCreation.Initializer.Expressions,
            _ => [arrayExpression],
        };

    /// <summary>
    /// Formats a value with the invariant culture: numbers must not be formatted with the culture of the
    /// build machine.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The text of the value; <c>null</c> for <c>null</c>.</returns>
    public static string? ToInvariantString(object? value)
        => value is IFormattable formattable
            ? formattable.ToString(format: null, CultureInfo.InvariantCulture)
            : value?.ToString();

    /// <summary>
    /// The bound first constructor argument.
    /// </summary>
    private bool TryGetConstructorConstant(out TypedConstant constant)
    {
        if (attributeData.ConstructorArguments.Length > 0 &&
            attributeData.ConstructorArguments[0].Kind != TypedConstantKind.Error)
        {
            constant = attributeData.ConstructorArguments[0];
            return true;
        }

        constant = default;
        return false;
    }

    /// <summary>
    /// The name of the member of an enum constant; null when no member has its value.
    /// </summary>
    private static string? GetEnumMemberName(TypedConstant constant)
    {
        if (constant is not { Kind: TypedConstantKind.Enum, Type: { } enumType })
        {
            return null;
        }

        foreach (var member in enumType.GetMembers())
        {
            if (member is IFieldSymbol { HasConstantValue: true } field &&
                Equals(field.ConstantValue, constant.Value))
            {
                return field.Name;
            }
        }

        return null;
    }

    /// <summary>
    /// The text after the last dot: the member of an enum value written as Type.Member.
    /// </summary>
    private static string GetLastSegment(string text)
        => text.Substring(text.LastIndexOf('.') + 1);

    /// <summary>
    /// The arguments without a name, and those named after a constructor parameter, in the order written.
    /// </summary>
    private IEnumerable<ExpressionSyntax> GetPositionalExpressions()
        => SyntaxArguments
            .Where(x => x.NameEquals is null)
            .Select(x => x.Expression);

    /// <summary>
    /// The content of a string literal, or the name a nameof expression gives, which is the last name of
    /// what it names, as the compiler gives it; null for any other expression.
    /// </summary>
    private static string? GetStringValue(ExpressionSyntax expression)
    {
        if (expression is LiteralExpressionSyntax literal &&
            literal.IsKind(SyntaxKind.StringLiteralExpression))
        {
            return literal.Token.ValueText;
        }

        if (expression is not InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.ValueText: "nameof" } } invocation ||
            invocation.ArgumentList.Arguments.Count != 1)
        {
            return null;
        }

        return invocation.ArgumentList.Arguments[0].Expression switch
        {
            MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
            SimpleNameSyntax simpleName => simpleName.Identifier.ValueText,
            var other => other.ToString(),
        };
    }
}