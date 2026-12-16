namespace Atc.XamlToolkit.SourceGenerators.Models.AttributeOptions;

/// <summary>
/// The options of a <c>[DependencyProperty]</c>, <c>[StyledProperty]</c> or <c>[AttachedProperty]</c>, read
/// with <see cref="AttributeArguments"/>, so they read the same whether or not the attribute resolves.
/// </summary>
/// <remarks>
/// What counts as set is what the generator has always counted as set: an option written as <c>null</c> is set.
/// </remarks>
internal sealed record FrameworkElementPropertyOptions
{
    /// <summary>Gets the name given to the constructor; <c>null</c> when there is none.</summary>
    public string? Name { get; init; }

    /// <summary>Gets <c>PropertyName</c>; <c>null</c> when not set.</summary>
    public string? PropertyName { get; init; }

    /// <summary>Gets a value indicating whether <c>DefaultValue</c>, or the <c>UnsetValue</c> of <c>[DirectProperty]</c>, is set, also as <c>null</c>.</summary>
    public bool IsDefaultValueSet { get; init; }

    /// <summary>
    /// Gets the text of <c>DefaultValue</c> before it is fitted to the property type: a string or a char as its
    /// content, a number with the invariant culture, <c>typeof</c> with the type's full name, any other value
    /// as written.
    /// </summary>
    public string? DefaultValue { get; init; }

    /// <summary>Gets the string, when <c>DefaultValue</c> is a string.</summary>
    public string? DefaultValueString { get; init; }

    /// <summary>Gets the char, when <c>DefaultValue</c> is a char.</summary>
    public char? DefaultValueChar { get; init; }

    /// <summary>Gets <c>DefaultValueExpression</c>, trimmed; <c>null</c> when not set or only white space.</summary>
    public string? DefaultValueExpression { get; init; }

    /// <summary>Gets <c>PropertyChangedCallback</c>; <c>null</c> when not set or <c>null</c>.</summary>
    public string? PropertyChangedCallback { get; init; }

    /// <summary>Gets <c>CoerceValueCallback</c>; <c>null</c> when not set or <c>null</c>.</summary>
    public string? CoerceValueCallback { get; init; }

    /// <summary>Gets a value indicating whether <c>ValidateValueCallback</c> is set, also as <c>null</c>.</summary>
    public bool IsValidateValueCallbackSet { get; init; }

    /// <summary>Gets <c>ValidateValueCallback</c>; <c>null</c> when not set or <c>null</c>.</summary>
    public string? ValidateValueCallback { get; init; }

    /// <summary>Gets <c>Flags</c> as written; <c>null</c> when not set.</summary>
    public string? Flags { get; init; }

    /// <summary>Gets <c>DefaultUpdateSourceTrigger</c> as written; <c>null</c> when not set.</summary>
    public string? DefaultUpdateSourceTrigger { get; init; }

    /// <summary>Gets <c>IsAnimationProhibited</c>; <c>null</c> when not set.</summary>
    public bool? IsAnimationProhibited { get; init; }

    /// <summary>Gets a value indicating whether <c>Inherits</c> (Avalonia) is <c>true</c>.</summary>
    public bool Inherits { get; init; }

    /// <summary>Gets the member name of <c>DefaultBindingMode</c> (Avalonia); <c>null</c> when not set.</summary>
    public string? DefaultBindingMode { get; init; }

    /// <summary>Gets a value indicating whether <c>EnableDataValidation</c> (Avalonia) is <c>true</c>.</summary>
    public bool EnableDataValidation { get; init; }

    /// <summary>Gets <c>Category</c>, escaped for a string literal; <c>null</c> when not set or <c>null</c>.</summary>
    public string? Category { get; init; }

    /// <summary>Gets <c>Description</c>, escaped for a string literal; <c>null</c> when not set or <c>null</c>.</summary>
    public string? Description { get; init; }

    /// <summary>Gets <c>GenerateDocumentation</c>; <c>null</c> when not set.</summary>
    public bool? GenerateDocumentation { get; init; }

    /// <summary>Gets a value indicating whether <c>GeneratePartialHooks</c> is <c>true</c>.</summary>
    public bool GeneratePartialHooks { get; init; }

    /// <summary>Gets a value indicating whether <c>GenerateCoerceHook</c> is <c>true</c>.</summary>
    public bool GenerateCoerceHook { get; init; }

    /// <summary>Gets a value indicating whether <c>BrowsableForTargetType</c> is <c>true</c>.</summary>
    public bool BrowsableForTargetType { get; init; }

    /// <summary>Gets a value indicating whether <c>GenerateClrAccessors</c> is not <c>false</c>.</summary>
    public bool GenerateClrAccessors { get; init; }

    /// <summary>Gets a value indicating whether <c>IsReadOnly</c> is <c>true</c>.</summary>
    public bool IsReadOnly { get; init; }

    /// <summary>Gets <c>AccessModifier</c> as a C# modifier; empty for public and when not set.</summary>
    public string AccessModifier { get; init; } = string.Empty;

    /// <summary>Gets a value indicating whether <c>AccessModifier</c> is set: public reads as empty too.</summary>
    public bool IsAccessModifierSet { get; init; }

    /// <summary>Gets <c>SetterAccessModifier</c> as a C# modifier; empty for public and when not set.</summary>
    public string SetterAccessModifier { get; init; } = string.Empty;

    /// <summary>Gets a value indicating whether <c>SetterAccessModifier</c> is set: public reads as empty too.</summary>
    public bool IsSetterAccessModifierSet { get; init; }

    /// <summary>Gets <c>PropertyKeyAccessModifier</c> as a C# modifier; empty for public and when not set.</summary>
    public string PropertyKeyAccessModifier { get; init; } = string.Empty;

    /// <summary>Gets a value indicating whether <c>PropertyKeyAccessModifier</c> is set: public reads as empty too.</summary>
    public bool IsPropertyKeyAccessModifierSet { get; init; }

    /// <summary>Gets the type of <c>TargetType</c>; <c>null</c> when not set.</summary>
    public string? TargetType { get; init; }

    /// <summary>Gets the type of <c>AddOwnerOf</c>; <c>null</c> when not set.</summary>
    public string? AddOwnerOf { get; init; }

    /// <summary>Gets the member of <c>NullElementHandling</c>; <c>null</c> when not set.</summary>
    public string? NullElementHandling { get; init; }

    /// <summary>Gets <c>ElementParameterName</c>; <c>null</c> when not set.</summary>
    public string? ElementParameterName { get; init; }

    /// <summary>Gets the member of <c>MetadataType</c>; <c>null</c> when not set.</summary>
    public string? MetadataType { get; init; }

    /// <summary>
    /// Reads the options of a property attribute.
    /// </summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>The options.</returns>
    public static FrameworkElementPropertyOptions Read(AttributeData attribute)
    {
        var arguments = AttributeArguments.Of(attribute);

        // [DirectProperty] has UnsetValue in place of DefaultValue: the value the property takes when it is cleared.
        var defaultValue = ReadDefaultValue(arguments, NameConstants.DefaultValue);
        if (!defaultValue.IsSet)
        {
            defaultValue = ReadDefaultValue(arguments, NameConstants.UnsetValue);
        }

        var defaultValueExpression = arguments.GetString(NameConstants.DefaultValueExpression);

        return new FrameworkElementPropertyOptions
        {
            Name = arguments.GetConstructorString(),
            PropertyName = arguments.GetString(NameConstants.PropertyName),
            IsDefaultValueSet = defaultValue.IsSet,
            DefaultValue = defaultValue.Text,
            DefaultValueString = defaultValue.Value as string,
            DefaultValueChar = defaultValue.Value as char?,
            DefaultValueExpression = string.IsNullOrWhiteSpace(defaultValueExpression) ? null : defaultValueExpression!.Trim(),
            PropertyChangedCallback = arguments.GetString(NameConstants.PropertyChangedCallback)?.ExtractInnerContent(),
            CoerceValueCallback = arguments.GetString(NameConstants.CoerceValueCallback)?.ExtractInnerContent(),
            IsValidateValueCallbackSet = arguments.IsSet(NameConstants.ValidateValueCallback),
            ValidateValueCallback = arguments.GetString(NameConstants.ValidateValueCallback)?.ExtractInnerContent(),
            Flags = arguments.GetText(NameConstants.Flags),
            DefaultUpdateSourceTrigger = arguments.GetText(NameConstants.DefaultUpdateSourceTrigger),
            IsAnimationProhibited = arguments.IsSet(NameConstants.IsAnimationProhibited)
                ? arguments.GetBool(NameConstants.IsAnimationProhibited) == true
                : null,
            Inherits = arguments.GetBool(NameConstants.Inherits) == true,
            DefaultBindingMode = arguments.GetEnumMemberName(NameConstants.DefaultBindingMode),
            EnableDataValidation = arguments.GetBool(NameConstants.EnableDataValidation) == true,
            Category = ToStringLiteralContent(arguments.GetString(NameConstants.Category)),
            Description = ToStringLiteralContent(arguments.GetString(NameConstants.Description)),
            GenerateDocumentation = arguments.GetBool(NameConstants.GenerateDocumentation),
            GeneratePartialHooks = arguments.GetBool(NameConstants.GeneratePartialHooks) == true,
            GenerateCoerceHook = arguments.GetBool(NameConstants.GenerateCoerceHook) == true,
            BrowsableForTargetType = arguments.GetBool(NameConstants.BrowsableForTargetType) == true,
            GenerateClrAccessors = arguments.GetBool(NameConstants.GenerateClrAccessors) != false,
            IsReadOnly = arguments.GetBool(NameConstants.IsReadOnly) == true,
            AccessModifier = arguments.GetAccessModifier(NameConstants.AccessModifier),
            IsAccessModifierSet = arguments.GetEnumMemberName(NameConstants.AccessModifier) is not null,
            SetterAccessModifier = arguments.GetAccessModifier(NameConstants.SetterAccessModifier),
            IsSetterAccessModifierSet = arguments.GetEnumMemberName(NameConstants.SetterAccessModifier) is not null,
            PropertyKeyAccessModifier = arguments.GetAccessModifier(NameConstants.PropertyKeyAccessModifier),
            IsPropertyKeyAccessModifierSet = arguments.GetEnumMemberName(NameConstants.PropertyKeyAccessModifier) is not null,
            TargetType = arguments.GetTypeName(NameConstants.TargetType),
            AddOwnerOf = arguments.GetTypeName(NameConstants.AddOwnerOf),
            NullElementHandling = arguments.GetEnumMemberName(NameConstants.NullElementHandling),
            ElementParameterName = arguments.GetString(NameConstants.ElementParameterName),
            MetadataType = arguments.GetEnumMemberName(NameConstants.MetadataType),
        };
    }

    /// <summary>
    /// Gets <c>DefaultValue</c> as the text the default value of a property of the type is worked out from:
    /// a string for a <c>string</c> property and a char for a <c>char</c> property are escaped, without their
    /// quotes; a string for an <c>object</c> property is a string literal.
    /// </summary>
    /// <param name="propertyType">The type of the property, as the generated code writes it in short.</param>
    /// <returns>The text; <c>null</c> when <c>DefaultValue</c> is not set or is <c>null</c>.</returns>
    public string? GetDefaultValue(string propertyType)
    {
        var type = propertyType.RemoveNullableSuffix();

        if (DefaultValueString is not null &&
            type is "string" or "object")
        {
            var literal = SymbolDisplay.FormatLiteral(DefaultValueString, quote: true);
            return type == "object"
                ? literal
                : literal.Substring(1, literal.Length - 2);
        }

        if (DefaultValueChar is { } charValue &&
            type == "char")
        {
            var literal = SymbolDisplay.FormatLiteral(charValue, quote: true);
            return literal.Substring(1, literal.Length - 2);
        }

        return DefaultValue;
    }

    // DefaultValue is object, so it can hold any constant: a string, a char, a number, true or false, null, an
    // enum value, a type or an array. A value that does not bind is a literal (also a negative number) or is
    // copied as written.
    private static (bool IsSet, string? Text, object? Value) ReadDefaultValue(
        AttributeArguments arguments,
        string argumentName)
    {
        if (arguments.TryGetConstant(argumentName, out var constant))
        {
            switch (constant.Kind)
            {
                case TypedConstantKind.Array:
                    var values = constant.IsNull
                        ? []
                        : constant.Values
                            .Where(x => x.Value is not null)
                            .Select(x => AttributeArguments.ToInvariantString(x.Value))
                            .ToList();
                    return values.Count == 0
                        ? (false, null, null)
                        : (true, string.Join(", ", values), null);
                case TypedConstantKind.Type:
                    // The name of the type alone is not a value: written as typeof.
                    return (true, constant.ToQualifiedArgument(), null);
                case TypedConstantKind.Enum:
                    return (true, arguments.GetText(argumentName), null);
                default:
                    return (true, AttributeArguments.ToInvariantString(constant.Value), constant.Value);
            }
        }

        return arguments.FindExpression(argumentName) switch
        {
            null => (false, null, null),
            LiteralExpressionSyntax literal when !literal.IsKind(SyntaxKind.DefaultLiteralExpression)
                => (true, AttributeArguments.ToInvariantString(literal.Token.Value), literal.Token.Value),
            PrefixUnaryExpressionSyntax { Operand: LiteralExpressionSyntax operand } negation
                when negation.IsKind(SyntaxKind.UnaryMinusExpression) && operand.IsKind(SyntaxKind.NumericLiteralExpression)
                => (true, "-" + AttributeArguments.ToInvariantString(operand.Token.Value), null),
            var expression => (true, expression.ToString(), null),
        };
    }

    /// <summary>
    /// The content of a string literal for the text, without its quotes.
    /// </summary>
    private static string? ToStringLiteralContent(string? text)
    {
        if (text is null)
        {
            return null;
        }

        var literal = SymbolDisplay.FormatLiteral(text, quote: true);
        return literal.Substring(1, literal.Length - 2);
    }
}