namespace Atc.XamlToolkit.SourceGenerators.Tests.CodeFixes;

/// <summary>
/// The code fix of <c>AtcXamlToolkit0033</c> sets the property where the field is written, so the generated setter runs.
/// </summary>
public sealed class ObservablePropertyFieldWriteCodeFixProviderTests : GeneratorTestBase
{
    /// <summary>
    /// The field's name becomes the property's, with the receiver and the trivia kept; where a local or parameter has
    /// the property's name, the property is set as <c>this.Name</c>.
    /// </summary>
    /// <param name="members">The members added to the view model, with one write of a field.</param>
    /// <param name="expectedMembers">The members after the fix.</param>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Theory]
    [InlineData("public void Rename(string value) => name = value;", "public void Rename(string value) => Name = value;")]
    [InlineData("public void Rename(string value) => this.name = value;", "public void Rename(string value) => this.Name = value;")]
    [InlineData("public void Rename(string value) => name /* old */ = value;", "public void Rename(string value) => Name /* old */ = value;")]
    [InlineData("public void Add() => count += 2;", "public void Add() => Count += 2;")]
    [InlineData("public void Add() => count++;", "public void Add() => Count++;")]
    [InlineData("public void Remove() => --count;", "public void Remove() => --Count;")]
    [InlineData("public void Fill() => name ??= \"x\";", "public void Fill() => Name ??= \"x\";")]
    [InlineData("public static void Reset(TestViewModel other) => other.name = string.Empty;", "public static void Reset(TestViewModel other) => other.Name = string.Empty;")]
    [InlineData("public static void Reset(TestViewModel? other) => other?.name = string.Empty;", "public static void Reset(TestViewModel? other) => other?.Name = string.Empty;")]
    [InlineData("public void Rename(string Name) => name = Name;", "public void Rename(string Name) => this.Name = Name;")]
    [InlineData("public void Rename() { var Name = \"x\"; name = Name; }", "public void Rename() { var Name = \"x\"; this.Name = Name; }")]
    [InlineData("public TestViewModel() { System.Action reset = () => name = string.Empty; reset(); }", "public TestViewModel() { System.Action reset = () => Name = string.Empty; reset(); }")]
    public async Task Fix_SetsTheProperty(
        string members,
        string expectedMembers)
    {
        var fixedSources = await CodeActionTestRunner.ApplyCodeFixAsync<ObservablePropertyFieldWriteAnalyzer, ObservablePropertyFieldWriteCodeFixProvider>(
            ViewModel(members));

        fixedSources.Should().Equal(ViewModel(expectedMembers));
        await AssertNothingReportedAsync(fixedSources);
    }

    [Theory]
    [InlineData("public void Select(int index) => selectedIndex = index;", "public void Select(int index) => SelectedIndex = index;")]
    [InlineData("public void Next() => this.selectedIndex++;", "public void Next() => this.SelectedIndex++;")]
    public async Task Fix_OfADirectPropertyField_SetsTheProperty(
        string members,
        string expectedMembers)
    {
        var fixedSources = await CodeActionTestRunner.ApplyCodeFixForAvaloniaConsumerAsync<ObservablePropertyFieldWriteAnalyzer, ObservablePropertyFieldWriteCodeFixProvider>(
            Picker(members));

        fixedSources.Should().Equal(Picker(expectedMembers));
        var (diagnostics, errors) = await RunAnalyzerAfterGeneratorsForAvaloniaConsumerAsync<ObservablePropertyFieldWriteAnalyzer>(fixedSources);
        errors.Should().BeEmpty();
        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Fix_HasATitleThatNamesTheProperty()
    {
        var fixes = await CodeActionTestRunner.GetCodeFixesAsync<ObservablePropertyFieldWriteAnalyzer, ObservablePropertyFieldWriteCodeFixProvider>(
            ViewModel("public void Clear() => name = string.Empty;"));

        fixes.Should().ContainSingle().Which.Titles.Should().Equal("Set the property 'Name'");
    }

    [Fact]
    public async Task Fix_InAGenericClass_SetsTheProperty()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel<T> : ViewModelBase
            {
                [ObservableProperty]
                private T? value;

                public void Clear() => value = default;
            }
            """;

        var fixedSources = await CodeActionTestRunner.ApplyCodeFixAsync<ObservablePropertyFieldWriteAnalyzer, ObservablePropertyFieldWriteCodeFixProvider>(inputCode);

        fixedSources.Should().Equal(inputCode.Replace("=> value = default", "=> Value = default", StringComparison.Ordinal));
        await AssertNothingReportedAsync(fixedSources);
    }

    /// <summary>
    /// The field is private (the generator takes no other), so the write is in the class or a class nested in it,
    /// where a private setter is accessible.
    /// </summary>
    /// <param name="members">The members added to the view model, with one write of the field.</param>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Theory]
    [InlineData("public void Add() => count++;")]
    [InlineData("private static class Counter { public static void Add(TestViewModel viewModel) => viewModel.count++; }")]
    public async Task Fix_OfAPropertyWithAPrivateSetter_SetsTheProperty(
        string members)
    {
        var inputCode =
            $$"""
              namespace TestNamespace;

              public partial class TestViewModel : ViewModelBase
              {
                  [ObservableProperty(SetterAccessModifier = PropertyAccessModifier.Private)]
                  private int count;

                  {{members}}
              }
              """;

        var fixedSources = await CodeActionTestRunner.ApplyCodeFixAsync<ObservablePropertyFieldWriteAnalyzer, ObservablePropertyFieldWriteCodeFixProvider>(inputCode);

        fixedSources.Should().Equal(inputCode.Replace("count++", "Count++", StringComparison.Ordinal));
        await AssertNothingReportedAsync(fixedSources);
    }

    /// <summary>
    /// A property gives a copy of its value, so it cannot be passed by ref or out, nor have a member of its struct
    /// value set (CS0206, CS1612): the write is reported, and no fix is offered.
    /// </summary>
    /// <param name="members">The members added to the view model, with a write the property cannot take.</param>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Theory]
    [InlineData("public void Add() => global::System.Threading.Interlocked.Increment(ref count);")]
    [InlineData("public void Parse(string text) => int.TryParse(text, out count);")]
    [InlineData("public void Move() => spot.X = 1;")]
    [InlineData("public void Move() => spot.X++;")]
    [InlineData("public void Move() => (spot.X, spot.Y) = (1, 2);")]
    public async Task Write_ThatThePropertyCannotTake_HasNoFix(string members)
    {
        var fixes = await CodeActionTestRunner.GetCodeFixesAsync<ObservablePropertyFieldWriteAnalyzer, ObservablePropertyFieldWriteCodeFixProvider>(
            ViewModel(members));

        fixes.Should().NotBeEmpty();
        fixes.Should().AllSatisfy(x => x.Titles.Should().BeEmpty());
    }

    /// <summary>
    /// The partial hooks and the methods the callbacks name run in the setter: setting the property there would run
    /// the setter again, and without end for a value that changes each time (<c>count = count + 1</c>).
    /// </summary>
    /// <param name="attribute">The <c>[ObservableProperty]</c> of the field, with hooks or callbacks.</param>
    /// <param name="method">A method that the setter runs and that writes the field.</param>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Theory]
    [InlineData("[ObservableProperty(GeneratePartialHooks = true)]", "partial void OnCountChanged(int value) => count = count + 1;")]
    [InlineData("[ObservableProperty(GeneratePartialHooks = true)]", "partial void OnCountChanging(int value) => count = 0;")]
    [InlineData("[ObservableProperty(GeneratePartialHooks = true)]", "partial void OnCountChanged(int oldValue, int newValue) => count = oldValue + 1;")]
    [InlineData("[ObservableProperty(GeneratePartialHooks = true)]", "partial void OnCountChanging(int oldValue, int newValue) => count = 0;")]
    [InlineData("[ObservableProperty(AfterChangedCallback = nameof(Bump))]", "private void Bump() => count = count + 1;")]
    [InlineData("[ObservableProperty(BeforeChangedCallback = \"Bump\")]", "private void Bump() => count++;")]
    [InlineData("[ObservableProperty(AfterChangedCallback = \"Log(); Bump();\")]", "private void Log() { } private void Bump() => count++;")]
    public async Task Write_InAMethodTheSetterRuns_HasNoFix(
        string attribute,
        string method)
    {
        var inputCode =
            $$"""
              namespace TestNamespace;

              public partial class TestViewModel : ViewModelBase
              {
                  {{attribute}}
                  private int count;

                  {{method}}
              }
              """;

        var fixes = await CodeActionTestRunner.GetCodeFixesAsync<ObservablePropertyFieldWriteAnalyzer, ObservablePropertyFieldWriteCodeFixProvider>(inputCode);

        fixes.Should().ContainSingle().Which.Titles.Should().BeEmpty();
    }

    /// <summary>
    /// Fix All in a document sets the property at every write it can take, deconstruction elements included, and
    /// leaves the others reported.
    /// </summary>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Fact]
    public async Task FixAll_SetsThePropertyAtEveryWriteItCanTake()
    {
        var fixedSources = await CodeActionTestRunner.ApplyFixAllInDocumentAsync<ObservablePropertyFieldWriteAnalyzer, ObservablePropertyFieldWriteCodeFixProvider>(
            ViewModel("public void Reset() { name = string.Empty; count = 0; (name, count) = (\"x\", 1); this.count++; int.TryParse(\"1\", out count); spot.X = 1; }"));

        fixedSources.Should().Equal(
            ViewModel("public void Reset() { Name = string.Empty; Count = 0; (Name, Count) = (\"x\", 1); this.Count++; int.TryParse(\"1\", out count); spot.X = 1; }"));

        var (diagnostics, errors) = await RunAnalyzerAfterGeneratorsAsync<ObservablePropertyFieldWriteAnalyzer>(fixedSources);
        errors.Should().BeEmpty();
        diagnostics.Should().HaveCount(2);
    }

    private static async Task AssertNothingReportedAsync(string[] sources)
    {
        var (diagnostics, errors) = await RunAnalyzerAfterGeneratorsAsync<ObservablePropertyFieldWriteAnalyzer>(sources);

        errors.Should().BeEmpty();
        diagnostics.Should().BeEmpty();
    }

    private static string ViewModel(string members)
        => $$"""
             namespace TestNamespace;

             public struct Spot
             {
                 public int X;

                 public int Y { get; set; }
             }

             public partial class TestViewModel : ViewModelBase
             {
                 [ObservableProperty]
                 private string name = string.Empty;

                 [ObservableProperty]
                 private int count;

                 [ObservableProperty]
                 private Spot spot;

                 {{members}}
             }
             """;

    private static string Picker(string members)
        => $$"""
             using Atc.XamlToolkit.Controls.Attributes;
             using Avalonia.Controls;

             namespace TestNamespace;

             public partial class Picker : Control
             {
                 [DirectProperty]
                 private int selectedIndex = -1;

                 {{members}}
             }
             """;
}