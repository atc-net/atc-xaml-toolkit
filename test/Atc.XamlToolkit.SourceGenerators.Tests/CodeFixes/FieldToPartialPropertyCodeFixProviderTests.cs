namespace Atc.XamlToolkit.SourceGenerators.Tests.CodeFixes;

/// <summary>
/// The fix of <c>AtcXamlToolkit0041</c> and <c>AtcXamlToolkit0042</c> converts the field as the refactoring does, and its
/// Fix All converts every field in the scope that it can, as <c>dotnet format</c> runs it: the fields it refuses stay,
/// and stay reported.
/// </summary>
public sealed class FieldToPartialPropertyCodeFixProviderTests : GeneratorTestBase
{
    private const string WpfTypes = Generators.FrameworkElementGeneratorTests_PartialProperty.WpfTypes;

    private static readonly Regex PartialPropertyDeclaration = new(@"\bpartial [\w.<>?\[\]]+ [A-Z]\w* \{", RegexOptions.None, TimeSpan.FromSeconds(1));

    [Fact]
    public async Task CodeFix_ConvertsTheField()
    {
        var fixedSources = await CodeActionTestRunner.ApplyCodeFixAsync<PartialPropertyCandidateAnalyzer, FieldToPartialPropertyCodeFixProvider>(
            "namespace TestNamespace;\n\npublic partial class GaugeControl : System.Windows.Controls.UserControl\n{\n    [DependencyProperty(DefaultValue = 1.0)]\n    private double value;\n}",
            WpfTypes);

        fixedSources[0].Should().Be(
            "namespace TestNamespace;\n\npublic partial class GaugeControl : System.Windows.Controls.UserControl\n{\n    [DependencyProperty(DefaultValue = 1.0)]\n    public partial double Value { get; set; }\n}");
    }

    [Fact]
    public async Task CodeFix_OfARefusedField_IsNotOffered()
    {
        var fixes = await CodeActionTestRunner.GetCodeFixesAsync<PartialPropertyCandidateAnalyzer, FieldToPartialPropertyCodeFixProvider>(
            "namespace TestNamespace;\n\npublic partial class ListControl : System.Windows.Controls.UserControl\n{\n    [DependencyProperty]\n    private System.Collections.ObjectModel.ObservableCollection<int> items = [];\n}",
            WpfTypes);

        var fix = fixes.Should().ContainSingle().Which;
        fix.Text.Should().Be("items");
        fix.Titles.Should().BeEmpty();
    }

    [Fact]
    public async Task FixAll_InSolution_ConvertsEveryFieldItCan()
    {
        const string viewModel =
            """
            namespace TestNamespace;

            public partial class OrderViewModel : ViewModelBase
            {
                [ObservableProperty]
                private int first;

                [ObservableProperty]
                private int second;

                [ObservableProperty]
                private int counter;

                public int Total => first + second;

                public void Bump() => System.Threading.Interlocked.Increment(ref counter);
            }
            """;

        const string control =
            """
            namespace TestNamespace;

            public partial class GaugeControl : System.Windows.Controls.UserControl
            {
                [DependencyProperty]
                private double value;

                [DependencyProperty]
                private double minimum;

                [DependencyProperty(DefaultValue = 100.0)]
                private double maximum;

                [DependencyProperty]
                private System.Collections.Generic.List<int> items = [];
            }
            """;

        const string secondControl =
            """
            namespace TestNamespace;

            public partial class LabelControl : System.Windows.Controls.UserControl
            {
                [DependencyProperty]
                private string? caption;

                [DependencyProperty]
                private bool isHighlighted;
            }
            """;

        var fixedSources = await CodeActionTestRunner.ApplyFixAllAsync<PartialPropertyCandidateAnalyzer, FieldToPartialPropertyCodeFixProvider>(
            FixAllScope.Solution,
            viewModel,
            control,
            secondControl,
            WpfTypes);

        fixedSources.Sum(x => PartialPropertyDeclaration.Matches(x).Count).Should().Be(7);
        fixedSources[0].Should().Contain("public int Total => First + Second;").And.Contain("private int counter;");
        fixedSources[1].Should().Contain("private System.Collections.Generic.List<int> items = [];");

        var (diagnostics, errors) = await RunRulesOffByDefaultAfterGeneratorsAsync<PartialPropertyCandidateAnalyzer>(fixedSources);
        errors.Should().BeEmpty();
        diagnostics
            .Select(x => x.GetMessage(System.Globalization.CultureInfo.InvariantCulture))
            .Should()
            .BeEquivalentTo("'counter' can be the partial property 'Counter'", "'items' can be the partial property 'Items'");
    }

    /// <summary>
    /// <c>dotnet format</c> takes the equivalence key from the fix of the first diagnostic of the solution, of any id,
    /// which a field the conversion refuses does not have; the Fix All still converts every field of the run's id.
    /// </summary>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Fact]
    public async Task FixAll_AsDotnetFormatRunsIt_WithARefusedFieldFirst_ConvertsTheOthers()
    {
        const string viewModel =
            """
            namespace TestNamespace;

            public partial class OrderViewModel : ViewModelBase
            {
                [ObservableProperty]
                private int counter;

                [ObservableProperty]
                private string title = string.Empty;

                [ObservableProperty]
                private int count;

                public void Bump() => System.Threading.Interlocked.Increment(ref counter);
            }
            """;

        const string control =
            """
            namespace TestNamespace;

            public partial class GaugeControl : System.Windows.Controls.UserControl
            {
                [DependencyProperty]
                private System.Collections.Generic.List<int> items = [];

                [DependencyProperty]
                private double value;

                [DependencyProperty]
                private string? caption;
            }
            """;

        // As `--diagnostics AtcXamlToolkit0041 AtcXamlToolkit0042` runs them: one pass per id, the first diagnostic being 'counter'.
        var afterDependencyProperties = await CodeActionTestRunner.ApplyFixAllAsDotnetFormatAsync<PartialPropertyCandidateAnalyzer, FieldToPartialPropertyCodeFixProvider>(
            "AtcXamlToolkit0042",
            viewModel,
            control,
            WpfTypes);
        var fixedSources = await CodeActionTestRunner.ApplyFixAllAsDotnetFormatAsync<PartialPropertyCandidateAnalyzer, FieldToPartialPropertyCodeFixProvider>(
            "AtcXamlToolkit0041",
            afterDependencyProperties);

        fixedSources[0].Should()
            .Contain("private int counter;")
            .And.Contain("public partial string Title { get; set; } = string.Empty;")
            .And.Contain("public partial int Count { get; set; }");
        fixedSources[1].Should()
            .Contain("private System.Collections.Generic.List<int> items = [];")
            .And.Contain("public partial double Value { get; set; }")
            .And.Contain("public partial string? Caption { get; set; }");
    }

    /// <summary>
    /// <c>dotnet format</c> runs the fix of each project that references the package, all with the diagnostics found
    /// before the first run. Here the first diagnostic is the <c>AtcXamlToolkit0041</c> of <c>name</c>, in a file the run of
    /// <c>AtcXamlToolkit0042</c> leaves as it was, so the second project's run asks for a Fix All too, and finds none of
    /// the diagnostics in the changed solution: it gets an action that changes nothing, not "Unable to fix".
    /// </summary>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Fact]
    public async Task FixAll_AsDotnetFormatRunsItForEachProject_GivesTheLaterRunsAnAction()
    {
        const string viewModel =
            """
            namespace TestNamespace;

            public partial class PersonViewModel : ViewModelBase
            {
                [ObservableProperty]
                private string name = string.Empty;
            }
            """;

        const string control =
            """
            namespace TestNamespace;

            public partial class GaugeControl : System.Windows.Controls.UserControl
            {
                [DependencyProperty]
                private double value;
            }
            """;

        var projects = await CodeActionTestRunner.ApplyFixAllAsDotnetFormatInTwoTargetsAsync<PartialPropertyCandidateAnalyzer, FieldToPartialPropertyCodeFixProvider>(
            "AtcXamlToolkit0042",
            viewModel,
            control,
            WpfTypes);

        projects[0][0].Should().Be(viewModel);
        projects[0][1].Should().Contain("public partial double Value { get; set; }");
        projects[1].Should().Equal(projects[0]);
    }

    /// <summary>
    /// A project with two target frameworks is two projects that share their files: a reference in the other's copy of a
    /// file is the same reference, and the field is converted in both copies alike.
    /// </summary>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Fact]
    public async Task FixAll_InAProjectWithTwoTargets_ConvertsAReferencedField()
    {
        const string viewModel =
            """
            namespace TestNamespace;

            public partial class PersonViewModel : ViewModelBase
            {
                [ObservableProperty]
                private string name = string.Empty;

                public string Upper => name.ToUpperInvariant();
            }
            """;

        var projects = await CodeActionTestRunner.ApplyFixAllAsDotnetFormatInTwoTargetsAsync<PartialPropertyCandidateAnalyzer, FieldToPartialPropertyCodeFixProvider>(
            "AtcXamlToolkit0041",
            viewModel);

        projects[0][0].Should()
            .Contain("public partial string Name { get; set; } = string.Empty;")
            .And.Contain("public string Upper => Name.ToUpperInvariant();");
        projects[1].Should().Equal(projects[0]);

        var (diagnostics, errors) = await RunRulesOffByDefaultAfterGeneratorsAsync<PartialPropertyCandidateAnalyzer>(projects[0]);
        errors.Should().BeEmpty();
        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task FixAll_InAProjectWithTwoTargets_RenamesACrefOfADependencyProperty()
    {
        const string control =
            """
            namespace TestNamespace;

            /// <summary>Shows <see cref="value"/>.</summary>
            public partial class GaugeControl : System.Windows.Controls.UserControl
            {
                [DependencyProperty]
                private double value;
            }
            """;

        var projects = await CodeActionTestRunner.ApplyFixAllAsDotnetFormatInTwoTargetsAsync<PartialPropertyCandidateAnalyzer, FieldToPartialPropertyCodeFixProvider>(
            "AtcXamlToolkit0042",
            control,
            WpfTypes);

        projects[0][0].Should()
            .Contain("/// <summary>Shows <see cref=\"Value\"/>.</summary>")
            .And.Contain("public partial double Value { get; set; }");
        projects[1].Should().Equal(projects[0]);
    }

    [Fact]
    public async Task FixAll_WithReferencesThatContainEachOther_ConvertsBoth()
    {
        const string viewModel =
            """
            namespace TestNamespace;

            public partial class NodeViewModel : ViewModelBase
            {
                [ObservableProperty]
                private NodeViewModel next = null!;

                [ObservableProperty]
                private int count;

                public int NextCount() => this.next.count;
            }
            """;

        var fixedSources = await CodeActionTestRunner.ApplyFixAllAsync<PartialPropertyCandidateAnalyzer, FieldToPartialPropertyCodeFixProvider>(
            FixAllScope.Document,
            viewModel);

        fixedSources[0].Should()
            .Contain("public partial NodeViewModel Next { get; set; } = null!;")
            .And.Contain("public partial int Count { get; set; }")
            .And.Contain("public int NextCount() => this.Next.Count;");

        var (diagnostics, errors) = await RunRulesOffByDefaultAfterGeneratorsAsync<PartialPropertyCandidateAnalyzer>(fixedSources);
        errors.Should().BeEmpty();
        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task FixAll_OfBothRules_InOneDocument()
    {
        const string control =
            """
            namespace TestNamespace;

            [INotifyPropertyChanged]
            public partial class StatusControl : System.Windows.Controls.UserControl
            {
                [ObservableProperty]
                private string? status;

                [DependencyProperty]
                private double value;
            }
            """;

        var fixedSources = await CodeActionTestRunner.ApplyFixAllAsync<PartialPropertyCandidateAnalyzer, FieldToPartialPropertyCodeFixProvider>(
            FixAllScope.Document,
            control,
            WpfTypes);

        fixedSources[0].Should()
            .Contain("public partial string? Status { get; set; }")
            .And.Contain("public partial double Value { get; set; }");

        var (diagnostics, errors) = await RunRulesOffByDefaultAfterGeneratorsAsync<PartialPropertyCandidateAnalyzer>(fixedSources);
        errors.Should().BeEmpty();
        diagnostics.Should().BeEmpty();
    }
}