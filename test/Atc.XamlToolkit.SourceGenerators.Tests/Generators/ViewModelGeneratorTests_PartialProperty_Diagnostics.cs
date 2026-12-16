namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// The diagnostics of <c>[ObservableProperty]</c> on a property, and of the attributes that go with it on a field or a
/// property. Before the attributes could go on a property, the compiler rejected them there; every placement it now
/// accepts either generates code or is reported.
/// </summary>
[SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK.")]
public sealed class ViewModelGeneratorTests_PartialProperty_Diagnostics : GeneratorTestBase
{
    [Theory]
    [InlineData("public int Count { get; set; }", "it is not partial")]
    [InlineData("public partial int Count { get; set; }\r\n    public partial int Count { get => 0; set { } }", "its implementation is written")]
    [InlineData("public static partial int Count { get; set; }", "it is static")]
    [InlineData("public partial int Count { get; }", "it has no set accessor")]
    [InlineData("public partial int Count { set; }", "it has no get accessor")]
    [InlineData("public partial int Count { get; init; }", "its set accessor is 'init'")]
    [InlineData("public partial ref int Count { get; }", "it returns a reference")]
    public void Property_TheGeneratorCannotImplement_IsReportedAtItsName(
        string declaration,
        string reason)
    {
        var inputCode =
            $$"""
              namespace TestNamespace;

              public partial class TestViewModel : ViewModelBase
              {
                  [ObservableProperty]
                  {{declaration}}
              }
              """;

        var (generatorResult, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        var diagnostic = diagnostics.Should().ContainSingle(x => x.Id == "AtcXamlToolkit0030").Subject;
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Contain(reason);
        GetText(diagnostic).Should().Be("Count");
        generatorResult.GeneratedSources.Should().BeEmpty();
    }

    [Fact]
    public void Indexer_IsReported()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                public partial int this[int index] { get; set; }
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        var diagnostic = diagnostics.Should().ContainSingle(x => x.Id == "AtcXamlToolkit0030").Subject;
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Contain("it is an indexer");
        GetText(diagnostic).Should().Be("this");
    }

    [Fact]
    public void PartialProperty_BeforeCSharp14_IsReportedAndNotImplemented()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                public partial int Count { get; set; }
            }
            """;

        var (generatorResult, diagnostics) = RunGeneratorWithLanguageVersion<ViewModelGenerator>(LanguageVersion.CSharp13, inputCode);

        var diagnostic = diagnostics.Should().ContainSingle(x => x.Id == "AtcXamlToolkit0031").Subject;
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        GetText(diagnostic).Should().Be("Count");
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Be(
            "Partial property 'Count' is decorated with [ObservableProperty], but its file is compiled with a C# version before 14. The generated implementation keeps the value in the backing field of the 'field' keyword, which C# 14 introduced, so none is generated. Set LangVersion to 14 or later, or put [ObservableProperty] on a private field.");
        generatorResult.GeneratedSources.Should().BeEmpty();
    }

    [Fact]
    public void PartialProperty_InCSharp14_IsNotReported()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                public partial int Count { get; set; }
            }
            """;

        var (_, diagnostics) = RunGeneratorWithLanguageVersion<ViewModelGenerator>(LanguageVersion.CSharp14, inputCode);

        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public void PartialProperty_InAClassThatCannotRaisePropertyChanged_IsReported()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class Plain
            {
                [ObservableProperty]
                public partial int Count { get; set; }
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        var diagnostic = diagnostics.Should().ContainSingle(x => x.Id == "AtcXamlToolkit0014").Subject;
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().StartWith("'Count' is decorated with [ObservableProperty], but class 'Plain'");
        GetText(diagnostic).Should().Be("Count");
    }

    [Theory]
    [InlineData("[ObservableProperty(\"Total\")]", "PropertyName", "\"Total\"")]
    [InlineData("[ObservableProperty(SetterAccessModifier = PropertyAccessModifier.Private)]", "SetterAccessModifier", "SetterAccessModifier = PropertyAccessModifier.Private")]
    [InlineData("[ObservableProperty(IsRequired = true)]", "IsRequired", "IsRequired = true")]
    public void PartialProperty_OptionItsDeclarationGives_IsReportedAsIgnored(
        string attribute,
        string option,
        string argument)
    {
        var inputCode =
            $$"""
              namespace TestNamespace;

              public partial class TestViewModel : ViewModelBase
              {
                  {{attribute}}
                  public partial int Count { get; set; }
              }
              """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        var diagnostic = diagnostics.Should().ContainSingle(x => x.Id == "AtcXamlToolkit0013").Subject;
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().StartWith($"'{option}' on 'Count' in 'TestViewModel' has no effect");
        GetText(diagnostic).Should().Be(argument);
    }

    [Fact]
    public void PartialProperty_IsRequiredFalse_IsNotReported()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty(IsRequired = false)]
                public partial int Count { get; set; }
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        diagnostics.Should().BeEmpty();
    }

    [Theory]
    [InlineData("BroadcastOnChange")]
    [InlineData("UseIsDirty")]
    public void PartialProperty_OptionOfViewModelBaseInAnObservableObject_IsReportedAsIgnored(
        string option)
    {
        var inputCode =
            $$"""
              namespace TestNamespace;

              public partial class TestViewModel : ObservableObject
              {
                  [ObservableProperty({{option}} = true)]
                  public partial int Count { get; set; }
              }
              """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        var diagnostic = diagnostics.Should().ContainSingle(x => x.Id == "AtcXamlToolkit0013").Subject;
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().StartWith($"'{option}' on 'Count'");
    }

    [Theory]
    [InlineData("[NotifyPropertyChangedFor(nameof(Total))]", "NotifyPropertyChangedFor", "private int count;")]
    [InlineData("[NotifyPropertyChangedFor(nameof(Total))]", "NotifyPropertyChangedFor", "public int Count { get; set; }")]
    [InlineData("[NotifyCanExecuteChangedFor(\"SaveCommand\")]", "NotifyCanExecuteChangedFor", "private int count;")]
    [InlineData("[NotifyCanExecuteChangedFor(\"SaveCommand\")]", "NotifyCanExecuteChangedFor", "public int Count { get; set; }")]
    [InlineData("[NotifyDataErrorInfo]", "NotifyDataErrorInfo", "private int count;")]
    [InlineData("[NotifyDataErrorInfo]", "NotifyDataErrorInfo", "public int Count { get; set; }")]
    public void CompanionAttribute_OnAMemberWithoutObservableProperty_IsReportedAtTheAttribute(
        string attribute,
        string attributeName,
        string member)
    {
        ArgumentNullException.ThrowIfNull(attribute);

        var inputCode =
            $$"""
              namespace TestNamespace;

              public partial class TestViewModel : ViewModelBase
              {
                  public int Total => 0;

                  {{attribute}}
                  {{member}}

                  [RelayCommand]
                  private void Save()
                  {
                  }
              }
              """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        var diagnostic = diagnostics.Should().ContainSingle(x => x.Id == "AtcXamlToolkit0032").Subject;
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().StartWith($"[{attributeName}] on '");
        GetText(diagnostic).Should().Be(attribute.Trim('[', ']'));
        diagnostics.Should().NotContain(x => x.Id == "AtcXamlToolkit0005" || x.Id == "AtcXamlToolkit0006" || x.Id == "AtcXamlToolkit0009");
    }

    [Fact]
    public void NotifyDataErrorInfo_OnAMemberWithoutObservablePropertyInAClassThatCannotValidate_IsReportedOnce()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ObservableObject
            {
                [NotifyDataErrorInfo]
                public int Count { get; set; }
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        diagnostics.Select(x => x.Id).Should().Equal("AtcXamlToolkit0032");
    }

    [Fact]
    public void NotifyAttributes_OnAPartialProperty_AreCheckedAsOnAField()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ObservableObject
            {
                [ObservableProperty]
                [NotifyPropertyChangedFor("Missing")]
                [NotifyCanExecuteChangedFor("MissingCommand")]
                [NotifyDataErrorInfo]
                public partial int Count { get; set; }
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        diagnostics.Select(x => x.Id).Should().BeEquivalentTo("AtcXamlToolkit0005", "AtcXamlToolkit0006", "AtcXamlToolkit0009");
        diagnostics.Single(x => x.Id == "AtcXamlToolkit0005").GetMessage(System.Globalization.CultureInfo.InvariantCulture)
            .Should().StartWith("[NotifyPropertyChangedFor] on 'Count' references property 'Missing'");
        GetText(diagnostics.Single(x => x.Id == "AtcXamlToolkit0009")).Should().Be("Count");
    }

    [Fact]
    public void NotifyPropertyChangedFor_NamingAPartialProperty_IsNotReported()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                [NotifyPropertyChangedFor(nameof(Total))]
                private int count;

                [ObservableProperty]
                public partial int Total { get; set; }
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        diagnostics.Should().BeEmpty();
    }

    [Fact]
    public void ComputedProperty_ReadingAPartialProperty_IsNotReportedAndIsRaised()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                public partial int Count { get; set; }

                [ComputedProperty]
                public int Double => Count * 2;
            }
            """;

        var (generatorResult, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        diagnostics.Should().BeEmpty();
        generatorResult.GeneratedSources.Single().SourceText.ToString().Should().Contain("OnPropertyChanged(DoubleChangedArgs);");
    }

    [Fact]
    public void ComputedProperty_ReadingAPartialPropertyOfABaseClass_IsReported()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class BaseViewModel : ViewModelBase
            {
                [ObservableProperty]
                public partial int Count { get; set; }
            }

            public partial class DerivedViewModel : BaseViewModel
            {
                [ComputedProperty]
                public int Double => Count * 2;
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        var diagnostic = diagnostics.Should().ContainSingle(x => x.Id == "AtcXamlToolkit0021").Subject;
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Should().Contain("reads 'Count', which is generated in the base class 'BaseViewModel'");
    }

    [Fact]
    public void RelayCommand_CanExecuteOfAPartialProperty_FollowsIt()
    {
        var assembly = EmitAndLoadForCoreOnlyConsumer(
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
                public partial bool CanSave { get; set; }

                [RelayCommand(CanExecute = nameof(CanSave))]
                private void Save()
                {
                }
            }
            """);

        var type = assembly.GetType("TestNamespace.TestViewModel", throwOnError: true)!;
        var viewModel = Activator.CreateInstance(type)!;
        var command = (System.Windows.Input.ICommand)type.GetProperty("SaveCommand")!.GetValue(viewModel)!;
        var raised = 0;
        command.CanExecuteChanged += (_, _) => raised++;

        command.CanExecute(parameter: null).Should().BeFalse();

        type.GetProperty("CanSave")!.SetValue(viewModel, value: true);

        command.CanExecute(parameter: null).Should().BeTrue();
        raised.Should().Be(1);
    }

    [Fact]
    public void RelayCommand_AutoSetIsBusyWithAPartialIsBusy_SetsIt()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            [INotifyPropertyChanged]
            public partial class Worker
            {
                [ObservableProperty]
                public partial bool IsBusy { get; set; }

                [RelayCommand(AutoSetIsBusy = true)]
                private Task Run() => Task.CompletedTask;
            }
            """;

        var problems = GetEveryWarningWithAllGenerators(withPlatformPackage: true, inputCode);
        if (problems.Count > 0)
        {
            Assert.Fail(string.Join(Environment.NewLine, problems));
        }

        string.Join(Environment.NewLine, GetSourcesGeneratedForAvaloniaConsumer(inputCode))
            .Should().Contain("IsBusy = true");
    }

    [Fact]
    public void NotifyOnCultureChange_OnAPartialProperty_IsRaised()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                [NotifyOnCultureChange]
                public partial string Label { get; set; } = string.Empty;
            }
            """;

        var problems = GetEveryWarningWithAllGenerators(withPlatformPackage: true, inputCode);
        if (problems.Count > 0)
        {
            Assert.Fail(string.Join(Environment.NewLine, problems));
        }

        string.Join(Environment.NewLine, GetSourcesGeneratedForAvaloniaConsumer(inputCode))
            .Should().MatchRegex(@"RaiseCultureDependentPropertiesCore\(\)\s*\{[^}]*Label");
    }

    private static string GetText(Diagnostic diagnostic)
        => diagnostic.Location.SourceTree!.GetText().ToString(diagnostic.Location.SourceSpan);
}