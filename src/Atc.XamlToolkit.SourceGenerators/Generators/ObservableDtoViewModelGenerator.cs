namespace Atc.XamlToolkit.SourceGenerators.Generators;

/// <summary>
/// Source generator for generating observable DTO view models.
/// </summary>
[Generator]
public sealed class ObservableDtoViewModelGenerator : IIncrementalGenerator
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
                predicate: static (syntaxNode, _) => ObservableDtoViewModelGeneratorHelper.IsSyntaxTarget(syntaxNode),
                transform: static (context, _) => ObservableDtoViewModelGeneratorHelper.GetSemanticTarget(context))
            .Where(static target => target is not null)
            .WithTrackingName("ObservableDtoViewModelGenerator.SemanticTarget")
            .Collect()
            .Select(static (viewModels, _) => HintNameHelper.ToOnePerClassWithUniqueHintNames(
                viewModels,
                static vm => vm.HintNameOrDefault,
                static (vm, hintName) => vm with { HintName = hintName }))
            .WithTrackingName("ObservableDtoViewModelGenerator.Deduplicated")
            .SelectMany(static (viewModels, _) => viewModels);

        // One output per class: an edit only regenerates the files of the classes whose model changed.
        context.RegisterSourceOutput(
            viewModelsToGenerate,
            static (spc, source) => Execute(spc, source));
    }

    private static void Execute(
        SourceProductionContext context,
        ObservableDtoViewModelToGenerate? viewModelToGenerate)
    {
        if (viewModelToGenerate is null)
        {
            return;
        }

        ReportDiagnostics(context, viewModelToGenerate);

        var builder = new ObservableDtoViewModelBuilder
        {
            XamlPlatform = viewModelToGenerate.XamlPlatform,
        };

        builder.GenerateStart(viewModelToGenerate);

        builder.GenerateDtoFieldAndCommandBackingFields(viewModelToGenerate);

        builder.GenerateConstructor(viewModelToGenerate);

        builder.GenerateCustomCommandProperties(viewModelToGenerate);

        builder.GenerateInnerModelProperty(viewModelToGenerate);

        builder.GenerateProperties(viewModelToGenerate);

        builder.GenerateMethods(viewModelToGenerate);

        builder.GenerateCustomProperties(viewModelToGenerate);

        builder.GenerateCustomCommandMethods(viewModelToGenerate);

        builder.GenerateToString(viewModelToGenerate);

        builder.GenerateEnd();

        var sourceText = builder.ToSourceText();

        context.AddSource(
            viewModelToGenerate.GeneratedFileName,
            sourceText);
    }

    private static void ReportDiagnostics(
        SourceProductionContext context,
        ObservableDtoViewModelToGenerate viewModelToGenerate)
    {
        foreach (var memberNotWrapped in viewModelToGenerate.MembersNotWrapped)
        {
            context.ReportDiagnostic(
                DiagnosticFactory.CreateDtoMemberNotWrapped(
                    memberNotWrapped.MemberName,
                    viewModelToGenerate.ClassName,
                    memberNotWrapped.Reason,
                    viewModelToGenerate.AttributeLocation?.ToLocation()));
        }

        foreach (var ignoredOption in viewModelToGenerate.IgnoredOptions)
        {
            context.ReportDiagnostic(
                DiagnosticFactory.CreateIgnoredOption(
                    ignoredOption.Option,
                    "[ObservableDtoViewModel]",
                    viewModelToGenerate.ClassName,
                    ignoredOption.Reason,
                    ignoredOption.Location?.ToLocation()));
        }
    }
}