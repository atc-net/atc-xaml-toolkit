namespace Atc.XamlToolkit.WinUI.Tests.XUnitTestTypes;

/// <summary>
/// A source for a <c>{Binding}</c> made in code. WinUI reads it through reflection, which needs a public type.
/// </summary>
public sealed class ConverterBindingSource
{
    public bool Flag { get; set; }

    public bool? NullableFlag { get; set; }
}