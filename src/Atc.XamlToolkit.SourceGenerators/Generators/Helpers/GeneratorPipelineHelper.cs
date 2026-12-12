namespace Atc.XamlToolkit.SourceGenerators.Generators.Helpers;

/// <summary>
/// The parts of the generators' pipelines that are the same in each generator.
/// </summary>
internal static class GeneratorPipelineHelper
{
    /// <summary>
    /// Gets one model per class from the declarations the syntax predicate picks, each model with a hint name
    /// that no other class of the generator has.
    /// </summary>
    /// <typeparam name="T">The type of the models.</typeparam>
    /// <param name="syntaxProvider">The syntax provider of the generator's context.</param>
    /// <param name="predicate">Picks the declarations to look at.</param>
    /// <param name="transform">Gets the model of a declaration; <c>null</c> when there is nothing to generate.</param>
    /// <param name="targetTrackingName">The tracking name of the models per declaration.</param>
    /// <param name="deduplicatedTrackingName">The tracking name of the models per class.</param>
    /// <param name="getHintName">Gets the hint name of a model, without extension.</param>
    /// <param name="withHintName">Copies a model with another hint name.</param>
    /// <returns>One model per class.</returns>
    public static IncrementalValuesProvider<T> CreateOnePerClass<T>(
        this SyntaxValueProvider syntaxProvider,
        Func<SyntaxNode, CancellationToken, bool> predicate,
        Func<GeneratorSyntaxContext, CancellationToken, T?> transform,
        string targetTrackingName,
        string deduplicatedTrackingName,
        Func<T, string> getHintName,
        Func<T, string, T> withHintName)
        where T : class
        => syntaxProvider
            .CreateSyntaxProvider(predicate, transform)
            .Where(static target => target is not null)
            .WithTrackingName(targetTrackingName)
            .Collect()
            .Select((targets, _) => HintNameHelper.ToOnePerClassWithUniqueHintNames(targets, getHintName, withHintName))
            .WithTrackingName(deduplicatedTrackingName)
            .SelectMany(static (targets, _) => targets);

    /// <summary>
    /// Reports the problems of the models that have something to report. The diagnostics point into the syntax
    /// trees of the compilation, so that <c>#pragma</c> applies to them. Only those models are combined with
    /// the compilation, so an edit does not regenerate the files of the others.
    /// </summary>
    /// <typeparam name="T">The type of the models.</typeparam>
    /// <param name="context">The generator's context.</param>
    /// <param name="models">The models.</param>
    /// <param name="hasAnythingToReport">Whether a model has something to report.</param>
    /// <param name="report">Reports the problems of a model.</param>
    public static void RegisterProblemsOutput<T>(
        this IncrementalGeneratorInitializationContext context,
        IncrementalValuesProvider<T> models,
        Func<T, bool> hasAnythingToReport,
        Action<SourceProductionContext, T, Compilation> report)
        => context.RegisterSourceOutput(
            models
                .Where(hasAnythingToReport)
                .Combine(context.CompilationProvider),
            (spc, pair) => report(spc, pair.Left, pair.Right));
}