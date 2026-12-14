namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// Every combination of the <c>[RelayCommand]</c> options, on every method shape, generates code that compiles:
/// <c>AutoSetIsBusy</c>, <c>ParameterValue(s)</c>, <c>SupportsCancellation</c>, <c>ExecuteOnBackgroundThread</c> and
/// <c>CanExecute</c>, on a method that returns nothing, a <c>Task</c>, a <c>ValueTask</c> or a value, with 0, 1 or 2
/// parameters, with and without a <c>CancellationToken</c>.
/// </summary>
/// <remarks>
/// The generator may report an option it ignores on a shape; the code must compile all the same. The code is
/// compiled against the Avalonia package, the platform the tests can compile; the expression that creates a
/// command is the same on every platform. It is also compiled against the core package alone, where the commands
/// are the portable ones and the code uses no platform type.
/// </remarks>
public sealed class GeneratorTests_RelayCommand_EveryOptionCombination : GeneratorTestBase
{
    private static readonly bool[] Flags = [false, true];

    private static readonly string[] ReturnTypes = ["void", "Task", "ValueTask", "int"];

    private static readonly int[] ParameterCounts = [0, 1, 2];

    private static readonly string[] Parameters = ["int a", "string b"];

    [Theory]
    [InlineData("ShapesViewModel : ViewModelBase", "")]
    [InlineData("ShapesWithDispatcherViewModel : ViewModelBase", "private readonly Atc.XamlToolkit.Threading.IUiDispatcher? dispatcher;")]
    [InlineData("ShapesBehavior", "public bool IsBusy { get; set; }")]
    public void EveryCombination_Compiles(
        string classDeclaration,
        string members)
        => AssertCompilesWithAllGenerators(ToInputCode(classDeclaration, members));

    [Theory]
    [InlineData("ShapesViewModel : ViewModelBase", "")]
    [InlineData("ShapesWithDispatcherViewModel : ViewModelBase", "private readonly Atc.XamlToolkit.Threading.IUiDispatcher? dispatcher;")]
    [InlineData("ShapesBehavior", "public bool IsBusy { get; set; }")]
    public void EveryCombination_InALibraryWithoutAPlatformPackage_Compiles(
        string classDeclaration,
        string members)
    {
        var (problems, diagnosticIds) = CompileWithAllGeneratorsForCoreOnlyConsumer(ToInputCode(classDeclaration, members));

        if (problems.Count > 0)
        {
            Assert.Fail(string.Join(Environment.NewLine, problems));
        }

        diagnosticIds.Should().NotContain("AtcXamlToolkit0026");
    }

    private static string ToInputCode(
        string classDeclaration,
        string members)
    {
        var methods = string.Join(Environment.NewLine, GetShapes().Select(ToMethod));

        return $$"""
                 namespace TestNamespace;

                 public partial class {{classDeclaration}}
                 {
                     {{members}}

                     private bool CanRun() => true;

                 {{methods}}
                 }
                 """;
    }

    private static IEnumerable<Shape> GetShapes()
        => from autoSetIsBusy in Flags
           from hasParameterValues in Flags
           from supportsCancellation in Flags
           from hasToken in Flags
           from executeOnBackgroundThread in Flags
           from hasCanExecute in Flags
           from returnType in ReturnTypes
           from parameterCount in ParameterCounts
           where !hasParameterValues || parameterCount > 0
           select new Shape(
               autoSetIsBusy,
               hasParameterValues,
               supportsCancellation,
               hasToken,
               executeOnBackgroundThread,
               hasCanExecute,
               returnType,
               parameterCount);

    private static string ToMethod(
        Shape shape,
        int index)
    {
        var options = new (bool IsSet, string Text)[]
            {
                (shape.AutoSetIsBusy, "AutoSetIsBusy = true"),
                (shape.HasParameterValues, shape.ParameterCount == 1 ? "ParameterValue = 1" : "ParameterValues = [1, \"s\"]"),
                (shape.SupportsCancellation, "SupportsCancellation = true"),
                (shape.ExecuteOnBackgroundThread, "ExecuteOnBackgroundThread = true"),
                (shape.HasCanExecute, "CanExecute = nameof(CanRun)"),
            }
            .Where(x => x.IsSet)
            .Select(x => x.Text)
            .ToList();

        var parameters = Parameters.Take(shape.ParameterCount).ToList();

        if (shape.HasToken)
        {
            parameters.Add("CancellationToken cancellationToken");
        }

        var body = shape.ReturnType switch
        {
            "void" => " { }",
            "Task" => " => Task.CompletedTask;",
            "ValueTask" => " => default;",
            _ => " => 0;",
        };

        var attribute = options.Count == 0
            ? "[RelayCommand]"
            : $"[RelayCommand({string.Join(", ", options)})]";

        return $"    {attribute}{Environment.NewLine}    private {shape.ReturnType} Run{index}({string.Join(", ", parameters)}){body}{Environment.NewLine}";
    }

    private sealed record Shape(
        bool AutoSetIsBusy,
        bool HasParameterValues,
        bool SupportsCancellation,
        bool HasToken,
        bool ExecuteOnBackgroundThread,
        bool HasCanExecute,
        string ReturnType,
        int ParameterCount);
}