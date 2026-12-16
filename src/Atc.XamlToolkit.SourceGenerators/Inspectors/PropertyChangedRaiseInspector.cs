namespace Atc.XamlToolkit.SourceGenerators.Inspectors;

/// <summary>
/// Decides how generated code raises <c>PropertyChanged</c> for a name it knows: with a cached
/// <c>PropertyChangedEventArgs</c> through <c>OnPropertyChanged(PropertyChangedEventArgs)</c>, or, as before, by name
/// through the class's own <c>RaisePropertyChanged(string)</c> / <c>OnPropertyChanged(string)</c>.
/// </summary>
internal static class PropertyChangedRaiseInspector
{
    /// <summary>
    /// Tells whether generated code in the class can raise with cached event args: the class has the toolkit's
    /// <c>OnPropertyChanged(PropertyChangedEventArgs)</c> (from <c>ObservableObject</c> or <c>[INotifyPropertyChanged]</c>)
    /// and neither it nor a base class declares a raise method of its own that takes the name, which must keep running.
    /// </summary>
    /// <param name="classSymbol">The class.</param>
    /// <returns>True when generated code raises with cached event args; otherwise, false.</returns>
    public static bool UsesCachedArgs(INamedTypeSymbol classSymbol)
    {
        if (!classSymbol.CheckBaseClasses().HasAnyBase &&
            !ViewModelGeneratorHelper.ClassOrBaseClassHasINotifyPropertyChangedAttribute(classSymbol))
        {
            return false;
        }

        for (var type = classSymbol; type is not null; type = type.BaseType)
        {
            if (type.TypeKind == TypeKind.Error)
            {
                return false;
            }

            var isOwn = SymbolEqualityComparer.Default.Equals(type, classSymbol);

            if (!isOwn &&
                type.IsToolkitTypeOrUnresolved())
            {
                continue;
            }

            if (DeclaresARaiseByName(type, classSymbol, isOwn) ||
                DeclaresAnOnPropertyChangedThatTakesEventArgs(type))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// A method of the class or a non-toolkit base that takes the event args wins overload resolution over the
    /// toolkit's, so a raise through it would reach the user's method instead of the event; it is not visible to a
    /// derived class when private, which cannot call it either. Either way the by-name call stays.
    /// </summary>
    private static bool DeclaresAnOnPropertyChangedThatTakesEventArgs(
        INamedTypeSymbol type)
    {
        foreach (var member in type.GetMembers(NameConstants.OnPropertyChanged))
        {
            if (member is IMethodSymbol { Parameters.Length: 1, Arity: 0 } method &&
                method.Parameters[0].Type.SpecialType != SpecialType.System_String &&
                method.Parameters[0].Type.Name is nameof(System.ComponentModel.PropertyChangedEventArgs) or nameof(EventArgs) or "Object")
            {
                return true;
            }
        }

        return false;
    }

    private static bool DeclaresARaiseByName(
        INamedTypeSymbol type,
        INamedTypeSymbol classSymbol,
        bool isOwn)
    {
        foreach (var name in new[] { NameConstants.RaisePropertyChanged, NameConstants.OnPropertyChanged })
        {
            foreach (var member in type.GetMembers(name))
            {
                if (member is IMethodSymbol method &&
                    ViewModelGeneratorHelper.TakesAPropertyName(method) &&
                    (isOwn || member.IsVisibleToDerivedClass(classSymbol.ContainingAssembly)))
                {
                    return true;
                }
            }
        }

        return false;
    }
}