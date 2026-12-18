namespace Atc.XamlToolkit.SourceGenerators.Tests.Refactorings;

/// <summary>
/// The refactoring turns an <c>[ObservableProperty]</c> field into a partial property and every reference to the field
/// into the property, where that compiles and does what the code did.
/// </summary>
public sealed partial class FieldToPartialPropertyRefactoringProviderTests : GeneratorTestBase
{
    /// <summary>
    /// A file that makes the test project an Avalonia one, whose package has the commands a <c>[RelayCommand]</c>
    /// creates; the WPF and WinUI command types need Windows.
    /// </summary>
    private const string AvaloniaProject = "namespace Avalonia;";

    /// <summary>
    /// The options only a field may have become the property's name, the modifier of its setter and
    /// <c>required</c>, and leave the attribute; the other options stay.
    /// </summary>
    public static TheoryData<string, string> OptionsOnlyAFieldMayHave
        => new()
        {
            { "[ObservableProperty(\"FullName\")]\n    private string $$name = string.Empty;", "[ObservableProperty]\n    public partial string FullName { get; set; } = string.Empty;" },
            { "[ObservableProperty(SetterAccessModifier = PropertyAccessModifier.Private)]\n    private int $$count;", "[ObservableProperty]\n    public partial int Count { get; private set; }" },
            { "[ObservableProperty(SetterAccessModifier = PropertyAccessModifier.Protected)]\n    private int $$count;", "[ObservableProperty]\n    public partial int Count { get; protected set; }" },
            { "[ObservableProperty(IsRequired = true)]\n    private string $$name;", "[ObservableProperty]\n    public required partial string Name { get; set; }" },
            { "[ObservableProperty(AfterChangedCallback = nameof(Log), IsRequired = false)]\n    private int $$count;", "[ObservableProperty(AfterChangedCallback = nameof(Log))]\n    public partial int Count { get; set; }" },
            { "[ObservableProperty(\n        \"Total\",\n        AfterChangedCallback = nameof(Log))]\n    private int $$count;", "[ObservableProperty(\n        AfterChangedCallback = nameof(Log))]\n    public partial int Total { get; set; }" },
            { "[ObservableProperty, NotifyPropertyChangedFor(nameof(Greeting))]\n    private string? $$name;", "[ObservableProperty, NotifyPropertyChangedFor(nameof(Greeting))]\n    public partial string? Name { get; set; }" },
            { "[ObservableProperty(UseIsDirty = true)]\n    private int $$count;", "[ObservableProperty(UseIsDirty = true)]\n    public partial int Count { get; set; }" },
        };

    /// <summary>
    /// An attribute not valid on a property stays on the backing field.
    /// </summary>
    public static TheoryData<string, string> AttributesNotValidOnAProperty
        => new()
        {
            { "[ObservableProperty]\n    [NonSerialized]\n    private int $$count;", "[ObservableProperty]\n    [field: NonSerialized]\n    public partial int Count { get; set; }" },
            { "[ObservableProperty, NonSerialized]\n    private int $$count;", "[ObservableProperty]\n    [field: NonSerialized]\n    public partial int Count { get; set; }" },
            { "[ObservableProperty]\n    [field: NonSerialized]\n    private int $$count;", "[ObservableProperty]\n    [field: NonSerialized]\n    public partial int Count { get; set; }" },
        };

    /// <summary>
    /// A property gives a copy of its value: it cannot be passed by reference, and setting a member of it or calling a
    /// method that is not readonly on it changes the copy.
    /// </summary>
    public static TheoryData<string, string> UsesThePropertyCannotTake
        => new()
        {
            { "[ObservableProperty]\n    private int $$count;", "public void Add() => global::System.Threading.Interlocked.Increment(ref count);" },
            { "[ObservableProperty]\n    private int $$count;", "public void Parse() => int.TryParse(\"1\", out count);" },
            { "[ObservableProperty]\n    private int $$count;", "public int Twice() => Double(in count); private static int Double(in int value) => value * 2;" },
            { "[ObservableProperty]\n    private int $$count;", "public ref int Count2() => ref count;" },
            { "[ObservableProperty]\n    private Spot $$spot;", "public void Move() => spot.X = 1;" },
            { "[ObservableProperty]\n    private Spot $$spot;", "public void Reset() => spot.Reset();" },
        };

    /// <summary>
    /// The setter would run where the field was written without it: again from its own hooks or callbacks, or on an
    /// object under construction when it does more than notify.
    /// </summary>
    public static TheoryData<string, string> UsesWhereTheSetterWouldRunWhereItDidNot
        => new()
        {
            { "[ObservableProperty(GeneratePartialHooks = true)]\n    private int $$count;", "partial void OnCountChanged(int value) => count = 0;" },
            { "[ObservableProperty(AfterChangedCallback = nameof(Bump))]\n    private int $$count;", "private void Bump() => count++;" },
            { "[ObservableProperty(UseIsDirty = true)]\n    private int $$count;", "public TestViewModel(int count) => this.count = count;" },
            { "[ObservableProperty(BroadcastOnChange = true)]\n    private int $$count;", "public TestViewModel() => count = 1;" },
            { "[ObservableProperty]\n    [NotifyDataErrorInfo]\n    private int $$count;", "public static TestViewModel Create() => new() { count = 1 };" },
        };

    [Fact]
    public async Task Convert_KeepsTheDocumentationAndInitializer_AndUsesTheProperty()
    {
        var fixedSources = await ApplyAsync(
            ViewModel(
                """
                /// <summary>
                    /// The name of the person.
                    /// </summary>
                    [ObservableProperty]
                    private string $$name = string.Empty;
                """,
                """
                public TestViewModel(string name) => this.name = name;

                    public void Rename(string value) => name = value;

                    public string Shout() => name.ToUpperInvariant();
                """));

        fixedSources.Should().Equal(
            ViewModel(
                """
                /// <summary>
                    /// The name of the person.
                    /// </summary>
                    [ObservableProperty]
                    public partial string Name { get; set; } = string.Empty;
                """,
                """
                public TestViewModel(string name) => this.Name = name;

                    public void Rename(string value) => Name = value;

                    public string Shout() => Name.ToUpperInvariant();
                """));
    }

    /// <summary>
    /// The toolkit copies the text of a callback into the setter it generates, where a partial property has no field of
    /// that name: the field's own callbacks, and another property's.
    /// </summary>
    public static TheoryData<string, string> CopiedTextThatNamesTheField
        => new()
        {
            { "[ObservableProperty(AfterChangedCallback = \"Log(count)\")]\n    private int $$count;", "private void Log(int value) { }" },
            { "[ObservableProperty]\n    private int $$count;", "[ObservableProperty(BeforeChangedCallback = \"Log(count)\")]\n    private int other;\n\n    private void Log(int value) { }" },
            { "[ObservableProperty]\n    private int $$count;", "[ObservableProperty(AfterChangedCallback = \"\"\"Log(count)\"\"\")]\n    private int other;\n\n    private void Log(int value) { }" },
        };

    /// <summary>
    /// A display text of a toolkit attribute is written into the generated code as a string, never as code, so a field
    /// it names as a word converts: on the field's own attribute, and on another property's.
    /// </summary>
    public static TheoryData<string, string> DisplayTextsThatNameTheField
        => new()
        {
            {
                "[ObservableProperty]\n    [global::Atc.XamlToolkit.Metadata.PropertyDisplay(\"Animate the picture\", \"Motion\", 3)]\n    private bool animate;\n\n    [ObservableProperty]\n    private string $$picture = string.Empty;",
                "[ObservableProperty]\n    [global::Atc.XamlToolkit.Metadata.PropertyDisplay(\"Animate the picture\", \"Motion\", 3)]\n    private bool animate;\n\n    [ObservableProperty]\n    public partial string Picture { get; set; } = string.Empty;"
            },
            {
                "[ObservableProperty]\n    [global::Atc.XamlToolkit.Metadata.PropertyDisplay(\"The picture\", GroupName = \"picture\", Description = \"The picture shown\")]\n    private string $$picture = string.Empty;",
                "[ObservableProperty]\n    [global::Atc.XamlToolkit.Metadata.PropertyDisplay(\"The picture\", GroupName = \"picture\", Description = \"The picture shown\")]\n    public partial string Picture { get; set; } = string.Empty;"
            },
        };

    /// <summary>
    /// Classes of the other kinds that implement an <c>[ObservableProperty]</c>: a DTO view model and a class with
    /// <c>[INotifyPropertyChanged]</c>.
    /// </summary>
    public static TheoryData<string, string> OtherKindsOfClass
        => new()
        {
            {
                """
                namespace TestNamespace;

                public class Person
                {
                    public string Name { get; set; } = string.Empty;
                }

                [ObservableDtoViewModel(typeof(Person))]
                public partial class PersonViewModel : ViewModelBase
                {
                    [ObservableProperty]
                    private bool $$isSelectedInList;

                    public void Select() => isSelectedInList = true;
                }
                """,
                """
                namespace TestNamespace;

                public class Person
                {
                    public string Name { get; set; } = string.Empty;
                }

                [ObservableDtoViewModel(typeof(Person))]
                public partial class PersonViewModel : ViewModelBase
                {
                    [ObservableProperty]
                    public partial bool IsSelectedInList { get; set; }

                    public void Select() => IsSelectedInList = true;
                }
                """
            },
            {
                """
                namespace TestNamespace;

                [INotifyPropertyChanged]
                public partial class Counter
                {
                    [ObservableProperty]
                    private int $$count;

                    public void Add() => count++;
                }
                """,
                """
                namespace TestNamespace;

                [INotifyPropertyChanged]
                public partial class Counter
                {
                    [ObservableProperty]
                    public partial int Count { get; set; }

                    public void Add() => Count++;
                }
                """
            },
        };

    /// <summary>
    /// The field becomes a partial property with the field's attributes, trivia, type and initializer.
    /// </summary>
    /// <param name="field">The field with its attributes.</param>
    /// <param name="expectedProperty">The partial property with its attributes.</param>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Theory]
    [MemberData(nameof(OptionsOnlyAFieldMayHave))]
    [MemberData(nameof(AttributesNotValidOnAProperty))]
    [MemberData(nameof(DisplayTextsThatNameTheField))]
    public async Task Convert_WritesTheFieldAsAPartialProperty(
        string field,
        string expectedProperty)
    {
        var fixedSources = await ApplyAsync(ViewModel(field));

        fixedSources.Should().Equal(ViewModel(expectedProperty));
    }

    /// <summary>
    /// Where the conversion cannot compile or would change what the code does, it is not offered.
    /// </summary>
    /// <param name="field">The field with its attributes.</param>
    /// <param name="members">The members that use the field.</param>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Theory]
    [MemberData(nameof(UsesThePropertyCannotTake))]
    [MemberData(nameof(UsesWhereTheSetterWouldRunWhereItDidNot))]
    [MemberData(nameof(CopiedTextThatNamesTheField))]
    public async Task Convert_WhereAUseOfTheFieldCannotBecomeTheProperty_IsNotOffered(
        string field,
        string members)
    {
        var titles = await CodeActionTestRunner.GetRefactoringTitlesAsync<FieldToPartialPropertyRefactoringProvider>(
            ViewModel(field, members));

        titles.Should().BeEmpty();
    }

    /// <summary>
    /// A DTO view model or a class with <c>[INotifyPropertyChanged]</c> converts as a view model does.
    /// </summary>
    /// <param name="source">The class with the field.</param>
    /// <param name="expectedSource">The class with the partial property.</param>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Theory]
    [MemberData(nameof(OtherKindsOfClass))]
    public async Task Convert_InAClassOfAnotherKind_WritesTheFieldAsAPartialProperty(
        string source,
        string expectedSource)
    {
        var fixedSources = await ApplyAsync(source);

        fixedSources.Should().Equal(expectedSource);
    }

    /// <summary>
    /// A nested class reaches the private field of the class it is in; its use becomes the property too.
    /// </summary>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Fact]
    public async Task Convert_UsesThePropertyInANestedClass()
    {
        var fixedSources = await ApplyAsync(
            ViewModel(
                "[ObservableProperty]\n    private string $$name = string.Empty;",
                "public sealed class Reader\n    {\n        public string Read(TestViewModel outer) => outer.name;\n    }"));

        fixedSources.Should().Equal(
            ViewModel(
                "[ObservableProperty]\n    public partial string Name { get; set; } = string.Empty;",
                "public sealed class Reader\n    {\n        public string Read(TestViewModel outer) => outer.Name;\n    }"));
    }

    /// <summary>
    /// A <c>CanExecute</c> that names the field with <c>nameof</c> is a reference, and names the property after.
    /// </summary>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Fact]
    public async Task Convert_OfAFieldACommandNamesWithNameof_NamesTheProperty()
    {
        var fixedSources = await ApplyAsync(
            ViewModel(
                "[ObservableProperty]\n    private bool $$canSave;",
                "[RelayCommand(CanExecute = nameof(canSave))]\n    private void Save()\n    {\n    }"),
            AvaloniaProject);

        fixedSources.Should().Equal(
            ViewModel(
                "[ObservableProperty]\n    public partial bool CanSave { get; set; }",
                "[RelayCommand(CanExecute = nameof(CanSave))]\n    private void Save()\n    {\n    }"),
            AvaloniaProject);
    }

    /// <summary>
    /// <c>[NotifyDataErrorInfo]</c> on the class makes the setter of a field with a validation attribute validate, so a
    /// constructor that writes such a field would validate an object under construction; the setter of a field without
    /// one only notifies.
    /// </summary>
    /// <param name="field">The field.</param>
    /// <param name="isOffered">Whether the conversion is offered.</param>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Theory]
    [InlineData("[ObservableProperty]\n    [Range(1, 10)]\n    private int $$count;", false)]
    [InlineData("[ObservableProperty]\n    private int $$count;", true)]
    public async Task Convert_OfAFieldAConstructorWritesInAClassWithNotifyDataErrorInfo_IsOfferedWhereTheSetterDoesNotValidate(
        string field,
        bool isOffered)
    {
        var titles = await CodeActionTestRunner.GetRefactoringTitlesAsync<FieldToPartialPropertyRefactoringProvider>(
            $$"""
              using System.ComponentModel.DataAnnotations;

              namespace TestNamespace;

              [NotifyDataErrorInfo]
              public partial class TestViewModel : ViewModelBase
              {
                  {{field}}

                  public TestViewModel() => count = 2;
              }
              """);

        titles.Should().HaveCount(isOffered ? 1 : 0);
    }

    /// <summary>
    /// A <c>CanExecute</c> that names the field in a string is copied into the command, where a partial property has
    /// no field of that name.
    /// </summary>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Fact]
    public async Task Convert_OfAFieldACommandNamesInAString_IsNotOffered()
    {
        var titles = await CodeActionTestRunner.GetRefactoringTitlesAsync<FieldToPartialPropertyRefactoringProvider>(
            ViewModel(
                "[ObservableProperty]\n    private bool $$canSave;",
                "[RelayCommand(CanExecute = \"canSave\")]\n    private void Save()\n    {\n    }"),
            AvaloniaProject);

        titles.Should().BeEmpty();
    }

    /// <summary>
    /// Every file of the class, a reference in a documentation comment, and a local of the property's name.
    /// </summary>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Fact]
    public async Task Convert_UsesThePropertyInEveryFileOfTheClass()
    {
        const string otherFile =
            """
            namespace TestNamespace;

            public partial class TestViewModel
            {
                /// <summary>
                /// Sets <see cref="name"/>.
                /// </summary>
                /// <param name="Name">The name.</param>
                public void Rename(string Name) => name = Name;

                public static void Clear(TestViewModel? other) => other?.name = string.Empty;
            }
            """;

        var fixedSources = await ApplyAsync(
            ViewModel("[ObservableProperty]\n    private string $$name = string.Empty;"),
            otherFile);

        fixedSources.Should().Equal(
            ViewModel("[ObservableProperty]\n    public partial string Name { get; set; } = string.Empty;"),
            otherFile
                .Replace("cref=\"name\"", "cref=\"Name\"", StringComparison.Ordinal)
                .Replace("=> name = Name", "=> this.Name = Name", StringComparison.Ordinal)
                .Replace("other?.name", "other?.Name", StringComparison.Ordinal));
    }

    /// <summary>
    /// A partial property with its implementation generated needs C# 14, the field form does not; a field declaration
    /// of two fields, a readonly, volatile or static field and a caret in the initializer get nothing.
    /// </summary>
    /// <param name="field">The field with its attributes.</param>
    /// <param name="languageVersion">The C# version of the project.</param>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Theory]
    [InlineData("[ObservableProperty]\n    private int $$count;", LanguageVersion.CSharp13)]
    [InlineData("[ObservableProperty]\n    private int $$first, second;", LanguageVersion.CSharp14)]
    [InlineData("[ObservableProperty]\n    private readonly int $$count;", LanguageVersion.CSharp14)]
    [InlineData("[ObservableProperty]\n    private volatile int $$count;", LanguageVersion.CSharp14)]
    [InlineData("[ObservableProperty]\n    private static int $$count;", LanguageVersion.CSharp14)]
    [InlineData("[ObservableProperty]\n    private string name = $$string.Empty;", LanguageVersion.CSharp14)]
    public async Task Convert_OfAFieldThatCannotBeAPartialProperty_IsNotOffered(
        string field,
        LanguageVersion languageVersion)
    {
        var titles = await CodeActionTestRunner.GetRefactoringTitlesForLanguageVersionAsync<FieldToPartialPropertyRefactoringProvider>(
            languageVersion,
            ViewModel(field));

        titles.Should().BeEmpty();
    }

    [Fact]
    public async Task Convert_HasATitleThatNamesTheProperty()
    {
        var titles = await CodeActionTestRunner.GetRefactoringTitlesAsync<FieldToPartialPropertyRefactoringProvider>(
            ViewModel("[ObservableProperty]\n    private string $$name = string.Empty;"));

        titles.Should().Equal("Convert to partial property 'Name'");
    }

    /// <summary>
    /// Applies the refactoring, and checks the result: it compiles with the generators without a warning, writes no
    /// field, and every generated setter does what it did, the backing field aside.
    /// </summary>
    private static async Task<string[]> ApplyAsync(params string[] sources)
    {
        var fixedSources = await CodeActionTestRunner.ApplyRefactoringAsync<FieldToPartialPropertyRefactoringProvider>(sources);

        var (diagnostics, errors) = await RunAnalyzerAfterGeneratorsAsync<ObservablePropertyFieldWriteAnalyzer>(fixedSources);
        errors.Should().BeEmpty();
        diagnostics.Should().BeEmpty();
        GetEveryWarningWithAllGenerators(withPlatformPackage: true, fixedSources).Should().BeEmpty();

        var sourcesWithoutCaret = sources
            .Select(x => x.Replace(CodeActionTestRunner.Caret, string.Empty, StringComparison.Ordinal))
            .ToArray();
        var generatedProperties = GetGeneratedProperties(fixedSources);
        generatedProperties.Should().NotBeEmpty();
        generatedProperties.Should().Equal(GetGeneratedProperties(sourcesWithoutCaret));

        return fixedSources;
    }

    /// <summary>
    /// The declaration line and setter of each property the generators implement, by name, with the backing field
    /// written as <c>field</c> and without <c>partial</c>: what the property does, whichever form it was made from.
    /// </summary>
    private static Dictionary<string, string> GetGeneratedProperties(
        string[] sources)
    {
        var properties = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var source in GetSourcesGeneratedForAvaloniaConsumer(sources))
        {
            var text = source.Replace("\r\n", "\n", StringComparison.Ordinal);
            foreach (Match match in GeneratedPropertyPattern().Matches(text))
            {
                var body = GetBlock(text, match.Index + match.Length);
                var backingField = match.Groups["backingField"].Value;
                var setter = string.Equals(backingField, "field", StringComparison.Ordinal)
                    ? body
                    : Regex.Replace(body, $@"\b{Regex.Escape(backingField)}\b", "field", RegexOptions.None, TimeSpan.FromSeconds(1));

                properties.Add(
                    match.Groups["name"].Value,
                    $"{match.Groups["declaration"].Value.Replace("partial ", string.Empty, StringComparison.Ordinal).Trim()}\n{match.Groups["setter"].Value.Trim()}\n{setter}");
            }
        }

        return properties;
    }

    /// <summary>
    /// The text from the first <c>{</c> at or after the index to the <c>}</c> that closes it.
    /// </summary>
    private static string GetBlock(
        string text,
        int index)
    {
        var start = text.IndexOf('{', index);
        var depth = 0;

        for (var i = start; i < text.Length; i++)
        {
            depth += text[i] switch
            {
                '{' => 1,
                '}' => -1,
                _ => 0,
            };

            if (depth == 0)
            {
                return text.Substring(start, i - start + 1);
            }
        }

        return text.Substring(start);
    }

    [GeneratedRegex(@"^(?<declaration>[ \t]*public [^\n]* (?<name>\w+))\n[ \t]*\{\n[ \t]*get => (?<backingField>\w+);\n(?<setter>[^\n]*\bset)\n", RegexOptions.Multiline, 1000)]
    private static partial Regex GeneratedPropertyPattern();

    private static string ViewModel(
        string field,
        string members = "")
        => $$"""
             namespace TestNamespace;

             public struct Spot
             {
                 public int X;

                 public void Reset() => X = 0;
             }

             public partial class TestViewModel : ViewModelBase
             {
                 {{field}}

                 public string Greeting => "Hello";

                 private void Log()
                 {
                 }

                 {{members}}
             }
             """;
}