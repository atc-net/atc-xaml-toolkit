namespace Atc.XamlToolkit.SourceGenerators.Generators;

/// <summary>
/// Source generator for generating framework element properties and commands.
/// </summary>
[Generator]
public sealed class FrameworkElementGenerator : IIncrementalGenerator
{
    /// <summary>
    /// Initializes the source generator.
    /// </summary>
    /// <param name="context">The initialization context.</param>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        //// #if DEBUG
        ////         if (!System.Diagnostics.Debugger.IsAttached)
        ////         {
        ////             System.Diagnostics.Debugger.Launch();
        ////         }
        //// #endif

        var viewModelsToGenerate = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (syntaxNode, _) => FrameworkElementGeneratorHelper.IsSyntaxTarget(syntaxNode),
                transform: static (context, _) => FrameworkElementGeneratorHelper.GetSemanticTarget(context))
            .Where(static target => target is not null)
            .WithTrackingName("FrameworkElementGenerator.SemanticTarget")
            .Collect()
            .Select(static (viewModels, _) => HintNameHelper.ToOnePerClassWithUniqueHintNames(
                viewModels,
                static vm => vm.HintNameOrDefault,
                static (vm, hintName) => vm with { HintName = hintName }))
            .WithTrackingName("FrameworkElementGenerator.Deduplicated")
            .SelectMany(static (viewModels, _) => viewModels);

        // One output per class: an edit only regenerates the files of the classes whose model changed.
        context.RegisterSourceOutput(
            viewModelsToGenerate,
            static (spc, source) => Execute(spc, source));

        // The diagnostics point into the syntax trees of the compilation, so that #pragma
        // applies to them. Only the classes with something to report are combined with it,
        // so an edit does not regenerate the files of the others.
        context.RegisterSourceOutput(
            viewModelsToGenerate
                .Where(static x => x is { HasAnythingToReport: true })
                .Combine(context.CompilationProvider),
            static (spc, pair) => ReportProblems(spc, pair.Left!, pair.Right));

        FrameworkElementGeneratorHelper.RegisterRoutedEventOnNonWpfDiagnostic(context);
        FrameworkElementDiagnosticHelper.RegisterFieldDiagnostics(context);
        FrameworkElementDiagnosticHelper.RegisterPropertyTemplateDiagnostics(context);
        FrameworkElementGeneratorHelper.RegisterMissingPartialDiagnostic(context);
    }

    /// <summary>
    /// Executes the source generation process.
    /// </summary>
    /// <param name="context">The source production context.</param>
    /// <param name="frameworkElementToGenerate">The framework element to generate.</param>
    private static void Execute(
        SourceProductionContext context,
        FrameworkElementToGenerate? frameworkElementToGenerate)
    {
        if (frameworkElementToGenerate is not { HasAnythingToGenerate: true })
        {
            return;
        }

        var frameworkElementBuilder = new FrameworkElementBuilder
        {
            XamlPlatform = frameworkElementToGenerate.XamlPlatform,
        };

        frameworkElementBuilder.GenerateStart(frameworkElementToGenerate);

        if (frameworkElementToGenerate.DefaultStyleKey is not null)
        {
            frameworkElementBuilder.GenerateDefaultStyleKey(frameworkElementToGenerate);
        }

        if (frameworkElementToGenerate.AttachedPropertiesToGenerate.Count > 0)
        {
            frameworkElementBuilder.GenerateAttachedProperties(
                frameworkElementToGenerate.XamlPlatform,
                frameworkElementToGenerate.AttachedPropertiesToGenerate);
        }

        if (frameworkElementToGenerate.DependencyPropertiesToGenerate.Count > 0)
        {
            frameworkElementBuilder.GenerateDependencyProperties(
                frameworkElementToGenerate.XamlPlatform,
                frameworkElementToGenerate.DependencyPropertiesToGenerate,
                frameworkElementToGenerate.HasOwnStaticConstructor);
        }

        if (frameworkElementToGenerate.RoutedEventsToGenerate.Count > 0 &&
            frameworkElementToGenerate.XamlPlatform == XamlPlatform.Wpf)
        {
            // Routed events are only supported in WPF.
            // For WinUI and Avalonia, the [RoutedEvent] attribute surfaces as
            // diagnostic AtcXamlToolkit0010 (see FrameworkElementGeneratorHelper).
            frameworkElementBuilder.GenerateRoutedEvents(frameworkElementToGenerate.RoutedEventsToGenerate);
        }

        if (frameworkElementToGenerate.RelayCommandsToGenerate.Count > 0)
        {
            frameworkElementBuilder.GenerateRelayCommands(frameworkElementBuilder, frameworkElementToGenerate.RelayCommandsToGenerate);

            // The cancel methods the cancel commands call, and DisposeCommands().
            frameworkElementBuilder.GenerateRelayCommandMethods(frameworkElementBuilder, frameworkElementToGenerate.RelayCommandsToGenerate);
        }

        frameworkElementBuilder.GenerateTemplateParts(frameworkElementToGenerate);

        frameworkElementBuilder.GenerateEnd();

        var sourceText = frameworkElementBuilder.ToSourceText();

        context.AddSource(
            frameworkElementToGenerate.GeneratedFileName,
            sourceText);
    }

    // Reports what was asked for but cannot be generated.
    private static void ReportProblems(
        SourceProductionContext context,
        FrameworkElementToGenerate frameworkElementToGenerate,
        Compilation compilation)
    {
        var className = frameworkElementToGenerate.ClassName;

        foreach (var unusableTemplate in frameworkElementToGenerate.UnusablePropertyTemplates)
        {
            context.ReportDiagnostic(
                DiagnosticFactory.CreateUnusablePropertyTemplate(
                    unusableTemplate.TemplateName,
                    className,
                    unusableTemplate.Location?.ToLocation(compilation)));
        }

        // The class has a static constructor of its own, so only a method was generated.
        // Unless that constructor calls it, the style key is never overridden.
        if (frameworkElementToGenerate.DefaultStyleKey?.OverrideNotCalledLocation is { } overrideNotCalledLocation)
        {
            context.ReportDiagnostic(
                DiagnosticFactory.CreateDefaultStyleKeyOverrideNotCalled(
                    className,
                    overrideNotCalledLocation.ToLocation(compilation)));
        }

        foreach (var ignoredOption in frameworkElementToGenerate.IgnoredTemplateOptions)
        {
            context.ReportDiagnostic(
                DiagnosticFactory.CreateIgnoredOption(
                    ignoredOption.Option,
                    ignoredOption.MemberName,
                    className,
                    ignoredOption.Reason,
                    ignoredOption.Location?.ToLocation(compilation)));
        }

        foreach (var duplicate in frameworkElementToGenerate.DuplicateMembers)
        {
            context.ReportDiagnostic(
                DiagnosticFactory.CreateDuplicateGeneratedName(
                    duplicate.Name,
                    className,
                    duplicate.Reason,
                    duplicate.Location?.ToLocation(compilation)));
        }

        foreach (var duplicateCommand in frameworkElementToGenerate.DuplicateCommands)
        {
            context.ReportDiagnostic(
                DiagnosticFactory.CreateDuplicateRelayCommandName(
                    duplicateCommand.CommandName,
                    className,
                    duplicateCommand.Location?.ToLocation(compilation)));
        }

        ReportIgnoredMemberOptions(context, frameworkElementToGenerate, compilation);
    }

    // Reports the options of the members' attributes that have no effect.
    private static void ReportIgnoredMemberOptions(
        SourceProductionContext context,
        FrameworkElementToGenerate frameworkElementToGenerate,
        Compilation compilation)
    {
        var ignoredOptions = frameworkElementToGenerate
            .AttachedPropertiesToGenerate
            .SelectMany(x => x.IgnoredOptions.Select(option => (x.Name, option, x.DiagnosticLocation)))
            .Concat(frameworkElementToGenerate
                .DependencyPropertiesToGenerate
                .SelectMany(x => x.IgnoredOptions.Select(option => (x.Name, option, x.DiagnosticLocation))))
            .Concat(frameworkElementToGenerate
                .RoutedEventsToGenerate
                .SelectMany(x => x.IgnoredOptions.Select(option => (x.Name, option, x.DiagnosticLocation))));

        foreach (var (memberName, ignoredOption, location) in ignoredOptions)
        {
            var separator = ignoredOption.IndexOf('|');

            context.ReportDiagnostic(
                DiagnosticFactory.CreateIgnoredOption(
                    ignoredOption.Substring(0, separator),
                    memberName,
                    frameworkElementToGenerate.ClassName,
                    ignoredOption.Substring(separator + 1),
                    location?.ToLocation(compilation)));
        }
    }
}