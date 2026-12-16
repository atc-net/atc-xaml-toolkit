namespace Atc.XamlToolkit.SourceGenerators.Tests.Analyzers;

/// <summary>
/// <c>AtcXamlToolkit0033</c>: a write to the field of an <c>[ObservableProperty]</c> skips the generated setter. The
/// analyzer runs after the generators, as in a build, so the generated setter, which writes the field, is part of what
/// it sees.
/// </summary>
public sealed class ObservablePropertyFieldWriteAnalyzerTests : GeneratorTestBase
{
    [Theory]
    [InlineData("public void Rename(string value) => name = value;", "name")]
    [InlineData("public void Rename(string value) => this.name = value;", "this.name")]
    [InlineData("public void Add() => count += 2;", "count")]
    [InlineData("public void Add() => count++;", "count")]
    [InlineData("public void Remove() => --count;", "count")]
    [InlineData("public void Fill() => name ??= \"x\";", "name")]
    [InlineData("public void Set() => (name, count) = (\"x\", 1);", "name", "count")]
    [InlineData("public void Set() => ((name, _), count) = ((\"x\", 2), 1);", "name", "count")]
    [InlineData("public void Add() => global::System.Threading.Interlocked.Increment(ref count);", "count")]
    [InlineData("public void Parse(string text) => int.TryParse(text, out count);", "count")]
    [InlineData("public static void Reset(TestViewModel other) => other.name = string.Empty;", "other.name")]
    [InlineData("public TestViewModel(TestViewModel other) => other.count = 1;", "other.count")]
    [InlineData("public TestViewModel() { System.Action reset = () => name = string.Empty; reset(); }", "name")]
    [InlineData("public TestViewModel() { Reset(); void Reset() => count = 0; }", "count")]
    public async Task Write_OutsideAConstructor_IsReported(
        string members,
        params string[] expectedTexts)
    {
        var (diagnostics, errors) = await RunAnalyzerAfterGeneratorsAsync<ObservablePropertyFieldWriteAnalyzer>(ViewModel(members));

        errors.Should().BeEmpty();
        diagnostics.Should().AllSatisfy(x => x.Id.Should().Be("AtcXamlToolkit0033"));
        diagnostics.Select(GetText).Should().Equal(expectedTexts);
    }

    /// <summary>
    /// A field or property of a struct field is part of the field: setting it changes the field in place.
    /// </summary>
    /// <param name="members">The members added to the view model, which write a member of the struct field.</param>
    /// <param name="expectedTexts">The text at the location of each reported write, in order.</param>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Theory]
    [InlineData("public void Move() => spot.X = 1;", "spot")]
    [InlineData("public void Move() => spot.Y = 2;", "spot")]
    [InlineData("public void Move() => spot.X++;", "spot")]
    [InlineData("public void Move() => spot.Y += 1;", "spot")]
    [InlineData("public void Move() => spot.Inner.Z = 3;", "spot")]
    [InlineData("public void Move() => global::System.Threading.Interlocked.Increment(ref spot.X);", "spot")]
    [InlineData("public void Move() => (spot.X, spot.Y) = (1, 2);", "spot", "spot")]
    public async Task Write_OfAMemberOfAStructField_IsReported(
        string members,
        params string[] expectedTexts)
    {
        var (diagnostics, errors) = await RunAnalyzerAfterGeneratorsAsync<ObservablePropertyFieldWriteAnalyzer>(ViewModelWithStructField(members));

        errors.Should().BeEmpty();
        diagnostics.Select(GetText).Should().Equal(expectedTexts);
        diagnostics.Should().AllSatisfy(x => x.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Contain("'Spot'"));
    }

    /// <summary>
    /// A member of a class field is another object; a method called on a struct field is not looked at.
    /// </summary>
    /// <param name="members">The members added to the view model: a read, writes in a constructor, writes to a member of the class field, a call of a method on the struct field, or a set of the property.</param>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Theory]
    [InlineData("public int Read() => spot.X + spot.Y + spot.Inner.Z;")]
    [InlineData("public TestViewModel() { spot.X = 1; spot.Y++; spot.Inner.Z = 3; }")]
    [InlineData("public void Set() => holder.Value = 1;")]
    [InlineData("public void Set() => holder.Value++;")]
    [InlineData("public void Reset() => spot.Reset();")]
    [InlineData("public void Set() => Spot = new Spot { X = 1 };")]
    public async Task Write_OfAClassFieldMemberOrAStructMethod_IsNotReported(
        string members)
    {
        var (diagnostics, errors) = await RunAnalyzerAfterGeneratorsAsync<ObservablePropertyFieldWriteAnalyzer>(ViewModelWithStructField(members));

        errors.Should().BeEmpty();
        diagnostics.Should().BeEmpty();
    }

    /// <summary>
    /// The diagnostic names the property to set, for the code fix, only where the property can take the write: a
    /// property gives a copy of its value, so it cannot be passed by ref or out, nor have a member of a struct set.
    /// </summary>
    /// <param name="members">The members added to the view model, with one write of a field.</param>
    /// <param name="expectedPropertyToSet">The property the diagnostic names to set; <c>null</c> for none.</param>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Theory]
    [InlineData("public void Rename(string value) => name = value;", "Name")]
    [InlineData("public void Add() => count++;", "Count")]
    [InlineData("public void Set() => (name, _) = (\"x\", 1);", "Name")]
    [InlineData("public void Add() => global::System.Threading.Interlocked.Increment(ref count);", null)]
    [InlineData("public void Parse(string text) => int.TryParse(text, out count);", null)]
    public async Task Write_NamesThePropertyToSet_WhereThePropertyCanTakeTheWrite(
        string members,
        string? expectedPropertyToSet)
    {
        var (diagnostics, errors) = await RunAnalyzerAfterGeneratorsAsync<ObservablePropertyFieldWriteAnalyzer>(ViewModel(members));

        errors.Should().BeEmpty();
        diagnostics.Should().ContainSingle().Which.Properties
            .GetValueOrDefault(ObservablePropertyFieldWriteAnalyzer.PropertyToSetKey)
            .Should().Be(expectedPropertyToSet);
    }

    [Fact]
    public async Task Write_HasAMessageThatNamesTheProperty()
    {
        var (diagnostics, _) = await RunAnalyzerAfterGeneratorsAsync<ObservablePropertyFieldWriteAnalyzer>(
            ViewModel("public void Clear() => name = string.Empty;"));

        var diagnostic = diagnostics.Should().ContainSingle().Which;
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Warning);
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture)
            .Should().Be("Writing the field 'name' skips the setter of the [ObservableProperty] 'Name': PropertyChanged is not raised, and no change callback, IsDirty, broadcast or validation runs. Set 'Name' instead.");
    }

    [Theory]
    [InlineData("public TestViewModel() { name = \"x\"; this.count = 1; count++; (name, count) = (\"y\", 2); int.TryParse(\"3\", out count); }")]
    [InlineData("public static TestViewModel Create() => new TestViewModel { name = \"x\", count = 1 };")]
    [InlineData("public int Twice() => count * 2;")]
    [InlineData("public bool IsEmpty() => string.IsNullOrEmpty(name);")]
    [InlineData("public int Twice() => Double(in count); private static int Double(in int value) => value * 2;")]
    [InlineData("public void Rename(string value) => Name = value;")]
    [InlineData("public void Add() => Count++;")]
    [InlineData("private int other; public void Set() => other = 1;")]
    public async Task ConstructorInitializerReadOrProperty_IsNotReported(
        string members)
    {
        var (diagnostics, errors) = await RunAnalyzerAfterGeneratorsAsync<ObservablePropertyFieldWriteAnalyzer>(ViewModel(members));

        errors.Should().BeEmpty();
        diagnostics.Should().BeEmpty();
    }

    /// <summary>
    /// The generated setter writes the field, and so does the callback text the generator copies into it.
    /// </summary>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Fact]
    public async Task GeneratedCode_IsNotReported()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty(
                    AfterChangedCallback = "title = title.Trim();",
                    BroadcastOnChange = true,
                    UseIsDirty = true,
                    GeneratePartialHooks = true)]
                [NotifyPropertyChangedFor(nameof(Greeting))]
                private string title = string.Empty;

                [ObservableProperty]
                private int value;

                public string Greeting => "Hello " + title;
            }
            """;

        var (diagnostics, errors) = await RunAnalyzerAfterGeneratorsAsync<ObservablePropertyFieldWriteAnalyzer>(inputCode);

        errors.Should().BeEmpty();
        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public async Task Write_InAGenericClass_IsReported()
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

        var (diagnostics, errors) = await RunAnalyzerAfterGeneratorsAsync<ObservablePropertyFieldWriteAnalyzer>(inputCode);

        errors.Should().BeEmpty();
        var diagnostic = diagnostics.Should().ContainSingle().Which;
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Contain("the [ObservableProperty] 'Value'");
    }

    /// <summary>
    /// With no generated property, the field is all there is: the class is not partial, so the generator reports it
    /// (AtcXamlToolkit0002) and generates nothing.
    /// </summary>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Fact]
    public async Task Write_WithoutAGeneratedProperty_IsNotReported()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                private int count;

                public void Add() => count++;
            }
            """;

        var (diagnostics, _) = await RunAnalyzerAfterGeneratorsAsync<ObservablePropertyFieldWriteAnalyzer>(inputCode);

        diagnostics.Should().BeEmpty();
    }

    /// <summary>
    /// [DependencyProperty] makes the property; the generator leaves [ObservableProperty] out and reports it as
    /// AtcXamlToolkit0013.
    /// </summary>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Fact]
    public async Task Write_OfAFieldWithAFrameworkElementAttribute_IsNotReported()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestControl
            {
                [ObservableProperty]
                [DependencyProperty]
                private int count;

                public void Add() => count++;
            }
            """;

        var (diagnostics, _) = await RunAnalyzerAfterGeneratorsAsync<ObservablePropertyFieldWriteAnalyzer>(inputCode);

        diagnostics.Should().BeEmpty();
    }

    /// <summary>
    /// Another library's [ObservableProperty] is not the toolkit's, even beside a property of the field's name.
    /// </summary>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Fact]
    public async Task Write_OfAFieldWithAnotherObservablePropertyAttribute_IsNotReported()
    {
        const string inputCode =
            """
            namespace Other
            {
                [System.AttributeUsage(System.AttributeTargets.Field)]
                public sealed class ObservablePropertyAttribute : System.Attribute;
            }

            namespace TestNamespace
            {
                public partial class TestViewModel : ViewModelBase
                {
                    [Other.ObservableProperty]
                    private int count;

                    public int Count => count;

                    public void Add() => count++;
                }
            }
            """;

        var (diagnostics, errors) = await RunAnalyzerAfterGeneratorsAsync<ObservablePropertyFieldWriteAnalyzer>(inputCode);

        errors.Should().BeEmpty();
        diagnostics.Should().BeEmpty();
    }

    private static string ViewModel(string members)
        => $$"""
             namespace TestNamespace;

             public partial class TestViewModel : ViewModelBase
             {
                 [ObservableProperty]
                 private string name = string.Empty;

                 [ObservableProperty]
                 private int count;

                 {{members}}
             }
             """;

    private static string ViewModelWithStructField(string members)
        => $$"""
             namespace TestNamespace;

             public struct Inner
             {
                 public int Z;
             }

             public struct Spot
             {
                 public int X;

                 public int Y { get; set; }

                 public Inner Inner;

                 public void Reset() => X = 0;
             }

             public sealed class Holder
             {
                 public int Value { get; set; }
             }

             public partial class TestViewModel : ViewModelBase
             {
                 [ObservableProperty]
                 private Spot spot;

                 [ObservableProperty]
                 private Holder holder = new();

                 {{members}}
             }
             """;

    private static string GetText(Diagnostic diagnostic)
        => diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken).ToString(diagnostic.Location.SourceSpan);
}