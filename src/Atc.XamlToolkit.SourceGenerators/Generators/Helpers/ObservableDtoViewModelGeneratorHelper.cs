namespace Atc.XamlToolkit.SourceGenerators.Generators.Helpers;

/// <summary>
/// Predicate and transform helpers for <see cref="ObservableDtoViewModelGenerator"/>.
/// Lives apart from the generator class so the generator only carries the main flow
/// (Initialize / Execute).
/// </summary>
internal static class ObservableDtoViewModelGeneratorHelper
{
    /// <summary>
    /// Determines if a given syntax node is a valid target for code generation (predicate phase).
    /// </summary>
    /// <param name="syntaxNode">The syntax node to check.</param>
    /// <returns>True if the node is a valid target; otherwise, false.</returns>
    /// <remarks>
    /// Performs early filtering to optimize performance by checking:
    /// <list type="bullet">
    /// <item><description>The node is a partial class declaration</description></item>
    /// <item><description>The class has attributes (looking for ObservableDtoViewModel attribute)</description></item>
    /// <item><description>The class has a base list (inherits from a base class)</description></item>
    /// <item><description>The class specifically has the ObservableDtoViewModel attribute (syntax-only check)</description></item>
    /// </list>
    /// This avoids expensive semantic model operations on classes that won't generate code.
    /// </remarks>
    public static bool IsSyntaxTarget(SyntaxNode syntaxNode)
    {
        if (syntaxNode is not ClassDeclarationSyntax classDeclaration)
        {
            return false;
        }

        // Must be partial (required for source generation)
        if (!classDeclaration.Modifiers.Any(m => m.IsKind(SyntaxKind.PartialKeyword)))
        {
            return false;
        }

        // A file-local type cannot have a partial declaration in a generated file
        if (classDeclaration.Modifiers.Any(m => m.Text == "file"))
        {
            return false;
        }

        // Must have a base list (inherits from a base class)
        if (classDeclaration.BaseList is null)
        {
            return false;
        }

        // Must have the ObservableDtoViewModel attribute on this declaration.
        // For multi-file partial classes, only the declaration with the attribute
        // needs to pass the predicate; the semantic phase will discover all partials.
        return classDeclaration.AttributeLists.Count > 0 &&
               HasObservableDtoViewModelAttribute(classDeclaration.AttributeLists);
    }

    /// <summary>
    /// Determines whether <see cref="ObservableDtoViewModelGenerator"/> emits the class, and
    /// with it the <c>[ObservableProperty]</c> and <c>[RelayCommand]</c> members the class
    /// declares itself. When it does not, those members are left to <see cref="ViewModelGenerator"/>.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="classSymbol">The class.</param>
    /// <param name="cancellationToken">The token of the generator run.</param>
    /// <returns>True if the DTO generator emits the class; otherwise, false.</returns>
    public static bool EmitsClass(
        Compilation compilation,
        INamedTypeSymbol classSymbol,
        CancellationToken cancellationToken = default)
    {
        if (!classSymbol.HasObservableDtoViewModelAttribute())
        {
            return false;
        }

        var (hasAnyBase, inheritFromViewModel) = classSymbol.CheckBaseClasses();

        return hasAnyBase &&
               ObservableDtoViewModelInspector
                   .Inspect(compilation, classSymbol, inheritFromViewModel, cancellationToken)
                   .FoundAnythingToGenerate;
    }

    /// <summary>
    /// Extracts the semantic target for code generation (transform phase).
    /// </summary>
    /// <param name="context">The generator syntax context.</param>
    /// <param name="cancellationToken">The token the generator driver cancels when the run is no longer needed.</param>
    /// <returns>An <see cref="ObservableDtoViewModelToGenerate"/> object if valid; otherwise, null.</returns>
    [SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK.")]
    public static ObservableDtoViewModelToGenerate? GetSemanticTarget(
        GeneratorSyntaxContext context,
        CancellationToken cancellationToken)
    {
        var classDeclarationSyntax = (ClassDeclarationSyntax)context.Node;
        var classSymbol = context.SemanticModel.GetDeclaredSymbol(classDeclarationSyntax, cancellationToken);

        if (classSymbol is null)
        {
            return null;
        }

        // Only the first declaration that qualifies does the full semantic analysis.
        if (classSymbol.HasEarlierQualifyingDeclaration(classDeclarationSyntax, IsSyntaxTarget))
        {
            return null;
        }

        var hasAttribute = classSymbol.HasObservableDtoViewModelAttribute();
        if (!hasAttribute)
        {
            return null;
        }

        var (hasAnyBase, inheritFromViewModel) = classSymbol.CheckBaseClasses();

        if (!hasAnyBase)
        {
            return null;
        }

        var result = ObservableDtoViewModelInspector.Inspect(
            context.SemanticModel.Compilation,
            classSymbol,
            inheritFromViewModel,
            cancellationToken);

        if (!result.FoundAnythingToGenerate)
        {
            return null;
        }

        // Without any command types there are no commands to generate (AtcXamlToolkit0026); a project
        // without a platform package gets the portable ones of the core package.
        var customCommands = context.SemanticModel.Compilation.LacksRelayCommandTypes()
            ? []
            : result.CustomCommands.ToArray();

        return new ObservableDtoViewModelToGenerate(
            NamespaceName: classSymbol.GetNamespaceName(),
            ClassName: classSymbol.Name,
            ClassAccessModifier: classSymbol.GetAccessModifier(),
            DtoTypeName: result.DtoTypeName!,
            IsDtoRecord: result.IsDtoRecord,
            HasCustomToString: result.HasCustomToString,
            UseIsDirty: result.UseIsDirty,
            EnableValidationOnPropertyChanged: result.EnableValidationOnPropertyChanged,
            EnableValidationOnInit: result.EnableValidationOnInit,
            Properties: new EquatableArray<DtoPropertyInfo>(result.Properties.ToArray()),
            Methods: new EquatableArray<DtoMethodInfo>(result.Methods.ToArray()),
            CustomProperties: new EquatableArray<ObservablePropertyToGenerate>(result.CustomProperties.ToArray()),
            CustomCommands: new EquatableArray<RelayCommandToGenerate>(customCommands),
            ComputedProperties: new EquatableArray<ComputedPropertyToGenerate>(result.ComputedProperties.ToArray()),
            XamlPlatform: context.SemanticModel.Compilation.GetXamlPlatform())
        {
            TypeParameterList = classSymbol.GetTypeParameterList(),
            ContainingTypeDeclarations = classSymbol.GetContainingTypeDeclarations(),
            HintName = classSymbol.GetHintName(),
            IsDtoValueType = result.IsDtoValueType,
            UsesPortableRelayCommands = context.SemanticModel.Compilation.UsesPortableRelayCommands(),
            RaiseWithCachedArgs = PropertyChangedRaiseInspector.UsesCachedArgs(classSymbol),
            AttributeLocation = result.AttributeLocation,
            MembersNotWrapped = new EquatableArray<DtoMemberNotWrapped>(result.MembersNotWrapped.ToArray()),
            IgnoredOptions = new EquatableArray<DtoIgnoredOption>(result.IgnoredOptions.ToArray()),
            DuplicateCommands = new EquatableArray<DuplicateCommandToReport>(result.DuplicateCommands.ToArray()),
        };
    }

    /// <summary>
    /// Checks if the attribute lists contain the ObservableDtoViewModel attribute.
    /// This performs a fast syntax-only check for the attribute name.
    /// </summary>
    /// <remarks>
    /// ObservableDtoViewModel attribute (platform-agnostic, works on WPF, WinUI, and Avalonia):
    /// <list type="bullet">
    /// <item><description><b>ObservableDtoViewModel</b> - Generates a ViewModel wrapper around a DTO class</description></item>
    /// </list>
    /// This attribute generates:
    /// <list type="bullet">
    /// <item><description>INotifyPropertyChanged implementation for all DTO properties</description></item>
    /// <item><description>IsDirty tracking to detect changes from the original DTO</description></item>
    /// <item><description>InnerModel property to access the underlying DTO</description></item>
    /// <item><description>Optional validation support via DataAnnotations</description></item>
    /// <item><description>Optional computed properties with dependency tracking</description></item>
    /// </list>
    /// </remarks>
    /// <param name="attributeLists">The attribute lists of a class declaration.</param>
    /// <returns>True when one of them has the attribute; otherwise, false.</returns>
    public static bool HasObservableDtoViewModelAttribute(
        SyntaxList<AttributeListSyntax> attributeLists)
    {
        foreach (var attributeList in attributeLists)
        {
            foreach (var attribute in attributeList.Attributes)
            {
                // Get the attribute name - for generic attributes,
                // we need to check the base identifier name.
                var attributeName = attribute.GetSimpleAttributeName();

                // Check for ObservableDtoViewModel attribute (with or without "Attribute" suffix).
                // Platform-agnostic: works across WPF, WinUI, and Avalonia.
                if (attributeName is NameConstants.ObservableDtoViewModel or NameConstants.ObservableDtoViewModelAttribute)
                {
                    return true;
                }
            }
        }

        return false;
    }
}