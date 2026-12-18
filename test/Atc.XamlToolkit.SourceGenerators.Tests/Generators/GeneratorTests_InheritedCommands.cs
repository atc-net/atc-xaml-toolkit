namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// The members a [RelayCommand] generates in a class whose base class has members of the same names: a base class
/// from a reference or written by hand shows them, and one in the compilation gets them from the generators, which
/// is predicted. A command that hides one is generated with <c>new</c> and reported; one whose method overrides the
/// method of the base class's command is left out, as that command calls the override. <c>DisposeCommands()</c>
/// overrides the base class's one and calls it.
/// </summary>
public sealed class GeneratorTests_InheritedCommands : GeneratorTestBase
{
    private const string HidesInheritedMemberDiagnosticId = "AtcXamlToolkit0038";

    private static string Code(string declarations)
        => $$"""
             namespace Contoso.App;

             {{declarations}}
             """;

    private static string BaseViewModel(string members)
        => Code($$"""
                  public partial class BaseViewModel : ViewModelBase
                  {
                      {{members}}
                  }
                  """);

    private static string ShapeViewModel(
        string members,
        string baseClass = "BaseViewModel")
        => Code($$"""
                  public partial class ShapeViewModel : {{baseClass}}
                  {
                      {{members}}
                  }
                  """);

    /// <summary>
    /// The file generated for the class: the one that declares it.
    /// </summary>
    private static string GeneratedFor(
        string className,
        params string[] inputCodes)
    {
        var sources = GetSourcesGeneratedForAvaloniaConsumer(inputCodes)
            .Where(x => new[] { " ", "<", "\r", "\n" }.Any(end => x.Contains($"partial class {className}{end}", StringComparison.Ordinal)))
            .ToList();

        return string.Join(Environment.NewLine, sources);
    }

    private static string Message(Diagnostic diagnostic)
        => diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture);

    private static string LocatedText(Diagnostic diagnostic)
        => diagnostic.Location.SourceTree!.GetText().ToString(diagnostic.Location.SourceSpan);

    private static List<Diagnostic> Diagnostics(params string[] inputCodes)
        => GetGeneratorDiagnosticsForAvaloniaConsumer(inputCodes).ToList();

    private static Diagnostic SingleHidesDiagnostic(params string[] inputCodes)
    {
        var diagnostic = Assert.Single(Diagnostics(inputCodes), x => x.Id == HidesInheritedMemberDiagnosticId);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        return diagnostic;
    }

    private static void AssertDeclares(
        string generatedCode,
        string modifiers,
        string memberName)
        => Assert.Matches($@"\n\s*{modifiers} \S+ {memberName}\b", generatedCode);

    private static void AssertDeclaresMethod(
        string generatedCode,
        string modifiers,
        string methodName)
        => Assert.Contains($"{modifiers} void {methodName}()", generatedCode, StringComparison.Ordinal);

    [Fact]
    public void Command_ThatHidesTheCommandOfABaseClassInTheCompilation_IsGeneratedWithNewAndReported()
    {
        var baseCode = BaseViewModel("[RelayCommand] private void Save() { }");
        var inputCode = ShapeViewModel("[RelayCommand] private void Save() { }");

        AssertCompilesWithAllGenerators(baseCode, inputCode);

        var diagnostic = SingleHidesDiagnostic(baseCode, inputCode);
        Assert.Equal("RelayCommand", LocatedText(diagnostic));
        Assert.Contains("'BaseViewModel.SaveCommand'", Message(diagnostic), StringComparison.Ordinal);

        AssertDeclares(GeneratedFor("ShapeViewModel", baseCode, inputCode), "public new", "SaveCommand");
        AssertDeclares(GeneratedFor("BaseViewModel", baseCode, inputCode), "public", "SaveCommand");
    }

    [Theory]
    [InlineData("public IRelayCommand SaveCommand { get; } = new RelayCommand(() => { });")]
    [InlineData("public virtual IRelayCommand SaveCommand => new RelayCommand(() => { });")]
    [InlineData("protected int SaveCommand { get; set; }")]
    [InlineData("internal readonly int SaveCommand = 1;")]
    [InlineData("protected void SaveCommand(int value) { }")]
    [InlineData("public event EventHandler? SaveCommand;")]
    [InlineData("public sealed class SaveCommand { }")]
    public void Command_ThatHidesAMemberDeclaredInTheBaseClass_IsGeneratedWithNewAndReported(
        string member)
    {
        var baseCode = BaseViewModel(member);
        var inputCode = ShapeViewModel("[RelayCommand(\"Save\")] private void Store() { }");

        AssertCompilesWithAllGenerators(baseCode, inputCode);

        var diagnostic = SingleHidesDiagnostic(baseCode, inputCode);
        Assert.Equal("RelayCommand(\"Save\")", LocatedText(diagnostic));
        Assert.Contains("'BaseViewModel.SaveCommand", Message(diagnostic), StringComparison.Ordinal);

        AssertDeclares(GeneratedFor("ShapeViewModel", baseCode, inputCode), "public new", "SaveCommand");
    }

    /// <summary>
    /// The base class has no member of the name the class can see, or gets none from the generators.
    /// </summary>
    /// <param name="baseCode">The base class, with no <c>SaveCommand</c> the derived class can see.</param>
    [Theory]
    [InlineData("public partial class BaseViewModel : ViewModelBase { private IRelayCommand SaveCommand => new RelayCommand(() => { }); }")]
    [InlineData("public partial class BaseViewModel : ViewModelBase { private void Save() { } }")]
    [InlineData("public partial class BaseViewModel : ViewModelBase { [RelayCommand(\"Store\")] private void Save() { } }")]
    [InlineData("public partial class BaseViewModel : ViewModelBase { [RelayCommand] private void Save(ref int value) { } }")]
    public void Command_ThatHidesNothing_IsGeneratedWithoutNew(string baseCode)
    {
        var inputCode = ShapeViewModel("[RelayCommand] private void Save() { }");

        AssertCompilesWithAllGenerators(Code(baseCode), inputCode);

        Assert.DoesNotContain(Diagnostics(Code(baseCode), inputCode), x => x.Id == HidesInheritedMemberDiagnosticId);
        AssertDeclares(GeneratedFor("ShapeViewModel", Code(baseCode), inputCode), "public", "SaveCommand");
    }

    /// <summary>
    /// The generators make no commands for a base class that is not partial, or that no generator handles.
    /// </summary>
    /// <param name="baseCode">The base class, with a <c>[RelayCommand]</c> the generators make no command for.</param>
    /// <param name="baseClass">The name of the base class the view model derives from.</param>
    [Theory]
    [InlineData("public class BaseViewModel : ViewModelBase { [RelayCommand] private void Save() { } }", "BaseViewModel")]
    [InlineData("public partial class BaseShape { [RelayCommand] private void Save() { } }", "BaseShape")]
    public void Command_OfABaseClassTheGeneratorsMakeNoCommandsFor_IsNotHidden(
        string baseCode,
        string baseClass)
    {
        var inputCode = Code($$"""
                               [INotifyPropertyChanged]
                               public partial class ShapeViewModel : {{baseClass}}
                               {
                                   [RelayCommand] private void Save() { }
                               }
                               """);

        Assert.DoesNotContain(Diagnostics(Code(baseCode), inputCode), x => x.Id == HidesInheritedMemberDiagnosticId);

        AssertDeclares(GeneratedFor("ShapeViewModel", Code(baseCode), inputCode), "public", "SaveCommand");
    }

    [Fact]
    public void CancellableCommand_ThatHidesTheCancellableCommandOfABaseClass_IsGeneratedWithNewForEachMember()
    {
        const string method = "[RelayCommand(SupportsCancellation = true)] private Task Load(CancellationToken cancellationToken) => Task.CompletedTask;";
        var baseCode = BaseViewModel(method);
        var inputCode = ShapeViewModel(method);

        AssertCompilesWithAllGenerators(baseCode, inputCode);

        var message = Message(SingleHidesDiagnostic(baseCode, inputCode));
        Assert.Contains("'BaseViewModel.LoadCommand'", message, StringComparison.Ordinal);
        Assert.Contains("'BaseViewModel.LoadCancelCommand'", message, StringComparison.Ordinal);
        Assert.Contains("'BaseViewModel.CancelLoad()'", message, StringComparison.Ordinal);

        var generatedCode = GeneratedFor("ShapeViewModel", baseCode, inputCode);
        AssertDeclares(generatedCode, "public new", "LoadCommand");
        AssertDeclares(generatedCode, "public new", "LoadCancelCommand");
        AssertDeclaresMethod(generatedCode, "public new", "CancelLoad");
    }

    [Theory]
    [InlineData("public void CancelLoad() { }", true)]
    [InlineData("protected int CancelLoad { get; set; }", true)]
    [InlineData("public void CancelLoad(int value) { }", false)]
    [InlineData("public void CancelLoad<T>() { }", false)]
    [InlineData("private void CancelLoad() { }", false)]
    public void CancelMethod_HidesAParameterlessMethodOrAnyOtherMemberOfTheBaseClass(
        string member,
        bool hides)
    {
        var baseCode = BaseViewModel(member);
        var inputCode = ShapeViewModel("[RelayCommand(SupportsCancellation = true)] private Task Load(CancellationToken cancellationToken) => Task.CompletedTask;");

        AssertCompilesWithAllGenerators(baseCode, inputCode);

        var generatedCode = GeneratedFor("ShapeViewModel", baseCode, inputCode);
        AssertDeclares(generatedCode, "public", "LoadCommand");
        AssertDeclaresMethod(generatedCode, hides ? "public new" : "public", "CancelLoad");

        var diagnostics = Diagnostics(baseCode, inputCode).Where(x => x.Id == HidesInheritedMemberDiagnosticId).ToList();

        if (hides)
        {
            Assert.Contains("'BaseViewModel.CancelLoad", Message(Assert.Single(diagnostics)), StringComparison.Ordinal);
        }
        else
        {
            Assert.Empty(diagnostics);
        }
    }

    /// <summary>
    /// The base class's second [RelayCommand] named Save is left out (AtcXamlToolkit0001), so it has no SaveCancelCommand.
    /// </summary>
    [Fact]
    public void Command_ThatHidesOnlyWhatTheBaseClassGenerates_IsGeneratedWithNewForThoseMembersOnly()
    {
        var baseCode = BaseViewModel(
            """
            [RelayCommand] private void Save() { }
            [RelayCommand("Save", SupportsCancellation = true)] private Task Other(CancellationToken cancellationToken) => Task.CompletedTask;
            """);
        var inputCode = ShapeViewModel("[RelayCommand(SupportsCancellation = true)] private Task Save(CancellationToken cancellationToken) => Task.CompletedTask;");

        AssertCompilesWithAllGenerators(baseCode, inputCode);

        var message = Message(SingleHidesDiagnostic(baseCode, inputCode));
        Assert.Contains("'BaseViewModel.SaveCommand'", message, StringComparison.Ordinal);
        Assert.DoesNotContain("SaveCancelCommand", message, StringComparison.Ordinal);

        var generatedCode = GeneratedFor("ShapeViewModel", baseCode, inputCode);
        AssertDeclares(generatedCode, "public new", "SaveCommand");
        AssertDeclares(generatedCode, "public", "SaveCancelCommand");
        AssertDeclaresMethod(generatedCode, "public", "CancelSave");
    }

    [Fact]
    public void Command_ThatHidesTheCommandOfAClassFurtherUpTheChain_IsGeneratedWithNew()
    {
        var baseCode = BaseViewModel("[RelayCommand] private void Save() { }");
        var middleCode = Code("public class MiddleViewModel : BaseViewModel { }");
        var inputCode = ShapeViewModel("[RelayCommand] private void Save() { }", baseClass: "MiddleViewModel");

        AssertCompilesWithAllGenerators(baseCode, middleCode, inputCode);

        Assert.Contains("'BaseViewModel.SaveCommand'", Message(SingleHidesDiagnostic(baseCode, middleCode, inputCode)), StringComparison.Ordinal);
        AssertDeclares(GeneratedFor("ShapeViewModel", baseCode, middleCode, inputCode), "public new", "SaveCommand");
    }

    [Fact]
    public void Command_ThatHidesTheCommandOfAGenericBaseClass_IsGeneratedWithNew()
    {
        var baseCode = Code("public partial class BaseViewModel<T> : ViewModelBase { [RelayCommand] private void Save() { } }");
        var inputCode = ShapeViewModel("[RelayCommand] private void Save() { }", baseClass: "BaseViewModel<int>");

        AssertCompilesWithAllGenerators(baseCode, inputCode);

        SingleHidesDiagnostic(baseCode, inputCode);
        AssertDeclares(GeneratedFor("ShapeViewModel", baseCode, inputCode), "public new", "SaveCommand");
    }

    [Fact]
    public void Command_ThatHidesTheCommandOfABaseControl_IsGeneratedWithNew()
    {
        var baseCode = Code("public partial class BaseControl : global::Avalonia.Controls.UserControl { [RelayCommand] private void Save() { } }");
        var inputCode = Code("public partial class ShapeControl : BaseControl { [RelayCommand] private void Save() { } }");

        AssertCompilesWithAllGenerators(baseCode, inputCode);

        SingleHidesDiagnostic(baseCode, inputCode);
        AssertDeclares(GeneratedFor("ShapeControl", baseCode, inputCode), "public new", "SaveCommand");
    }

    [Fact]
    public void Command_ThatHidesTheCommandOfABaseClassInAReference_IsGeneratedWithNewAndReported()
    {
        const string baseCode =
            """
            using Atc.XamlToolkit.Command;
            using Atc.XamlToolkit.Mvvm;

            namespace Lib;

            public partial class BaseViewModel : ViewModelBase
            {
                [RelayCommand] private void Save() { }
            }
            """;

        const string inputCode =
            """
            using Atc.XamlToolkit.Command;
            using Atc.XamlToolkit.Mvvm;

            namespace TestNamespace;

            public partial class ShapeViewModel : Lib.BaseViewModel
            {
                [RelayCommand] private void Save() { }
            }
            """;

        var reference = CreateGeneratedAssemblyReference<ViewModelGenerator>(baseCode);

        Assert.Empty(CompileWithReferencedAssembly<ViewModelGenerator>(reference, inputCode));

        var result = RunGeneratorWithReferencedAssembly<ViewModelGenerator>(reference, inputCode);
        Assert.Equal(HidesInheritedMemberDiagnosticId, Assert.Single(result.Diagnostics).Id);
        AssertDeclares(Assert.Single(result.GeneratorResult.GeneratedSources).SourceText.ToString(), "public new", "SaveCommand");
    }

    /// <summary>
    /// The base class's command calls the method, so the override runs; a second command would split IsExecuting
    /// and CanExecute between two instances.
    /// </summary>
    [Fact]
    public void Command_OfAnOverrideOfTheMethodOfABaseClassCommand_IsLeftOutAndReported()
    {
        var baseCode = BaseViewModel("[RelayCommand] protected virtual void Save() { }");
        var inputCode = ShapeViewModel("public bool Saved { get; private set; } [RelayCommand] protected override void Save() => Saved = true;");

        AssertCompilesWithAllGenerators(baseCode, inputCode);

        var diagnostic = SingleHidesDiagnostic(baseCode, inputCode);
        Assert.Contains("'BaseViewModel.SaveCommand'", Message(diagnostic), StringComparison.Ordinal);
        Assert.Contains("Remove [RelayCommand] from the override", Message(diagnostic), StringComparison.Ordinal);

        Assert.DoesNotContain("SaveCommand", GeneratedFor("ShapeViewModel", baseCode, inputCode), StringComparison.Ordinal);

        var assembly = EmitAndLoadForAvaloniaConsumer(baseCode, inputCode);
        var viewModel = Activator.CreateInstance(assembly.GetType("Contoso.App.ShapeViewModel")!)!;
        var command = (System.Windows.Input.ICommand)viewModel.GetType().GetProperty("SaveCommand")!.GetValue(viewModel)!;
        command.Execute(null);
        Assert.True((bool)viewModel.GetType().GetProperty("Saved")!.GetValue(viewModel)!);
    }

    [Fact]
    public void Command_OfAnOverrideWhoseBaseCommandHasAnotherName_IsGenerated()
    {
        var baseCode = BaseViewModel("[RelayCommand(\"Store\")] protected virtual void Save() { }");
        var inputCode = ShapeViewModel("[RelayCommand] protected override void Save() { }");

        AssertCompilesWithAllGenerators(baseCode, inputCode);

        Assert.DoesNotContain(Diagnostics(baseCode, inputCode), x => x.Id == HidesInheritedMemberDiagnosticId);
        AssertDeclares(GeneratedFor("ShapeViewModel", baseCode, inputCode), "public", "SaveCommand");
    }

    /// <summary>
    /// 'new' cannot hide an abstract member: the class has to implement it.
    /// </summary>
    [Fact]
    public void Command_ThatHidesAnAbstractMemberOfTheBaseClass_IsLeftOutAndReported()
    {
        var baseCode = Code("public abstract partial class BaseViewModel : ViewModelBase { public abstract IRelayCommand SaveCommand { get; } }");
        var inputCode = Code("public abstract partial class ShapeViewModel : BaseViewModel { [RelayCommand] private void Save() { } }");

        AssertCompilesWithAllGenerators(baseCode, inputCode);

        var diagnostic = SingleHidesDiagnostic(baseCode, inputCode);
        Assert.Contains("abstract", Message(diagnostic), StringComparison.Ordinal);
        Assert.DoesNotContain("SaveCommand", GeneratedFor("ShapeViewModel", baseCode, inputCode), StringComparison.Ordinal);
    }

    [Fact]
    public void DisposeCommands_InAClassThatCanBeDerivedFrom_IsVirtual()
    {
        var inputCode = Code("public partial class ShapeViewModel : ViewModelBase { [RelayCommand] private Task Load() => Task.CompletedTask; }");

        AssertCompilesWithAllGenerators(inputCode);

        AssertDeclaresMethod(GeneratedFor("ShapeViewModel", inputCode), "public virtual", "DisposeCommands");
    }

    [Fact]
    public void DisposeCommands_InASealedClass_IsNotVirtual()
    {
        var inputCode = Code("public sealed partial class ShapeViewModel : ViewModelBase { [RelayCommand] private Task Load() => Task.CompletedTask; }");

        AssertCompilesWithAllGenerators(inputCode);

        AssertDeclaresMethod(GeneratedFor("ShapeViewModel", inputCode), "public", "DisposeCommands");
        Assert.DoesNotContain("virtual", GeneratedFor("ShapeViewModel", inputCode), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("public partial class BaseViewModel : ViewModelBase { [RelayCommand] private Task Fetch() => Task.CompletedTask; }", "public partial class ShapeViewModel : BaseViewModel")]
    [InlineData("public partial class BaseViewModel<T> : ViewModelBase { [RelayCommand] private Task Fetch() => Task.CompletedTask; }", "public partial class ShapeViewModel : BaseViewModel<int>")]
    [InlineData("public partial class BaseViewModel : ViewModelBase { [RelayCommand] private Task Fetch() => Task.CompletedTask; } public partial class MiddleViewModel : BaseViewModel { [RelayCommand] private void Clear() { } }", "public partial class ShapeViewModel : MiddleViewModel")]
    [InlineData("public partial class BaseViewModel : ViewModelBase { [RelayCommand] private Task Fetch() => Task.CompletedTask; } public class MiddleViewModel : BaseViewModel { }", "public partial class ShapeViewModel : MiddleViewModel")]
    [InlineData("public partial class BaseViewModel : ViewModelBase { [RelayCommand] private Task Fetch() => Task.CompletedTask; }", "public sealed partial class ShapeViewModel : BaseViewModel")]
    public void DisposeCommands_OfADerivedClass_OverridesTheOneTheBaseClassGets(
        string baseCode,
        string declaration)
    {
        var inputCode = Code($"{declaration} {{ [RelayCommand] private Task Load() => Task.CompletedTask; }}");

        AssertCompilesWithAllGenerators(Code(baseCode), inputCode);

        var generatedCode = GeneratedFor("ShapeViewModel", Code(baseCode), inputCode);
        AssertDeclaresMethod(generatedCode, "public override", "DisposeCommands");
        Assert.Contains("base.DisposeCommands();", generatedCode, StringComparison.Ordinal);
        AssertDeclaresMethod(GeneratedFor("BaseViewModel", Code(baseCode), inputCode), "public virtual", "DisposeCommands");
    }

    /// <summary>
    /// Called through the base class, it disposes the commands of the derived class: its getter creates the
    /// command, so the backing field is set.
    /// </summary>
    [Fact]
    public void DisposeCommands_CalledThroughTheBaseClass_DisposesTheCommandsOfTheDerivedClass()
    {
        var baseCode = BaseViewModel("[RelayCommand] private Task Fetch() => Task.CompletedTask;");
        var inputCode = ShapeViewModel("[RelayCommand] private Task Load() => Task.CompletedTask;");

        var assembly = EmitAndLoadForAvaloniaConsumer(baseCode, inputCode);
        var viewModel = Activator.CreateInstance(assembly.GetType("Contoso.App.ShapeViewModel")!)!;
        var loadCommandField = viewModel.GetType().GetField("loadCommand", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var fetchCommandField = assembly.GetType("Contoso.App.BaseViewModel")!.GetField("fetchCommand", BindingFlags.Instance | BindingFlags.NonPublic)!;

        Assert.Null(loadCommandField.GetValue(viewModel));
        assembly.GetType("Contoso.App.BaseViewModel")!.GetMethod("DisposeCommands")!.Invoke(viewModel, null);

        Assert.NotNull(loadCommandField.GetValue(viewModel));
        Assert.NotNull(fetchCommandField.GetValue(viewModel));
    }

    /// <summary>
    /// The generators make no DisposeCommands() for a base class that is not partial, or whose commands are not async.
    /// </summary>
    /// <param name="baseCode">The base class, which gets no DisposeCommands() from the generators.</param>
    [Theory]
    [InlineData("public class BaseViewModel : ViewModelBase { [RelayCommand] private Task Fetch() => Task.CompletedTask; }")]
    [InlineData("public partial class BaseViewModel : ViewModelBase { [RelayCommand] private void Fetch() { } }")]
    [InlineData("public partial class BaseViewModel : ViewModelBase { [RelayCommand] private Task Fetch(ref int value) => Task.CompletedTask; }")]
    public void DisposeCommands_OfAClassWhoseBaseClassGetsNone_IsVirtual(
        string baseCode)
    {
        var inputCode = ShapeViewModel("[RelayCommand] private Task Load() => Task.CompletedTask;");

        var generatedCode = GeneratedFor("ShapeViewModel", Code(baseCode), inputCode);
        AssertDeclaresMethod(generatedCode, "public virtual", "DisposeCommands");
        Assert.DoesNotContain("base.DisposeCommands();", generatedCode, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("public virtual void DisposeCommands() { }", "public override", true)]
    [InlineData("protected virtual void DisposeCommands() { }", "protected override", true)]
    [InlineData("public abstract void DisposeCommands();", "public override", false)]
    [InlineData("public void DisposeCommands() { }", "public new virtual", true)]
    [InlineData("public virtual Task DisposeCommands() => Task.CompletedTask;", "public new virtual", false)]
    [InlineData("public int DisposeCommands { get; set; }", "public new virtual", false)]
    [InlineData("public void DisposeCommands(bool disposing) { }", "public virtual", false)]
    [InlineData("private void DisposeCommands() { }", "public virtual", false)]
    public void DisposeCommands_OfAClassWhoseBaseClassDeclaresOne_OverridesOrHidesIt(
        string member,
        string modifiers,
        bool callsBase)
    {
        var baseCode = Code($"public abstract partial class BaseViewModel : ViewModelBase {{ {member} }}");
        var inputCode = ShapeViewModel("[RelayCommand] private Task Load() => Task.CompletedTask;");

        AssertCompilesWithAllGenerators(baseCode, inputCode);

        var generatedCode = GeneratedFor("ShapeViewModel", baseCode, inputCode);
        AssertDeclaresMethod(generatedCode, modifiers, "DisposeCommands");
        Assert.Equal(callsBase, generatedCode.Contains("base.DisposeCommands();", StringComparison.Ordinal));
    }

    /// <summary>
    /// A base class's DisposeCommands() that the generators make is declared as the one of its own base class lets it
    /// be, so the override in a class derived from it has the same accessibility.
    /// </summary>
    /// <param name="member">The DisposeCommands() of the class at the root of the chain.</param>
    /// <param name="baseModifiers">The modifiers of the DisposeCommands() the generators make in the base class.</param>
    /// <param name="modifiers">The modifiers of the DisposeCommands() the generators make in the derived class.</param>
    [Theory]
    [InlineData("public virtual void DisposeCommands() { }", "public override", "public override")]
    [InlineData("protected virtual void DisposeCommands() { }", "protected override", "protected override")]
    [InlineData("internal virtual void DisposeCommands() { }", "internal override", "internal override")]
    [InlineData("protected internal virtual void DisposeCommands() { }", "protected internal override", "protected internal override")]
    [InlineData("private protected virtual void DisposeCommands() { }", "private protected override", "private protected override")]
    [InlineData("public void DisposeCommands() { }", "public new virtual", "public override")]
    public void DisposeCommands_OfAClassWhoseBaseClassGetsOneFromTheGenerators_OverridesItWithItsAccessibility(
        string member,
        string baseModifiers,
        string modifiers)
    {
        var baseCode = Code(
            $$"""
              public abstract partial class RootViewModel : ViewModelBase { {{member}} }
              public partial class BaseViewModel : RootViewModel { [RelayCommand] private Task Fetch() => Task.CompletedTask; }
              """);
        var inputCode = ShapeViewModel("[RelayCommand] private Task Load() => Task.CompletedTask;");

        AssertCompilesWithAllGenerators(baseCode, inputCode);

        AssertDeclaresMethod(GeneratedFor("BaseViewModel", baseCode, inputCode), baseModifiers, "DisposeCommands");
        var generatedCode = GeneratedFor("ShapeViewModel", baseCode, inputCode);
        AssertDeclaresMethod(generatedCode, modifiers, "DisposeCommands");
        Assert.Contains("base.DisposeCommands();", generatedCode, StringComparison.Ordinal);
    }

    /// <summary>
    /// A sealed override in the chain cannot be overridden again.
    /// </summary>
    [Fact]
    public void DisposeCommands_OfAClassWhoseBaseClassSealsIt_HidesIt()
    {
        var baseCode = Code(
            """
            public partial class FirstViewModel : ViewModelBase { public virtual void DisposeCommands() { } }
            public partial class BaseViewModel : FirstViewModel { public sealed override void DisposeCommands() { } }
            """);
        var inputCode = ShapeViewModel("[RelayCommand] private Task Load() => Task.CompletedTask;");

        AssertCompilesWithAllGenerators(baseCode, inputCode);

        AssertDeclaresMethod(GeneratedFor("ShapeViewModel", baseCode, inputCode), "public new virtual", "DisposeCommands");
    }

    [Fact]
    public void DisposeCommands_OfASealedClassWhoseBaseClassHasOneThatCannotBeOverridden_IsNotVirtual()
    {
        var baseCode = BaseViewModel("public void DisposeCommands() { }");
        var inputCode = Code("public sealed partial class ShapeViewModel : BaseViewModel { [RelayCommand] private Task Load() => Task.CompletedTask; }");

        AssertCompilesWithAllGenerators(baseCode, inputCode);

        AssertDeclaresMethod(GeneratedFor("ShapeViewModel", baseCode, inputCode), "public new", "DisposeCommands");
    }

    [Fact]
    public void DisposeCommands_ThatTheClassDeclares_IsNotGenerated()
    {
        var inputCode = Code(
            """
            public partial class ShapeViewModel : ViewModelBase
            {
                [RelayCommand] private Task Load() => Task.CompletedTask;

                public void DisposeCommands() => LoadCommand.Dispose();
            }
            """);

        AssertCompilesWithAllGenerators(inputCode);

        Assert.DoesNotContain("DisposeCommands", GeneratedFor("ShapeViewModel", inputCode), StringComparison.Ordinal);
    }

    [Fact]
    public void DisposeCommands_BesideAnOverloadTheClassDeclares_IsGenerated()
    {
        var inputCode = Code(
            """
            public partial class ShapeViewModel : ViewModelBase
            {
                [RelayCommand] private Task Load() => Task.CompletedTask;

                public void DisposeCommands(bool disposing) { }
            }
            """);

        AssertCompilesWithAllGenerators(inputCode);

        AssertDeclaresMethod(GeneratedFor("ShapeViewModel", inputCode), "public virtual", "DisposeCommands");
    }

    [Fact]
    public void DisposeCommands_OfADerivedControl_OverridesTheOneOfTheBaseControl()
    {
        var baseCode = Code("public partial class BaseControl : global::Avalonia.Controls.UserControl { [RelayCommand] private Task Fetch() => Task.CompletedTask; }");
        var inputCode = Code("public partial class ShapeControl : BaseControl { [RelayCommand] private Task Load() => Task.CompletedTask; }");

        AssertCompilesWithAllGenerators(baseCode, inputCode);

        var generatedCode = GeneratedFor("ShapeControl", baseCode, inputCode);
        AssertDeclaresMethod(generatedCode, "public override", "DisposeCommands");
        Assert.Contains("base.DisposeCommands();", generatedCode, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("public partial class BaseViewModel : ViewModelBase { [RelayCommand] private Task Fetch() => Task.CompletedTask; }", "public override", true)]
    [InlineData("public class BaseViewModel : ViewModelBase { public void DisposeCommands() { } }", "public new virtual", true)]
    public void DisposeCommands_OfAClassWhoseBaseClassIsInAReference_OverridesOrHidesItsOne(
        string baseClass,
        string modifiers,
        bool callsBase)
    {
        var baseCode = $"""
                        using Atc.XamlToolkit.Command;
                        using Atc.XamlToolkit.Mvvm;
                        using System.Threading.Tasks;

                        namespace Lib;

                        {baseClass}
                        """;

        const string inputCode =
            """
            using Atc.XamlToolkit.Command;
            using Atc.XamlToolkit.Mvvm;
            using System.Threading.Tasks;

            namespace TestNamespace;

            public partial class ShapeViewModel : Lib.BaseViewModel
            {
                [RelayCommand] private Task Load() => Task.CompletedTask;
            }
            """;

        var reference = CreateGeneratedAssemblyReference<ViewModelGenerator>(baseCode);

        Assert.Empty(CompileWithReferencedAssembly<ViewModelGenerator>(reference, inputCode));

        var generatedCode = Assert.Single(RunGeneratorWithReferencedAssembly<ViewModelGenerator>(reference, inputCode).GeneratorResult.GeneratedSources).SourceText.ToString();
        AssertDeclaresMethod(generatedCode, modifiers, "DisposeCommands");
        Assert.Equal(callsBase, generatedCode.Contains("base.DisposeCommands();", StringComparison.Ordinal));
    }

    [Fact]
    public void BaseClassesThatFormACycle_AreInspectedToTheEnd()
    {
        var inputCode = Code("""
                             [INotifyPropertyChanged]
                             public partial class FirstViewModel : SecondViewModel
                             {
                                 [RelayCommand] private Task Load() => Task.CompletedTask;
                             }

                             [INotifyPropertyChanged]
                             public partial class SecondViewModel : FirstViewModel
                             {
                                 [RelayCommand] private Task Load() => Task.CompletedTask;
                             }
                             """);

        Assert.Contains(CreateCompilation(inputCode).GetDiagnostics(TestContext.Current.CancellationToken), x => x.Id == "CS0146");
        Assert.DoesNotContain(Diagnostics(inputCode), x => x.Id is "CS8784" or "CS8785");
    }

    [Fact]
    public void Command_OfADerivedClass_FollowsAnEditOfItsBaseClass()
    {
        var baseCode = BaseViewModel("[RelayCommand] private Task Load() => Task.CompletedTask;");
        var shapeCode = ShapeViewModel("[RelayCommand] private Task Save() => Task.CompletedTask;");
        var editedBaseCode = BaseViewModel("[RelayCommand] private Task Load() => Task.CompletedTask; [RelayCommand] private Task Save() => Task.CompletedTask;");

        var result = RunGeneratorIncrementalAfterEdit<ViewModelGenerator>(
            [baseCode, shapeCode],
            editedIndex: 0,
            editedBaseCode);

        var generatedCode = Assert.Single(result.GeneratedSources, x => x.HintName.Contains("ShapeViewModel", StringComparison.Ordinal)).SourceText.ToString();
        AssertDeclares(generatedCode, "public new", "SaveCommand");
        AssertDeclaresMethod(generatedCode, "public override", "DisposeCommands");
    }

    [Fact]
    public void ModelOfAClassWhoseCommandHidesABaseClassMember_IsCachedAfterAnUnrelatedEdit()
    {
        var result = RunGeneratorIncrementalAfterUnrelatedEdit<ViewModelGenerator>(
            BaseViewModel("[RelayCommand] private Task Load() => Task.CompletedTask;"),
            ShapeViewModel("[RelayCommand] private Task Load() => Task.CompletedTask;"));

        AssertTrackedStepIsCached(result, "ViewModelGenerator.SemanticTarget");
        AssertTrackedStepIsCached(result, "ViewModelGenerator.Deduplicated");
    }
}