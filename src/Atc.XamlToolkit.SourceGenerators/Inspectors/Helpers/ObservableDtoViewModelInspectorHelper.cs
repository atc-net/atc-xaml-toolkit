namespace Atc.XamlToolkit.SourceGenerators.Inspectors.Helpers;

internal static class ObservableDtoViewModelInspectorHelper
{
    private const string ValidationNotSupportedReason = "the class does not inherit ObservableValidator, which has the InitializeValidation method it calls";

    /// <summary>
    /// Why UseIsDirty has no effect in a class that does not inherit ViewModelBase. An IsDirty
    /// property the class declares itself is not set either.
    /// </summary>
    public const string IsDirtyNotSupportedReason = "IsDirty is only set in a class that inherits ViewModelBase";

    /// <summary>
    /// Leaves out the DTO members whose name the view model already has. The view model's own
    /// members, written by the user or generated from its [ObservableProperty] fields and
    /// [RelayCommand] methods, win without a warning. A name taken by the generated InnerModel
    /// property or dto field, by the class name or by a member of a base class is reported.
    /// A method is only left out for a member that is not a method, or for a method it cannot
    /// overload. A member the DTO inherits is never reported: it was never wrapped before.
    /// </summary>
    /// <param name="viewModelClassSymbol">The view model class.</param>
    /// <param name="viewModelInspectorResult">The members generated from the view model's own fields and methods.</param>
    /// <param name="properties">The DTO properties to wrap.</param>
    /// <param name="methods">The DTO methods to wrap.</param>
    /// <param name="membersNotWrapped">The DTO members to report.</param>
    public static void RemoveMembersWithTakenNames(
        INamedTypeSymbol viewModelClassSymbol,
        ViewModelInspectorResult viewModelInspectorResult,
        List<DtoPropertyInfo> properties,
        List<DtoMethodInfo> methods,
        List<DtoMemberNotWrapped> membersNotWrapped)
    {
        var takenNames = GetTakenNames(viewModelClassSymbol, viewModelInspectorResult);

        properties.RemoveAll(p => IsTaken(takenNames, p.Name, signatureKey: null, p.IsInherited, membersNotWrapped));
        methods.RemoveAll(m => IsTaken(takenNames, m.Name, m.SignatureKey, m.IsInherited, membersNotWrapped));
    }

    /// <summary>
    /// Finds the validation options set on an [ObservableDtoViewModel] class that cannot call
    /// InitializeValidation.
    /// </summary>
    /// <param name="viewModelClassSymbol">The view model class.</param>
    /// <param name="attribute">The [ObservableDtoViewModel] attribute.</param>
    /// <param name="enableValidationOnPropertyChanged">The EnableValidationOnPropertyChanged value.</param>
    /// <param name="enableValidationOnInit">The EnableValidationOnInit value.</param>
    /// <returns>The options that have no effect.</returns>
    public static List<DtoIgnoredOption> GetIgnoredValidationOptions(
        INamedTypeSymbol viewModelClassSymbol,
        AttributeData attribute,
        bool enableValidationOnPropertyChanged,
        bool enableValidationOnInit)
    {
        var ignoredOptions = new List<DtoIgnoredOption>();

        if ((!enableValidationOnPropertyChanged && !enableValidationOnInit) ||
            viewModelClassSymbol.InheritsFrom(
                NameConstants.ObservableValidator,
                NameConstants.ViewModelBase,
                NameConstants.MainWindowViewModelBase,
                NameConstants.ViewModelDialogBase))
        {
            return ignoredOptions;
        }

        if (enableValidationOnPropertyChanged)
        {
            ignoredOptions.Add(new DtoIgnoredOption(
                NameConstants.EnableValidationOnPropertyChanged,
                ValidationNotSupportedReason,
                GetArgumentLocation(attribute, NameConstants.EnableValidationOnPropertyChanged)));
        }

        if (enableValidationOnInit)
        {
            ignoredOptions.Add(new DtoIgnoredOption(
                NameConstants.EnableValidationOnInit,
                ValidationNotSupportedReason,
                GetArgumentLocation(attribute, NameConstants.EnableValidationOnInit)));
        }

        return ignoredOptions;
    }

    /// <summary>
    /// Gets UseIsDirty when it is set to true on a class that does not inherit ViewModelBase,
    /// which has the IsDirty property it sets. Its default, true, is not reported.
    /// </summary>
    /// <param name="attribute">The [ObservableDtoViewModel] attribute.</param>
    /// <param name="inheritFromViewModel">Whether the class inherits ViewModelBase.</param>
    /// <returns>The option that has no effect, or null.</returns>
    public static DtoIgnoredOption? GetIgnoredUseIsDirtyOption(
        AttributeData attribute,
        bool inheritFromViewModel)
        => !inheritFromViewModel &&
           attribute.NamedArguments.Any(x => x is { Key: NameConstants.UseIsDirty, Value.Value: true })
            ? new DtoIgnoredOption(
                NameConstants.UseIsDirty,
                IsDirtyNotSupportedReason,
                GetArgumentLocation(attribute, NameConstants.UseIsDirty))
            : null;

    private static DiagnosticLocation? GetArgumentLocation(
        AttributeData attribute,
        string argumentName)
    {
        var argument = (attribute.ApplicationSyntaxReference?.GetSyntax() as AttributeSyntax)?
            .ArgumentList?
            .Arguments
            .FirstOrDefault(x => x.NameEquals?.Name.Identifier.ValueText == argumentName);

        return argument is not null
            ? DiagnosticLocation.From(argument.GetLocation())
            : DiagnosticLocation.From(attribute);
    }

    private static bool IsTaken(
        Dictionary<string, List<TakenName>> takenNames,
        string escapedName,
        string? signatureKey,
        bool isInherited,
        List<DtoMemberNotWrapped> membersNotWrapped)
    {
        var name = escapedName.TrimStart('@');
        if (!takenNames.TryGetValue(name, out var takenNamesOfMember))
        {
            return false;
        }

        var clashes = takenNamesOfMember
            .Where(x => signatureKey is null ||
                        x.SignatureKey is null ||
                        string.Equals(x.SignatureKey, signatureKey, StringComparison.Ordinal))
            .ToList();

        if (clashes.Count == 0)
        {
            return false;
        }

        if (!isInherited &&
            clashes.TrueForAll(x => x.Reason is not null))
        {
            membersNotWrapped.Add(new DtoMemberNotWrapped(name, clashes[0].Reason!));
        }

        return true;
    }

    private static Dictionary<string, List<TakenName>> GetTakenNames(
        INamedTypeSymbol viewModelClassSymbol,
        ViewModelInspectorResult viewModelInspectorResult)
    {
        var takenNames = new Dictionary<string, List<TakenName>>(StringComparer.Ordinal);

        foreach (var member in viewModelClassSymbol.GetMembers())
        {
            if (!member.IsImplicitlyDeclared)
            {
                Add(takenNames, member.Name, GetSignatureKey(member), reason: null);
            }
        }

        foreach (var property in viewModelInspectorResult.PropertiesToGenerate)
        {
            Add(takenNames, property.Name, signatureKey: null, reason: null);
        }

        foreach (var command in viewModelInspectorResult.RelayCommandsToGenerate)
        {
            Add(takenNames, command.CommandName, signatureKey: null, reason: null);

            if (command.SupportsCancellation)
            {
                Add(takenNames, command.CommandName.Replace(NameConstants.Command, "CancelCommand"), signatureKey: null, reason: null);
                Add(takenNames, "Cancel" + command.CommandName.Replace(NameConstants.Command, string.Empty), signatureKey: "0()", reason: null);
            }
        }

        Add(takenNames, "InnerModel", signatureKey: null, "the view model's InnerModel property has that name");
        Add(takenNames, "dto", signatureKey: null, "the view model's dto field has that name");
        Add(takenNames, viewModelClassSymbol.Name, signatureKey: null, "a member cannot have the name of its class");

        for (var baseType = viewModelClassSymbol.BaseType; baseType is not null; baseType = baseType.BaseType)
        {
            foreach (var member in baseType.GetMembers())
            {
                if (IsVisibleToDerivedClass(member, viewModelClassSymbol.ContainingAssembly))
                {
                    Add(takenNames, member.Name, GetSignatureKey(member), $"the base class '{baseType.Name}' has a member of that name");
                }
            }
        }

        return takenNames;
    }

    private static void Add(
        Dictionary<string, List<TakenName>> takenNames,
        string name,
        string? signatureKey,
        string? reason)
    {
        if (!takenNames.TryGetValue(name, out var takenNamesOfMember))
        {
            takenNamesOfMember = [];
            takenNames.Add(name, takenNamesOfMember);
        }

        takenNamesOfMember.Add(new TakenName(signatureKey, reason));
    }

    // A method can be declared next to another method of the same name; any other member cannot.
    private static string? GetSignatureKey(ISymbol member)
        => member is IMethodSymbol { MethodKind: MethodKind.Ordinary } methodSymbol
            ? methodSymbol.GetSignatureKey()
            : null;

    private static bool IsVisibleToDerivedClass(
        ISymbol member,
        IAssemblySymbol assembly)
        => member.DeclaredAccessibility switch
        {
            Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal => true,
            Accessibility.Internal or Accessibility.ProtectedAndInternal =>
                SymbolEqualityComparer.Default.Equals(member.ContainingAssembly, assembly),
            _ => false,
        };

    /// <summary>
    /// A name the view model already has.
    /// </summary>
    /// <param name="SignatureKey">The overload signature when the member is a method; otherwise, null.</param>
    /// <param name="Reason">Why a DTO member of that name is not wrapped; null when the user's own member wins without a warning.</param>
    private sealed record TakenName(
        string? SignatureKey,
        string? Reason);
}