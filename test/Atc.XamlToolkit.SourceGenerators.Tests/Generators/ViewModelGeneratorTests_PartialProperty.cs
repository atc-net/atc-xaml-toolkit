namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// <c>[ObservableProperty]</c> on a partial property: the generator writes the implementation, which keeps the value
/// in the property's own backing field (<c>field</c>). The implementation must match the declaration exactly: a
/// difference in type, modifiers or accessor accessibility is an error, and a difference in nullability a warning,
/// which breaks a build that treats warnings as errors.
/// </summary>
[SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK.")]
public sealed class ViewModelGeneratorTests_PartialProperty : GeneratorTestBase
{
    private static readonly bool[] Flags = [false, true];

    public static TheoryData<string> Declarations
        => new()
        {
            // Types
            "public partial string Name { get; set; } = string.Empty;",
            "public partial string? Name { get; set; }",
            "public partial int Count { get; set; }",
            "public partial int? Count { get; set; }",
            "public partial (int Count, string Name) Pair { get; set; }",
            "public partial (int, string?)? Pair { get; set; }",
            "public partial List<string?> Items { get; set; } = [];",
            "public partial Dictionary<string, List<int>> Map { get; set; } = [];",
            "public partial nint Handle { get; set; }",
            "public partial IntPtr Pointer { get; set; }",
            "public partial dynamic Bag { get; set; } = new object();",
            "public partial object Thing { get; set; } = new();",
            "public partial int[] Numbers { get; set; } = [];",
            "public partial string?[]? Names { get; set; }",
            "public partial int[,] Grid { get; set; } = new int[1, 1];",
            "public partial T? Value { get; set; }",
            "public partial Func<int, string>? Format { get; set; }",
            "public partial DateTime When { get; set; }",
            "public partial StringComparison Comparison { get; set; }",

            // Modifiers
            "public required partial string Name { get; set; }",
            "public virtual partial int Count { get; set; }",
            "public override partial string Title { get; set; } = string.Empty;",
            "public sealed override partial string Title { get; set; } = string.Empty;",
            "public new partial string Caption { get; set; } = string.Empty;",
            "protected internal partial int Count { get; set; }",
            "private protected partial int Count { get; set; }",
            "internal partial int Count { get; set; }",
            "protected partial int Count { get; set; }",
            "private partial int Count { get; set; }",
            "partial int Count { get; set; }",

            // Accessor accessibility
            "public partial int Count { get; private set; }",
            "public partial int Count { get; protected set; }",
            "public partial int Count { get; internal set; }",
            "public partial int Count { get; protected internal set; }",
            "public partial int Count { get; private protected set; }",
            "public partial int Count { private get; set; }",

            // Attributes that restrict who may name the property
            "[Obsolete(\"Use another.\")] public partial int Count { get; set; }",
            "[Experimental(\"ATC0001\")] public partial int Count { get; set; }",

            // A file whose nullable annotations are off
            """
            #nullable disable
                public partial string Legacy { get; set; }
            #nullable restore
            """,
        };

    [Theory]
    [MemberData(nameof(Declarations))]
    public void Declaration_IsImplementedWithoutAnyWarning(string declaration)
        => AssertNoWarning(GetEveryWarningWithAllGenerators(withPlatformPackage: true, ToDeclarationInput(declaration)));

    [Theory]
    [MemberData(nameof(Declarations))]
    public void Declaration_InALibraryWithoutAPlatformPackage_IsImplementedWithoutAnyWarning(
        string declaration)
        => AssertNoWarning(GetEveryWarningWithAllGenerators(withPlatformPackage: false, ToDeclarationInput(declaration)));

    [Theory]
    [InlineData("public partial class OptionsViewModel : ViewModelBase", true)]
    [InlineData("public partial class OptionsObservable : ObservableObject", false)]
    [InlineData("[INotifyPropertyChanged] public partial class OptionsPlain", false)]
    public void EveryOptionCombination_Compiles(
        string classHeader,
        bool canValidate)
        => AssertCompilesWithAllGenerators(ToOptionsInput(classHeader, canValidate));

    [Fact]
    public void EveryOptionCombination_InALibraryWithoutAPlatformPackage_Compiles()
    {
        var (problems, _) = CompileWithAllGeneratorsForCoreOnlyConsumer(
            ToOptionsInput("public partial class OptionsViewModel : ViewModelBase", canValidate: true));

        if (problems.Count > 0)
        {
            Assert.Fail(string.Join(Environment.NewLine, problems));
        }
    }

    [Fact]
    public void PartialProperty_GeneratesTheImplementation()
    {
        const string inputCode =
            """
            #nullable enable

            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                public partial string Name { get; private set; } = string.Empty;
            }
            """;

        const string expectedCode =
            """
            // <auto-generated>
            #nullable enable

            namespace TestNamespace;

            public partial class TestViewModel
            {
                public partial string Name
                {
                    get => field;
                    private set
                    {
                        if (field == value)
                        {
                            return;
                        }

                        field = value;
                        OnPropertyChanged(NameChangedArgs);
                    }
                }

                private static readonly global::System.ComponentModel.PropertyChangedEventArgs NameChangedArgs = new global::System.ComponentModel.PropertyChangedEventArgs(nameof(Name));
            }

            #nullable disable
            """;

        var generatorResult = RunGenerator<ViewModelGenerator>(inputCode);

        AssertGeneratorRunResultAsEqual(expectedCode, generatorResult);
    }

    [Fact]
    public void PartialProperty_WhereNullableAnnotationsAreOff_IsImplementedInARegionWhereTheyAreOffToo()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
            #nullable disable
                public partial string Legacy { get; set; }
            #nullable restore

                [ObservableProperty]
                public partial string? Name { get; set; }
            }
            """;

        var source = GetGeneratedSource(inputCode);

        source.Should().MatchRegex(@"#nullable disable\s+public partial string Legacy");
        source.Should().MatchRegex(@"\}\s+#nullable enable\s+public partial string\? Name");
    }

    [Fact]
    public void PartialProperty_BesideAnObservableField_BothAreGenerated()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                private string firstName = string.Empty;

                [ObservableProperty]
                public partial string LastName { get; set; } = string.Empty;
            }
            """;

        var source = GetGeneratedSource(inputCode);

        source.Should().Contain("public string FirstName");
        source.Should().Contain("public partial string LastName");
    }

    [Fact]
    public void PartialProperty_ObsoleteOrExperimental_RaisesByName()
    {
        const string inputCode =
            """
            using System.Diagnostics.CodeAnalysis;

            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                [Obsolete("Use another.")]
                public partial int Old { get; set; }

                [ObservableProperty]
                [Experimental("ATC0001")]
                public partial int Trial { get; set; }
            }
            """;

        var source = GetGeneratedSource(inputCode);

        source.Should().Contain("RaisePropertyChanged(nameof(Old));");
        source.Should().Contain("RaisePropertyChanged(nameof(Trial));");
        source.Should().NotContain("ChangedArgs");
    }

    [Fact]
    public void PartialProperty_DoesNotCopyItsAttributes()
    {
        const string inputCode =
            """
            using System.ComponentModel.DataAnnotations;

            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                [Required]
                [StringLength(10)]
                public partial string Name { get; set; } = string.Empty;
            }
            """;

        AssertNoWarning(GetEveryWarningWithAllGenerators(withPlatformPackage: true, inputCode));
        GetGeneratedSource(inputCode).Should().NotContain("Required").And.NotContain("StringLength");
    }

    [Fact]
    public void PartialProperty_GenerateDocumentation_WritesASummaryOnlyWhenTheDeclarationHasNone()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty(GenerateDocumentation = true)]
                public partial int Count { get; set; }

                /// <summary>
                /// Gets or sets the total, as the user wrote it.
                /// </summary>
                [ObservableProperty(GenerateDocumentation = true)]
                public partial int Total { get; set; }
            }
            """;

        var source = GetGeneratedSource(inputCode);

        source.Should().Contain("Gets or sets the Count.");
        source.Should().NotContain("Gets or sets the Total.");
        source.Should().NotContain("as the user wrote it");
    }

    [Fact]
    public void PartialProperty_KeepsItsInitialValueAndRaisesForItselfAndItsComputedProperty()
    {
        var assembly = EmitAndLoadForCoreOnlyConsumer(
            """
            namespace TestNamespace;

            public partial class PersonViewModel : ViewModelBase
            {
                [ObservableProperty]
                public partial string Name { get; set; } = "Ada";

                [ObservableProperty]
                public partial int Count { get; private set; }

                [ComputedProperty]
                public int Double => Count * 2;

                public void Increment() => Count++;
            }
            """);

        var type = assembly.GetType("TestNamespace.PersonViewModel", throwOnError: true)!;
        var viewModel = (System.ComponentModel.INotifyPropertyChanged)Activator.CreateInstance(type)!;
        var raised = new List<string?>();
        viewModel.PropertyChanged += (_, e) => raised.Add(e.PropertyName);
        var name = type.GetProperty("Name")!;

        name.GetValue(viewModel).Should().Be("Ada");

        name.SetValue(viewModel, "Ada");
        name.SetValue(viewModel, "Grace");
        type.GetMethod("Increment")!.Invoke(viewModel, parameters: null);

        name.GetValue(viewModel).Should().Be("Grace");
        type.GetProperty("Double")!.GetValue(viewModel).Should().Be(2);
        raised.Should().Equal("Name", "Count", "Double");
        type.GetProperty("Count")!.SetMethod!.IsPrivate.Should().BeTrue();
    }

    [Fact]
    public void PartialProperty_WithHooksAndValidation_CallsThemInOrder()
    {
        var assembly = EmitAndLoadForCoreOnlyConsumer(
            """
            using System.ComponentModel.DataAnnotations;

            namespace TestNamespace;

            public partial class PersonViewModel : ViewModelBase
            {
                public List<string> Calls { get; } = [];

                [ObservableProperty(GeneratePartialHooks = true)]
                [NotifyDataErrorInfo]
                [Range(0, 10)]
                public partial int Count { get; set; }

                partial void OnCountChanging(int value) => Calls.Add($"Changing {value} {HasErrors}");

                partial void OnCountChanged(int value) => Calls.Add($"Changed {value} {HasErrors}");
            }
            """);

        var type = assembly.GetType("TestNamespace.PersonViewModel", throwOnError: true)!;
        var viewModel = Activator.CreateInstance(type)!;

        type.GetProperty("Count")!.SetValue(viewModel, 42);

        type.GetProperty("Calls")!.GetValue(viewModel).Should().BeEquivalentTo(
            new[] { "Changing 42 False", "Changed 42 True" },
            options => options.WithStrictOrdering());
    }

    [Fact]
    public void PartialProperty_InADtoViewModel_IsImplementedOnce()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public class PersonDto
            {
                public string FirstName { get; set; } = string.Empty;
            }

            [ObservableDtoViewModel(typeof(PersonDto))]
            public partial class PersonViewModel : ViewModelBase
            {
                [ObservableProperty]
                public partial string Note { get; set; } = string.Empty;
            }
            """;

        AssertNoWarning(GetEveryWarningWithAllGenerators(withPlatformPackage: true, inputCode));
        GetSourcesGeneratedForAvaloniaConsumer(inputCode)
            .Count(x => x.Contains("public partial string Note", StringComparison.Ordinal))
            .Should().Be(1);
    }

    [Fact]
    public void PartialProperty_InANestedClass_IsImplemented()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class Outer
            {
                public partial class InnerViewModel : ViewModelBase
                {
                    [ObservableProperty]
                    public partial string Name { get; set; } = string.Empty;
                }
            }
            """;

        AssertNoWarning(GetEveryWarningWithAllGenerators(withPlatformPackage: true, inputCode));
    }

    private static void AssertNoWarning(IReadOnlyList<string> problems)
    {
        if (problems.Count > 0)
        {
            Assert.Fail(string.Join(Environment.NewLine, problems));
        }
    }

    private static string GetGeneratedSource(string inputCode)
        => string.Join(Environment.NewLine, GetSourcesGeneratedForAvaloniaConsumer(inputCode));

    /// <summary>
    /// A view model with a base class, so that the declaration can override and hide; generic, so that it can use T.
    /// </summary>
    private static string ToDeclarationInput(string declaration)
        => $$"""
             using System.Diagnostics.CodeAnalysis;

             namespace TestNamespace;

             public class BaseViewModel : ViewModelBase
             {
                 public virtual string Title { get; set; } = string.Empty;

                 public string Caption { get; set; } = string.Empty;
             }

             public partial class TestViewModel<T> : BaseViewModel
             {
                 [ObservableProperty]
                 {{declaration}}
             }
             """;

    private static string ToOptionsInput(
        string classHeader,
        bool canValidate)
    {
        var properties = string.Join(
            Environment.NewLine,
            GetOptionShapes(canValidate).Select(ToProperty));
        return $$"""
                 using System.ComponentModel.DataAnnotations;

                 namespace TestNamespace;

                 {{classHeader}}
                 {
                     public int Total => 0;

                     [RelayCommand]
                     private void Run()
                     {
                     }

                     private void Before()
                     {
                     }

                     private void After()
                     {
                     }

                 {{properties}}
                 }
                 """;
    }

    private static IEnumerable<OptionShape> GetOptionShapes(bool canValidate)
        => from notifiesProperties in Flags
           from notifiesCommands in Flags
           from hasCallbacks in Flags
           from broadcasts in Flags
           from usesIsDirty in Flags
           from hasHooks in Flags
           from validates in Flags
           from hasPrivateSetter in Flags
           where canValidate || !validates
           select new OptionShape(
               notifiesProperties,
               notifiesCommands,
               hasCallbacks,
               broadcasts,
               usesIsDirty,
               hasHooks,
               validates,
               hasPrivateSetter);

    private static string ToProperty(
        OptionShape shape,
        int index)
    {
        var options = new (bool IsSet, string Text)[]
            {
                (shape.NotifiesProperties, "DependentPropertyNames = [nameof(Total)]"),
                (shape.NotifiesCommands, "DependentCommandNames = [\"RunCommand\"]"),
                (shape.HasCallbacks, "BeforeChangedCallback = nameof(Before), AfterChangedCallback = \"After();\""),
                (shape.Broadcasts, "BroadcastOnChange = true"),
                (shape.UsesIsDirty, "UseIsDirty = true"),
                (shape.HasHooks, "GeneratePartialHooks = true"),
            }
            .Where(x => x.IsSet)
            .Select(x => x.Text)
            .ToList();

        var attributes = new List<string>
        {
            options.Count == 0
                ? "[ObservableProperty]"
                : $"[ObservableProperty({string.Join(", ", options)})]",
        };

        if (shape.NotifiesProperties)
        {
            attributes.Add("[NotifyPropertyChangedFor(nameof(Total))]");
        }

        if (shape.NotifiesCommands)
        {
            attributes.Add("[NotifyCanExecuteChangedFor(\"RunCommand\")]");
        }

        if (shape.Validates)
        {
            attributes.Add("[NotifyDataErrorInfo]");
            attributes.Add("[Range(0, 10)]");
        }

        var setter = shape.HasPrivateSetter ? "private set" : "set";

        return $"    {string.Join(" ", attributes)}{Environment.NewLine}    public partial int P{index} {{ get; {setter}; }}{Environment.NewLine}";
    }

    private sealed record OptionShape(
        bool NotifiesProperties,
        bool NotifiesCommands,
        bool HasCallbacks,
        bool Broadcasts,
        bool UsesIsDirty,
        bool HasHooks,
        bool Validates,
        bool HasPrivateSetter);
}