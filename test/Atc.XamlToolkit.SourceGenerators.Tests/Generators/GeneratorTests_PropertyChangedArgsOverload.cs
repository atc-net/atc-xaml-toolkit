namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// The scaffolding of <c>[INotifyPropertyChanged]</c> has <c>OnPropertyChanged(PropertyChangedEventArgs)</c>, which
/// generated setters call with cached event args.
/// </summary>
public sealed class GeneratorTests_PropertyChangedArgsOverload : GeneratorTestBase
{
    [Fact]
    public void Scaffolding_HasTheOverloadThatTakesEventArgs()
    {
        var source = GetScaffolding(
            """
            namespace Contoso.App;

            [INotifyPropertyChanged]
            public partial class Item
            {
            }
            """);

        source.Should().Contain(
            "protected void OnPropertyChanged(global::System.ComponentModel.PropertyChangedEventArgs e)" + Environment.NewLine +
            "        => PropertyChanged?.Invoke(this, e);");
    }

    [Fact]
    public void Scaffolding_OfAClassThatFollowsTheCulture_RaisesTheCoreEvent()
    {
        var source = GetScaffolding(
            """
            namespace Contoso.App;

            [INotifyPropertyChanged]
            public partial class Item
            {
                [NotifyOnCultureChange]
                public string Text => "x";
            }
            """);

        source.Should().Contain("=> PropertyChangedCore?.Invoke(this, e);");
    }

    [Fact]
    public void Scaffolding_OfAClassThatDeclaresTheOverloadItself_DoesNotAddASecondOne()
    {
        const string inputCode =
            """
            namespace Contoso.App;

            [INotifyPropertyChanged]
            public partial class Item
            {
                protected void OnPropertyChanged(System.ComponentModel.PropertyChangedEventArgs e)
                    => RaisePropertyChanged(e.PropertyName);
            }
            """;

        GetScaffolding(inputCode)
            .Should()
            .NotContain("PropertyChangedEventArgs e)");

        AssertCompilesWithAllGenerators(inputCode);
    }

    [Fact]
    public void Scaffolding_OfAClassWhoseHandWrittenBaseHasTheOverload_DeclaresItWithNew()
    {
        const string inputCode =
            """
            namespace Contoso.App;

            public class Base : System.ComponentModel.INotifyPropertyChanged
            {
                public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

                protected void OnPropertyChanged(System.ComponentModel.PropertyChangedEventArgs e)
                    => PropertyChanged?.Invoke(this, e);
            }

            [INotifyPropertyChanged]
            public partial class Item : Base
            {
            }
            """;

        GetScaffolding(inputCode)
            .Should()
            .Contain("protected new void OnPropertyChanged(global::System.ComponentModel.PropertyChangedEventArgs e)");

        AssertCompilesWithAllGenerators(inputCode);
    }

    private static string GetScaffolding(string inputCode)
        => RunGenerator<ViewModelGenerator>(inputCode)
            .GeneratorResult
            .GeneratedSources
            .Single(x => x.HintName.Contains("INotifyPropertyChanged", StringComparison.Ordinal))
            .SourceText
            .ToString();
}