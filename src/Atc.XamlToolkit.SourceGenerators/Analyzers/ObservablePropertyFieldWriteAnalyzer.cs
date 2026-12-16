namespace Atc.XamlToolkit.SourceGenerators.Analyzers;

/// <summary>
/// Reports a write to the field of an <c>[ObservableProperty]</c> or a <c>[DirectProperty]</c> outside a constructor
/// (<c>AtcXamlToolkit0033</c>): it skips the generated setter, so nothing is notified, marked dirty, broadcast or
/// validated, and Avalonia's property system does not see the change of a direct property.
/// </summary>
/// <remarks>
/// An analyzer runs on the compilation with the generated files in it, and the generated setter writes the field, so
/// generated code is not analyzed. The setter does not exist when the generator leaves the field out (a class it does
/// not handle, or one it reports), and then the field is not reported either. A direct property's field passed to
/// <c>SetAndRaise</c> is set as the generated setter sets it.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ObservablePropertyFieldWriteAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    /// The key of the diagnostic property that names the property to set instead of the field. It is there only when
    /// the property can take the write, and the code fix is offered only then.
    /// </summary>
    internal const string PropertyToSetKey = "PropertyToSet";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        [DiagnosticFactory.ObservablePropertyFieldWrittenDescriptor];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        // The generated setter writes the field, and so does the callback text copied into it.
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(static startContext =>
        {
            // Without the toolkit's attributes there is nothing to report, as with an attribute that does not resolve.
            // [DirectProperty] is in the Avalonia package only.
            var observablePropertyType = startContext.Compilation.GetTypeByMetadataName(AttributeMetadataNames.ObservableProperty);
            var directPropertyType = startContext.Compilation.GetTypeByMetadataName(AttributeMetadataNames.DirectProperty);
            if (observablePropertyType is null && directPropertyType is null)
            {
                return;
            }

            startContext.RegisterOperationAction(
                operationContext => AnalyzeFieldReference(operationContext, observablePropertyType, directPropertyType),
                OperationKind.FieldReference);
        });
    }

    private static void AnalyzeFieldReference(
        OperationAnalysisContext context,
        INamedTypeSymbol? observablePropertyType,
        INamedTypeSymbol? directPropertyType)
    {
        var fieldReference = (IFieldReferenceOperation)context.Operation;
        var fieldSymbol = fieldReference.Field.OriginalDefinition;

        // This runs for every field reference, and most are reads, so the shape is checked before the attributes.
        if (fieldSymbol.IsStatic)
        {
            return;
        }

        var write = ObservablePropertyFieldReferences.GetWrite(fieldReference);
        if (write == FieldWrite.None ||
            ObservablePropertyFieldReferences.IsOnAnObjectUnderConstruction(fieldReference, context.ContainingSymbol))
        {
            return;
        }

        // [DirectProperty] makes the property also beside [ObservableProperty], which the generator leaves out.
        if (GetAttribute(fieldSymbol, directPropertyType) is { } directPropertyAttribute)
        {
            AnalyzeDirectPropertyFieldWrite(context, fieldReference, fieldSymbol, write, directPropertyAttribute);
            return;
        }

        if (GetAttribute(fieldSymbol, observablePropertyType) is not { } attribute ||
            ViewModelGeneratorHelper.GetFrameworkElementPropertyAttributeName(fieldSymbol) is not null)
        {
            return;
        }

        var propertyName = ViewModelGeneratorHelper.GetGeneratedPropertyName(fieldSymbol);
        if (GetInstanceProperty(fieldSymbol.ContainingType, propertyName) is not { } property)
        {
            return;
        }

        // The generator takes private fields only, so the write is in the class, where the setter is accessible
        // whatever its SetterAccessModifier.
        var canSetProperty = write == FieldWrite.Value &&
                             property.SetMethod is not null &&
                             !ObservablePropertyFieldReferences.RunsInTheSetter(context.ContainingSymbol, fieldSymbol.ContainingType, propertyName, attribute);

        context.ReportDiagnostic(
            DiagnosticFactory.CreateObservablePropertyFieldWritten(
                fieldSymbol.Name,
                propertyName,
                canSetProperty,
                fieldReference.Syntax.GetLocation()));
    }

    /// <summary>
    /// The field of a <c>[DirectProperty]</c> is the value of the property, which its setter sets with
    /// <c>SetAndRaise</c>: a write of the field otherwise is not seen by bindings, <c>PropertyChanged</c> or the change
    /// callback. With another property attribute beside it the field is a marker, and no direct property is made.
    /// </summary>
    private static void AnalyzeDirectPropertyFieldWrite(
        OperationAnalysisContext context,
        IFieldReferenceOperation fieldReference,
        IFieldSymbol fieldSymbol,
        FieldWrite write,
        AttributeData attribute)
    {
        if (ObservablePropertyFieldReferences.IsPassedToSetAndRaise(fieldReference) ||
            FrameworkElementInspectorHelper.HasOtherPropertyAttributeThanDirectProperty(fieldSymbol))
        {
            return;
        }

        var propertyName = FrameworkElementInspectorHelper.GetPropertyNameOfField(fieldSymbol, attribute);
        if (GetInstanceProperty(fieldSymbol.ContainingType, propertyName) is not { } property)
        {
            return;
        }

        // The change callback and the partial hooks run in SetAndRaise. A read-only direct property has a setter in
        // the class too: it is registered without a setter, so only bindings and SetValue cannot set it.
        var canSetProperty = write == FieldWrite.Value &&
                             property.SetMethod is not null &&
                             !ObservablePropertyFieldReferences.RunsInTheSetter(
                                 context.ContainingSymbol,
                                 fieldSymbol.ContainingType,
                                 propertyName,
                                 FrameworkElementPropertyOptions.Read(attribute).PropertyChangedCallback,
                                 secondCallback: null);

        context.ReportDiagnostic(
            DiagnosticFactory.CreateDirectPropertyFieldWritten(
                fieldSymbol.Name,
                propertyName,
                canSetProperty,
                fieldReference.Syntax.GetLocation()));
    }

    private static AttributeData? GetAttribute(
        IFieldSymbol fieldSymbol,
        INamedTypeSymbol? attributeType)
    {
        if (attributeType is null)
        {
            return null;
        }

        foreach (var attribute in fieldSymbol.GetAttributes())
        {
            if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, attributeType))
            {
                return attribute;
            }
        }

        return null;
    }

    private static IPropertySymbol? GetInstanceProperty(
        INamedTypeSymbol typeSymbol,
        string propertyName)
    {
        foreach (var member in typeSymbol.GetMembers(propertyName))
        {
            if (member is IPropertySymbol { IsStatic: false } property)
            {
                return property;
            }
        }

        return null;
    }
}