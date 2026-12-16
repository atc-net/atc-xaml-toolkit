namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// An attribute used through a <c>using</c> alias, of the same file or a <c>global using</c> alias
/// of another file. The generators find a class by the full name of the attribute
/// (<c>ForAttributeWithMetadataName</c>), which an alias resolves to wherever it is declared.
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

    [Theory]
    [InlineData("global using SP = Atc.XamlToolkit.Controls.Attributes.StyledPropertyAttribute;", "namespace Contoso.App;\r\n\r\npublic partial class MyControl : global::Avalonia.Controls.UserControl { [SP] private int count; }", " CountProperty = ")]
    [InlineData("global using SPI = Atc.XamlToolkit.Controls.Attributes.StyledPropertyAttribute<int>;", "namespace Contoso.App;\r\n\r\n[SPI(\"Count\")] public partial class MyControl : global::Avalonia.Controls.UserControl { }", " CountProperty = ")]
    [InlineData("global using OP = Atc.XamlToolkit.Mvvm.ObservablePropertyAttribute;", "namespace Contoso.App;\r\n\r\n[INotifyPropertyChanged] public partial class Item { [OP] private int count; }", "public int Count")]
    [InlineData("global using DTO = Atc.XamlToolkit.Mvvm.ObservableDtoViewModelAttribute;", "namespace Contoso.App;\r\n\r\npublic class Person { public string Name { get; set; } = string.Empty; }\r\n\r\n[DTO(typeof(Person))] public partial class PersonViewModel : ViewModelBase { }", "public string Name")]
    public void AttributeThroughAGlobalAliasOfAnotherFile_IsGenerated(
        string globalUsing,
        string inputCode,
        string expectedText)
    {
        AssertCompilesWithAllGenerators(globalUsing, inputCode);

        string.Join(Environment.NewLine, GetSourcesGeneratedForAvaloniaConsumer(globalUsing, inputCode))
            .Should()
            .Contain(expectedText);
    }

    /// <summary>
    /// One case for each pipeline that only reports: it finds the attribute through the alias too,
    /// and looks at it by what it is, not by the name it is written with.
    /// </summary>
    /// <param name="globalUsing">The global using alias of the attribute, in a file of its own.</param>
    /// <param name="declarations">The classes that use the attribute through the alias.</param>
    /// <param name="expectedId">The id of the diagnostic the pipeline reports.</param>
    [Theory]
    [InlineData("global using OP = Atc.XamlToolkit.Mvvm.ObservablePropertyAttribute;", "public class Item : ViewModelBase { [OP] private int count; }", "AtcXamlToolkit0002")]
    [InlineData("global using OP = Atc.XamlToolkit.Mvvm.ObservablePropertyAttribute;", "public partial class Item : ViewModelBase { [OP] public int count; }", "AtcXamlToolkit0003")]
    [InlineData("global using NPCF = Atc.XamlToolkit.Mvvm.NotifyPropertyChangedForAttribute;", "public partial class Item : ViewModelBase { [ObservableProperty] [NPCF(\"Missing\")] private int count; }", "AtcXamlToolkit0005")]
    [InlineData("global using NCECF = Atc.XamlToolkit.Mvvm.NotifyCanExecuteChangedForAttribute;", "public partial class Item : ViewModelBase { [ObservableProperty] [NCECF(\"MissingCommand\")] private int count; }", "AtcXamlToolkit0006")]
    [InlineData("global using CP = Atc.XamlToolkit.Mvvm.ComputedPropertyAttribute;", "public partial class Item : ViewModelBase { [CP] public int Answer => 42; }", "AtcXamlToolkit0007")]
    [InlineData("global using NDEI = Atc.XamlToolkit.Mvvm.NotifyDataErrorInfoAttribute;", "public partial class Item : ObservableObject { [ObservableProperty] [NDEI] private int count; }", "AtcXamlToolkit0009")]
    [InlineData("global using RC = Atc.XamlToolkit.Mvvm.RelayCommandAttribute;", "public partial class Item : ViewModelBase { [RC(SupportsCancellation = true)] private void Save() { } }", "AtcXamlToolkit0013")]
    [InlineData("global using Inpc = Atc.XamlToolkit.Mvvm.INotifyPropertyChangedAttribute;", "[Inpc] public static partial class Settings { }", "AtcXamlToolkit0017")]
    [InlineData("global using NOCC = Atc.XamlToolkit.Mvvm.NotifyOnCultureChangeAttribute;", "public partial class Item : ViewModelBase { [NOCC] public static string Title => \"x\"; }", "AtcXamlToolkit0022")]
    [InlineData("global using NOCC = Atc.XamlToolkit.Mvvm.NotifyOnCultureChangeAttribute;", "[NOCC] public partial class Item { }", "AtcXamlToolkit0023")]
    [InlineData("global using DTO = Atc.XamlToolkit.Mvvm.ObservableDtoViewModelAttribute;", "public class Person { public string Name { get; set; } = string.Empty; } [DTO(typeof(Person))] public partial class PersonViewModel { }", "AtcXamlToolkit0025")]
    [InlineData("global using PD = Atc.XamlToolkit.Metadata.PropertyDisplayAttribute;", "public class Settings { [PD] public int Volume; }", "AtcXamlToolkit0029")]
    [InlineData("global using SP = Atc.XamlToolkit.Controls.Attributes.StyledPropertyAttribute;", "public class MyControl : global::Avalonia.Controls.UserControl { [SP] private int count; }", "AtcXamlToolkit0002")]
    [InlineData("global using SP = Atc.XamlToolkit.Controls.Attributes.StyledPropertyAttribute;", "public partial class MyControl : global::Avalonia.Controls.UserControl { [SP] public int count; }", "AtcXamlToolkit0003")]
    [InlineData("global using SP = Atc.XamlToolkit.Controls.Attributes.StyledPropertyAttribute;", "public partial class MyControl : global::Avalonia.Controls.UserControl { [SP(DefaultValue = PropertyDefaultValueConstants.NaN)] private int? count; }", "AtcXamlToolkit0028")]
    [InlineData("global using SPU = Atc.XamlToolkit.Controls.Attributes.StyledPropertyAttribute<uint>;", "[SPU(\"Count\", DefaultValue = PropertyDefaultValueConstants.NaN)] public partial class MyControl : global::Avalonia.Controls.UserControl { }", "AtcXamlToolkit0028")]
    [InlineData("global using DPT = Atc.XamlToolkit.Controls.Attributes.DependencyPropertyTemplateAttribute;", "[DPT] [StyledProperty<int>(\"Value\")] internal abstract class Members { [StyledProperty] private int count; }", "AtcXamlToolkit0020")]
    [InlineData("global using SPI = Atc.XamlToolkit.Controls.Attributes.StyledPropertyAttribute<int>;", "[DependencyPropertyTemplate] [SPI(\"Value\")] internal abstract class Members { [StyledProperty] private int count; }", "AtcXamlToolkit0020")]
    public void DiagnosticOfAnAttributeThroughAGlobalAliasOfAnotherFile_IsReported(
        string globalUsing,
        string declarations,
        string expectedId)
    {
        var inputCode = "using Atc.XamlToolkit;\r\nusing Atc.XamlToolkit.Controls.Attributes;\r\n\r\nnamespace Contoso.App;\r\n\r\n" + declarations;

        var ids = GetGeneratorDiagnosticIdsForAvaloniaConsumer(globalUsing, inputCode);

        ids.Should().Contain(expectedId);
        ids.Should().NotContain("CS8785", "no generator may fail");
    }
}