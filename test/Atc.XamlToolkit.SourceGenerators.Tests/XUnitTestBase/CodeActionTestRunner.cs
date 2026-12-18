namespace Atc.XamlToolkit.SourceGenerators.Tests.XUnitTestBase;

/// <summary>
/// Runs a code fix or a code refactoring as the IDE does: on a workspace project whose compilation has the files the
/// toolkit's generators make, so a diagnostic about a generated member is reported and the fix can bind to that member.
/// </summary>
/// <remarks>
/// The project is the compilation of <see cref="GeneratorTestBase.CreateCompilation"/>: the same sources, file paths,
/// references and options, with the three generators as an analyzer reference, which the workspace runs.
/// </remarks>
internal static class CodeActionTestRunner
{
    /// <summary>
    /// The marker of the caret in the first source of a refactoring, where the refactoring is asked for.
    /// </summary>
    public const string Caret = "$$";

    /// <summary>
    /// The titles of the refactorings the provider offers at the caret.
    /// </summary>
    /// <typeparam name="TRefactoring">The refactoring provider.</typeparam>
    /// <param name="sources">The C# sources of the consumer project; the first marks the caret with <see cref="Caret"/>.</param>
    /// <returns>The titles of the refactorings offered.</returns>
    public static Task<IReadOnlyList<string>> GetRefactoringTitlesAsync<TRefactoring>(
        params string[] sources)
        where TRefactoring : CodeRefactoringProvider, new()
        => GetRefactoringTitlesAsync<TRefactoring>(languageVersion: null, sources);

    /// <summary>
    /// The titles of the refactorings the provider offers at the caret, with the sources parsed as a C# version.
    /// </summary>
    /// <typeparam name="TRefactoring">The refactoring provider.</typeparam>
    /// <param name="languageVersion">The C# version of the project.</param>
    /// <param name="sources">The C# sources of the consumer project; the first marks the caret with <see cref="Caret"/>.</param>
    /// <returns>The titles of the refactorings offered.</returns>
    public static Task<IReadOnlyList<string>> GetRefactoringTitlesForLanguageVersionAsync<TRefactoring>(
        LanguageVersion languageVersion,
        params string[] sources)
        where TRefactoring : CodeRefactoringProvider, new()
        => GetRefactoringTitlesAsync<TRefactoring>(languageVersion, sources);

    /// <summary>
    /// Applies the one refactoring the provider offers at the caret.
    /// </summary>
    /// <typeparam name="TRefactoring">The refactoring provider.</typeparam>
    /// <param name="sources">The C# sources of the consumer project; the first marks the caret with <see cref="Caret"/>.</param>
    /// <returns>The sources after the refactoring, in the order given, without the caret.</returns>
    public static Task<string[]> ApplyRefactoringAsync<TRefactoring>(
        params string[] sources)
        where TRefactoring : CodeRefactoringProvider, new()
        => ApplyRefactoringAsync<TRefactoring>(GeneratorTestBase.CreateCompilation, sources);

    /// <summary>
    /// Applies the one refactoring the provider offers at the caret, in an Avalonia consumer project with the real
    /// Avalonia (<see cref="GeneratorTestBase.CreateAvaloniaConsumerCompilation"/>).
    /// </summary>
    /// <typeparam name="TRefactoring">The refactoring provider.</typeparam>
    /// <param name="sources">The C# sources of the consumer project; the first marks the caret with <see cref="Caret"/>.</param>
    /// <returns>The sources after the refactoring, in the order given, without the caret.</returns>
    public static Task<string[]> ApplyRefactoringForAvaloniaConsumerAsync<TRefactoring>(
        params string[] sources)
        where TRefactoring : CodeRefactoringProvider, new()
        => ApplyRefactoringAsync<TRefactoring>(GeneratorTestBase.CreateAvaloniaConsumerCompilation, sources);

    private static async Task<string[]> ApplyRefactoringAsync<TRefactoring>(
        Func<string[], Compilation> createCompilation,
        string[] sources)
        where TRefactoring : CodeRefactoringProvider, new()
    {
        var (sourcesWithoutCaret, caret) = TakeCaret(sources);
        using var workspace = new AdhocWorkspace();
        var project = CreateProject(workspace, createCompilation(sourcesWithoutCaret));
        await AssertCompilesAsync(project);

        var action = (await GetRefactoringsAsync<TRefactoring>(project, caret)).Should().ContainSingle().Which;
        return await GetSourcesAsync(await ApplyAsync(action), sources.Length);
    }

    /// <summary>
    /// Reports the analyzer's diagnostics on the sources and the titles of the code fixes the provider offers for each.
    /// </summary>
    /// <typeparam name="TAnalyzer">The analyzer that reports the diagnostics.</typeparam>
    /// <typeparam name="TCodeFix">The code fix provider.</typeparam>
    /// <param name="sources">The C# sources of the consumer project.</param>
    /// <returns>The text at each diagnostic's location, in source order, with the titles of the fixes offered.</returns>
    public static async Task<IReadOnlyList<(string Text, IReadOnlyList<string> Titles)>> GetCodeFixesAsync<TAnalyzer, TCodeFix>(
        params string[] sources)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TCodeFix : CodeFixProvider, new()
    {
        using var workspace = new AdhocWorkspace();
        var project = CreateProject(workspace, sources);
        var diagnostics = await GetDiagnosticsAsync<TAnalyzer>(project);

        var result = new List<(string Text, IReadOnlyList<string> Titles)>();

        foreach (var diagnostic in diagnostics)
        {
            var actions = await GetCodeFixesAsync(new TCodeFix(), project, diagnostic);
            var text = (await diagnostic.Location.SourceTree!.GetTextAsync(TestContext.Current.CancellationToken))
                .ToString(diagnostic.Location.SourceSpan);
            result.Add((text, actions.Select(x => x.Title).ToList()));
        }

        return result;
    }

    /// <summary>
    /// Applies the code fix of the one diagnostic that has a fix.
    /// </summary>
    /// <typeparam name="TAnalyzer">The analyzer that reports the diagnostics.</typeparam>
    /// <typeparam name="TCodeFix">The code fix provider.</typeparam>
    /// <param name="sources">The C# sources of the consumer project.</param>
    /// <returns>The sources after the fix, in the order given.</returns>
    public static Task<string[]> ApplyCodeFixAsync<TAnalyzer, TCodeFix>(
        params string[] sources)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TCodeFix : CodeFixProvider, new()
        => ApplyCodeFixAsync<TAnalyzer, TCodeFix>(GeneratorTestBase.CreateCompilation(sources), sources.Length);

    /// <summary>
    /// Applies the code fix of the one diagnostic that has a fix, in an Avalonia consumer project with the real
    /// Avalonia (<see cref="GeneratorTestBase.CreateAvaloniaConsumerCompilation"/>).
    /// </summary>
    /// <typeparam name="TAnalyzer">The analyzer that reports the diagnostics.</typeparam>
    /// <typeparam name="TCodeFix">The code fix provider.</typeparam>
    /// <param name="sources">The C# sources of the consumer project.</param>
    /// <returns>The sources after the fix, in the order given.</returns>
    public static Task<string[]> ApplyCodeFixForAvaloniaConsumerAsync<TAnalyzer, TCodeFix>(
        params string[] sources)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TCodeFix : CodeFixProvider, new()
        => ApplyCodeFixAsync<TAnalyzer, TCodeFix>(GeneratorTestBase.CreateAvaloniaConsumerCompilation(sources), sources.Length);

    private static async Task<string[]> ApplyCodeFixAsync<TAnalyzer, TCodeFix>(
        Compilation compilation,
        int sourceCount)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TCodeFix : CodeFixProvider, new()
    {
        using var workspace = new AdhocWorkspace();
        var project = CreateProject(workspace, compilation);
        var diagnostics = await GetDiagnosticsAsync<TAnalyzer>(project);

        var actions = new List<CodeAction>();

        foreach (var diagnostic in diagnostics)
        {
            actions.AddRange(await GetCodeFixesAsync(new TCodeFix(), project, diagnostic));
        }

        var action = actions.Should().ContainSingle("one diagnostic has one fix").Which;
        return await GetSourcesAsync(await ApplyAsync(action), sourceCount);
    }

    /// <summary>
    /// Applies the code fix to every diagnostic of the document of the first one at once, with the provider's
    /// Fix All, as the IDE's "Fix all occurrences in document" does.
    /// </summary>
    /// <typeparam name="TAnalyzer">The analyzer that reports the diagnostics.</typeparam>
    /// <typeparam name="TCodeFix">The code fix provider.</typeparam>
    /// <param name="sources">The C# sources of the consumer project.</param>
    /// <returns>The sources after the fix, in the order given.</returns>
    public static Task<string[]> ApplyFixAllInDocumentAsync<TAnalyzer, TCodeFix>(
        params string[] sources)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TCodeFix : CodeFixProvider, new()
        => ApplyFixAllAsync<TAnalyzer, TCodeFix>(FixAllScope.Document, sources);

    /// <summary>
    /// Applies the code fix to every diagnostic in the scope at once, with the provider's Fix All, as the IDE's "Fix all
    /// occurrences in" does: the fix of the first diagnostic with one gives the equivalence key, and the Fix All gets every
    /// id the provider fixes. <see cref="ApplyFixAllAsDotnetFormatAsync{TAnalyzer, TCodeFix}(string, string[])"/> runs it as <c>dotnet format</c> does.
    /// </summary>
    /// <typeparam name="TAnalyzer">The analyzer that reports the diagnostics.</typeparam>
    /// <typeparam name="TCodeFix">The code fix provider.</typeparam>
    /// <param name="scope">The scope: the document of the first diagnostic with a fix, its project or the solution.</param>
    /// <param name="sources">The C# sources of the consumer project.</param>
    /// <returns>The sources after the fix, in the order given.</returns>
    public static async Task<string[]> ApplyFixAllAsync<TAnalyzer, TCodeFix>(
        FixAllScope scope,
        params string[] sources)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TCodeFix : CodeFixProvider, new()
    {
        using var workspace = new AdhocWorkspace();
        var project = CreateProject(workspace, sources);
        var diagnostics = await GetDiagnosticsAsync<TAnalyzer>(project);

        var codeFix = new TCodeFix();
        CodeAction? firstAction = null;
        Diagnostic? firstDiagnostic = null;

        foreach (var diagnostic in diagnostics)
        {
            var actions = await GetCodeFixesAsync(codeFix, project, diagnostic);
            if (actions.Count > 0)
            {
                firstAction = actions[0];
                firstDiagnostic = diagnostic;
                break;
            }
        }

        firstAction.Should().NotBeNull("a diagnostic has a fix");
        var fixAllProvider = codeFix.GetFixAllProvider();
        fixAllProvider.Should().NotBeNull();

        var fixAllContext = new FixAllContext(
            project.GetDocument(firstDiagnostic!.Location.SourceTree)!,
            codeFix,
            scope,
            firstAction!.EquivalenceKey,
            codeFix.FixableDiagnosticIds,
            new KnownDiagnosticProvider(diagnostics),
            TestContext.Current.CancellationToken);

        var fixAllAction = await fixAllProvider!.GetFixAsync(fixAllContext);
        fixAllAction.Should().NotBeNull();
        return await GetSourcesAsync(await ApplyAsync(fixAllAction!), sources.Length);
    }

    private static async Task<IReadOnlyList<string>> GetRefactoringTitlesAsync<TRefactoring>(
        LanguageVersion? languageVersion,
        string[] sources)
        where TRefactoring : CodeRefactoringProvider, new()
    {
        var (sourcesWithoutCaret, caret) = TakeCaret(sources);
        using var workspace = new AdhocWorkspace();
        var project = CreateProject(workspace, sourcesWithoutCaret);

        if (languageVersion is { } version)
        {
            project = project.WithParseOptions(((CSharpParseOptions)project.ParseOptions!).WithLanguageVersion(version));
        }

        await AssertCompilesAsync(project);
        return (await GetRefactoringsAsync<TRefactoring>(project, caret)).Select(x => x.Title).ToList();
    }

    private static async Task<IReadOnlyList<CodeAction>> GetRefactoringsAsync<TRefactoring>(
        Project project,
        int caret)
        where TRefactoring : CodeRefactoringProvider, new()
    {
        var document = project.Documents.Single(x => string.Equals(x.FilePath, "Input0.cs", StringComparison.Ordinal));
        var actions = new List<CodeAction>();
        var context = new CodeRefactoringContext(
            document,
            new TextSpan(caret, 0),
            actions.Add,
            TestContext.Current.CancellationToken);

        await new TRefactoring().ComputeRefactoringsAsync(context);
        return actions;
    }

    private static (string[] Sources, int Caret) TakeCaret(string[] sources)
    {
        var caret = sources[0].IndexOf(Caret, StringComparison.Ordinal);
        caret.Should().BeGreaterThanOrEqualTo(0, "the first source marks the caret");
        return ([sources[0].Remove(caret, Caret.Length), .. sources.Skip(1)], caret);
    }

    private static Project CreateProject(
        AdhocWorkspace workspace,
        string[] sources)
        => CreateProject(workspace, GeneratorTestBase.CreateCompilation(sources));

    private static Project CreateProject(
        AdhocWorkspace workspace,
        Compilation compilation)
        => AddProject(workspace.CurrentSolution, compilation, "TestProject");

    private static Project AddProject(
        Solution solution,
        Compilation compilation,
        string name)
    {
        var projectId = ProjectId.CreateNewId();
        solution = solution.AddProject(
            ProjectInfo.Create(
                projectId,
                VersionStamp.Default,
                name: name,
                assemblyName: compilation.AssemblyName!,
                LanguageNames.CSharp,
                compilationOptions: compilation.Options,
                parseOptions: compilation.SyntaxTrees.First().Options,
                metadataReferences: compilation.References,
                analyzerReferences: [new ToolkitGeneratorsReference()]));

        foreach (var syntaxTree in compilation.SyntaxTrees)
        {
            solution = solution.AddDocument(
                DocumentId.CreateNewId(projectId),
                syntaxTree.FilePath,
                syntaxTree.GetText(TestContext.Current.CancellationToken),
                filePath: syntaxTree.FilePath);
        }

        return solution.GetProject(projectId)!;
    }

    /// <summary>
    /// Applies the Fix All of one diagnostic id to the solution as <c>dotnet format analyzers --diagnostics</c> does: it
    /// asks the fix of the first diagnostic of the solution, of any id, for the equivalence key, which is <c>null</c> when
    /// that diagnostic has no fix, and gives the Fix All the one id. It runs the fix once for each project, as
    /// <c>dotnet format</c> gathers the code fixes of every project, each with the diagnostics found before the first run,
    /// and fails when a run gets no Fix All action, for which <c>dotnet format</c> prints "Unable to fix".
    /// </summary>
    /// <typeparam name="TAnalyzer">The analyzer that reports the diagnostics.</typeparam>
    /// <typeparam name="TCodeFix">The code fix provider.</typeparam>
    /// <param name="diagnosticId">The id of the run.</param>
    /// <param name="sources">The C# sources of the consumer project.</param>
    /// <returns>The sources after the fix, in the order given.</returns>
    public static async Task<string[]> ApplyFixAllAsDotnetFormatAsync<TAnalyzer, TCodeFix>(
        string diagnosticId,
        params string[] sources)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TCodeFix : CodeFixProvider, new()
        => (await ApplyFixAllInProjectsAsDotnetFormatAsync<TAnalyzer, TCodeFix>(diagnosticId, projectCount: 1, sources))[0];

    /// <summary>
    /// Like <see cref="ApplyFixAllAsDotnetFormatAsync{TAnalyzer, TCodeFix}(string, string[])"/>, in two projects that hold the same files, as a project with two
    /// target frameworks has them: each file is a document of both, linked by its path.
    /// </summary>
    /// <typeparam name="TAnalyzer">The analyzer that reports the diagnostics.</typeparam>
    /// <typeparam name="TCodeFix">The code fix provider.</typeparam>
    /// <param name="diagnosticId">The id of the run.</param>
    /// <param name="sources">The C# sources of the consumer project.</param>
    /// <returns>The sources of each project after the fix, in the order given.</returns>
    public static Task<IReadOnlyList<string[]>> ApplyFixAllAsDotnetFormatInTwoTargetsAsync<TAnalyzer, TCodeFix>(
        string diagnosticId,
        params string[] sources)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TCodeFix : CodeFixProvider, new()
        => ApplyFixAllInProjectsAsDotnetFormatAsync<TAnalyzer, TCodeFix>(diagnosticId, projectCount: 2, sources);

    private static async Task<IReadOnlyList<string[]>> ApplyFixAllInProjectsAsDotnetFormatAsync<TAnalyzer, TCodeFix>(
        string diagnosticId,
        int projectCount,
        string[] sources)
        where TAnalyzer : DiagnosticAnalyzer, new()
        where TCodeFix : CodeFixProvider, new()
    {
        using var workspace = new AdhocWorkspace();
        var compilation = GeneratorTestBase.CreateCompilation(sources);
        var solution = workspace.CurrentSolution;
        var projectIds = new List<ProjectId>();

        for (var i = 0; i < projectCount; i++)
        {
            var project = AddProject(solution, compilation, $"TestProject{i}");
            solution = project.Solution;
            projectIds.Add(project.Id);
        }

        var diagnosticsByProject = new Dictionary<Project, ImmutableArray<Diagnostic>>();

        foreach (var projectId in projectIds)
        {
            var project = solution.GetProject(projectId)!;
            diagnosticsByProject.Add(project, await GetDiagnosticsAsync<TAnalyzer>(project));
        }

        var first = diagnosticsByProject.Values.SelectMany(x => x).Should().NotBeEmpty().And.Subject.First();
        var diagnosticProvider = new DotnetFormatDiagnosticProvider(diagnosticsByProject);

        foreach (var codeFix in projectIds.Select(_ => new TCodeFix()))
        {
            // A run does nothing when the solution no longer has the syntax tree of the first diagnostic: a run before changed its file.
            if (solution.GetDocument(first.Location.SourceTree) is not { } document)
            {
                continue;
            }

            var actions = await GetCodeFixesAsync(codeFix, document.Project, first);

            var fixAllContext = new FixAllContext(
                document,
                codeFix,
                FixAllScope.Solution,
                actions.Count > 0 ? actions[0].EquivalenceKey : null,
                [diagnosticId],
                diagnosticProvider,
                TestContext.Current.CancellationToken);

            var fixAllAction = await codeFix.GetFixAllProvider()!.GetFixAsync(fixAllContext);
            fixAllAction.Should().NotBeNull("dotnet format prints \"Unable to fix\" when the provider returns no Fix All action");
            solution = await ApplyAsync(fixAllAction!);
        }

        var result = new List<string[]>();

        foreach (var projectId in projectIds)
        {
            result.Add(await GetSourcesAsync(solution.GetProject(projectId)!, sources.Length));
        }

        return result;
    }

    private static async Task<Compilation> AssertCompilesAsync(Project project)
    {
        var compilation = (await project.GetCompilationAsync(TestContext.Current.CancellationToken))!;
        compilation.SyntaxTrees.Count().Should().BeGreaterThan(project.Documents.Count(), "the workspace runs the generators");

        var errors = compilation
            .GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(x => x.Severity == DiagnosticSeverity.Error)
            .Select(x => $"{x.Id} {x.GetMessage(System.Globalization.CultureInfo.InvariantCulture)} @ {x.Location.GetLineSpan()}");
        errors.Should().BeEmpty("the input compiles with the generated code");

        return compilation;
    }

    /// <summary>
    /// The analyzer's diagnostics, its rules that are off by default turned on, as a project that turns them on in its
    /// <c>.editorconfig</c> has them.
    /// </summary>
    /// <typeparam name="TAnalyzer">The analyzer.</typeparam>
    /// <param name="project">The project, which compiles.</param>
    /// <returns>The diagnostics, by file and position.</returns>
    private static async Task<ImmutableArray<Diagnostic>> GetDiagnosticsAsync<TAnalyzer>(
        Project project)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        var compilation = await AssertCompilesAsync(project);
        var analyzer = new TAnalyzer();
        var rulesOffByDefault = analyzer.SupportedDiagnostics
            .Where(x => !x.IsEnabledByDefault)
            .Select(x => new KeyValuePair<string, ReportDiagnostic>(x.Id, ReportDiagnostic.Info));
        var diagnostics = await compilation
            .WithOptions(compilation.Options.WithSpecificDiagnosticOptions(compilation.Options.SpecificDiagnosticOptions.SetItems(rulesOffByDefault)))
            .WithAnalyzers([analyzer])
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);

        return
        [
            .. diagnostics
                .OrderBy(x => x.Location.SourceTree?.FilePath, StringComparer.Ordinal)
                .ThenBy(x => x.Location.SourceSpan.Start),
        ];
    }

    private static async Task<IReadOnlyList<CodeAction>> GetCodeFixesAsync(
        CodeFixProvider codeFix,
        Project project,
        Diagnostic diagnostic)
    {
        if (!codeFix.FixableDiagnosticIds.Contains(diagnostic.Id, StringComparer.Ordinal))
        {
            return [];
        }

        var actions = new List<CodeAction>();
        var context = new CodeFixContext(
            project.GetDocument(diagnostic.Location.SourceTree)!,
            diagnostic,
            (action, _) => actions.Add(action),
            TestContext.Current.CancellationToken);

        await codeFix.RegisterCodeFixesAsync(context);
        return actions;
    }

    private static async Task<Solution> ApplyAsync(CodeAction action)
    {
        var operations = await action.GetOperationsAsync(TestContext.Current.CancellationToken);
        return operations.OfType<ApplyChangesOperation>().Should().ContainSingle().Which.ChangedSolution;
    }

    private static Task<string[]> GetSourcesAsync(
        Solution solution,
        int count)
        => GetSourcesAsync(solution.Projects.Single(), count);

    private static async Task<string[]> GetSourcesAsync(
        Project project,
        int count)
    {
        var documents = project.Documents.ToList();
        var sources = new string[count];

        for (var i = 0; i < count; i++)
        {
            var document = documents.Single(x => string.Equals(x.FilePath, $"Input{i}.cs", StringComparison.Ordinal));
            sources[i] = (await document.GetTextAsync(TestContext.Current.CancellationToken)).ToString();
        }

        return sources;
    }
}