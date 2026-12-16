namespace Atc.XamlToolkit.SourceGenerators.Models.AttributeToGenerate;

internal abstract record BaseFrameworkElementPropertyToGenerate(
    bool IsOwnerTypeStatic,
    string OwnerType,
    string Name,
    string Type,
    bool IsReadOnly,
    bool UseNewKeyword,
    object? DefaultValue,
    string? PropertyChangedCallback,
    string? CoerceValueCallback,
    string? ValidateValueCallback,
    string? Flags,
    string? DefaultUpdateSourceTrigger,
    bool? IsAnimationProhibited,
    string? Category,
    string? Description,
    bool GenerateDocumentation)
{
    public EquatableArray<string> DocumentationComments { get; init; } = EquatableArray<string>.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether a typed <c>On{Name}Changed</c> partial method is
    /// generated. When true, <see cref="PropertyChangedCallback"/> names the generated static
    /// callback that calls it.
    /// </summary>
    public bool GeneratePartialHooks { get; init; }

    /// <summary>
    /// Gets or sets the callback the user named in the attribute, when
    /// <see cref="GeneratePartialHooks"/> replaced it with the generated one.
    /// </summary>
    public string? UserPropertyChangedCallback { get; init; }

    /// <summary>
    /// Gets or sets a value indicating whether a typed <c>Coerce{Name}</c> partial method is
    /// generated. When true, <see cref="CoerceValueCallback"/> names the generated static
    /// callback that calls it.
    /// </summary>
    public bool GenerateCoerceHook { get; init; }

    /// <summary>
    /// Gets or sets the coerce callback the user named in the attribute, when
    /// <see cref="GenerateCoerceHook"/> replaced it with the generated one.
    /// </summary>
    public string? UserCoerceValueCallback { get; init; }

    /// <summary>
    /// Gets or sets the C# modifier of the generated members, e.g. <c>internal</c>; empty
    /// for public.
    /// </summary>
    public string AccessModifier { get; init; } = string.Empty;

    /// <summary>
    /// Gets the C# modifier of the generated identifier field, CLR property and
    /// <c>Get{Name}</c> method.
    /// </summary>
    public string MemberAccessModifier
        => AccessModifier.Length == 0 ? "public" : AccessModifier;

    /// <summary>
    /// Gets the C# modifier of the generated <c>Set{Name}</c> method.
    /// </summary>
    public string SetMethodAccessModifier
        => SetterAccessModifier.Length == 0 ? MemberAccessModifier : SetterAccessModifier;

    /// <summary>
    /// Gets the setter of the generated CLR property with its modifier. An accessor modifier
    /// must be more restrictive than the property, so it is left out when it is the same.
    /// </summary>
    public string SetterKeyword
        => SetterAccessModifier.Length == 0 || SetterAccessModifier == AccessModifier
            ? "set"
            : $"{SetterAccessModifier} set";

    /// <summary>
    /// Gets or sets a value indicating whether the CLR property, or the accessor methods of
    /// an attached property, are generated.
    /// </summary>
    public bool GenerateClrAccessors { get; init; } = true;

    /// <summary>
    /// Gets or sets the type of the element parameter of the accessor methods of an attached
    /// property; <c>null</c> for the platform's default.
    /// </summary>
    public string? TargetType { get; init; }

    /// <summary>
    /// Gets or sets a value indicating whether an Avalonia property inherits its value from the
    /// parent element (<c>inherits: true</c> in the registration).
    /// </summary>
    public bool Inherits { get; init; }

    /// <summary>
    /// Gets or sets the member name of the Avalonia <c>BindingMode</c> a binding to the property
    /// uses by default; <c>null</c> for Avalonia's default.
    /// </summary>
    public string? DefaultBindingMode { get; init; }

    /// <summary>
    /// Gets or sets a value indicating whether an Avalonia styled property takes part in data
    /// validation (<c>enableDataValidation: true</c> in the registration).
    /// </summary>
    public bool EnableDataValidation { get; init; }

    /// <summary>
    /// Gets or sets how the accessor methods of an attached property treat a null element:
    /// the name of the <c>NullElementHandling</c> member, or <c>null</c> for the default.
    /// </summary>
    public string? NullElementHandling { get; init; }

    /// <summary>
    /// Gets or sets the name of the element parameter of the accessor methods of an
    /// attached property.
    /// </summary>
    public string ElementParameterName { get; init; } = "element";

    /// <summary>
    /// Gets or sets the metadata class asked for with <c>MetadataType</c> when it is
    /// <c>PropertyMetadata</c> or <c>UIPropertyMetadata</c>; <c>null</c> when the generator
    /// chooses the class.
    /// </summary>
    public string? MetadataType { get; init; }

    /// <summary>
    /// Gets or sets a value indicating whether the <c>Get{Name}</c> method of an attached
    /// property gets <c>[AttachedPropertyBrowsableForType]</c> for <see cref="TargetType"/>.
    /// </summary>
    public bool BrowsableForTargetType { get; init; }

    /// <summary>
    /// Gets or sets the options that were set on the attribute but have no effect. They are
    /// reported as diagnostics.
    /// </summary>
    public EquatableArray<IgnoredOption> IgnoredOptions { get; init; } = EquatableArray<IgnoredOption>.Empty;

    /// <summary>
    /// Gets or sets where the diagnostics for <see cref="IgnoredOptions"/> point. It is only
    /// set when there is something to report, so that moving a declaration within its file
    /// does not change the model.
    /// </summary>
    public DiagnosticLocation? DiagnosticLocation { get; init; }

    /// <summary>
    /// Gets or sets a value indicating whether the metadata the attribute asks for is left
    /// out of <c>AddOwner</c>, because the owner is not a <c>DependencyObject</c>.
    /// </summary>
    public bool DropsMetadataOverride { get; init; }

    /// <summary>
    /// Gets or sets the type whose existing dependency property is shared with
    /// <c>AddOwner</c> instead of registering a new one (WPF only); <c>null</c> otherwise.
    /// </summary>
    public string? AddOwnerOf { get; init; }

    /// <summary>
    /// Gets or sets a value indicating whether the attribute states a default value, as
    /// opposed to <see cref="DefaultValue"/> being derived from the property type.
    /// </summary>
    public bool HasExplicitDefaultValue { get; init; }

    /// <summary>
    /// Gets or sets a value indicating whether the property is registered as a read-only
    /// dependency property with a <c>DependencyPropertyKey</c> (WPF only).
    /// </summary>
    public bool UsesPropertyKey { get; init; }

    /// <summary>
    /// Gets or sets a value indicating whether the <c>{Name}Property</c> identifier field hides an accessible member of a
    /// base class, so it is declared with <c>new</c>. <see cref="UseNewKeyword"/> says the same of the CLR property of a
    /// field; a partial property states <c>new</c> itself.
    /// </summary>
    public bool IdentifierHidesInherited { get; init; }

    /// <summary>
    /// Gets or sets the field an Avalonia direct property keeps its value in: the attributed field, or <c>field</c>
    /// for a partial property; <c>null</c> for a property whose value the property system keeps.
    /// </summary>
    public string? DirectPropertyBackingField { get; init; }

    /// <summary>
    /// Gets a value indicating whether the property is an Avalonia direct property, registered with
    /// <c>RegisterDirect</c> and kept in <see cref="DirectPropertyBackingField"/>.
    /// </summary>
    public bool IsDirect
        => DirectPropertyBackingField is not null;

    /// <summary>
    /// Gets or sets a value indicating whether a direct property is registered without a setter, so bindings and
    /// <c>SetValue</c> cannot set it.
    /// </summary>
    public bool IsReadOnlyDirectProperty { get; init; }

    /// <summary>
    /// Gets or sets the C# modifier of the <c>{Name}PropertyKey</c> field.
    /// </summary>
    public string PropertyKeyAccessModifier { get; init; } = "private";

    /// <summary>
    /// Gets the field the generated code writes through: the key of a read-only dependency
    /// property, otherwise the property identifier itself.
    /// </summary>
    public string WritablePropertyIdentifier
        => UsesPropertyKey ? $"{Name}PropertyKey" : $"{Name}Property";

    /// <summary>
    /// Gets or sets the C# modifier of the property's setter, e.g. <c>private</c>;
    /// empty for a setter that is as accessible as the property.
    /// </summary>
    public string SetterAccessModifier { get; init; } = string.Empty;

    /// <summary>
    /// Gets or sets the modifiers of the partial property the generator implements, as declared and without
    /// <c>partial</c>, each followed by a space, such as <c>"public new "</c>; <c>null</c> for a property
    /// generated from a field or from an attribute on the class.
    /// </summary>
    public string? PartialPropertyModifiers { get; init; }

    /// <summary>
    /// Gets or sets the C# modifier of the getter of a partial property as declared, e.g. <c>private</c>;
    /// empty when it has none.
    /// </summary>
    public string GetterAccessModifier { get; init; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether a partial property is declared where nullable annotations are
    /// disabled, so its implementation is generated in a <c>#nullable disable</c> region.
    /// </summary>
    public bool NullableAnnotationsDisabled { get; init; }

    /// <summary>
    /// Gets or sets a value indicating whether the type is a <c>Nullable&lt;T&gt;</c> value type,
    /// a type where a trailing '?' is only a nullability annotation, or unknown (<c>null</c>).
    /// </summary>
    public bool? IsNullableValueType { get; init; }

    /// <summary>
    /// Gets or sets the namespaces the generated file must import for the property type,
    /// which is written by its simple name, and for the default value and the callbacks,
    /// which are copied as written.
    /// </summary>
    public EquatableArray<string> RequiredNamespaces { get; init; } = EquatableArray<string>.Empty;

    /// <summary>
    /// Gets or sets the <c>using static</c> and alias directives, without <c>using</c>, the generated file must
    /// have for the default value and the callbacks, which are copied as written.
    /// </summary>
    public EquatableArray<string> UsingDirectives { get; init; } = EquatableArray<string>.Empty;

    /// <summary>
    /// Gets the type as it must be written in a <c>typeof</c> expression or as a type argument:
    /// a nullable value type keeps its '?', a nullable reference type loses it.
    /// </summary>
    public string TypeForTypeOf
        => IsNullableValueType switch
        {
            true => Type,
            false => Type.RemoveNullableSuffix(),
            _ => Type.TrimNullableForTypeOf(),
        };

    public bool HasAnyMetadata
        => DefaultValue is not null ||
           PropertyChangedCallback is not null ||
           CoerceValueCallback is not null ||
           Flags is not null ||
           DefaultUpdateSourceTrigger is not null ||
           IsAnimationProhibited is not null;

    public bool HasAnyValidateValueCallback
        => ValidateValueCallback is not null;

    public static T Create<T>(
        bool isOwnerTypeStatic,
        string ownerType,
        string name,
        string type,
        bool isReadOnly,
        bool useNewKeyword,
        object? defaultValue,
        string? propertyChangedCallback,
        string? coerceValueCallback,
        string? validateValueCallback,
        string? flags,
        string? defaultUpdateSourceTrigger,
        bool? isAnimationProhibited,
        string? category,
        string? description,
        bool generateDocumentation)
        where T : BaseFrameworkElementPropertyToGenerate
    {
        BaseFrameworkElementPropertyToGenerate result;

        if (typeof(T) == typeof(AttachedPropertyToGenerate))
        {
            result = new AttachedPropertyToGenerate(
                isOwnerTypeStatic,
                ownerType,
                name,
                type,
                isReadOnly,
                useNewKeyword,
                defaultValue,
                propertyChangedCallback,
                coerceValueCallback,
                validateValueCallback,
                flags,
                defaultUpdateSourceTrigger,
                isAnimationProhibited,
                category,
                description,
                generateDocumentation);
        }
        else
        {
            result = new DependencyPropertyToGenerate(
                isOwnerTypeStatic,
                ownerType,
                name,
                type,
                isReadOnly,
                useNewKeyword,
                defaultValue,
                propertyChangedCallback,
                coerceValueCallback,
                validateValueCallback,
                flags,
                defaultUpdateSourceTrigger,
                isAnimationProhibited,
                category,
                description,
                generateDocumentation);
        }

        return (T)result;
    }
}