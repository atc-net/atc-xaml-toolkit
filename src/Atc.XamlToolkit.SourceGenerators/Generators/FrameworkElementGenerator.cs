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

        // A class is found by a framework-element attribute, or a [RelayCommand], on it or a member.
        var viewModelsToGenerate = context.SyntaxProvider.CreateOnePerClass(
            AttributeMetadataNames.FrameworkElement,
            transform: static (classSymbol, compilation, cancellationToken) => FrameworkElementGeneratorHelper.GetSemanticTarget(classSymbol, compilation, cancellationToken),
            targetTrackingName: "FrameworkElementGenerator.SemanticTarget",
            deduplicatedTrackingName: "FrameworkElementGenerator.Deduplicated",
            getHintName: static vm => vm.HintNameOrDefault,
            withHintName: static (vm, hintName) => vm with { HintName = hintName });

        // One output per class: an edit only regenerates the files of the classes whose model changed.
        context.RegisterSourceOutput(
            viewModelsToGenerate,
            static (spc, source) => Execute(spc, source));

        context.RegisterProblemsOutput(
            viewModelsToGenerate,
            static x => x.HasAnythingToReport,
            static (spc, model, compilation) => ReportProblems(spc, model, compilation));

        FrameworkElementGeneratorHelper.RegisterRoutedEventOnNonWpfDiagnostic(context);
        FrameworkElementDiagnosticHelper.RegisterMemberDiagnostics(context);
        FrameworkElementDiagnosticHelper.RegisterDefaultValueDiagnostics(context);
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
            UsesPortableRelayCommands = frameworkElementToGenerate.UsesPortableRelayCommands,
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
            context.ReportDiagnostic(
                DiagnosticFactory.CreateIgnoredOption(
                    ignoredOption.Option,
                    memberName,
                    frameworkElementToGenerate.ClassName,
                    ignoredOption.Reason,
                    location?.ToLocation(compilation)));
        }
    }
}