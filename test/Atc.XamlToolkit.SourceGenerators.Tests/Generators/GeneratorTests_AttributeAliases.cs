namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// An attribute used through a <c>using</c> alias of the same file. The generators look for
/// attributes by name before anything is resolved, so an alias has to be looked up there too:
/// without it, the class was left out without a word.
/// </summary>
public sealed class GeneratorTests_AttributeAliases : GeneratorTestBase
{
    [Theory]
    [InlineData("using SP = Atc.XamlToolkit.Controls.Attributes.StyledPropertyAttribute;\r\n\r\nnamespace Contoso.App;\r\n\r\npublic partial class MyControl : global::Avalonia.Controls.UserControl { [SP] private int count; }", " CountProperty = ")]
    [InlineData("using SPI = Atc.XamlToolkit.Controls.Attributes.StyledPropertyAttribute<int>;\r\n\r\nnamespace Contoso.App;\r\n\r\n[SPI(\"Count\")] public partial class MyControl : global::Avalonia.Controls.UserControl { }", " CountProperty = ")]
    [InlineData("namespace Contoso.App\r\n{\r\n    using SP = Atc.XamlToolkit.Controls.Attributes.StyledPropertyAttribute;\r\n\r\n    public partial class MyControl : global::Avalonia.Controls.UserControl { [SP] private int count; }\r\n}", " CountProperty = ")]
    [InlineData("global using SP = Atc.XamlToolkit.Controls.Attributes.StyledPropertyAttribute;\r\n\r\nnamespace Contoso.App;\r\n\r\npublic partial class MyControl : global::Avalonia.Controls.UserControl { [SP] private int count; }", " CountProperty = ")]
    [InlineData("using INPC = Atc.XamlToolkit.Mvvm.INotifyPropertyChangedAttribute;\r\n\r\nnamespace Contoso.App;\r\n\r\n[INPC] public partial class Item { [ObservableProperty] private int count; }", "event global::System.ComponentModel.PropertyChangedEventHandler")]
    [InlineData("using OP = Atc.XamlToolkit.Mvvm.ObservablePropertyAttribute;\r\n\r\nnamespace Contoso.App;\r\n\r\n[INotifyPropertyChanged] public partial class Item { [OP] private int count; }", "public int Count")]
    [InlineData("using DTO = Atc.XamlToolkit.Mvvm.ObservableDtoViewModelAttribute;\r\n\r\nnamespace Contoso.App;\r\n\r\npublic class Person { public string Name { get; set; } = string.Empty; }\r\n\r\n[DTO(typeof(Person))] public partial class PersonViewModel : ViewModelBase { }", "public string Name")]
    public void AttributeThroughAnAliasOfTheFile_IsGenerated(
        string inputCode,
        string expectedText)
    {
        AssertCompilesWithAllGenerators(inputCode);

        string.Join(Environment.NewLine, GetSourcesGeneratedForAvaloniaConsumer(inputCode))
            .Should()
            .Contain(expectedText);
    }
}