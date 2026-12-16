namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// [RelayCommand] arguments the generated code cannot use: a CanExecute of no usable member, ParameterValue(s) that
/// do not fit the method, and a name that gives no identifier or that the class declares. Each is reported at the
/// argument, and the command is generated without it, so the generated code compiles.
/// </summary>
public sealed class ViewModelGeneratorTests_RelayCommand_Arguments : GeneratorTestBase
{
    private const string IgnoredOptionDiagnosticId = "AtcXamlToolkit0013";
    private const string CanExecuteNotUsableDiagnosticId = "AtcXamlToolkit0034";
    private const string ParameterValuesNotUsableDiagnosticId = "AtcXamlToolkit0035";
    private const string CommandNameNotUsableDiagnosticId = "AtcXamlToolkit0036";
    private const string AsyncVoidDiagnosticId = "AtcXamlToolkit0037";

    private static string ViewModel(string members)
        => $$"""
             namespace Contoso.App;

             public partial class ShapeViewModel : ViewModelBase
             {
                 {{members}}
             }
             """;

    /// <summary>
    /// A method that takes a CancellationToken gets SupportsCancellation, so its command passes its own token
    /// (without it, AtcXamlToolkit0027 notes that the token is never cancelled).
    /// </summary>
    private static string Command(
        string arguments,
        string method)
        => method?.Contains("CancellationToken", StringComparison.Ordinal) == true
            ? $"[RelayCommand({arguments}, SupportsCancellation = true)] {method}"
            : $"[RelayCommand({arguments})] {method}";

    private static string GeneratedCode(params string[] inputCodes)
        => string.Join(Environment.NewLine, GetSourcesGeneratedForAvaloniaConsumer(inputCodes));

    /// <summary>
    /// The expression that creates SaveCommand, which can span lines.
    /// </summary>
    private static string CommandExpression(
        string generatedCode,
        string commandName = "SaveCommand")
    {
        var start = generatedCode.IndexOf($" {commandName} => ", StringComparison.Ordinal);
        Assert.True(start >= 0, $"{commandName} is not generated.");
        return generatedCode[start..generatedCode.IndexOf(';', start)];
    }

    private static string LocatedText(Diagnostic diagnostic)
        => diagnostic.Location.SourceTree!.GetText().ToString(diagnostic.Location.SourceSpan);

    private static string Message(Diagnostic diagnostic)
        => diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// A bare name is a method group, the last argument of the command; anything else is found in the expression.
    /// </summary>
    private static void AssertCanExecute(
        string expected,
        string commandExpression)
    {
        if (SyntaxFacts.IsValidIdentifier(expected))
        {
            Assert.EndsWith(" " + expected + ")", commandExpression, StringComparison.Ordinal);
            Assert.DoesNotContain("=> " + expected, commandExpression, StringComparison.Ordinal);
        }
        else
        {
            Assert.Contains(expected, commandExpression, StringComparison.Ordinal);
        }
    }

    private static Diagnostic SingleDiagnostic(
        string inputCode,
        string diagnosticId)
    {
        var diagnostic = Assert.Single(GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode));
        Assert.Equal(diagnosticId, diagnostic.Id);
        return diagnostic;
    }

    [Theory]
    [InlineData("private void Save() { }", "", "'ShapeViewModel' has no property, field or method named 'CanSave'")]
    [InlineData("private void Save() { }", "private int CanSave() => 1;", "'CanSave' returns 'int', not bool")]
    [InlineData("private void Save() { }", "private void CanSave() { }", "'CanSave' returns nothing, not bool")]
    [InlineData("private void Save() { }", "private Task<bool> CanSave() => Task.FromResult(true);", "'CanSave' returns 'System.Threading.Tasks.Task<bool>', not bool")]
    [InlineData("private void Save() { }", "private bool CanSave(int value) => true;", "no method 'CanSave' takes no arguments")]
    [InlineData("private void Save(string text) { }", "private bool CanSave(int value) => true;", "no method 'CanSave' takes the command's parameter of type 'string'")]
    [InlineData("private void Save(int id, string text) { }", "private bool CanSave(string text, int id) => true;", "no method 'CanSave' takes the command's parameters (int, string)")]
    [InlineData("private Task Save(CancellationToken cancellationToken) => Task.CompletedTask;", "private bool CanSave(CancellationToken cancellationToken) => true;", "no method 'CanSave' takes no arguments")]
    [InlineData("private void Save() { }", "private bool CanSave<T>() => true;", "'CanSave' is generic, and the command passes nothing to infer its type arguments from")]
    [InlineData("private void Save() { }", "private int CanSave => 1;", "'CanSave' is of type 'int', not bool")]
    [InlineData("private void Save() { }", "private bool? CanSave => true;", "'CanSave' is of type 'bool?', not bool")]
    [InlineData("private void Save() { }", "[ObservableProperty] private bool? canSave;", "'CanSave' is of type 'bool?', not bool")]
    [InlineData("private void Save() { }", "private bool CanSave { set { } }", "'CanSave' has no get accessor 'ShapeViewModel' can use")]
    [InlineData("private void Save() { }", "private readonly int CanSave = 1;", "'CanSave' is a field of type 'int', not bool")]
    [InlineData("private void Save() { }", "private sealed class CanSave { }", "'CanSave' is a type, not a property, field or method that gives a bool")]
    [InlineData("private void Save() { }", "public event EventHandler? CanSave;", "'CanSave' is an event, not a property, field or method that gives a bool")]
    public void CanExecute_ThatCannotBeUsed_IsReportedAndLeftOut(
        string method,
        string member,
        string reason)
    {
        var inputCode = ViewModel($"{Command("CanExecute = \"CanSave\"", method)} {member}");

        AssertCompilesWithAllGenerators(inputCode);

        var diagnostic = SingleDiagnostic(inputCode, CanExecuteNotUsableDiagnosticId);
        Assert.Equal("CanExecute = \"CanSave\"", LocatedText(diagnostic));
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Contains(reason, Message(diagnostic), StringComparison.Ordinal);

        Assert.DoesNotContain("CanSave", CommandExpression(GeneratedCode(inputCode)), StringComparison.Ordinal);
    }

    /// <summary>
    /// CanExecute is called with the fixed values the command passes to its method.
    /// </summary>
    [Fact]
    public void CanExecute_ThatDoesNotTakeTheParameterValue_IsReportedAndLeftOut()
    {
        var inputCode = ViewModel("[RelayCommand(CanExecute = \"CanSave\", ParameterValue = 5)] private void Save(int id) { } private bool CanSave(string text) => true;");

        AssertCompilesWithAllGenerators(inputCode);

        var diagnostic = SingleDiagnostic(inputCode, CanExecuteNotUsableDiagnosticId);
        Assert.Equal("CanExecute = \"CanSave\"", LocatedText(diagnostic));
        Assert.Contains("no method 'CanSave' takes the value (5)", Message(diagnostic), StringComparison.Ordinal);
        Assert.DoesNotContain("CanSave", CommandExpression(GeneratedCode(inputCode)), StringComparison.Ordinal);
    }

    [Fact]
    public void CanExecute_ThatCannotBeUsed_InAControl_IsReportedOnceAndLeftOut()
    {
        const string inputCode =
            """
            namespace Contoso.App;

            public partial class ShapeControl : global::Avalonia.Controls.UserControl
            {
                [RelayCommand(CanExecute = "CanSave")]
                private void Save() { }
            }
            """;

        AssertCompilesWithAllGenerators(inputCode);

        var diagnostic = SingleDiagnostic(inputCode, CanExecuteNotUsableDiagnosticId);
        Assert.Equal("CanExecute = \"CanSave\"", LocatedText(diagnostic));
        Assert.DoesNotContain("CanSave", CommandExpression(GeneratedCode(inputCode)), StringComparison.Ordinal);
    }

    /// <summary>
    /// The CanExecute method is called in a lambda where its parameters or result convert from the command's,
    /// and passed as a method group where they are exactly the command's.
    /// </summary>
    /// <param name="method">The command's method <c>Save</c>, whose parameters CanSave is matched against.</param>
    /// <param name="member">The member <c>CanSave</c> that CanExecute names, or the field it is generated from.</param>
    /// <param name="expectedCanExecute">The CanExecute the generated command passes: a bare name for a method group, else a lambda.</param>
    [Theory]
    [InlineData("private void Save(string text) { }", "private bool CanSave() => true;", "_ => CanSave()")]
    [InlineData("private void Save(string text) { }", "private bool CanSave(string text) => true;", "CanSave")]
    [InlineData("private void Save(string text) { }", "private static bool CanSave(string text) => true;", "CanSave")]
    [InlineData("private void Save(string text) { }", "private bool CanSave() => true; private bool CanSave(string text) => true;", "CanSave")]
    [InlineData("private void Save(string text) { }", "private bool CanSave(object value) => true;", "x => CanSave(x)")]
    [InlineData("private void Save(int id) { }", "private bool CanSave(long id) => true;", "x => CanSave(x)")]
    [InlineData("private void Save(int id) { }", "private bool CanSave(int? id) => true;", "x => CanSave(x)")]
    [InlineData("private void Save(int id, int count) { }", "private bool CanSave(long id, long count) => true;", "x => CanSave(x.Item1, x.Item2)")]
    [InlineData("private void Save(string text) { }", "private bool CanSave<T>(T value) => true;", "x => CanSave(x)")]
    [InlineData("private void Save(string text) { }", "private bool CanSave(string text, int limit = 3) => true;", "x => CanSave(x)")]
    [InlineData("private void Save() { }", "private bool CanSave(int limit = 3) => true;", "() => CanSave()")]
    [InlineData("private void Save() { }", "private bool CanSave() => true;", "CanSave")]
    [InlineData("private Task Save(CancellationToken cancellationToken) => Task.CompletedTask;", "private bool CanSave() => true;", "CanSave")]
    [InlineData("private void Save() { }", "private bool CanSave => true;", "() => CanSave")]
    [InlineData("private void Save() { }", "[ObservableProperty] private bool canSave;", "() => CanSave")]
    [InlineData("private void Save() { }", "[ObservableProperty] public partial bool CanSave { get; set; }", "() => CanSave")]
    [InlineData("private void Save() { }", "private readonly Func<bool> CanSave = () => true;", "CanSave")]
    public void CanExecute_ThatCanBeUsed_IsNotReported(
        string method,
        string member,
        string expectedCanExecute)
    {
        var inputCode = ViewModel($"{Command("CanExecute = \"CanSave\"", method)} {member}");

        AssertCompilesWithAllGenerators(inputCode);
        Assert.Empty(GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode));

        AssertCanExecute(expectedCanExecute, CommandExpression(GeneratedCode(inputCode)));
    }

    [Theory]
    [InlineData("private void Save(int id) { }", "private bool CanSave(long id) => true;")]
    [InlineData("private void Save(string text) { }", "private bool CanSave() => true;")]
    [InlineData("private void Save() { }", "private bool CanSave(int limit = 3) => true;")]
    [InlineData("private void Save() { }", "[ObservableProperty] private bool canSave;")]
    public void CanExecute_Inverted_ThatCanBeUsed_IsNotReported(
        string method,
        string member)
    {
        var inputCode = ViewModel($"{Command("CanExecute = \"CanSave\", InvertCanExecute = true", method)} {member}");

        AssertCompilesWithAllGenerators(inputCode);
        Assert.Empty(GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode));
        Assert.Contains("!CanSave", CommandExpression(GeneratedCode(inputCode)), StringComparison.Ordinal);
    }

    /// <summary>
    /// A property another generator adds is not in the compilation, but its type is known where it comes from.
    /// </summary>
    [Fact]
    public void CanExecute_ObservablePropertyOfABaseClass_IsNotReported()
    {
        const string inputCode =
            """
            namespace Contoso.App;

            public partial class ShapeViewModelBase : ViewModelBase
            {
                [ObservableProperty]
                private bool canSave;
            }

            public partial class ShapeViewModel : ShapeViewModelBase
            {
                [RelayCommand(CanExecute = "CanSave")]
                private void Save() { }
            }
            """;

        AssertCompilesWithAllGenerators(inputCode);
        Assert.Empty(GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode));
        Assert.Contains("() => CanSave", CommandExpression(GeneratedCode(inputCode)), StringComparison.Ordinal);
    }

    /// <summary>
    /// A property another of the toolkit's generators adds, here the CLR property of a styled property, is not in
    /// the compilation the generators look at; it is taken as a property, unchecked.
    /// </summary>
    [Fact]
    public void CanExecute_PropertyOfAStyledProperty_IsNotReported()
    {
        const string inputCode =
            """
            using Atc.XamlToolkit.Controls.Attributes;

            namespace Contoso.App;

            public partial class ShapeControl : global::Avalonia.Controls.UserControl
            {
                [StyledProperty]
                private bool isEditable;

                [RelayCommand(CanExecute = "IsEditable")]
                private void Save() { }
            }
            """;

        AssertCompilesWithAllGenerators(inputCode);
        Assert.Empty(GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode));
        Assert.Contains("() => IsEditable", CommandExpression(GeneratedCode(inputCode)), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("public bool IsReady { get; set; }", "IsReady", "() => IsReady")]
    [InlineData("public string Title { get; set; } = \"\"; public bool CanRun() => true;", "CanRun", "CanRun")]
    [InlineData("public string Title { get; set; } = \"\"; public bool CanRun(int limit = 3) => true;", "CanRun", "() => CanRun()")]
    public void CanExecute_MemberOfTheWrappedDto_IsNotReported(
        string dtoMembers,
        string canExecute,
        string expectedCanExecute)
    {
        var inputCode =
            $$"""
              namespace Contoso.App;

              public class Job
              {
                  {{dtoMembers}}
              }

              [ObservableDtoViewModel(typeof(Job))]
              public partial class JobViewModel : ViewModelBase
              {
                  [RelayCommand(CanExecute = "{{canExecute}}")]
                  private void Run() { }
              }
              """;

        AssertCompilesWithAllGenerators(inputCode);
        Assert.Empty(GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode));
        AssertCanExecute(expectedCanExecute, CommandExpression(GeneratedCode(inputCode), "RunCommand"));
    }

    [Fact]
    public void CanExecute_PropertyOfTheWrappedDtoThatIsNotABool_IsReportedAndLeftOut()
    {
        const string inputCode =
            """
            namespace Contoso.App;

            public class Job
            {
                public bool? IsReady { get; set; }
            }

            [ObservableDtoViewModel(typeof(Job))]
            public partial class JobViewModel : ViewModelBase
            {
                [RelayCommand(CanExecute = "IsReady")]
                private void Run() { }
            }
            """;

        AssertCompilesWithAllGenerators(inputCode);

        var diagnostic = SingleDiagnostic(inputCode, CanExecuteNotUsableDiagnosticId);
        Assert.Contains("'IsReady' is of type 'bool?', not bool", Message(diagnostic), StringComparison.Ordinal);
        Assert.DoesNotContain("IsReady", CommandExpression(GeneratedCode(inputCode), "RunCommand"), StringComparison.Ordinal);
    }

    [Fact]
    public void CanExecute_Empty_IsReportedAsHavingNoEffect()
    {
        var inputCode = ViewModel("[RelayCommand(CanExecute = \"\")] private void Save() { }");

        AssertCompilesWithAllGenerators(inputCode);

        var diagnostic = SingleDiagnostic(inputCode, IgnoredOptionDiagnosticId);
        Assert.Equal("CanExecute = \"\"", LocatedText(diagnostic));
        Assert.Contains("it is empty, so it names no member", Message(diagnostic), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("InvertCanExecute = true")]
    [InlineData("CanExecute = null, InvertCanExecute = true")]
    public void InvertCanExecute_WithoutCanExecute_IsReportedAsHavingNoEffect(
        string arguments)
    {
        var inputCode = ViewModel($"[RelayCommand({arguments})] private void Save() {{ }}");

        AssertCompilesWithAllGenerators(inputCode);

        var diagnostic = SingleDiagnostic(inputCode, IgnoredOptionDiagnosticId);
        Assert.Equal("InvertCanExecute = true", LocatedText(diagnostic));
        Assert.Contains("no CanExecute is given, so there is nothing to invert", Message(diagnostic), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("ParameterValue = \"x\"", "private void Save(int id) { }", "the value \"x\" cannot be passed to the parameter 'id' of type 'int'")]
    [InlineData("ParameterValue = null", "private void Save(int id) { }", "the value null cannot be passed to the parameter 'id' of type 'int'")]
    [InlineData("ParameterValue = 1.5", "private void Save(float scale) { }", "cannot be passed to the parameter 'scale' of type 'float'")]
    [InlineData("ParameterValue = 300", "private void Save(byte level) { }", "the value 300 cannot be passed to the parameter 'level' of type 'byte'")]
    [InlineData("ParameterValue = -1", "private void Save(uint id) { }", "the value -1 cannot be passed to the parameter 'id' of type 'uint'")]
    [InlineData("ParameterValues = [1, \"x\"]", "private void Save(int id, int count) { }", "the value \"x\" cannot be passed to the parameter 'count' of type 'int'")]
    [InlineData("ParameterValue = 1", "private void Save() { }", "'Save' takes no parameters")]
    [InlineData("ParameterValue = 1", "private Task Save(CancellationToken cancellationToken) => Task.CompletedTask;", "'Save' takes no parameters but its CancellationToken")]
    [InlineData("ParameterValues = [1, 2]", "private void Save(int id) { }", "'Save' takes 1 parameter, and 2 values are given")]
    [InlineData("ParameterValues = [1]", "private void Save(int id, int count) { }", "'Save' takes 2 parameters without a default value, and 1 value is given")]
    [InlineData("ParameterValue = 1", "private Task Save(int id, int count = 2, CancellationToken cancellationToken = default) => Task.CompletedTask;", "'Save' takes 2 parameters before its CancellationToken, and the command passes the token after the values, so it needs 2 values, not 1")]
    public void ParameterValues_ThatDoNotFitTheMethod_AreReportedAndLeftOut(
        string argument,
        string method,
        string reason)
    {
        var inputCode = ViewModel(Command(argument, method));

        AssertCompilesWithAllGenerators(inputCode);

        var diagnostic = SingleDiagnostic(inputCode, ParameterValuesNotUsableDiagnosticId);
        Assert.Equal(argument, LocatedText(diagnostic));
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Contains(reason, Message(diagnostic), StringComparison.Ordinal);
    }

    /// <summary>
    /// A value is checked as the generated code writes it: (byte)1 and 1L are the int constant 1, and an int constant
    /// converts to a smaller type, an enum (0) or a nullable type when it fits.
    /// </summary>
    /// <param name="argument">The ParameterValue or ParameterValues argument as written in the attribute.</param>
    /// <param name="method">The command's method <c>Save</c>, whose parameters the values fit.</param>
    [Theory]
    [InlineData("ParameterValue = (byte)1", "private void Save(sbyte level) { }")]
    [InlineData("ParameterValue = 1L", "private void Save(int id) { }")]
    [InlineData("ParameterValue = 255", "private void Save(byte level) { }")]
    [InlineData("ParameterValue = 1", "private void Save(byte? level) { }")]
    [InlineData("ParameterValue = 0", "private void Save(Shape shape) { }")]
    [InlineData("ParameterValue = Shape.Square", "private void Save(Shape shape) { }")]
    [InlineData("ParameterValue = 'a'", "private void Save(int code) { }")]
    [InlineData("ParameterValue = 3000000000", "private void Save(long id) { }")]
    [InlineData("ParameterValue = 1f", "private void Save(double scale) { }")]
    [InlineData("ParameterValue = 1", "private void Save(object value) { }")]
    [InlineData("ParameterValue = \"x\"", "private void Save(object value) { }")]
    [InlineData("ParameterValue = null", "private void Save(string? text) { }")]
    [InlineData("ParameterValue = null", "private void Save(int? id) { }")]
    [InlineData("ParameterValue = typeof(string)", "private void Save(Type type) { }")]
    [InlineData("ParameterValue = 1", "private void Save(int id, int count = 2) { }")]
    [InlineData("ParameterValues = [1, 2, 3]", "private void Save(params int[] ids) { }")]
    [InlineData("ParameterValue = 1", "private Task Save(int id, CancellationToken cancellationToken) => Task.CompletedTask;")]
    public void ParameterValues_ThatFitTheMethod_AreNotReported(
        string argument,
        string method)
    {
        var inputCode = ViewModel($"{Command(argument, method)} public enum Shape {{ Circle, Square }}");

        AssertCompilesWithAllGenerators(inputCode);
        Assert.Empty(GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode));
    }

    [Theory]
    [InlineData("\"Save item\"")]
    [InlineData("\"2Save\"")]
    [InlineData("\"Save-item\"")]
    public void Name_ThatGivesNoIdentifier_IsReportedAndTheMethodNameIsUsed(
        string name)
    {
        var inputCode = ViewModel($"[RelayCommand({name})] private void Save() {{ }}");

        AssertCompilesWithAllGenerators(inputCode);

        var diagnostic = SingleDiagnostic(inputCode, CommandNameNotUsableDiagnosticId);
        Assert.Equal(name, LocatedText(diagnostic));
        Assert.Contains("so the command is named 'SaveCommand', after the method", Message(diagnostic), StringComparison.Ordinal);
        Assert.NotEmpty(CommandExpression(GeneratedCode(inputCode)));
    }

    [Theory]
    [InlineData("[RelayCommand]", "public IRelayCommand SaveCommand { get; } = new RelayCommand(() => { });", "RelayCommand")]
    [InlineData("[RelayCommand]", "private void SaveCommand(int id) { }", "RelayCommand")]
    [InlineData("[RelayCommand(\"Store\")]", "private readonly string StoreCommand = \"\";", "\"Store\"")]
    public void Name_ThatTheClassDeclares_IsReportedAndNoCommandIsGenerated(
        string attribute,
        string member,
        string locatedText)
    {
        var inputCode = ViewModel($"{attribute} private void Save() {{ }} {member}");

        AssertCompilesWithAllGenerators(inputCode);

        var diagnostic = SingleDiagnostic(inputCode, CommandNameNotUsableDiagnosticId);
        Assert.Equal(locatedText, LocatedText(diagnostic));
        Assert.Contains("so no command is generated", Message(diagnostic), StringComparison.Ordinal);
        Assert.DoesNotContain("global::Atc.XamlToolkit.Command.RelayCommand(", GeneratedCode(inputCode), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("public void CancelSave() { }")]
    [InlineData("public IRelayCommand? SaveCancelCommand { get; }")]
    public void CancellationName_ThatTheClassDeclares_IsReportedAndTheCommandIsGeneratedWithoutCancellation(
        string member)
    {
        var inputCode = ViewModel($"[RelayCommand(SupportsCancellation = true)] private Task Save(CancellationToken cancellationToken) => Task.CompletedTask; {member}");

        AssertCompilesWithAllGenerators(inputCode);

        var diagnostic = SingleDiagnostic(inputCode, CommandNameNotUsableDiagnosticId);
        Assert.Equal("RelayCommand(SupportsCancellation = true)", LocatedText(diagnostic));
        Assert.Contains("so the command is generated without cancellation", Message(diagnostic), StringComparison.Ordinal);

        var generatedCode = GeneratedCode(inputCode);
        Assert.NotEmpty(CommandExpression(generatedCode));
        Assert.DoesNotContain("SaveCancelCommand =>", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("void CancelSave()", generatedCode, StringComparison.Ordinal);
    }

    /// <summary>
    /// An overload of the cancel method with parameters does not clash with it.
    /// </summary>
    [Fact]
    public void CancelMethodOverloadWithParameters_IsNotReported()
    {
        var inputCode = ViewModel("[RelayCommand(SupportsCancellation = true)] private Task Save(CancellationToken cancellationToken) => Task.CompletedTask; public void CancelSave(int reason) { }");

        AssertCompilesWithAllGenerators(inputCode);
        Assert.Empty(GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode));
        Assert.Contains("void CancelSave()", GeneratedCode(inputCode), StringComparison.Ordinal);
    }

    /// <summary>
    /// The backing fields and the ValueTask adapter are not seen from outside, so a name the class has gets a number.
    /// </summary>
    /// <param name="methods">The <c>[RelayCommand]</c> methods of the view model.</param>
    /// <param name="member">A member of the view model with the name of a private member the generator adds.</param>
    /// <param name="expected">The text of the generated code that uses the numbered name.</param>
    [Theory]
    [InlineData("[RelayCommand] private void Save() { }", "private int saveCommand;", "saveCommand2 ??=")]
    [InlineData("[RelayCommand] private ValueTask Save() => ValueTask.CompletedTask;", "private Task SaveAsTask() => Task.CompletedTask;", "SaveAsTask2()")]
    [InlineData("[RelayCommand(\"SaveOne\")] private ValueTask Save(int id) => ValueTask.CompletedTask; [RelayCommand] private ValueTask Save() => ValueTask.CompletedTask;", "private int SaveAsTask;", "SaveAsTask2(int id)")]
    public void GeneratedPrivateName_ThatTheClassHas_GetsANumber(
        string methods,
        string member,
        string expected)
    {
        var inputCode = ViewModel($"{methods} {member}");

        AssertCompilesWithAllGenerators(inputCode);
        Assert.Empty(GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode));
        Assert.Contains(expected, GeneratedCode(inputCode), StringComparison.Ordinal);
    }

    /// <summary>
    /// The cancel command is the async command's own, so the class needs no field for it, and a member named as such a
    /// field would be is left alone.
    /// </summary>
    [Fact]
    public void CancelCommand_HasNoBackingField_SoAMemberNamedLikeOneIsLeftAlone()
    {
        var inputCode = ViewModel("[RelayCommand(SupportsCancellation = true)] private Task Save(CancellationToken cancellationToken) => Task.CompletedTask; private int saveCancelCommand;");

        AssertCompilesWithAllGenerators(inputCode);
        Assert.Empty(GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode));
        var generatedCode = GeneratedCode(inputCode);
        Assert.Contains("SaveCancelCommand => SaveCommand.CancelCommand;", generatedCode, StringComparison.Ordinal);
        Assert.DoesNotContain("saveCancelCommand", generatedCode, StringComparison.Ordinal);
    }

    /// <summary>
    /// A field of a base class the class can use would be hidden, which is a warning in the generated code.
    /// </summary>
    [Fact]
    public void GeneratedFieldName_ThatABaseClassUses_GetsANumber()
    {
        const string inputCode =
            """
            namespace Contoso.App;

            public partial class ShapeViewModelBase : ViewModelBase
            {
                protected int saveCommand;
            }

            public partial class ShapeViewModel : ShapeViewModelBase
            {
                [RelayCommand]
                private void Save() { }
            }
            """;

        AssertCompilesWithAllGenerators(inputCode);
        Assert.Empty(GetGeneratorDiagnosticsForAvaloniaConsumer(inputCode));
        Assert.Contains("saveCommand2 ??=", GeneratedCode(inputCode), StringComparison.Ordinal);
    }

    [Fact]
    public void AsyncVoidMethod_IsReported()
    {
        var inputCode = ViewModel("[RelayCommand] private async void Save() => await Task.Delay(1);");

        AssertCompilesWithAllGenerators(inputCode);

        var diagnostic = SingleDiagnostic(inputCode, AsyncVoidDiagnosticId);
        Assert.Equal("Save", LocatedText(diagnostic));
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
    }

    [Theory]
    [InlineData("[RelayCommand] private async Task Save() => await Task.Delay(1);")]
    [InlineData("[RelayCommand] private void Save() { }")]
    public void MethodThatIsNotAsyncVoid_IsNotReported(string method)
        => Assert.Empty(GetGeneratorDiagnosticsForAvaloniaConsumer(ViewModel(method)));
}