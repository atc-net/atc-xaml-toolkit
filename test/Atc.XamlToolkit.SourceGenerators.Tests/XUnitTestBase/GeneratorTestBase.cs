// ReSharper disable NotNullOrRequiredMemberIsNotInitialized
using TestResult = Atc.XUnit.TestResult;

namespace Atc.XamlToolkit.SourceGenerators.Tests.XUnitTestBase;

public abstract class GeneratorTestBase
{
    internal static (GeneratorRunResult GeneratorResult, ImmutableArray<Diagnostic> Diagnostics) RunGenerator<T>(
        params string[] inputCodes)
        where T : IIncrementalGenerator, new()
        => RunGenerator<T>(CreateCompilation(inputCodes));

    /// <summary>
    /// Runs the generator on the input parsed as the given C# version, as in a project that sets <c>LangVersion</c>.
    /// </summary>
    /// <typeparam name="T">The generator type.</typeparam>
    /// <param name="languageVersion">The C# version.</param>
    /// <param name="inputCodes">The source files of the compilation the generator runs on.</param>
    /// <returns>The generator's run result and diagnostics.</returns>
    internal static (GeneratorRunResult GeneratorResult, ImmutableArray<Diagnostic> Diagnostics) RunGeneratorWithLanguageVersion<T>(
        LanguageVersion languageVersion,
        params string[] inputCodes)
        where T : IIncrementalGenerator, new()
    {
        var compilation = CreateCompilation(inputCodes);
        var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(languageVersion);

        // Every tree of a compilation has the same language version, so they are replaced together.
        var syntaxTrees = compilation.SyntaxTrees
            .Select(x => x.WithRootAndOptions(x.GetRoot(), parseOptions))
            .ToList();

        return RunGenerator<T>(compilation.RemoveAllSyntaxTrees().AddSyntaxTrees(syntaxTrees));
    }

    /// <summary>
    /// Runs the generator on the input with <paramref name="referencedCode"/> compiled into an
    /// assembly of its own and passed as a metadata reference, as a type from another project
    /// (a Contracts project, a NuGet package) reaches the generator: without syntax.
    /// </summary>
    /// <typeparam name="T">The generator type.</typeparam>
    /// <param name="referencedCode">The source of the referenced assembly.</param>
    /// <param name="inputCodes">The source files of the compilation the generator runs on.</param>
    /// <returns>The generator's run result and diagnostics.</returns>
    internal static (GeneratorRunResult GeneratorResult, ImmutableArray<Diagnostic> Diagnostics) RunGeneratorWithReferencedAssembly<T>(
        string referencedCode,
        params string[] inputCodes)
        where T : IIncrementalGenerator, new()
        => RunGenerator<T>(CreateCompilation(inputCodes).AddReferences(CreateAssemblyReference(referencedCode)));

    /// <summary>
    /// Runs the generator on the input, which references <paramref name="reference"/>.
    /// </summary>
    /// <typeparam name="T">The generator type.</typeparam>
    /// <param name="reference">The referenced assembly.</param>
    /// <param name="inputCodes">The source files of the compilation the generator runs on.</param>
    /// <returns>The generator's run result and diagnostics.</returns>
    internal static (GeneratorRunResult GeneratorResult, ImmutableArray<Diagnostic> Diagnostics) RunGeneratorWithReferencedAssembly<T>(
        MetadataReference reference,
        params string[] inputCodes)
        where T : IIncrementalGenerator, new()
        => RunGenerator<T>(CreateCompilation(inputCodes).AddReferences(reference));

    /// <summary>
    /// Compiles <paramref name="code"/> into an assembly in memory and returns a metadata reference to it.
    /// </summary>
    /// <param name="code">The source of the assembly.</param>
    /// <returns>The metadata reference.</returns>
    internal static MetadataReference CreateAssemblyReference(string code)
        => Emit(CreateReferencedCompilation(code));

    /// <summary>
    /// Runs the generator on <paramref name="code"/>, compiles the result into an assembly in memory
    /// and returns a metadata reference to it: a base class from a project or a NuGet package that
    /// uses the toolkit, whose private fields the referencing compilation does not see.
    /// </summary>
    /// <typeparam name="T">The generator type.</typeparam>
    /// <param name="code">The source of the assembly.</param>
    /// <returns>The metadata reference.</returns>
    internal static MetadataReference CreateGeneratedAssemblyReference<T>(
        string code)
        where T : IIncrementalGenerator, new()
    {
        CSharpGeneratorDriver
            .Create(new T().AsSourceGenerator())
            .RunGeneratorsAndUpdateCompilation(CreateReferencedCompilation(code), out var outputCompilation, out _);

        return Emit(outputCompilation);
    }

    /// <summary>
    /// Runs the generator on the input, which references <paramref name="reference"/>, and returns
    /// the compile errors of the result, followed by the generated sources when there are any.
    /// </summary>
    /// <typeparam name="T">The generator type.</typeparam>
    /// <param name="reference">The referenced assembly.</param>
    /// <param name="inputCodes">The source files of the compilation the generator runs on.</param>
    /// <returns>The problems found; empty when the result compiles.</returns>
    internal static IReadOnlyList<string> CompileWithReferencedAssembly<T>(
        MetadataReference reference,
        params string[] inputCodes)
        where T : IIncrementalGenerator, new()
    {
        var inputCompilation = CSharpCompilation.Create(
            "compilation",
            inputCodes.Select(x => CSharpSyntaxTree.ParseText(x)),
            ConsumerMetadataReferences.Value.Append(reference),
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(new T().AsSourceGenerator());
        driver = driver.RunGeneratorsAndUpdateCompilation(
            inputCompilation,
            out var outputCompilation,
            out _);

        return CollectCompileProblems(driver.GetRunResult(), outputCompilation, []);
    }

    /// <summary>
    /// The references of a consumer project, so that generated code (INotifyPropertyChanged and
    /// the like) compiles in the referenced assembly.
    /// </summary>
    private static CSharpCompilation CreateReferencedCompilation(string code)
        => CSharpCompilation.Create(
            "ReferencedAssembly",
            [CSharpSyntaxTree.ParseText(code)],
            ConsumerMetadataReferences.Value,
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));

    private static MetadataReference Emit(Compilation compilation)
    {
        using var stream = new MemoryStream();
        var emitResult = compilation.Emit(stream);
        if (!emitResult.Success)
        {
            Assert.Fail(string.Join(Environment.NewLine, emitResult.Diagnostics.Where(x => x.Severity == DiagnosticSeverity.Error)));
        }

        return MetadataReference.CreateFromImage(stream.ToArray());
    }

    private static (GeneratorRunResult GeneratorResult, ImmutableArray<Diagnostic> Diagnostics) RunGenerator<T>(
        Compilation inputCompilation)
        where T : IIncrementalGenerator, new()
    {
        T generator = new();

        // The generated files are parsed as the input is, as in a project: a compilation has one language version.
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [generator.AsSourceGenerator()],
            parseOptions: inputCompilation.SyntaxTrees.FirstOrDefault()?.Options as CSharpParseOptions);

        driver = driver.RunGeneratorsAndUpdateCompilation(
            inputCompilation,
            out _,
            out var diagnostics);

        var runResult = driver.GetRunResult();

        var generatorResult = runResult.Results[0];

        return (generatorResult, diagnostics);
    }

    /// <summary>
    /// Runs the generator twice on equivalent compilations with
    /// <c>trackIncrementalGeneratorSteps</c> enabled. The second run's tracked
    /// step results expose the cache verdict for each named pipeline stage —
    /// <see cref="IncrementalStepRunReason.Cached"/> means the generator did
    /// not re-emit code on the second run, which is the goal when models
    /// implement value equality.
    /// </summary>
    /// <typeparam name="T">The generator type.</typeparam>
    /// <param name="inputCodes">Source files to compile for both runs.</param>
    /// <returns>The second run's <see cref="GeneratorRunResult"/>, exposing TrackedSteps.</returns>
    internal static GeneratorRunResult RunGeneratorIncremental<T>(
        params string[] inputCodes)
        where T : IIncrementalGenerator, new()
    {
        var firstCompilation = CreateCompilation(inputCodes);

        // A fresh compilation with the same source content but different
        // syntax-tree identity simulates an unrelated file edit elsewhere in
        // the user's project — what we want is for the model-producing
        // pipeline stages to report Cached because their input values are
        // value-equal even though their inputs are reference-distinct.
        var secondCompilation = CreateCompilation(inputCodes);

        T generator = new();

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [generator.AsSourceGenerator()],
            additionalTexts: null,
            parseOptions: null,
            optionsProvider: null,
            driverOptions: new GeneratorDriverOptions(
                disabledOutputs: IncrementalGeneratorOutputKind.None,
                trackIncrementalGeneratorSteps: true));

        driver = driver.RunGenerators(firstCompilation);
        driver = driver.RunGenerators(secondCompilation);

        return driver.GetRunResult().Results[0];
    }

    /// <summary>
    /// Runs the generator, then adds an unrelated file to the compilation and runs it again -
    /// what happens in the IDE when another file is edited: the syntax trees of the given
    /// sources stay the same instances, only the compilation changes.
    /// </summary>
    /// <typeparam name="T">The generator type.</typeparam>
    /// <param name="inputCodes">Source files to compile.</param>
    /// <returns>The second run's <see cref="GeneratorRunResult"/>, exposing TrackedSteps.</returns>
    internal static GeneratorRunResult RunGeneratorIncrementalAfterUnrelatedEdit<T>(
        params string[] inputCodes)
        where T : IIncrementalGenerator, new()
    {
        var firstCompilation = CreateCompilation(inputCodes);

        var secondCompilation = firstCompilation.AddSyntaxTrees(
            CSharpSyntaxTree.ParseText("namespace Unrelated { public class Other { } }"));

        T generator = new();

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [generator.AsSourceGenerator()],
            additionalTexts: null,
            parseOptions: null,
            optionsProvider: null,
            driverOptions: new GeneratorDriverOptions(
                disabledOutputs: IncrementalGeneratorOutputKind.None,
                trackIncrementalGeneratorSteps: true));

        driver = driver.RunGenerators(firstCompilation);
        driver = driver.RunGenerators(secondCompilation);

        return driver.GetRunResult().Results[0];
    }

    /// <summary>
    /// Runs the generator, then replaces one source file with an edited version and runs it
    /// again. The other syntax trees stay the same instances, as in the IDE.
    /// </summary>
    /// <typeparam name="T">The generator type.</typeparam>
    /// <param name="inputCodes">Source files to compile.</param>
    /// <param name="editedIndex">The index of the source file that is edited.</param>
    /// <param name="editedCode">The new content of that source file.</param>
    /// <returns>The second run's <see cref="GeneratorRunResult"/>, exposing TrackedOutputSteps.</returns>
    internal static GeneratorRunResult RunGeneratorIncrementalAfterEdit<T>(
        string[] inputCodes,
        int editedIndex,
        string editedCode)
        where T : IIncrementalGenerator, new()
    {
        var firstCompilation = CreateCompilation(inputCodes);

        var secondCompilation = firstCompilation.ReplaceSyntaxTree(
            firstCompilation.SyntaxTrees.ElementAt(editedIndex),
            CSharpSyntaxTree.ParseText(editedCode));

        T generator = new();

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [generator.AsSourceGenerator()],
            additionalTexts: null,
            parseOptions: null,
            optionsProvider: null,
            driverOptions: new GeneratorDriverOptions(
                disabledOutputs: IncrementalGeneratorOutputKind.None,
                trackIncrementalGeneratorSteps: true));

        driver = driver.RunGenerators(firstCompilation);
        driver = driver.RunGenerators(secondCompilation);

        return driver.GetRunResult().Results[0];
    }

    /// <summary>
    /// Asserts that every output entry of the given tracked step on the second
    /// run reports <see cref="IncrementalStepRunReason.Cached"/> or
    /// <see cref="IncrementalStepRunReason.Unchanged"/> — i.e. the model is
    /// value-equal across runs and the pipeline does not re-emit downstream.
    /// </summary>
    /// <param name="runResult">The second run's result from <see cref="RunGeneratorIncremental{T}"/>.</param>
    /// <param name="trackingName">The pipeline-stage tracking name to assert on.</param>
    internal static void AssertTrackedStepIsCached(
        GeneratorRunResult runResult,
        string trackingName)
    {
        if (!runResult.TrackedSteps.TryGetValue(trackingName, out var steps))
        {
            Assert.Fail(
                $"Tracked step '{trackingName}' was not present in the run result. "
                + $"Available: {string.Join(", ", runResult.TrackedSteps.Keys)}");
            return;
        }

        foreach (var step in steps)
        {
            foreach (var output in step.Outputs)
            {
                if (output.Reason is IncrementalStepRunReason.Cached
                    or IncrementalStepRunReason.Unchanged)
                {
                    continue;
                }

                Assert.Fail(
                    $"Tracked step '{trackingName}' was re-evaluated on the second run "
                    + $"(reason: {output.Reason}). Expected Cached or Unchanged. "
                    + "This usually means a model in the pipeline lacks value-based equality.");
            }
        }
    }

    internal static void AssertGeneratorRunResultAsEqual(
        string expectedCode,
        (GeneratorRunResult GeneratorResult, ImmutableArray<Diagnostic> Diagnostics) generatorResult)
    {
        var generatedCode = string.Empty;

        if (generatorResult.GeneratorResult.GeneratedSources.Length == 1)
        {
            generatedCode = generatorResult.GeneratorResult.GeneratedSources[0].SourceText.ToString();
            if (expectedCode.EnsureEnvironmentNewLines() == generatedCode.EnsureEnvironmentNewLines())
            {
                return;
            }
        }

        var testResults = new List<TestResult>
        {
            new(true, 0, $"Expected code:{Environment.NewLine}{expectedCode}{Environment.NewLine}{Environment.NewLine}"),
            new(true, 0, $"Generated code:{Environment.NewLine}{generatedCode}{Environment.NewLine}{Environment.NewLine}"),
        };

        TestResultHelper.AssertOnTestResults(testResults);
    }

    internal static void AssertGeneratorRunResultIsEmpty(
        (GeneratorRunResult GeneratorResult, ImmutableArray<Diagnostic> Diagnostics) generatorResult)
    {
        if (generatorResult.GeneratorResult.GeneratedSources.Length == 0)
        {
            return;
        }

        var generatedCode = generatorResult.GeneratorResult.GeneratedSources[0].SourceText.ToString();

        var testResults = new List<TestResult>
        {
            new(true, 0, $"Expected no code:{Environment.NewLine}{Environment.NewLine}"),
            new(true, 0, $"Generated code:{Environment.NewLine}{generatedCode}{Environment.NewLine}{Environment.NewLine}"),
        };

        TestResultHelper.AssertOnTestResults(testResults);
    }

    internal static void AssertGeneratorRunResultHasDiagnostics(
        string[] diagnosticCodes,
        (GeneratorRunResult GeneratorResult, ImmutableArray<Diagnostic> Diagnostics) generatorResult)
    {
        var collectedCodes = generatorResult.Diagnostics
            .Select(diagnostic => diagnostic.Id)
            .Order(StringComparer.Ordinal)
            .ToList();

        var orderedDiagnosticCodes = diagnosticCodes
            .Order(StringComparer.Ordinal)
            .ToList();

        if (collectedCodes.SequenceEqual(orderedDiagnosticCodes, StringComparer.Ordinal))
        {
            return;
        }

        var testResults = new List<TestResult>
        {
            new(true, 0, $"Expected error codes:{Environment.NewLine}{string.Join(", ", diagnosticCodes)}{Environment.NewLine}{Environment.NewLine}"),
            new(true, 0, $"Collected error codes:{Environment.NewLine}{string.Join(", ", collectedCodes)}{Environment.NewLine}{Environment.NewLine}"),
        };

        TestResultHelper.AssertOnTestResults(testResults);
    }

    /// <summary>
    /// Runs all three generators together on the given sources - the way a consumer project
    /// does - and asserts that no generator throws and that the resulting compilation
    /// (user code + generated code) has no errors.
    /// </summary>
    /// <remarks>
    /// The compilation mimics a minimal Avalonia consumer: the SDK implicit usings plus
    /// <c>Atc.XamlToolkit.Mvvm</c> and <c>Atc.XamlToolkit.Command</c>, nullable enabled, and
    /// references to <c>Atc.XamlToolkit</c>, <c>Atc.XamlToolkit.Avalonia</c> and Avalonia.
    /// </remarks>
    /// <param name="inputCodes">Source files to compile.</param>
    internal static void AssertCompilesWithAllGenerators(
        params string[] inputCodes)
    {
        var problems = CompileWithAllGenerators(inputCodes);
        if (problems.Count == 0)
        {
            return;
        }

        Assert.Fail(string.Join(Environment.NewLine, problems));
    }

    /// <summary>
    /// Runs all three generators together on the given sources and returns the generator
    /// exceptions and compile errors, followed by the generated sources.
    /// The list is empty when everything compiles.
    /// </summary>
    /// <param name="inputCodes">Source files to compile.</param>
    /// <returns>The problems found.</returns>
    internal static IReadOnlyList<string> CompileWithAllGenerators(
        params string[] inputCodes)
        => CompileWithAllGenerators(useConsumerGlobalUsings: true, inputCodes);

    /// <summary>
    /// Like <see cref="AssertCompilesWithAllGenerators"/>, but the consumer project has no
    /// global usings at all: the generated files must bring every namespace they need.
    /// </summary>
    /// <param name="inputCodes">Source files to compile.</param>
    internal static void AssertCompilesWithAllGeneratorsWithoutGlobalUsings(
        params string[] inputCodes)
    {
        var problems = CompileWithAllGenerators(useConsumerGlobalUsings: false, inputCodes);
        if (problems.Count == 0)
        {
            return;
        }

        Assert.Fail(string.Join(Environment.NewLine, problems));
    }

    /// <summary>
    /// Runs all three generators together on the given sources, in the same minimal Avalonia
    /// consumer compilation as <see cref="AssertCompilesWithAllGenerators"/>, and returns the
    /// generated source texts.
    /// </summary>
    /// <param name="inputCodes">Source files to compile.</param>
    /// <returns>The text of every generated file.</returns>
    internal static IReadOnlyList<string> GetSourcesGeneratedForAvaloniaConsumer(
        params string[] inputCodes)
        => RunAllGeneratorsForConsumer(useConsumerGlobalUsings: true, inputCodes, out _)
            .Results
            .SelectMany(x => x.GeneratedSources)
            .Select(x => x.SourceText.ToString())
            .ToList();

    /// <summary>
    /// Runs all three generators in the minimal Avalonia consumer compilation of
    /// <see cref="AssertCompilesWithAllGenerators"/>, emits the result and loads it, so a test can
    /// use the generated members at run time.
    /// </summary>
    /// <param name="inputCodes">Source files to compile.</param>
    /// <returns>The loaded assembly.</returns>
    internal static Assembly EmitAndLoadForAvaloniaConsumer(
        params string[] inputCodes)
    {
        RunAllGeneratorsForConsumer(useConsumerGlobalUsings: true, inputCodes, out var outputCompilation);

        using var stream = new MemoryStream();
        var emitResult = outputCompilation.Emit(stream);
        if (!emitResult.Success)
        {
            Assert.Fail(string.Join(Environment.NewLine, emitResult.Diagnostics.Where(x => x.Severity == DiagnosticSeverity.Error)));
        }

        return Assembly.Load(stream.ToArray());
    }

    internal static IReadOnlyList<string> GetGeneratorDiagnosticIdsForAvaloniaConsumer(
        params string[] inputCodes)
        => GetGeneratorDiagnosticsForAvaloniaConsumer(inputCodes)
            .Select(x => x.Id)
            .ToList();

    internal static IReadOnlyList<Diagnostic> GetGeneratorDiagnosticsForAvaloniaConsumer(
        params string[] inputCodes)
        => RunAllGeneratorsForConsumer(useConsumerGlobalUsings: true, inputCodes, out _)
            .Diagnostics
            .ToList();

    /// <summary>
    /// Runs all three generators for a library that references the core package only, with no
    /// platform package (a view-model library shared by a WPF and an Avalonia app), and returns the
    /// compile problems and the IDs of the generators' diagnostics.
    /// </summary>
    /// <param name="inputCodes">Source files to compile.</param>
    /// <returns>The compile problems, empty when the result compiles, and the diagnostic IDs.</returns>
    internal static (IReadOnlyList<string> Problems, IReadOnlyList<string> DiagnosticIds) CompileWithAllGeneratorsForCoreOnlyConsumer(
        params string[] inputCodes)
        => CompileWithReferences(
            ConsumerMetadataReferences.Value.Where(x => !IsPlatformReference(x)),
            inputCodes);

    /// <summary>
    /// Runs all three generators for a library that references neither the core package nor a platform package,
    /// so that the input can declare stand-ins of the toolkit's types, and returns the compile problems and the
    /// IDs of the generators' diagnostics.
    /// </summary>
    /// <param name="inputCodes">Source files to compile.</param>
    /// <returns>The compile problems, empty when the result compiles, and the diagnostic IDs.</returns>
    internal static (IReadOnlyList<string> Problems, IReadOnlyList<string> DiagnosticIds) CompileWithAllGeneratorsWithoutTheToolkit(
        params string[] inputCodes)
        => CompileWithReferences(
            ConsumerMetadataReferences.Value.Where(x => !IsPlatformReference(x) && !IsToolkitReference(x)),
            inputCodes);

    /// <summary>
    /// Runs all three generators together on the given sources and returns every warning and error of the result,
    /// the generators' own included, in the input as well as in the generated code, followed by the generated
    /// sources when there is one. It is for input without a warning of its own: a warning in the input, such as a
    /// difference between the two parts of a partial member, then comes from the generated code.
    /// </summary>
    /// <param name="withPlatformPackage">
    /// <see langword="true"/> for a library that references the Avalonia package, <see langword="false"/> for one
    /// that references the core package alone.
    /// </param>
    /// <param name="inputCodes">Source files to compile.</param>
    /// <returns>The warnings and errors, empty when there is none.</returns>
    internal static IReadOnlyList<string> GetEveryWarningWithAllGenerators(
        bool withPlatformPackage,
        params string[] inputCodes)
    {
        var runResult = RunAllGeneratorsForConsumer(
            useConsumerGlobalUsings: true,
            inputCodes,
            out var outputCompilation,
            withPlatformPackage ? null : ConsumerMetadataReferences.Value.Where(x => !IsPlatformReference(x)));

        var problems = runResult.Diagnostics
            .Concat(outputCompilation.GetDiagnostics())
            .Where(x => x.Severity >= DiagnosticSeverity.Warning)
            .Select(x => $"{x.Severity} {x.Id} {x.GetMessage(System.Globalization.CultureInfo.InvariantCulture)} @ {x.Location.GetLineSpan()}")
            .ToList();

        if (problems.Count > 0)
        {
            problems.AddRange(
                runResult.Results
                    .SelectMany(x => x.GeneratedSources)
                    .Select(x => $"{Environment.NewLine}----- {x.HintName}{Environment.NewLine}{x.SourceText}"));
        }

        return problems;
    }

    /// <summary>
    /// Runs one generator in the compilation of the platform the input selects (see <see cref="CreateCompilation"/>)
    /// and returns every warning and error of the result, the generator's own included, followed by the generated
    /// sources when there is one. The WPF and WinUI types are not referenced, so such an input declares the ones the
    /// generated code uses.
    /// </summary>
    /// <typeparam name="T">The generator type.</typeparam>
    /// <param name="inputCodes">Source files to compile.</param>
    /// <returns>The warnings and errors, empty when there is none.</returns>
    internal static IReadOnlyList<string> GetEveryWarning<T>(
        params string[] inputCodes)
        where T : IIncrementalGenerator, new()
        => GetEveryWarning<T>(CreateCompilation(inputCodes));

    /// <summary>
    /// Like <see cref="GetEveryWarning{T}(string[])"/>, with every file of the compilation, the generated ones
    /// included, parsed as the C# version given.
    /// </summary>
    /// <typeparam name="T">The generator type.</typeparam>
    /// <param name="languageVersion">The C# version.</param>
    /// <param name="inputCodes">Source files to compile.</param>
    /// <returns>The warnings and errors, empty when there is none.</returns>
    internal static IReadOnlyList<string> GetEveryWarningWithLanguageVersion<T>(
        LanguageVersion languageVersion,
        params string[] inputCodes)
        where T : IIncrementalGenerator, new()
    {
        var compilation = CreateCompilation(inputCodes);
        var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(languageVersion);
        var syntaxTrees = compilation.SyntaxTrees
            .Select(x => x.WithRootAndOptions(x.GetRoot(), parseOptions))
            .ToList();

        return GetEveryWarning<T>(compilation.RemoveAllSyntaxTrees().AddSyntaxTrees(syntaxTrees));
    }

    /// <summary>
    /// Runs the three generators on the input, in the compilation of the platform the input selects (see
    /// <see cref="CreateCompilation"/>), then the analyzer on the compilation they return, as a build does: the
    /// analyzer sees the generated files too.
    /// </summary>
    /// <typeparam name="TAnalyzer">The analyzer type.</typeparam>
    /// <param name="inputCodes">Source files to compile.</param>
    /// <returns>The analyzer's diagnostics, and the compile errors of the compilation it ran on.</returns>
    internal static async Task<(ImmutableArray<Diagnostic> Diagnostics, IReadOnlyList<string> Errors)> RunAnalyzerAfterGeneratorsAsync<TAnalyzer>(
        params string[] inputCodes)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            new ViewModelGenerator(),
            new FrameworkElementGenerator(),
            new ObservableDtoViewModelGenerator());
        driver.RunGeneratorsAndUpdateCompilation(CreateCompilation(inputCodes), out var outputCompilation, out _);

        var errors = outputCompilation
            .GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(x => x.Severity == DiagnosticSeverity.Error)
            .Select(x => $"{x.Id} {x.GetMessage(System.Globalization.CultureInfo.InvariantCulture)} @ {x.Location.GetLineSpan()}")
            .ToList();

        var diagnostics = await outputCompilation
            .WithAnalyzers([new TAnalyzer()])
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);

        return (diagnostics, errors);
    }

    /// <summary>
    /// Runs the three generators and then the analyzer as <see cref="RunAnalyzerAfterGeneratorsAsync{TAnalyzer}"/> does,
    /// with the analyzer's rules that are off by default turned on, as a project's <c>.editorconfig</c> turns them on.
    /// </summary>
    /// <typeparam name="TAnalyzer">The analyzer type.</typeparam>
    /// <param name="inputCodes">Source files to compile.</param>
    /// <returns>The analyzer's diagnostics, and the compile errors of the compilation it ran on.</returns>
    internal static Task<(ImmutableArray<Diagnostic> Diagnostics, IReadOnlyList<string> Errors)> RunRulesOffByDefaultAfterGeneratorsAsync<TAnalyzer>(
        params string[] inputCodes)
        where TAnalyzer : DiagnosticAnalyzer, new()
        => RunAnalyzerOnCompilationAfterGeneratorsAsync<TAnalyzer>(CreateCompilation(inputCodes), enableRulesOffByDefault: true);

    /// <summary>
    /// Runs the three generators and then the analyzer with its rules that are off by default turned on, with the input
    /// parsed as a C# version.
    /// </summary>
    /// <typeparam name="TAnalyzer">The analyzer type.</typeparam>
    /// <param name="languageVersion">The C# version of the input.</param>
    /// <param name="inputCodes">Source files to compile.</param>
    /// <returns>The analyzer's diagnostics, and the compile errors of the compilation it ran on.</returns>
    internal static Task<(ImmutableArray<Diagnostic> Diagnostics, IReadOnlyList<string> Errors)> RunRulesOffByDefaultAfterGeneratorsForLanguageVersionAsync<TAnalyzer>(
        LanguageVersion languageVersion,
        params string[] inputCodes)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        var compilation = CreateCompilation(inputCodes);
        var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(languageVersion);
        var syntaxTrees = compilation.SyntaxTrees
            .Select(x => x.WithRootAndOptions(x.GetRoot(), parseOptions))
            .ToList();

        return RunAnalyzerOnCompilationAfterGeneratorsAsync<TAnalyzer>(
            compilation.RemoveAllSyntaxTrees().AddSyntaxTrees(syntaxTrees),
            enableRulesOffByDefault: true);
    }

    /// <summary>
    /// Runs the three generators and then the analyzer with its rules that are off by default turned on, in the Avalonia
    /// consumer compilation of <see cref="CreateAvaloniaConsumerCompilation"/>, with the real Avalonia.
    /// </summary>
    /// <typeparam name="TAnalyzer">The analyzer type.</typeparam>
    /// <param name="inputCodes">Source files to compile.</param>
    /// <returns>The analyzer's diagnostics, and the compile errors of the compilation it ran on.</returns>
    internal static Task<(ImmutableArray<Diagnostic> Diagnostics, IReadOnlyList<string> Errors)> RunRulesOffByDefaultAfterGeneratorsForAvaloniaConsumerAsync<TAnalyzer>(
        params string[] inputCodes)
        where TAnalyzer : DiagnosticAnalyzer, new()
        => RunAnalyzerOnCompilationAfterGeneratorsAsync<TAnalyzer>(CreateAvaloniaConsumerCompilation(inputCodes), enableRulesOffByDefault: true);

    private static async Task<(ImmutableArray<Diagnostic> Diagnostics, IReadOnlyList<string> Errors)> RunAnalyzerOnCompilationAfterGeneratorsAsync<TAnalyzer>(
        Compilation compilation,
        bool enableRulesOffByDefault)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        var analyzer = new TAnalyzer();

        if (enableRulesOffByDefault)
        {
            var rulesOffByDefault = analyzer.SupportedDiagnostics
                .Where(x => !x.IsEnabledByDefault)
                .Select(x => new KeyValuePair<string, ReportDiagnostic>(x.Id, ReportDiagnostic.Info));
            compilation = compilation.WithOptions(compilation.Options.WithSpecificDiagnosticOptions(rulesOffByDefault));
        }

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [new ViewModelGenerator().AsSourceGenerator(), new FrameworkElementGenerator().AsSourceGenerator(), new ObservableDtoViewModelGenerator().AsSourceGenerator()],
            parseOptions: compilation.SyntaxTrees.FirstOrDefault()?.Options as CSharpParseOptions);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var errors = outputCompilation
            .GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(x => x.Severity == DiagnosticSeverity.Error)
            .Select(x => $"{x.Id} {x.GetMessage(System.Globalization.CultureInfo.InvariantCulture)} @ {x.Location.GetLineSpan()}")
            .ToList();

        var diagnostics = await outputCompilation
            .WithAnalyzers([analyzer])
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);

        return (diagnostics, errors);
    }

    /// <summary>
    /// Runs the three generators in the Avalonia consumer compilation of <see cref="CreateAvaloniaConsumerCompilation"/>,
    /// with the real Avalonia, then the analyzer on the compilation they return, as
    /// <see cref="RunAnalyzerAfterGeneratorsAsync{TAnalyzer}"/> does with platform stubs.
    /// </summary>
    /// <typeparam name="TAnalyzer">The analyzer.</typeparam>
    /// <param name="inputCodes">Source files to compile.</param>
    /// <returns>The analyzer's diagnostics and the compile errors.</returns>
    internal static async Task<(ImmutableArray<Diagnostic> Diagnostics, IReadOnlyList<string> Errors)> RunAnalyzerAfterGeneratorsForAvaloniaConsumerAsync<TAnalyzer>(
        params string[] inputCodes)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            new ViewModelGenerator(),
            new FrameworkElementGenerator(),
            new ObservableDtoViewModelGenerator());
        driver.RunGeneratorsAndUpdateCompilation(CreateAvaloniaConsumerCompilation(inputCodes), out var outputCompilation, out _);

        var errors = outputCompilation
            .GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(x => x.Severity == DiagnosticSeverity.Error)
            .Select(x => $"{x.Id} {x.GetMessage(System.Globalization.CultureInfo.InvariantCulture)} @ {x.Location.GetLineSpan()}")
            .ToList();

        var diagnostics = await outputCompilation
            .WithAnalyzers([new TAnalyzer()])
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);

        return (diagnostics, errors);
    }

    /// <summary>
    /// Runs the three generators on the input (see <see cref="CreateCompilation"/>), then the analyzers and
    /// suppressors given on the compilation they return, as a build does, and returns the warnings in the input files,
    /// the suppressed ones included (<see cref="Diagnostic.IsSuppressed"/>), and every analyzer exception (AD0001).
    /// </summary>
    /// <param name="analyzers">The analyzers and suppressors.</param>
    /// <param name="inputCodes">Source files to compile.</param>
    /// <returns>The warnings.</returns>
    internal static async Task<IReadOnlyList<Diagnostic>> GetInputWarningsAfterGeneratorsAsync(
        ImmutableArray<DiagnosticAnalyzer> analyzers,
        params string[] inputCodes)
    {
        var inputCompilation = CreateCompilation(inputCodes);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            new ViewModelGenerator(),
            new FrameworkElementGenerator(),
            new ObservableDtoViewModelGenerator());
        driver.RunGeneratorsAndUpdateCompilation(inputCompilation, out var outputCompilation, out _);

        var options = new CompilationWithAnalyzersOptions(
            new AnalyzerOptions([]),
            onAnalyzerException: null,
            concurrentAnalysis: false,
            logAnalyzerExecutionTime: false,
            reportSuppressedDiagnostics: true);
        var diagnostics = await outputCompilation
            .WithAnalyzers(analyzers, options)
            .GetAllDiagnosticsAsync(TestContext.Current.CancellationToken);

        var inputTrees = inputCompilation.SyntaxTrees.ToHashSet();
        return diagnostics
            .Where(x => x.Id == "AD0001" ||
                        (x.Severity == DiagnosticSeverity.Warning &&
                         x.Location.SourceTree is { } syntaxTree &&
                         inputTrees.Contains(syntaxTree)))
            .ToList();
    }

    private static IReadOnlyList<string> GetEveryWarning<T>(
        Compilation inputCompilation)
        where T : IIncrementalGenerator, new()
    {
        // The generated files are parsed as the input is, as in a project: a compilation has one language version.
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [new T().AsSourceGenerator()],
            parseOptions: inputCompilation.SyntaxTrees.FirstOrDefault()?.Options as CSharpParseOptions);
        driver = driver.RunGeneratorsAndUpdateCompilation(inputCompilation, out var outputCompilation, out var diagnostics);

        var problems = diagnostics
            .Concat(outputCompilation.GetDiagnostics())
            .Where(x => x.Severity >= DiagnosticSeverity.Warning)
            .Select(x => $"{x.Severity} {x.Id} {x.GetMessage(System.Globalization.CultureInfo.InvariantCulture)} @ {x.Location.GetLineSpan()}")
            .ToList();

        if (problems.Count > 0)
        {
            problems.AddRange(
                driver.GetRunResult().Results
                    .SelectMany(x => x.GeneratedSources)
                    .Select(x => $"{Environment.NewLine}----- {x.HintName}{Environment.NewLine}{x.SourceText}"));
        }

        return problems;
    }

    /// <summary>
    /// Runs all three generators for a library that references the core package only, as
    /// <see cref="CompileWithAllGeneratorsForCoreOnlyConsumer"/>, and returns the generated source texts.
    /// </summary>
    /// <param name="inputCodes">Source files to compile.</param>
    /// <returns>The text of every generated file.</returns>
    internal static IReadOnlyList<string> GetSourcesGeneratedForCoreOnlyConsumer(
        params string[] inputCodes)
        => RunAllGeneratorsForConsumer(
                useConsumerGlobalUsings: true,
                inputCodes,
                out _,
                ConsumerMetadataReferences.Value.Where(x => !IsPlatformReference(x)))
            .Results
            .SelectMany(x => x.GeneratedSources)
            .Select(x => x.SourceText.ToString())
            .ToList();

    /// <summary>
    /// Runs all three generators for a library that references the core package only, emits the result and
    /// loads it, so a test can run the generated members.
    /// </summary>
    /// <param name="inputCodes">Source files to compile.</param>
    /// <returns>The loaded assembly.</returns>
    internal static Assembly EmitAndLoadForCoreOnlyConsumer(
        params string[] inputCodes)
    {
        RunAllGeneratorsForConsumer(
            useConsumerGlobalUsings: true,
            inputCodes,
            out var outputCompilation,
            ConsumerMetadataReferences.Value.Where(x => !IsPlatformReference(x)));

        using var stream = new MemoryStream();
        var emitResult = outputCompilation.Emit(stream);
        if (!emitResult.Success)
        {
            Assert.Fail(string.Join(Environment.NewLine, emitResult.Diagnostics.Where(x => x.Severity == DiagnosticSeverity.Error)));
        }

        return Assembly.Load(stream.ToArray());
    }

    private static (IReadOnlyList<string> Problems, IReadOnlyList<string> DiagnosticIds) CompileWithReferences(
        IEnumerable<MetadataReference> references,
        string[] inputCodes)
    {
        var runResult = RunAllGeneratorsForConsumer(
            useConsumerGlobalUsings: true,
            inputCodes,
            out var outputCompilation,
            references);

        return (
            CollectCompileProblems(runResult, outputCompilation, []),
            runResult.Diagnostics.Select(x => x.Id).ToList());
    }

    private static bool IsToolkitReference(MetadataReference reference)
        => Path.GetFileName(reference.Display ?? string.Empty).Equals("Atc.XamlToolkit.dll", StringComparison.Ordinal);

    private static bool IsPlatformReference(MetadataReference reference)
    {
        var fileName = Path.GetFileName(reference.Display ?? string.Empty);
        return fileName.StartsWith("Avalonia.", StringComparison.Ordinal) ||
               fileName.Equals("Atc.XamlToolkit.Avalonia.dll", StringComparison.Ordinal);
    }

    private static IReadOnlyList<string> CompileWithAllGenerators(
        bool useConsumerGlobalUsings,
        string[] inputCodes)
    {
        var runResult = RunAllGeneratorsForConsumer(useConsumerGlobalUsings, inputCodes, out var outputCompilation);

        var problems = new List<string>();

        foreach (var result in runResult.Results.Where(x => x.Exception is not null))
        {
            problems.Add($"Generator exception: {result.Exception!.GetType().Name}: {result.Exception.Message}");
        }

        return CollectCompileProblems(runResult, outputCompilation, problems);
    }

    private static GeneratorDriverRunResult RunAllGeneratorsForConsumer(
        bool useConsumerGlobalUsings,
        string[] inputCodes,
        out Compilation outputCompilation,
        IEnumerable<MetadataReference>? references = null)
    {
        const string consumerGlobalUsings =
            """
            global using System;
            global using System.Collections.Generic;
            global using System.IO;
            global using System.Linq;
            global using System.Threading;
            global using System.Threading.Tasks;
            global using Atc.XamlToolkit.Command;
            global using Atc.XamlToolkit.Mvvm;
            """;

        var syntaxTrees = inputCodes
            .Prepend(useConsumerGlobalUsings ? consumerGlobalUsings : "// No global usings.")
            .Select((source, index) => CSharpSyntaxTree.ParseText(source, path: $"Input{index}.cs"))
            .ToArray();

        var inputCompilation = CSharpCompilation.Create(
            "compilation",
            syntaxTrees,
            references ?? ConsumerMetadataReferences.Value,
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            new ViewModelGenerator().AsSourceGenerator(),
            new ObservableDtoViewModelGenerator().AsSourceGenerator(),
            new FrameworkElementGenerator().AsSourceGenerator());

        driver = driver.RunGeneratorsAndUpdateCompilation(
            inputCompilation,
            out outputCompilation,
            out _);

        return driver.GetRunResult();
    }

    private static IReadOnlyList<string> CollectCompileProblems(
        GeneratorDriverRunResult runResult,
        Compilation outputCompilation,
        List<string> problems)
    {
        problems.AddRange(
            outputCompilation
                .GetDiagnostics()
                .Where(x => x.Severity == DiagnosticSeverity.Error)
                .Select(x => $"Compile error: {x.Id} {x.GetMessage(System.Globalization.CultureInfo.InvariantCulture)} @ {x.Location.GetLineSpan()}"));

        // Consumers commonly build with warnings as errors, so a warning inside generated
        // code breaks their build just like an error. Warnings in the test input are the
        // input's own business.
        problems.AddRange(
            outputCompilation
                .GetDiagnostics()
                .Where(x => x.Severity == DiagnosticSeverity.Warning &&
                            x.Location.SourceTree?.FilePath.EndsWith(".g.cs", StringComparison.Ordinal) == true)
                .Select(x => $"Warning in generated code: {x.Id} {x.GetMessage(System.Globalization.CultureInfo.InvariantCulture)} @ {x.Location.GetLineSpan()}"));

        if (problems.Count > 0)
        {
            problems.AddRange(
                runResult.Results
                    .SelectMany(x => x.GeneratedSources)
                    .Select(x => $"{Environment.NewLine}----- {x.HintName}{Environment.NewLine}{x.SourceText}"));
        }

        return problems;
    }

    private static readonly Lazy<MetadataReference[]> ConsumerMetadataReferences = new(CreateConsumerMetadataReferences);

    private static MetadataReference[] CreateConsumerMetadataReferences()
    {
        var frameworkAssemblies = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path =>
            {
                var fileName = Path.GetFileName(path);
                return fileName.StartsWith("System.", StringComparison.Ordinal)
                       || fileName is "mscorlib.dll" or "netstandard.dll";
            });

        var consumerAssemblies = Directory
            .GetFiles(AppContext.BaseDirectory, "*.dll")
            .Where(path =>
            {
                var fileName = Path.GetFileName(path);
                return fileName is "Atc.XamlToolkit.dll" or "Atc.XamlToolkit.Avalonia.dll"
                       || fileName.StartsWith("Avalonia.", StringComparison.Ordinal);
            });

        return frameworkAssemblies
            .Concat(consumerAssemblies)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToArray();
    }

    /// <summary>
    /// The compilation of an Avalonia consumer project with the real Avalonia, the toolkit and its Avalonia package, as
    /// <see cref="GetSourcesGeneratedForAvaloniaConsumer"/> compiles one: the sources are <c>Input0.cs</c>,
    /// <c>Input1.cs</c> and so on, and the global usings of a consumer come last.
    /// </summary>
    /// <param name="sources">The C# sources of the consumer project.</param>
    /// <returns>The compilation of the sources and the global usings.</returns>
    internal static Compilation CreateAvaloniaConsumerCompilation(
        params string[] sources)
    {
        const string consumerGlobalUsings =
            """
            global using System;
            global using System.Collections.Generic;
            global using System.IO;
            global using System.Linq;
            global using System.Threading;
            global using System.Threading.Tasks;
            global using Atc.XamlToolkit.Command;
            global using Atc.XamlToolkit.Mvvm;
            """;

        var syntaxTrees = sources
            .Select((source, index) => CSharpSyntaxTree.ParseText(source, path: $"Input{index}.cs"))
            .Append(CSharpSyntaxTree.ParseText(consumerGlobalUsings, path: "ConsumerGlobalUsings.cs"))
            .ToArray();

        return CSharpCompilation.Create(
            "compilation",
            syntaxTrees,
            ConsumerMetadataReferences.Value,
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));
    }

    /// <summary>
    /// The compilation of a consumer project of the platform the input selects: the toolkit's attributes
    /// resolve, as in a consumer's build. Every source has a path of its own, so a diagnostic finds its tree,
    /// and the global usings come last, so the index of a source is its index in the compilation.
    /// </summary>
    /// <param name="sources">The C# sources of the consumer project, whose platform stubs select the platform.</param>
    /// <returns>The compilation of the sources and the platform's global usings.</returns>
    internal static Compilation CreateCompilation(params string[] sources)
    {
        var platform = TestPlatformReferences.Detect(sources);

        var syntaxTrees = sources
            .Select((source, index) => CSharpSyntaxTree.ParseText(source, path: $"Input{index}.cs"))
            .Append(CSharpSyntaxTree.ParseText(TestPlatformReferences.GlobalUsings(platform), path: TestPlatformReferences.GlobalUsingsPath))
            .ToArray();

        return CSharpCompilation.Create(
            "compilation",
            syntaxTrees,
            TestPlatformReferences.For(platform),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }
}