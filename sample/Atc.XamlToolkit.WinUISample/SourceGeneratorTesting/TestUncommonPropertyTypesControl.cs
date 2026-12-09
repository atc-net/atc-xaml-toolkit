namespace Atc.XamlToolkit.WinUISample.SourceGeneratorTesting;

/// <summary>
/// A control with property types and default values whose generated code did not compile:
/// an array of bool, dynamic, and a type as the default value.
/// </summary>
public sealed partial class TestUncommonPropertyTypesControl : Microsoft.UI.Xaml.Controls.UserControl
{
    [DependencyProperty]
    private bool[]? flags;

    [DependencyProperty]
    private dynamic? data;

    [DependencyProperty(DefaultValue = typeof(string))]
    private System.Type? kind;

    [AttachedProperty]
    private static bool[]? attachedFlags;

    [AttachedProperty]
    private static dynamic? attachedData;

    [AttachedProperty(DefaultValue = typeof(string))]
    private static System.Type? attachedKind;
}