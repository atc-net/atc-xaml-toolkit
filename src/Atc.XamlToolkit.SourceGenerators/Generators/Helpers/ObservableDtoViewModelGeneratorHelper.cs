namespace Atc.XamlToolkit.SourceGenerators.Generators.Helpers;

/// <summary>
/// Predicate and transform helpers for <see cref="ObservableDtoViewModelGenerator"/>.
/// Lives apart from the generator class so the generator only carries the main flow
/// (Initialize / Execute).
/// </summary>
internal static class ObservableDtoViewModelGeneratorHelper
{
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
    /// Gets the model of a class that carries <c>[ObservableDtoViewModel]</c> (transform phase).
    /// </summary>
    /// <param name="classSymbol">The class.</param>
    /// <param name="compilation">The compilation.</param>
    /// <param name="cancellationToken">The token the generator driver cancels when the run is no longer needed.</param>
    /// <returns>An <see cref="ObservableDtoViewModelToGenerate"/> object if valid; otherwise, null.</returns>
    [SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK.")]
    public static ObservableDtoViewModelToGenerate? GetSemanticTarget(
        INamedTypeSymbol classSymbol,
        Compilation compilation,
        CancellationToken cancellationToken)
    {
        var (hasAnyBase, inheritFromViewModel) = classSymbol.CheckBaseClasses();

        if (!hasAnyBase)
        {
            return null;
        }

        var result = ObservableDtoViewModelInspector.Inspect(
            compilation,
            classSymbol,
            inheritFromViewModel,
            cancellationToken);

        if (!result.FoundAnythingToGenerate)
        {
            return null;
        }

        // Without any command types there are no commands to generate (AtcXamlToolkit0026); a project
        // without a platform package gets the portable ones of the core package.
        var customCommands = compilation.LacksRelayCommandTypes()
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
            XamlPlatform: compilation.GetXamlPlatform())
        {
            TypeParameterList = classSymbol.GetTypeParameterList(),
            ContainingTypeDeclarations = classSymbol.GetContainingTypeDeclarations(),
            HintName = classSymbol.GetHintName(),
            IsDtoValueType = result.IsDtoValueType,
            UsesPortableRelayCommands = compilation.UsesPortableRelayCommands(),
            RaiseWithCachedArgs = PropertyChangedRaiseInspector.UsesCachedArgs(classSymbol),
            AttributeLocation = result.AttributeLocation,
            MembersNotWrapped = new EquatableArray<DtoMemberNotWrapped>(result.MembersNotWrapped.ToArray()),
            IgnoredOptions = new EquatableArray<DtoIgnoredOption>(result.IgnoredOptions.ToArray()),
            DuplicateCommands = new EquatableArray<DuplicateCommandToReport>(result.DuplicateCommands.ToArray()),

            // Without command types no command is generated, so none hides anything.
            InheritedCommands = compilation.LacksRelayCommandTypes()
                ? EquatableArray<InheritedCommandToReport>.Empty
                : new EquatableArray<InheritedCommandToReport>(result.InheritedCommands.ToArray()),
            DisposeCommands = customCommands.Length > 0
                ? result.DisposeCommands
                : null,
        };
    }
}