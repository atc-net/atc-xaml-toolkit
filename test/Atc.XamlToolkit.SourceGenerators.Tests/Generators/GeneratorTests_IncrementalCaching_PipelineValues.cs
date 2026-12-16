namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// Pins that the values flowing through the generator pipelines are equatable,
/// so an unrelated edit does not re-run the outputs.
/// </summary>
public sealed class GeneratorTests_IncrementalCaching_PipelineValues : GeneratorTestBase
{
    private const string SourceWithDiagnostics =
        """
        namespace Test;

        public partial class MyViewModel : ObservableObject
        {
            [ObservableProperty]
            public string Title;

            [ObservableProperty]
            [NotifyPropertyChangedFor("Missing")]
            [NotifyCanExecuteChangedFor("MissingCommand")]
            [NotifyDataErrorInfo]
            private string firstName = string.Empty;

            [ObservableProperty]
            public string NotPartial { get; set; } = string.Empty;

            [ComputedProperty]
            public string Constant => "x";
        }

        public class NotPartialViewModel : ObservableObject
        {
            [ObservableProperty]
            private string name = string.Empty;
        }
        """;

    [Fact]
    public void INotifyPropertyChangedTarget_OnUnchangedInput_IsCached()
    {
        const string source =
            """
            namespace Test;

            [INotifyPropertyChanged]
            public partial class Item
            {
                [ObservableProperty]
                private int count;
            }
            """;

        var result = RunGeneratorIncremental<ViewModelGenerator>(source);

        AssertTrackedStepIsCached(result, "ViewModelGenerator.INotifyPropertyChangedTarget");
        AssertTrackedStepIsCached(result, "ViewModelGenerator.INotifyPropertyChangedDeduplicated");
    }

    [Theory]
    [InlineData("ViewModelGenerator.MissingPartialDiagnostic")]
    [InlineData("ViewModelGenerator.ObservablePropertyMemberDiagnostics")]
    [InlineData("ViewModelGenerator.NotifyPropertyChangedForDiagnostics")]
    [InlineData("ViewModelGenerator.NotifyCanExecuteChangedForDiagnostics")]
    [InlineData("ViewModelGenerator.ComputedPropertyDiagnostics")]
    [InlineData("ViewModelGenerator.NotifyDataErrorInfoDiagnostics")]
    public void ViewModelDiagnostics_AfterUnrelatedEdit_AreCached(
        string trackingName)
    {
        var result = RunGeneratorIncrementalAfterUnrelatedEdit<ViewModelGenerator>(SourceWithDiagnostics);

        AssertTrackedStepIsCached(result, trackingName);
    }

    [Theory]
    [InlineData("FrameworkElementGenerator.MemberProblems")]
    [InlineData("FrameworkElementGenerator.DefaultValueProblems")]
    [InlineData("FrameworkElementGenerator.PropertyTemplateProblems")]
    public void DirectPropertyProblems_AfterUnrelatedEdit_AreCached(
        string trackingName)
    {
        const string source =
            """
            namespace Avalonia
            {
                public class AvaloniaObject { }
            }

            namespace Test
            {
                using Atc.XamlToolkit;

                public partial class Settings
                {
                    [DirectProperty]
                    private int count;
                }

                public partial class MyControl : Avalonia.AvaloniaObject
                {
                    [DirectProperty]
                    private readonly int total;

                    [DirectProperty(UnsetValue = PropertyDefaultValueConstants.NaN)]
                    private int selectedIndex;

                    [DirectProperty]
                    public partial int Size { get; }
                }

                [DependencyPropertyTemplate]
                public sealed class Members
                {
                    [DirectProperty]
                    private int depth;
                }
            }
            """;

        var result = RunGeneratorIncrementalAfterUnrelatedEdit<FrameworkElementGenerator>(source);

        // Each pipeline has something to report, so its values are compared.
        result.Diagnostics.Select(x => x.Id).Should().Contain(
            ["AtcXamlToolkit0039", "AtcXamlToolkit0013", "AtcXamlToolkit0028", "AtcXamlToolkit0030", "AtcXamlToolkit0020"]);
        AssertTrackedStepIsCached(result, trackingName);
    }

    [Fact]
    public void DefaultValueOfAnotherType_AfterUnrelatedEdit_IsCached()
    {
        const string source =
            """
            namespace Test;

            public enum Shade
            {
                None,
                Dark,
            }

            public partial class MyControl
            {
                [DependencyProperty(DefaultValue = 1)]
                private Shade shade;

                [DependencyProperty(DefaultValueExpression = "5")]
                private double width;
            }
            """;

        var result = RunGeneratorIncrementalAfterUnrelatedEdit<FrameworkElementGenerator>(source);

        result.Diagnostics.Count(x => x.Id == "AtcXamlToolkit0040").Should().Be(2);
        AssertTrackedStepIsCached(result, "FrameworkElementGenerator.DefaultValueProblems");
    }

    [Fact]
    public void RoutedEventOnNonWpfDiagnostic_AfterUnrelatedEdit_IsCached()
    {
        // An Avalonia type in the compilation selects a platform without routed events.
        const string source =
            """
            namespace Avalonia
            {
                public class AvaloniaObject { }
            }

            namespace Test
            {
                public partial class MyControl
                {
                    [RoutedEvent]
                    private static readonly RoutedEvent tap;
                }
            }
            """;

        var result = RunGeneratorIncrementalAfterUnrelatedEdit<FrameworkElementGenerator>(source);

        AssertTrackedStepIsCached(result, "FrameworkElementGenerator.RoutedEventLocations");
    }
}