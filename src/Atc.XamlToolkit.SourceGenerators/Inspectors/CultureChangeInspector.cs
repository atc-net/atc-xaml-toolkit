namespace Atc.XamlToolkit.SourceGenerators.Inspectors;

/// <summary>
/// Finds what a view model raises when the culture changes: its members with
/// <c>[NotifyOnCultureChange]</c>, and whether a base class already follows the culture.
/// </summary>
internal static class CultureChangeInspector
{
    /// <summary>
    /// Inspects a class for the culture-change code to generate.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="classSymbol">The class symbol.</param>
    /// <returns>The culture-change part, or null when the class does not follow the culture.</returns>
    public static CultureChangeToGenerate? Inspect(
        Compilation compilation,
        INamedTypeSymbol classSymbol)
    {
        if (!FollowsCulture(classSymbol) ||
            GetChainProblem(compilation, classSymbol) is not null)
        {
            return null;
        }

        var propertyNames = new List<string>();

        foreach (var member in classSymbol.GetMembers())
        {
            if (!HasNotifyOnCultureChangeAttribute(member))
            {
                continue;
            }

            switch (member)
            {
                // A field that is not private, or whose name starts with an upper-case letter, gets no
                // property (AtcXamlToolkit0003 / 0004), so there is nothing to raise.
                case IFieldSymbol { IsStatic: false, DeclaredAccessibility: Accessibility.Private } field
                    when !char.IsUpper(field.Name[0]) &&
                         ViewModelGeneratorHelper.HasObservablePropertyAttribute(field):
                    propertyNames.Add(ViewModelGeneratorHelper.GetGeneratedPropertyName(field));
                    break;
                case IPropertySymbol { IsStatic: false, IsIndexer: false, GetMethod: not null } property:
                    propertyNames.Add(property.Name);
                    break;
            }
        }

        return new CultureChangeToGenerate(
            new EquatableArray<string>(propertyNames.ToArray()),
            OverridesBase: HasBaseCore(compilation, classSymbol),
            IsSealed: classSymbol.IsSealed);
    }

    /// <summary>
    /// Tells whether the class follows the culture: the class itself or a member declared in it
    /// carries <c>[NotifyOnCultureChange]</c>.
    /// </summary>
    /// <param name="classSymbol">The class symbol.</param>
    /// <returns>True when the class follows the culture.</returns>
    public static bool FollowsCulture(INamedTypeSymbol classSymbol)
    {
        if (HasNotifyOnCultureChangeAttribute(classSymbol))
        {
            return true;
        }

        foreach (var member in classSymbol.GetMembers())
        {
            if (HasNotifyOnCultureChangeAttribute(member))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Tells whether a base class has the virtual <c>RefreshCultureDependentStateCore()</c> the
    /// class overrides: a base class in a referenced assembly that has the method, or a base class
    /// in this compilation that follows the culture and gets the method generated.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="classSymbol">The class symbol.</param>
    /// <returns>True when the class overrides the base class's methods.</returns>
    public static bool HasBaseCore(
        Compilation compilation,
        INamedTypeSymbol classSymbol)
    {
        for (var type = classSymbol.BaseType; type is not null; type = type.BaseType)
        {
            if (HasOverridableCore(type) ||
                GetsGeneratedCore(compilation, type))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Tells why a class that follows the culture cannot be chained with the classes it derives
    /// from, for <c>AtcXamlToolkit0023</c>: its <c>PropertyChanged</c> event comes from an
    /// <c>[INotifyPropertyChanged]</c> base class that does not follow the culture, so the class is
    /// never registered, or a base class implements <c>ICultureChangeListener</c> by hand.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="classSymbol">The class symbol.</param>
    /// <returns>The reason, or null when the class can follow the culture.</returns>
    public static string? GetChainProblem(
        Compilation compilation,
        INamedTypeSymbol classSymbol)
    {
        if (!HasBaseCore(compilation, classSymbol) &&
            FindListenerBase(classSymbol) is { } listenerBase)
        {
            return $"its base class '{listenerBase.Name}' implements ICultureChangeListener without the generated methods, so the two cannot be chained";
        }

        if (!classSymbol.CheckBaseClasses().HasAnyBase &&
            FindPropertyChangedSource(classSymbol) is { } source &&
            !SymbolEqualityComparer.Default.Equals(source, classSymbol) &&
            !FollowsCulture(source) &&
            !HasOverridableCore(source))
        {
            return $"its PropertyChanged event comes from the [INotifyPropertyChanged] base class '{source.Name}', which does not follow the culture; add [NotifyOnCultureChange] to that class";
        }

        return null;
    }

    /// <summary>
    /// The nearest base class that implements ICultureChangeListener itself. A base class in this
    /// compilation that follows the culture gets the interface from generated code, which the
    /// compilation the generator reads does not contain.
    /// </summary>
    private static INamedTypeSymbol? FindListenerBase(
        INamedTypeSymbol classSymbol)
    {
        for (var type = classSymbol.BaseType; type is not null; type = type.BaseType)
        {
            if (type.Interfaces.Any(x => x.Name == NameConstants.ICultureChangeListener &&
                                         x.IsToolkitTypeOrUnresolved()))
            {
                return type;
            }
        }

        return null;
    }

    // The class whose generated [INotifyPropertyChanged] code declares the PropertyChanged event the
    // class raises: the class itself or the nearest base class with the attribute that gets the code.
    private static INamedTypeSymbol? FindPropertyChangedSource(
        INamedTypeSymbol classSymbol)
    {
        for (var type = classSymbol; type is not null; type = type.BaseType)
        {
            if (ViewModelGeneratorHelper.ClassHasINotifyPropertyChangedAttribute(type) &&
                ViewModelGeneratorHelper.GetINotifyPropertyChangedNotApplied(type) is not { GeneratesNothing: true })
            {
                return type;
            }
        }

        return null;
    }

    private static bool HasOverridableCore(INamedTypeSymbol type)
    {
        foreach (var member in type.GetMembers(NameConstants.RefreshCultureDependentStateCore))
        {
            if (member is IMethodSymbol { IsStatic: false, IsSealed: false, Parameters.Length: 0 } method &&
                (method.IsVirtual || method.IsOverride || method.IsAbstract) &&
                method.DeclaredAccessibility is Accessibility.Protected or Accessibility.ProtectedOrInternal or Accessibility.Public)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// A base class in this compilation gets the methods from this generator, which the compilation
    /// the generator reads does not contain yet. The conditions are those under which
    /// ViewModelGeneratorHelper.GetSemanticTarget generates the culture code for the class.
    /// </summary>
    private static bool GetsGeneratedCore(
        Compilation compilation,
        INamedTypeSymbol type)
        => !type.IsSealed &&
           IsPartialInSource(type) &&
           FollowsCulture(type) &&
           ViewModelGeneratorHelper.CanRaisePropertyChanged(type) &&
           !ObservableDtoViewModelGeneratorHelper.EmitsClass(compilation, type) &&
           GetChainProblem(compilation, type) is null;

    private static bool IsPartialInSource(INamedTypeSymbol type)
    {
        foreach (var syntaxReference in type.DeclaringSyntaxReferences)
        {
            if (syntaxReference.GetSyntax() is ClassDeclarationSyntax classDeclaration &&
                classDeclaration.Modifiers.Any(m => m.IsKind(SyntaxKind.PartialKeyword)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasNotifyOnCultureChangeAttribute(ISymbol symbol)
    {
        foreach (var attribute in symbol.GetAttributes())
        {
            if (attribute.GetToolkitAttributeName()
                is NameConstants.NotifyOnCultureChange
                or NameConstants.NotifyOnCultureChangeAttribute)
            {
                return true;
            }
        }

        return false;
    }
}