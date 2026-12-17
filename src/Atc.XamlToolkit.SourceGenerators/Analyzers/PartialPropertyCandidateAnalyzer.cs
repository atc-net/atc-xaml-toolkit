namespace Atc.XamlToolkit.SourceGenerators.Analyzers;

/// <summary>
/// Reports an attributed field that can be a partial property: an <c>[ObservableProperty]</c> field
/// (<c>AtcXamlToolkit0041</c>, C# 14) and a <c>[DependencyProperty]</c> or <c>[StyledProperty]</c> field
/// (<c>AtcXamlToolkit0042</c>, C# 13). Both rules are off by default; a project turns them on to convert its fields with
/// the code fix, one at a time or with Fix All and <c>dotnet format</c>.
/// </summary>
/// <remarks>
/// A field is reported when the generators made its property, so a partial property can take its place. The code fix
/// refuses a field whose conversion cannot compile or would change what the code does, and that field stays reported:
/// what is left after a run is the list to convert by hand or keep. A field that cannot be a partial property at all is
/// not reported: one the generators made no property for (a class they do not handle, a name clash, a property template,
/// <c>GenerateClrAccessors = false</c>, whose accessors the class writes itself), an attached or direct property, or one in a file before the C# version
/// the partial property needs. An analyzer has no workspace, so the references of the field are the code fix's to check.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PartialPropertyCandidateAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
    [
        DiagnosticFactory.ObservablePropertyFieldCanBePartialPropertyDescriptor,
        DiagnosticFactory.FrameworkElementFieldCanBePartialPropertyDescriptor,
    ];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(static startContext =>
        {
            // Without the toolkit's attributes there is nothing to report.
            if (startContext.Compilation.GetTypeByMetadataName(AttributeMetadataNames.ObservableProperty) is null &&
                startContext.Compilation.GetTypeByMetadataName(AttributeMetadataNames.DependencyProperty) is null &&
                startContext.Compilation.GetTypeByMetadataName(AttributeMetadataNames.StyledProperty) is null)
            {
                return;
            }

            startContext.RegisterSymbolAction(AnalyzeField, SymbolKind.Field);
        });
    }

    private static void AnalyzeField(SymbolAnalysisContext context)
    {
        var field = (IFieldSymbol)context.Symbol;
        if (field.Locations.Length == 0 ||
            field.Locations[0] is not { IsInSource: true, SourceTree.Options: CSharpParseOptions parseOptions } location)
        {
            return;
        }

        AttributeData? observableProperty = null;
        AttributeData? frameworkElementProperty = null;

        foreach (var attribute in field.GetAttributes())
        {
            if (attribute.AttributeClass is not { } attributeClass)
            {
                continue;
            }

            if (AttributeMetadataNames.Is(attributeClass, AttributeMetadataNames.DependencyProperty) ||
                AttributeMetadataNames.Is(attributeClass, AttributeMetadataNames.StyledProperty))
            {
                frameworkElementProperty ??= attribute;
            }
            else if (AttributeMetadataNames.Is(attributeClass, AttributeMetadataNames.AttachedProperty) ||
                     AttributeMetadataNames.Is(attributeClass, AttributeMetadataNames.DirectProperty))
            {
                // The property is an attached or a direct property, which stay fields.
                return;
            }
            else if (AttributeMetadataNames.Is(attributeClass, AttributeMetadataNames.ObservableProperty))
            {
                observableProperty ??= attribute;
            }
        }

        // Beside [DependencyProperty] or [StyledProperty], the generators leave [ObservableProperty] out.
        if (frameworkElementProperty is not null)
        {
            if (parseOptions.LanguageVersion >= LanguageVersion.CSharp13)
            {
                Report(
                    context,
                    field,
                    location,
                    DiagnosticFactory.FrameworkElementFieldCanBePartialPropertyDescriptor,
                    FrameworkElementInspectorHelper.GetPropertyNameOfField(field, frameworkElementProperty));
            }
        }
        else if (observableProperty is not null &&
                 parseOptions.LanguageVersion >= LanguageVersion.CSharp14)
        {
            Report(
                context,
                field,
                location,
                DiagnosticFactory.ObservablePropertyFieldCanBePartialPropertyDescriptor,
                ViewModelGeneratorHelper.GetGeneratedPropertyName(field));
        }
    }

    private static void Report(
        SymbolAnalysisContext context,
        IFieldSymbol field,
        Location location,
        DiagnosticDescriptor descriptor,
        string propertyName)
    {
        if (ToolkitGeneratedCode.HasGeneratedInstanceProperty(field, propertyName))
        {
            context.ReportDiagnostic(DiagnosticFactory.CreateFieldCanBePartialProperty(descriptor, field.Name, propertyName, location));
        }
    }
}