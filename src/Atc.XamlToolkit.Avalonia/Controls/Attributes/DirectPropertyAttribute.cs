namespace Atc.XamlToolkit.Controls.Attributes;

/// <summary>
/// Generates an Avalonia direct property: a property that keeps its value in a field of the object, registered with
/// <c>AvaloniaProperty.RegisterDirect</c>, whose setter calls <c>SetAndRaise</c>. Bindings, <c>GetValue</c> and
/// <c>SetValue</c> reach it as they reach a styled property, but styles cannot set it, its value is not inherited, and
/// it has no coercion or validation. Avalonia uses it for state the control works out itself, often read-only, such as
/// <c>SelectedIndex</c> or <c>IsPressed</c>; a value styles set is a <see cref="StyledPropertyAttribute"/>.
/// </summary>
/// <remarks>
/// <para>
/// On a private field, the field is the value: it is the backing field of the generated property, and its initializer
/// is the property's initial value. The generated members are the property identifier field and a CLR property named
/// after the field, without a leading underscore and with its first letter in upper case. Set the value through the
/// property, as a write to the field raises nothing.
/// </para>
/// <para>
/// On a partial property, the generator writes the implementation, which keeps the value in the backing field of the
/// <c>field</c> keyword (C# 14), and the property identifier field. The property keeps the name, modifiers and
/// accessor accessibility it is declared with, and may have an initializer. It needs a <c>set</c> accessor, which may
/// be <c>private</c>.
/// </para>
/// <para>
/// The class must derive from <c>AvaloniaObject</c>, which has <c>SetAndRaise</c>.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// [DirectProperty(UnsetValue = -1)]
/// private int selectedIndex = -1;
///
/// [DirectProperty(IsReadOnly = true)]
/// public partial bool IsPressed { get; private set; }
/// </code>
/// Generates:
/// <code>
/// public static readonly DirectProperty&lt;MyControl, int&gt; SelectedIndexProperty = ...
/// public int SelectedIndex { get => selectedIndex; set => SetAndRaise(SelectedIndexProperty, ref selectedIndex, value); }
///
/// public static readonly DirectProperty&lt;MyControl, bool&gt; IsPressedProperty = ...
/// public partial bool IsPressed { get => field; private set => SetAndRaise(IsPressedProperty, ref field, value); }
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, Inherited = false)]
public sealed class DirectPropertyAttribute : Attribute
{
    /// <summary>
    /// Gets or sets the name of the generated property. By default it is the name of the field with its first letter
    /// in upper case. State it when the field cannot have that name, for example because the class has locals or
    /// parameters of the same name. It has no effect on a partial property, which has the name it is declared with.
    /// </summary>
    public string? PropertyName { get; set; }

    /// <summary>
    /// Gets or sets the value the property takes when a binding to it gives no value, or when it is cleared with the
    /// <c>ClearValue</c> overload of the typed identifier, <c>ClearValue(SelectedIndexProperty)</c> (<c>unsetValue</c>
    /// in the registration). <c>ClearValue</c> given the identifier as an <c>AvaloniaProperty</c> leaves a direct
    /// property as it is, and a read-only one cannot be cleared. It is not the initial value: that is the field's
    /// initializer, so give the field the same value, as in <c>[DirectProperty(UnsetValue = -1)] private int
    /// selectedIndex = -1;</c>. When not set, it is the default of the type, so a property of a reference type is
    /// cleared to <see langword="null"/>. It is written as <c>DefaultValue</c> is on <see cref="StyledPropertyAttribute"/>:
    /// a string for a property of another type is copied as C# source text, such as <c>"Orientation.Vertical"</c>.
    /// The value is shared by every object, so it should be immutable.
    /// </summary>
    public object? UnsetValue { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the property is read-only to bindings and <c>SetValue</c>: it is
    /// registered without a setter, so only the class sets it, through its CLR property. On a private field, the
    /// setter of the generated CLR property is then <c>private</c>, unless <see cref="SetterAccessModifier"/> says
    /// otherwise; a partial property declares its setter, which should then be narrower than the property, such as
    /// <c>private set</c>. The default is <see langword="false"/>.
    /// </summary>
    public bool IsReadOnly { get; set; }

    /// <summary>
    /// Gets or sets the binding mode a binding to the property uses when the binding names none, for example
    /// <see cref="global::Avalonia.Data.BindingMode.TwoWay"/> for a selection a view model follows. When not set,
    /// Avalonia's default applies (<c>OneWay</c>).
    /// </summary>
    public global::Avalonia.Data.BindingMode DefaultBindingMode { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the property takes part in data validation:
    /// <c>enableDataValidation: true</c> in the registration, so the errors of a binding to it are passed to the
    /// control's <c>UpdateDataValidation</c>. The default is <see langword="false"/>.
    /// </summary>
    public bool EnableDataValidation { get; set; }

    /// <summary>
    /// Gets or sets the name of a static method that is called when the property value changes:
    /// <c>static void On{Name}Changed(TOwner sender, AvaloniaPropertyChangedEventArgs e)</c>, subscribed with
    /// <c>{Name}Property.Changed.AddClassHandler</c>.
    /// </summary>
    public string? PropertyChangedCallback { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a typed partial method is generated that is called when the property
    /// value changes: <c>partial void On{Name}Changed(T oldValue, T newValue)</c>. Implement the method in the class to
    /// react to the change; when it is not implemented, the call is removed by the compiler. Can be combined with
    /// <see cref="PropertyChangedCallback"/>, which then runs first.
    /// </summary>
    public bool GeneratePartialHooks { get; set; }

    /// <summary>
    /// Gets or sets the accessibility of the generated CLR property's setter. The default is
    /// <see cref="PropertyAccessModifier.Public"/>, or <see cref="PropertyAccessModifier.Private"/> with
    /// <see cref="IsReadOnly"/>. Without <see cref="IsReadOnly"/> this only restricts the C# setter: bindings and
    /// <c>SetValue</c> can still set the property. On a partial property it has no effect: the declaration gives the
    /// accessibility of its accessors.
    /// </summary>
    public PropertyAccessModifier SetterAccessModifier { get; set; }

    /// <summary>
    /// Gets or sets the accessibility of the generated members: the property identifier field and the CLR property.
    /// The default is <see cref="PropertyAccessModifier.Public"/>. <see cref="SetterAccessModifier"/> can restrict the
    /// setter further. On a partial property it has no effect: the identifier field takes the accessibility the
    /// property is declared with.
    /// </summary>
    public PropertyAccessModifier AccessModifier { get; set; }

    /// <summary>
    /// Gets or sets the category for design-time tools. The generator puts <c>[Category("...")]</c> on the generated
    /// CLR property.
    /// </summary>
    public string? Category { get; set; }

    /// <summary>
    /// Gets or sets the description for design-time tools. The generator puts <c>[Description("...")]</c> on the
    /// generated CLR property.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to emit a default <c>/// &lt;summary&gt;</c> XML comment on the
    /// generated CLR property (<c>Gets or sets the {Name}.</c>) and an <c>Identifies the {Name} direct property.</c>
    /// summary on the property identifier field. Field-level XML doc comments always win over the default summary.
    /// Defaults to <see langword="false"/>; can be flipped per-assembly via <c>[assembly: GenerateDocumentationDefault]</c>.
    /// </summary>
    public bool GenerateDocumentation { get; set; }
}