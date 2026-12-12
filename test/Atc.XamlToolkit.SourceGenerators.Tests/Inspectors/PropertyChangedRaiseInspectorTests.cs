namespace Atc.XamlToolkit.SourceGenerators.Tests.Inspectors;

public sealed class PropertyChangedRaiseInspectorTests : GeneratorTestBase
{
    [Theory]
    [InlineData("public class Item : ObservableObject { }", true)]
    [InlineData("public class Item : ViewModelBase { }", true)]
    [InlineData("[INotifyPropertyChanged] public partial class Item { }", true)]
    [InlineData("[INotifyPropertyChanged] public partial class Base { } public class Item : Base { }", true)]
    [InlineData("public class Item { }", false)]
    [InlineData("public class Item : ObservableObject { private void RaisePropertyChanged(string name) { } }", false)]
    [InlineData("public class Item : ObservableObject { protected void OnPropertyChanged(string name) { } }", false)]
    [InlineData("public class Base : ObservableObject { protected void RaisePropertyChanged(string name) { } } public class Item : Base { }", false)]
    [InlineData("public class Item : MissingBase { }", false)]
    public void UsesCachedArgs(
        string declarations,
        bool expected)
    {
        var compilation = CreateCompilation($"namespace Contoso.App; {declarations}");

        var actual = PropertyChangedRaiseInspector.UsesCachedArgs(compilation.GetTypeByMetadataName("Contoso.App.Item")!);

        actual.Should().Be(expected);
    }

    [Fact]
    public void UsesCachedArgs_ForAnInpcClassWhoseBaseInAnotherAssemblyHasTheGeneratedRaise_IsFalse()
    {
        var reference = CreateGeneratedAssemblyReference<ViewModelGenerator>(
            "namespace Contoso.Lib; [Atc.XamlToolkit.Mvvm.INotifyPropertyChanged] public partial class Base { }");

        var compilation = CreateCompilation("namespace Contoso.App; public class Item : Contoso.Lib.Base { }")
            .AddReferences(reference);

        PropertyChangedRaiseInspector.UsesCachedArgs(compilation.GetTypeByMetadataName("Contoso.App.Item")!)
            .Should()
            .BeFalse();
    }
}