namespace Atc.XamlToolkit.SourceGenerators.Analyzers;

/// <summary>
/// Suppresses the warnings about a field that only marks what a generator makes, and about the field of a required
/// <c>[ObservableProperty]</c>, so a project does not have to turn them off for every field.
/// </summary>
/// <remarks>
/// <para>
/// A field with <c>[DependencyProperty]</c>, <c>[StyledProperty]</c>, <c>[AttachedProperty]</c> or
/// <c>[RoutedEvent]</c> is never used: the generated code keeps the value in the property system. Its "never used"
/// warnings (CS0169, CA1823, IDE0051) and its "no value after the constructor" warning (CS8618) are suppressed, and
/// so is the suggestion to make it <c>readonly</c> (IDE0044), which would make the generated property get-only.
/// </para>
/// <para>
/// Kept: CS0649 (code reads the field, which always holds the default, not the property's value), and CS0414 and
/// IDE0052 (an initializer, which the generator ignores: set <c>DefaultValue</c> instead).
/// </para>
/// <para>
/// The field of an <c>[ObservableProperty(IsRequired = true)]</c> is set through the required property, so its
/// CS8618 is suppressed. Without <c>IsRequired</c> the property returns <see langword="null"/>, and CS8618 stays.
/// </para>
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MarkerFieldDiagnosticSuppressor : DiagnosticSuppressor
{
    private const string MarkerJustification =
        "The field marks a dependency, styled or attached property or a routed event that the generator makes; the generated code keeps the value in the property system and does not use the field.";

    private static readonly SuppressionDescriptor NeverUsedDescriptor =
        new("AtcXamlToolkitSPR0001", "CS0169", MarkerJustification);

    private static readonly SuppressionDescriptor UnusedFieldDescriptor =
        new("AtcXamlToolkitSPR0002", "CA1823", MarkerJustification);

    private static readonly SuppressionDescriptor UnusedMemberDescriptor =
        new("AtcXamlToolkitSPR0003", "IDE0051", MarkerJustification);

    private static readonly SuppressionDescriptor NoValueDescriptor =
        new("AtcXamlToolkitSPR0004", "CS8618", MarkerJustification);

    private static readonly SuppressionDescriptor MakeReadOnlyDescriptor =
        new("AtcXamlToolkitSPR0005", "IDE0044", "The generator makes a get-only property of a readonly field, so making the field readonly removes the property's setter.");

    private static readonly SuppressionDescriptor RequiredDescriptor =
        new("AtcXamlToolkitSPR0006", "CS8618", "The field is set through the required property the generator makes of it, which every object initializer sets.");

    /// <inheritdoc />
    public override ImmutableArray<SuppressionDescriptor> SupportedSuppressions { get; } =
    [
        NeverUsedDescriptor,
        UnusedFieldDescriptor,
        UnusedMemberDescriptor,
        NoValueDescriptor,
        MakeReadOnlyDescriptor,
        RequiredDescriptor,
    ];

    /// <inheritdoc />
    public override void ReportSuppressions(SuppressionAnalysisContext context)
    {
        foreach (var diagnostic in context.ReportedDiagnostics)
        {
            // With a constructor in the class, CS8618 is reported at the constructor, with the field as its
            // additional location.
            var location = diagnostic.Id == "CS8618" && diagnostic.AdditionalLocations.Count > 0
                ? diagnostic.AdditionalLocations[0]
                : diagnostic.Location;

            if (GetField(context, location) is { } fieldSymbol &&
                GetSuppression(diagnostic.Id, fieldSymbol) is { } descriptor)
            {
                context.ReportSuppression(Suppression.Create(descriptor, diagnostic));
            }
        }
    }

    private static SuppressionDescriptor? GetSuppression(
        string diagnosticId,
        IFieldSymbol fieldSymbol)
    {
        if (IsMarkerField(fieldSymbol))
        {
            return diagnosticId switch
            {
                "CS0169" => NeverUsedDescriptor,
                "CA1823" => UnusedFieldDescriptor,
                "IDE0051" => UnusedMemberDescriptor,
                "CS8618" => NoValueDescriptor,
                "IDE0044" => MakeReadOnlyDescriptor,
                _ => null,
            };
        }

        return diagnosticId == "CS8618" && HasRequiredObservableProperty(fieldSymbol)
            ? RequiredDescriptor
            : null;
    }

    private static IFieldSymbol? GetField(
        SuppressionAnalysisContext context,
        Location location)
    {
        if (location.SourceTree is not { } syntaxTree)
        {
            return null;
        }

        var node = syntaxTree
            .GetRoot(context.CancellationToken)
            .FindNode(location.SourceSpan, getInnermostNodeForTie: true);

        var declarator = node.FirstAncestorOrSelf<VariableDeclaratorSyntax>();
        if (declarator is null &&
            node is BaseFieldDeclarationSyntax { Declaration.Variables.Count: 1 } fieldDeclaration)
        {
            declarator = fieldDeclaration.Declaration.Variables[0];
        }

        return declarator is null
            ? null
            : context.GetSemanticModel(syntaxTree).GetDeclaredSymbol(declarator, context.CancellationToken) as IFieldSymbol;
    }

    private static bool IsMarkerField(IFieldSymbol fieldSymbol)
    {
        foreach (var attribute in fieldSymbol.GetAttributes())
        {
            if (attribute.IsAttribute(AttributeMetadataNames.DependencyProperty) ||
                attribute.IsAttribute(AttributeMetadataNames.StyledProperty) ||
                attribute.IsAttribute(AttributeMetadataNames.AttachedProperty) ||
                attribute.IsAttribute(AttributeMetadataNames.RoutedEvent))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The generated property is looked up, as the field keeps its warning when the generator makes no property of it.
    /// </summary>
    private static bool HasRequiredObservableProperty(IFieldSymbol fieldSymbol)
    {
        var isRequired = false;

        foreach (var attribute in fieldSymbol.GetAttributes())
        {
            if (attribute.IsAttribute(AttributeMetadataNames.ObservableProperty))
            {
                isRequired = ObservablePropertyOptions.Read(attribute).IsRequired;
                break;
            }
        }

        if (!isRequired)
        {
            return false;
        }

        foreach (var member in fieldSymbol.ContainingType.GetMembers(ViewModelGeneratorHelper.GetGeneratedPropertyName(fieldSymbol)))
        {
            if (member is IPropertySymbol { IsRequired: true })
            {
                return true;
            }
        }

        return false;
    }
}