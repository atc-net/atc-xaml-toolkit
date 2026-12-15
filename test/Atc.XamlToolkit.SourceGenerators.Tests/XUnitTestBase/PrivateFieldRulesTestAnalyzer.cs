namespace Atc.XamlToolkit.SourceGenerators.Tests.XUnitTestBase;

/// <summary>
/// Reports CA1823, IDE0051 and IDE0044 on every private field of the input, as the analyzers that own those IDs report
/// an unused field. A test compilation runs none of those analyzers, so a test of a suppressor needs these.
/// </summary>
// It is only run by the tests, in this assembly: not loaded by a compiler, so the rules for analyzers that ship
// do not apply.
#pragma warning disable RS1036, RS1038, RS1041
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class PrivateFieldRulesTestAnalyzer : DiagnosticAnalyzer
#pragma warning restore RS1036, RS1038, RS1041
{
    private static readonly ImmutableArray<DiagnosticDescriptor> Descriptors =
    [
        new("CA1823", "Avoid unused private fields", "Unused field '{0}'", "Performance", DiagnosticSeverity.Warning, isEnabledByDefault: true),
        new("IDE0051", "Remove unused private members", "Private member '{0}' is unused", "Style", DiagnosticSeverity.Warning, isEnabledByDefault: true),
        new("IDE0044", "Add readonly modifier", "Make field '{0}' readonly", "Style", DiagnosticSeverity.Warning, isEnabledByDefault: true),
    ];

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
        => Descriptors;

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(
            static symbolContext =>
            {
                if (symbolContext.Symbol is not IFieldSymbol { DeclaredAccessibility: Accessibility.Private, IsImplicitlyDeclared: false } fieldSymbol)
                {
                    return;
                }

                foreach (var descriptor in Descriptors)
                {
                    symbolContext.ReportDiagnostic(Diagnostic.Create(descriptor, fieldSymbol.Locations[0], fieldSymbol.Name));
                }
            },
            SymbolKind.Field);
    }
}