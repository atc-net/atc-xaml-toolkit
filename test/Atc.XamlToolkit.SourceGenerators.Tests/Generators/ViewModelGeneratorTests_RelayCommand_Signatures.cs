namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// [RelayCommand] methods whose shape the generated code did not handle: the command is
/// generated so that it compiles, or the method is reported and no command is generated.
/// </summary>
public sealed class ViewModelGeneratorTests_RelayCommand_Signatures : GeneratorTestBase
{
    private const string IgnoredOptionDiagnosticId = "AtcXamlToolkit0013";
    private const string UnsupportedSignatureDiagnosticId = "AtcXamlToolkit0016";
    private const string TokenNeverCancelledDiagnosticId = "AtcXamlToolkit0027";

    private static string ViewModel(string members)
        => $$"""
             namespace Contoso.App;

             public partial class ShapeViewModel : ViewModelBase
             {
                 {{members}}
             }
             """;

    private static string GeneratedCode(params string[] inputCodes)
        => string.Join(Environment.NewLine, GetSourcesGeneratedForAvaloniaConsumer(inputCodes));

    /// <summary>
    /// The expression that creates SaveCommand, which can span lines.
    /// </summary>
    private static string SaveCommandExpression(string generatedCode)
    {
        var start = generatedCode.IndexOf(" SaveCommand => ", StringComparison.Ordinal);
        Assert.True(start >= 0, "SaveCommand is not generated.");
        return generatedCode[start..generatedCode.IndexOf(';', start)];
    }

    private static string LocatedText(Diagnostic diagnostic)
        => diagnostic.Location.SourceTree!.GetText().ToString(diagnostic.Location.SourceSpan);

    /// <summary>
    /// More attribute arguments after the first one, if there are any.
    /// </summary>
    private static string AndMore(string arguments)
        => string.IsNullOrEmpty(arguments)
            ? string.Empty
            : ", " + arguments;

    /// <summary>
    /// A parameter is the command's cancellation token only when it is a
    /// System.Threading.CancellationToken, not when its type name merely ends like one.
    /// </summary>
    /// <param name="member">The command's method, whose parameter is of a type of the consumer named like <c>CancellationToken</c>, and that type when this file declares it.</param>
    [Theory]
    [InlineData("private void Save(MyCancellationToken token) { } public sealed class MyCancellationToken { }")]
    [InlineData("private Task Load(MyCancellationToken token) => Task.CompletedTask; public sealed class MyCancellationToken { }")]
    [InlineData("private void Save(global::Contoso.Models.CancellationToken token) { }")]
    public void ParameterOfATypeThatIsNotTheCancellationToken_IsTheCommandsParameter(
        string member)
    {
        var inputCode = ViewModel("[RelayCommand] " + member);
        const string otherCancellationToken = "namespace Contoso.Models;\r\n\r\npublic sealed class CancellationToken { }";

        AssertCompilesWithAllGenerators(inputCode, otherCancellationToken);
        Assert.DoesNotContain("CancellationToken.None", GeneratedCode(inputCode, otherCancellationToken), StringComparison.Ordinal);
    }

    /// <summary>
    /// A ParameterValue fills the method's other parameters; the token is still passed.
    /// </summary>
    /// <param name="arguments">The <c>[RelayCommand]</c> arguments: the ParameterValue and the options combined with it.</param>
    [Theory]
    [InlineData("ParameterValue = 5")]
    [InlineData("ParameterValue = 5, SupportsCancellation = true")]
    [InlineData("ParameterValue = 5, AutoSetIsBusy = true")]
    [InlineData("ParameterValue = 5, AutoSetIsBusy = true, SupportsCancellation = true")]
    [InlineData("ParameterValue = 5, ExecuteOnBackgroundThread = true")]
    [InlineData("ParameterValue = 5, ExecuteOnBackgroundThread = true, SupportsCancellation = true")]
    [InlineData("ParameterValue = 5, ExecuteOnBackgroundThread = true, AutoSetIsBusy = true")]
    [InlineData("ParameterValue = 5, ExecuteOnBackgroundThread = true, AutoSetIsBusy = true, SupportsCancellation = true")]
    public void ParameterValue_WithACancellationTokenParameter_Compiles(
        string arguments)
        => AssertCompilesWithAllGenerators(
            ViewModel($"[RelayCommand({arguments})] private Task Load(int id, CancellationToken cancellationToken) => Task.CompletedTask;"));

    [Theory]
    [InlineData("ParameterValues = [5, \"text\"]")]
    [InlineData("ParameterValues = [5, \"text\"], SupportsCancellation = true")]
    [InlineData("ParameterValues = [5, \"text\"], AutoSetIsBusy = true, SupportsCancellation = true")]
    public void ParameterValues_WithACancellationTokenParameter_Compiles(
        string arguments)
        => AssertCompilesWithAllGenerators(
            ViewModel($"[RelayCommand({arguments})] private Task Load(int id, string text, CancellationToken cancellationToken) => Task.CompletedTask;"));

    [Theory]
    [InlineData("ParameterValue = 5, SupportsCancellation = true")]
    [InlineData("ParameterValue = 5, AutoSetIsBusy = true, SupportsCancellation = true")]
    [InlineData("ParameterValue = 5, ExecuteOnBackgroundThread = true, SupportsCancellation = true")]
    public void ParameterValue_SupportsCancellation_PassesTheCommandsToken(
        string arguments)
    {
        var generatedCode = GeneratedCode(
            ViewModel($"[RelayCommand({arguments})] private Task Load(int id, CancellationToken cancellationToken) => Task.CompletedTask;"));

        Assert.Contains("Load(5, cancellationToken)", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("CancellationToken.None", generatedCode, StringComparison.Ordinal);
    }

    [Fact]
    public void ParameterValue_WithoutSupportsCancellation_PassesNoToken()
    {
        var generatedCode = GeneratedCode(
            ViewModel("[RelayCommand(ParameterValue = 5)] private Task Load(int id, CancellationToken cancellationToken) => Task.CompletedTask;"));

        Assert.Contains("Load(5, global::System.Threading.CancellationToken.None)", generatedCode, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("1.5f", "float")]
    [InlineData("0.1f", "float")]
    [InlineData("-0.25f", "float")]
    [InlineData("float.MaxValue", "float")]
    [InlineData("float.MinValue", "float")]
    [InlineData("float.Epsilon", "float")]
    [InlineData("float.NaN", "float")]
    [InlineData("float.PositiveInfinity", "float")]
    [InlineData("float.NegativeInfinity", "float")]
    [InlineData("1.5", "double")]
    [InlineData("double.MaxValue", "double")]
    [InlineData("double.Epsilon", "double")]
    [InlineData("double.NaN", "double")]
    [InlineData("double.PositiveInfinity", "double")]
    [InlineData("double.NegativeInfinity", "double")]
    public void ParameterValue_FloatingPointConstant_Compiles(
        string value,
        string parameterType)
        => AssertCompilesWithAllGenerators(
            ViewModel($"[RelayCommand(ParameterValue = {value})] private void Zoom({parameterType} value) {{ }}"));

    [Fact]
    public void ParameterValues_FloatingPointConstants_Compile()
        => AssertCompilesWithAllGenerators(
            ViewModel("[RelayCommand(ParameterValues = [1.5f, double.NaN, float.PositiveInfinity])] private void Zoom(float x, double y, float z) { }"));

    /// <summary>
    /// Passed to an object parameter, the constant must keep its type: 1.5f is a float.
    /// </summary>
    /// <param name="value">The ParameterValue as written in the attribute.</param>
    /// <param name="expectedCall">The call the generated command makes.</param>
    [Theory]
    [InlineData("1.5f", "Zoom(1.5F)")]
    [InlineData("0.1f", "Zoom(0.1F)")]
    [InlineData("2f", "Zoom(2F)")]
    [InlineData("float.NaN", "Zoom(float.NaN)")]
    [InlineData("double.NegativeInfinity", "Zoom(double.NegativeInfinity)")]
    [InlineData("2d", "Zoom(2D)")]
    public void ParameterValue_FloatingPointConstant_KeepsItsType(
        string value,
        string expectedCall)
    {
        var generatedCode = GeneratedCode(
            ViewModel($"[RelayCommand(ParameterValue = {value})] private void Zoom(object value) {{ }}"));

        Assert.Contains(expectedCall, generatedCode, StringComparison.Ordinal);
    }

    /// <summary>
    /// The cancel command only exists for methods that return a Task, so SupportsCancellation
    /// on any other method is reported and the command is generated as without it.
    /// </summary>
    /// <param name="arguments">The <c>[RelayCommand]</c> arguments, with <c>SupportsCancellation = true</c>.</param>
    /// <param name="member">The command's method, which does not return a <see cref="Task"/>.</param>
    [Theory]
    [InlineData("SupportsCancellation = true", "private void Save() { }")]
    [InlineData("SupportsCancellation = true, ExecuteOnBackgroundThread = true", "private void Save() { }")]
    [InlineData("SupportsCancellation = true, AutoSetIsBusy = true", "private void Save() { }")]
    [InlineData("SupportsCancellation = true, AutoSetIsBusy = true, ExecuteOnBackgroundThread = true", "private void Save() { }")]
    [InlineData("SupportsCancellation = true", "private void Save(string text) { }")]
    [InlineData("SupportsCancellation = true, AutoSetIsBusy = true", "private void Save(string text) { }")]
    [InlineData("SupportsCancellation = true", "private void Save(CancellationToken cancellationToken) { }")]
    [InlineData("SupportsCancellation = true, AutoSetIsBusy = true", "private void Save(CancellationToken cancellationToken) { }")]
    [InlineData("SupportsCancellation = true, ParameterValue = 1", "private void Save(int value) { }")]
    [InlineData("SupportsCancellation = true", "private Task Save() => new Task(); public sealed class Task { }")]
    public void SupportsCancellation_OnAMethodThatDoesNotReturnATask_IsReportedAndIgnored(
        string arguments,
        string member)
    {
        var inputCode = ViewModel($"[RelayCommand({arguments})] {member}");

        AssertCompilesWithAllGenerators(inputCode);

        var diagnostic = Assert.Single(GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode));
        Assert.Equal(IgnoredOptionDiagnosticId, diagnostic.Id);
        Assert.Equal("SupportsCancellation = true", LocatedText(diagnostic));
        Assert.DoesNotContain("CancelCommand", GeneratedCode(inputCode), StringComparison.Ordinal);
    }

    /// <summary>
    /// Without SupportsCancellation = true the command passes CancellationToken.None, a token that
    /// is never cancelled: an info diagnostic at the attribute says so.
    /// </summary>
    /// <param name="attribute">The attribute as written between the brackets, where the diagnostic is reported.</param>
    /// <param name="member">The asynchronous command's method, which takes a <see cref="CancellationToken"/>.</param>
    [Theory]
    [InlineData("RelayCommand", "private Task Load(CancellationToken cancellationToken) => Task.CompletedTask;")]
    [InlineData("RelayCommand(ParameterValue = 5)", "private Task Load(int id, CancellationToken cancellationToken) => Task.CompletedTask;")]
    [InlineData("RelayCommand(SupportsCancellation = false)", "private async ValueTask Load(CancellationToken cancellationToken) => await Task.Yield();")]
    [InlineData("RelayCommand(AutoSetIsBusy = true)", "private async Task<int> Load(string text, CancellationToken cancellationToken) { await Task.Yield(); return 1; }")]
    public void CancellationTokenParameter_WithoutSupportsCancellation_IsReportedAsInfo(
        string attribute,
        string member)
    {
        var inputCode = ViewModel($"[{attribute}] {member}");

        AssertCompilesWithAllGenerators(inputCode);

        var diagnostic = Assert.Single(GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode));
        Assert.Equal(TokenNeverCancelledDiagnosticId, diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Info, diagnostic.Severity);
        Assert.Equal(attribute, LocatedText(diagnostic));
    }

    [Theory]
    [InlineData("[RelayCommand(SupportsCancellation = true)] private Task Load(CancellationToken cancellationToken) => Task.CompletedTask;")]
    [InlineData("[RelayCommand] private void Save(CancellationToken cancellationToken) { }")]
    public void CancellationTokenParameter_WithSupportsCancellationOrOnASynchronousMethod_IsNotReported(
        string member)
    {
        var inputCode = ViewModel(member);

        Assert.DoesNotContain(GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode), x => x.Id == TokenNeverCancelledDiagnosticId);
    }

    [Theory]
    [InlineData("private Task Load() => Task.CompletedTask;")]
    [InlineData("private ValueTask Load() => ValueTask.CompletedTask;")]
    [InlineData("private async Task<int> Load() { await Task.Yield(); return 1; }")]
    public void SupportsCancellation_OnAMethodThatReturnsATask_IsNotReported(
        string member)
    {
        var inputCode = ViewModel($"[RelayCommand(SupportsCancellation = true)] {member}");

        AssertCompilesWithAllGenerators(inputCode);
        Assert.Empty(GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode));
    }

    /// <summary>
    /// A method that returns a type of the consumer named Task or ValueTask makes a command
    /// that is not asynchronous: only the types of System.Threading.Tasks are awaited.
    /// </summary>
    /// <param name="member">The command's method, which returns a type of the consumer named <c>Task</c> or <c>ValueTask</c>, and that type.</param>
    [Theory]
    [InlineData("private Task Save() => new Task(); public sealed class Task { }")]
    [InlineData("private Task<int> Save() => new Task<int>(); public sealed class Task<T> { }")]
    [InlineData("private ValueTask Save() => new ValueTask(); public sealed class ValueTask { }")]
    [InlineData("private ValueTask<int> Save() => new ValueTask<int>(); public sealed class ValueTask<T> { }")]
    public void MethodThatReturnsATypeOfTheConsumerNamedTask_MakesACommandThatIsNotAsynchronous(
        string member)
    {
        var inputCode = ViewModel("[RelayCommand] " + member);

        AssertCompilesWithAllGenerators(inputCode);
        Assert.Empty(GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode));
        Assert.DoesNotContain("RelayCommandAsync", GeneratedCode(inputCode), StringComparison.Ordinal);
    }

    /// <summary>
    /// A command that is not asynchronous ignores the value its method returns.
    /// </summary>
    /// <param name="arguments">The <c>[RelayCommand]</c> arguments; empty for none.</param>
    /// <param name="member">The command's method, which returns an <c>int</c>.</param>
    [Theory]
    [InlineData("", "private int Save() => 1;")]
    [InlineData("", "private int Save(int value) => value;")]
    [InlineData("", "private int Save(int value, string text) => value;")]
    [InlineData("CanExecute = nameof(CanSave)", "private int Save() => 1;")]
    [InlineData("CanExecute = nameof(CanSave)", "private int Save(int value) => value;")]
    [InlineData("ExecuteOnBackgroundThread = true", "private int Save() => 1;")]
    [InlineData("AutoSetIsBusy = true", "private int Save(int value) => value;")]
    public void MethodThatReturnsAValue_MakesACommandThatCompiles(
        string arguments,
        string member)
    {
        var inputCode = ViewModel($"private bool CanSave() => true; [RelayCommand({arguments})] {member}");

        AssertCompilesWithAllGenerators(inputCode);
        Assert.Empty(GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode));
    }

    [Fact]
    public void MethodThatReturnsAValue_InAControl_MakesACommandThatCompiles()
        => AssertCompilesWithAllGenerators(
            "namespace Contoso.App;\r\n\r\npublic partial class ShapeControl : global::Avalonia.Controls.UserControl { [RelayCommand] private int Save() => 1; [RelayCommand] private int Load(int value) => value; }");

    /// <summary>
    /// A CanExecute method without parameters is called without the command's parameter.
    /// </summary>
    /// <param name="arguments">More <c>[RelayCommand]</c> arguments after CanExecute; empty for none.</param>
    /// <param name="member">The command's method, which takes parameters.</param>
    [Theory]
    [InlineData("", "private void Save(string text) { }")]
    [InlineData("InvertCanExecute = true", "private void Save(string text) { }")]
    [InlineData("", "private Task Save(string text) => Task.CompletedTask;")]
    [InlineData("InvertCanExecute = true", "private Task Save(string text) => Task.CompletedTask;")]
    [InlineData("", "private void Save(string text, int count) { }")]
    [InlineData("InvertCanExecute = true", "private void Save(string text, int count) { }")]
    [InlineData("SupportsCancellation = true", "private Task Save(string text, CancellationToken cancellationToken) => Task.CompletedTask;")]
    [InlineData("AutoSetIsBusy = true", "private Task Save(string text) => Task.CompletedTask;")]
    [InlineData("ParameterValue = \"text\"", "private void Save(string text) { }")]
    [InlineData("ParameterValue = \"text\", InvertCanExecute = true", "private void Save(string text) { }")]
    public void CanExecute_MethodWithoutParameters_OnACommandWithParameters_Compiles(
        string arguments,
        string member)
        => AssertCompilesWithAllGenerators(
            ViewModel($"[RelayCommand(CanExecute = nameof(CanSave){AndMore(arguments)})] {member} private bool CanSave() => true;"));

    [Fact]
    public void CanExecute_MethodWithoutParametersInABaseClass_OnACommandWithAParameter_Compiles()
        => AssertCompilesWithAllGenerators(
            """
            namespace Contoso.App;

            public class ShapeViewModelBase : ViewModelBase
            {
                protected bool CanSave() => true;
            }

            public partial class ShapeViewModel : ShapeViewModelBase
            {
                [RelayCommand(CanExecute = nameof(CanSave))]
                private void Save(string text) { }
            }
            """);

    [Fact]
    public void CanExecute_WithAnOverloadThatTakesTheParameter_UsesThatOverload()
    {
        var inputCode = ViewModel(
            "[RelayCommand(CanExecute = nameof(CanSave))] private void Save(string text) { } private bool CanSave() => true; private bool CanSave(string text) => text.Length > 0;");

        AssertCompilesWithAllGenerators(inputCode);
        Assert.DoesNotContain("CanSave()", GeneratedCode(inputCode), StringComparison.Ordinal);
    }

    /// <summary>
    /// A bool field named by CanExecute is read, as a property is.
    /// </summary>
    /// <param name="arguments">More <c>[RelayCommand]</c> arguments after CanExecute; empty for none.</param>
    /// <param name="member">The command's method, with or without parameters.</param>
    [Theory]
    [InlineData("", "private void Save() { }")]
    [InlineData("InvertCanExecute = true", "private void Save() { }")]
    [InlineData("", "private void Save(string text) { }")]
    [InlineData("", "private void Save(string text, int count) { }")]
    [InlineData("", "private Task Save() => Task.CompletedTask;")]
    [InlineData("AutoSetIsBusy = true", "private Task Save() => Task.CompletedTask;")]
    [InlineData("ParameterValue = \"text\"", "private void Save(string text) { }")]
    public void CanExecute_BoolField_Compiles(
        string arguments,
        string member)
        => AssertCompilesWithAllGenerators(
            ViewModel($"[RelayCommand(CanExecute = nameof(canSave){AndMore(arguments)})] {member} private bool canSave = true;"));

    [Theory]
    [InlineData("protected bool canSave = true;")]
    [InlineData("protected static bool canSave = true;")]
    public void CanExecute_BoolFieldInABaseClass_Compiles(string field)
        => AssertCompilesWithAllGenerators(
            $$"""
              namespace Contoso.App;

              public class ShapeViewModelBase : ViewModelBase
              {
                  {{field}}
              }

              public partial class ShapeViewModel : ShapeViewModelBase
              {
                  [RelayCommand(CanExecute = nameof(canSave))]
                  private void Save() { }
              }
              """);

    /// <summary>
    /// A CanExecute that names only members of a base class the class cannot use has no effect:
    /// it is reported, and the command is generated without it.
    /// </summary>
    /// <param name="member">The private member <c>canSave</c> of the base class.</param>
    [Theory]
    [InlineData("private bool canSave = true;")]
    [InlineData("private bool canSave() => true;")]
    [InlineData("[ObservableProperty] private bool canSave;")]
    public void CanExecute_PrivateMemberOfABaseClass_IsReportedAndIgnored(
        string member)
    {
        var inputCode =
            $$"""
              namespace Contoso.App;

              public partial class ShapeViewModelBase : ViewModelBase
              {
                  {{member}}
              }

              public partial class ShapeViewModel : ShapeViewModelBase
              {
                  [RelayCommand(CanExecute = "canSave")]
                  private void Save() { }
              }
              """;

        AssertCompilesWithAllGenerators(inputCode);

        var diagnostic = Assert.Single(GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode));
        Assert.Equal(IgnoredOptionDiagnosticId, diagnostic.Id);
        Assert.Equal("CanExecute = \"canSave\"", LocatedText(diagnostic));

        Assert.DoesNotContain("canSave", SaveCommandExpression(GeneratedCode(inputCode)), StringComparison.Ordinal);
    }

    /// <summary>
    /// A member the class can use is called, also when a base class has a private one of that name.
    /// </summary>
    /// <param name="grandBaseMember">A member of the base class's base class; empty for none.</param>
    /// <param name="baseMember">A member of the base class, which the class can use unless it is private.</param>
    /// <param name="member">A member of the class itself; empty for none.</param>
    /// <param name="canExecute">The member name given to CanExecute.</param>
    /// <param name="expectedCanExecute">How the generated command uses that member, at the end of its expression.</param>
    [Theory]
    [InlineData("", "private bool canSave = true;", "private bool canSave() => true;", "canSave", " canSave")]
    [InlineData("", "[ObservableProperty] private bool canSave;", "", "CanSave", "() => CanSave")]
    [InlineData("private bool CanSave() => true;", "[ObservableProperty] private bool canSave;", "", "CanSave", "() => CanSave")]
    [InlineData("", "private protected bool canSave = true;", "", "canSave", "() => canSave")]
    [InlineData("", "internal bool canSave = true;", "", "canSave", "() => canSave")]
    public void CanExecute_MemberTheClassCanUse_IsNotReported(
        string grandBaseMember,
        string baseMember,
        string member,
        string canExecute,
        string expectedCanExecute)
    {
        var inputCode =
            $$"""
              namespace Contoso.App;

              public partial class ShapeViewModelGrandBase : ViewModelBase
              {
                  {{grandBaseMember}}
              }

              public partial class ShapeViewModelBase : ShapeViewModelGrandBase
              {
                  {{baseMember}}
              }

              public partial class ShapeViewModel : ShapeViewModelBase
              {
                  {{member}}

                  [RelayCommand(CanExecute = "{{canExecute}}")]
                  private void Save() { }
              }
              """;

        AssertCompilesWithAllGenerators(inputCode);
        Assert.Empty(GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode));
        Assert.EndsWith(expectedCanExecute + ")", SaveCommandExpression(GeneratedCode(inputCode)), StringComparison.Ordinal);
    }

    /// <summary>
    /// A delegate field is passed on as the CanExecute delegate, as before.
    /// </summary>
    /// <param name="field">The delegate field <c>canSave</c> that CanExecute names.</param>
    /// <param name="member">The command's method, which takes the parameters the delegate takes.</param>
    [Theory]
    [InlineData("private readonly Func<bool> canSave = () => true;", "private void Save() { }")]
    [InlineData("private readonly Func<string, bool> canSave = text => text.Length > 0;", "private void Save(string text) { }")]
    public void CanExecute_DelegateField_Compiles(
        string field,
        string member)
        => AssertCompilesWithAllGenerators(
            ViewModel($"[RelayCommand(CanExecute = nameof(canSave))] {member} {field}"));

    [Theory]
    [InlineData("private Task Load(CancellationToken cancellationToken, int id) => Task.CompletedTask;")]
    [InlineData("private Task Load(CancellationToken first, CancellationToken second) => Task.CompletedTask;")]
    [InlineData("private void Load(ref int value) { }")]
    [InlineData("private void Load(out int value) { value = 0; }")]
    [InlineData("private void Load(in int value) { }")]
    [InlineData("private void Load<T>(T value) { }")]
    [InlineData("private void Load<T>() { }")]
    public void UnsupportedSignature_IsReportedAndNoCommandIsGenerated(
        string member)
    {
        var inputCode = ViewModel($"[RelayCommand] {member}");

        AssertCompilesWithAllGenerators(inputCode);

        var diagnostic = Assert.Single(GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode));
        Assert.Equal(UnsupportedSignatureDiagnosticId, diagnostic.Id);
        Assert.Equal("Load", LocatedText(diagnostic));
        Assert.DoesNotContain("LoadCommand", GeneratedCode(inputCode), StringComparison.Ordinal);
    }

    [Fact]
    public void UnsupportedSignature_InAControl_IsReportedOnceAndNoCommandIsGenerated()
    {
        const string inputCode =
            """
            namespace Contoso.App;

            public partial class ShapeControl : global::Avalonia.Controls.UserControl
            {
                [RelayCommand]
                private void Load<T>(T value) { }

                [RelayCommand]
                private void Save() { }
            }
            """;

        AssertCompilesWithAllGenerators(inputCode);

        var diagnostic = Assert.Single(GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode));
        Assert.Equal(UnsupportedSignatureDiagnosticId, diagnostic.Id);
        Assert.Equal("Load", LocatedText(diagnostic));

        var generatedCode = GeneratedCode(inputCode);
        Assert.DoesNotContain("LoadCommand", generatedCode, StringComparison.Ordinal);
        Assert.Contains("SaveCommand", generatedCode, StringComparison.Ordinal);
    }

    [Fact]
    public void SupportedSignatures_AreNotReported()
    {
        var inputCode = ViewModel(
            """
            [RelayCommand] private void Save() { }
                [RelayCommand] private void Rename(string text) { }
                [RelayCommand] private Task Load(int id, CancellationToken cancellationToken) => Task.CompletedTask;
                [RelayCommand] private Task Refresh(CancellationToken cancellationToken) => Task.CompletedTask;
                [RelayCommand] private void Add(params int[] values) { }
                [RelayCommand] private void Remove(int index = 0) { }
            """);

        AssertCompilesWithAllGenerators(inputCode);

        // Load and Refresh only get the info that their token is never cancelled.
        var diagnostics = GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode);
        Assert.Equal(2, diagnostics.Count);
        Assert.All(diagnostics, x => Assert.Equal(TokenNeverCancelledDiagnosticId, x.Id));
    }
}