// ReSharper disable InvertIf
// ReSharper disable ForeachCanBeConvertedToQueryUsingAnotherGetEnumerator
namespace Atc.XamlToolkit.SourceGenerators.Extensions.CodeAnalysis;

internal static class NamedTypeSymbolExtensions
{
    /// <summary>
    /// Gets a value indicating whether a declaration of the type before <paramref name="declaration"/> qualifies
    /// already. A partial class declared in several places is one target per declaration; only the first that
    /// qualifies does the work, so the class is analysed, and reported, once.
    /// </summary>
    /// <param name="typeSymbol">The type.</param>
    /// <param name="declaration">The declaration at hand, one of the type's declarations.</param>
    /// <param name="qualifies">Whether a declaration of the type qualifies.</param>
    /// <returns><c>true</c> when an earlier declaration qualifies; otherwise, <c>false</c>.</returns>
    public static bool HasEarlierQualifyingDeclaration(
        this INamedTypeSymbol typeSymbol,
        SyntaxNode declaration,
        Func<SyntaxNode, bool> qualifies)
    {
        foreach (var reference in typeSymbol.DeclaringSyntaxReferences)
        {
            if (reference.SyntaxTree == declaration.SyntaxTree &&
                reference.Span == declaration.Span)
            {
                return false;
            }

            if (qualifies(reference.GetSyntax()))
            {
                return true;
            }
        }

        return false;
    }

    [SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK.")]
    public static List<DtoPropertyInfo> ExtractProperties(
        this INamedTypeSymbol namedTypeSymbol,
        List<string>? ignorePropertyNames = null,
        IAssemblySymbol? accessingAssembly = null,
        List<DtoMemberNotWrapped>? membersNotWrapped = null,
        INamedTypeSymbol? viewModelClass = null)
    {
        var ignoreSet = ignorePropertyNames is not null
            ? new HashSet<string>(ignorePropertyNames, StringComparer.Ordinal)
            : new HashSet<string>(StringComparer.Ordinal);

        var primaryConstructorParameters = GetPrimaryConstructorParameterNames(namedTypeSymbol);

        var properties = new List<DtoPropertyInfo>();

        // The public names of the more derived types, which hide a base property of that name.
        var hidingNames = new HashSet<string>(StringComparer.Ordinal);

        foreach (var type in GetTypesToWrap(namedTypeSymbol))
        {
            var isInherited = !SymbolEqualityComparer.Default.Equals(type, namedTypeSymbol);

            foreach (var p in type.GetMembers().OfType<IPropertySymbol>())
            {
                // An indexer has no name to bind to, or to list in IgnorePropertyNames.
                if (p.DeclaredAccessibility != Accessibility.Public ||
                    p.IsStatic ||
                    p.IsIndexer ||
                    ignoreSet.Contains(p.Name) ||
                    hidingNames.Contains(p.Name))
                {
                    continue;
                }

                var getMethod = GetGetMethod(p);
                if (getMethod is null ||
                    !IsCallableFromAnotherType(getMethod, accessingAssembly))
                {
                    // An inherited property was never wrapped, so leaving it out is not reported.
                    if (!isInherited)
                    {
                        membersNotWrapped?.Add(new DtoMemberNotWrapped(p.Name, "it has no get accessor the view model can call"));
                    }

                    continue;
                }

                properties.Add(CreateDtoPropertyInfo(p, primaryConstructorParameters, accessingAssembly, isInherited, viewModelClass));
            }

            hidingNames.UnionWith(type
                .GetMembers()
                .Where(x => x.DeclaredAccessibility == Accessibility.Public)
                .Select(x => x.Name));
        }

        return properties;
    }

    /// <summary>
    /// Gets the DTO and the base types whose members are wrapped with its own: those in the
    /// DTO's assembly, most derived first. A base type from another assembly, such as
    /// <c>List&lt;T&gt;</c> or <c>Exception</c>, is not the DTO's own data.
    /// </summary>
    /// <summary>
    /// Gets the names of the parameters of a record's primary constructor, the properties a view model
    /// sets with a <c>with</c> expression. A record in the compilation has the constructor in its syntax.
    /// A record from another assembly has no syntax: there, the compiler-generated <c>Deconstruct</c>,
    /// which a record gets for its primary constructor, names the same parameters. That is also how a
    /// record struct from another assembly is found, which Roslyn does not report as a record.
    /// </summary>
    private static HashSet<string> GetPrimaryConstructorParameterNames(
        INamedTypeSymbol namedTypeSymbol)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        var isFromSource = !namedTypeSymbol.DeclaringSyntaxReferences.IsEmpty;
        if (isFromSource && !namedTypeSymbol.IsRecord)
        {
            return names;
        }

        var primaryConstructor = namedTypeSymbol.Constructors.FirstOrDefault(c =>
            c.Parameters.Length > 0 &&
            c.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is RecordDeclarationSyntax);

        var parameters = primaryConstructor?.Parameters ??
                         namedTypeSymbol
                             .GetMembers("Deconstruct")
                             .OfType<IMethodSymbol>()
                             .FirstOrDefault(m => m.DeclaringSyntaxReferences.IsEmpty && m.IsCompilerGenerated())?
                             .Parameters;

        if (parameters is not null)
        {
            foreach (var parameter in parameters.Value)
            {
                names.Add(parameter.Name);
            }
        }

        return names;
    }

    private static List<INamedTypeSymbol> GetTypesToWrap(
        INamedTypeSymbol namedTypeSymbol)
    {
        var types = new List<INamedTypeSymbol> { namedTypeSymbol };

        for (var baseType = namedTypeSymbol.BaseType;
             baseType is not null &&
             SymbolEqualityComparer.Default.Equals(baseType.ContainingAssembly, namedTypeSymbol.ContainingAssembly);
             baseType = baseType.BaseType)
        {
            types.Add(baseType);
        }

        return types;
    }

    // An override that only declares a set accessor gets its get accessor from the property it overrides.
    private static IMethodSymbol? GetGetMethod(IPropertySymbol propertySymbol)
    {
        for (var property = propertySymbol; property is not null; property = property.OverriddenProperty)
        {
            if (property.GetMethod is not null)
            {
                return property.GetMethod;
            }
        }

        return null;
    }

    private static DtoPropertyInfo CreateDtoPropertyInfo(
        IPropertySymbol p,
        HashSet<string> primaryConstructorParameters,
        IAssemblySymbol? accessingAssembly,
        bool isInherited,
        INamedTypeSymbol? viewModelClass)
    {
        var isRecordParameter = primaryConstructorParameters.Contains(p.Name);

        // A setter the view model cannot call makes the property read-only.
        // Init-only record parameters are still writable through a 'with' expression.
        var isReadOnly = p.SetMethod is null ||
                         !IsCallableFromAnotherType(p.SetMethod, accessingAssembly) ||
                         (p.SetMethod.IsInitOnly && !isRecordParameter);

        // The namespaces of every attribute of the property are imported, as before some of
        // them were written with global:: names.
        var requiredNamespaces = new SortedSet<string>(StringComparer.Ordinal);
        var attributes = p.ExtractPropertyAttributes(requiredNamespaces, viewModelClass);

        foreach (var attribute in p.GetAttributes())
        {
            attribute.AddRequiredNamespacesTo(requiredNamespaces);
        }

        var documentationComments = p.ExtractPropertyDocumentationComments();

        return new DtoPropertyInfo(
            p.Name.EscapeKeyword(),
            p.Type.ToFullyQualifiedTypeName(),
            isRecordParameter,
            isReadOnly,
            new EquatableArray<string>(attributes.ToArray()),
            new EquatableArray<string>(documentationComments?.ToArray() ?? []))
        {
            UseEqualityComparer = !p.Type.SupportsEqualityOperator(),
            RequiredNamespaces = new EquatableArray<string>(requiredNamespaces.ToArray()),
            IsObsolete = p.IsObsolete(),
            IsInherited = isInherited,
        };
    }

    // Public always; internal (and protected internal) when the caller is in the same assembly.
    private static bool IsCallableFromAnotherType(
        IMethodSymbol methodSymbol,
        IAssemblySymbol? accessingAssembly)
        => methodSymbol.DeclaredAccessibility switch
        {
            Accessibility.Public => true,
            Accessibility.Internal or Accessibility.ProtectedOrInternal =>
                accessingAssembly is not null &&
                SymbolEqualityComparer.Default.Equals(methodSymbol.ContainingAssembly, accessingAssembly),
            _ => false,
        };

    public static List<DtoMethodInfo> ExtractMethods(
        this INamedTypeSymbol namedTypeSymbol,
        List<string>? ignoreMethodNames = null)
    {
        var ignoreSet = ignoreMethodNames is not null
            ? new HashSet<string>(ignoreMethodNames, StringComparer.Ordinal)
            : new HashSet<string>(StringComparer.Ordinal);

        var methods = new List<DtoMethodInfo>();

        // A base method is hidden by a member of a more derived type that is not a method,
        // or by a method with the same parameters.
        var hidingNames = new HashSet<string>(StringComparer.Ordinal);
        var hidingSignatures = new HashSet<string>(StringComparer.Ordinal);

        foreach (var type in GetTypesToWrap(namedTypeSymbol))
        {
            var isInherited = !SymbolEqualityComparer.Default.Equals(type, namedTypeSymbol);

            foreach (var m in type.GetMembers().OfType<IMethodSymbol>())
            {
                if (m.DeclaredAccessibility != Accessibility.Public ||
                    m is not { IsStatic: false, MethodKind: MethodKind.Ordinary } ||
                    m.IsCompilerGenerated() ||
                    m.Name == "ToString" ||
                    m.IsGenericMethod ||
                    OverridesObjectMember(m) ||
                    ignoreSet.Contains(m.Name) ||
                    hidingNames.Contains(m.Name) ||
                    hidingSignatures.Contains(m.Name + m.GetSignatureKey()))
                {
                    continue;
                }

                methods.Add(CreateDtoMethodInfo(m, isInherited));
            }

            foreach (var member in type.GetMembers().Where(x => x.DeclaredAccessibility == Accessibility.Public))
            {
                if (member is IMethodSymbol { MethodKind: MethodKind.Ordinary } method)
                {
                    hidingSignatures.Add(method.Name + method.GetSignatureKey());
                }
                else
                {
                    hidingNames.Add(member.Name);
                }
            }
        }

        return methods;
    }

    private static DtoMethodInfo CreateDtoMethodInfo(
        IMethodSymbol m,
        bool isInherited)
    {
        var parameters = m.Parameters
            .Select(p => new DtoMethodParameterInfo(
                p.Name.EscapeKeyword(),
                p.Type.ToFullyQualifiedTypeName(),
                GetParameterModifier(p),
                GetParameterDefaultValue(p)))
            .ToArray();

        return new DtoMethodInfo(
            m.Name.EscapeKeyword(),
            m.ReturnType.ToFullyQualifiedTypeName(),
            new EquatableArray<DtoMethodParameterInfo>(parameters))
        {
            SignatureKey = m.GetSignatureKey(),
            ObsoleteAttribute = m.GetObsoleteAttribute(),
            IsInherited = isInherited,
        };
    }

    // Equals(object) and GetHashCode() overrides cannot be forwarded without 'override'.
    private static bool OverridesObjectMember(IMethodSymbol methodSymbol)
    {
        if (!methodSymbol.IsOverride)
        {
            return false;
        }

        var rootMethod = methodSymbol;
        while (rootMethod.OverriddenMethod is not null)
        {
            rootMethod = rootMethod.OverriddenMethod;
        }

        return rootMethod.ContainingType.SpecialType == SpecialType.System_Object;
    }

    private static string GetParameterModifier(IParameterSymbol parameterSymbol)
    {
        if (parameterSymbol.IsParams)
        {
            return "params";
        }

        return parameterSymbol.RefKind switch
        {
            RefKind.Ref => "ref",
            RefKind.Out => "out",
            RefKind.In => "in",
            _ => string.Empty,
        };
    }

    // SymbolDisplay.FormatPrimitive drops the suffix of a decimal or float literal and
    // writes NaN and the infinities as bare words, none of which compiles.
    private static string FormatLiteral(object value)
        => value switch
        {
            decimal d => d.ToString(CultureInfo.InvariantCulture) + "m",
            float f when float.IsNaN(f) => "float.NaN",
            float f when float.IsPositiveInfinity(f) => "float.PositiveInfinity",
            float f when float.IsNegativeInfinity(f) => "float.NegativeInfinity",
            float f => f.ToString("R", CultureInfo.InvariantCulture) + "f",
            double d when double.IsNaN(d) => "double.NaN",
            double d when double.IsPositiveInfinity(d) => "double.PositiveInfinity",
            double d when double.IsNegativeInfinity(d) => "double.NegativeInfinity",
            _ => SymbolDisplay.FormatPrimitive(value, quoteStrings: true, useHexadecimalNumbers: false) ?? "default",
        };

    private static string? GetParameterDefaultValue(
        IParameterSymbol parameterSymbol)
    {
        if (!parameterSymbol.HasExplicitDefaultValue)
        {
            return null;
        }

        var type = parameterSymbol.Type;
        var isNullableValueType = type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;

        var value = parameterSymbol.ExplicitDefaultValue;
        if (value is null)
        {
            return type.IsReferenceType || isNullableValueType
                ? "null"
                : "default";
        }

        var literal = FormatLiteral(value);

        if (isNullableValueType && type is INamedTypeSymbol { TypeArguments.Length: 1 } nullableType)
        {
            type = nullableType.TypeArguments[0];
        }

        // The default value of an enum parameter is its underlying number.
        return type.TypeKind == TypeKind.Enum
            ? $"({type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)})({literal})"
            : literal;
    }

    /// <summary>
    /// Gets the namespace of the type; empty for a type in the global namespace.
    /// </summary>
    /// <param name="namedTypeSymbol">The type symbol.</param>
    /// <returns>The namespace name, or an empty string.</returns>
    public static string GetNamespaceName(this INamedTypeSymbol namedTypeSymbol)
        => namedTypeSymbol.ContainingNamespace is { IsGlobalNamespace: false } containingNamespace
            ? containingNamespace.ToDisplayString()
            : string.Empty;

    /// <summary>
    /// Gets the type parameter list of the type, e.g. <c>&lt;TKey, TValue&gt;</c>;
    /// empty for a non-generic type.
    /// </summary>
    /// <param name="namedTypeSymbol">The type symbol.</param>
    /// <returns>The type parameter list, or an empty string.</returns>
    public static string GetTypeParameterList(
        this INamedTypeSymbol namedTypeSymbol)
        => namedTypeSymbol.TypeParameters.Length == 0
            ? string.Empty
            : $"<{string.Join(", ", namedTypeSymbol.TypeParameters.Select(x => x.Name.EscapeKeyword()))}>";

    /// <summary>
    /// Gets the partial declarations of the types the type is nested in, outermost first.
    /// </summary>
    /// <param name="namedTypeSymbol">The type symbol.</param>
    /// <returns>The declarations, e.g. <c>partial class Outer&lt;T&gt;</c>.</returns>
    public static EquatableArray<string> GetContainingTypeDeclarations(
        this INamedTypeSymbol namedTypeSymbol)
    {
        var declarations = new List<string>();

        for (var containingType = namedTypeSymbol.ContainingType;
             containingType is not null;
             containingType = containingType.ContainingType)
        {
            var keyword = containingType.TypeKind switch
            {
                TypeKind.Struct => containingType.IsRecord ? "record struct" : "struct",
                TypeKind.Interface => "interface",
                _ => containingType.IsRecord ? "record" : "class",
            };

            declarations.Insert(0, $"partial {keyword} {containingType.Name.EscapeKeyword()}{containingType.GetTypeParameterList()}");
        }

        return new EquatableArray<string>(declarations.ToArray());
    }

    /// <summary>
    /// Gets a file name stem that is unique for the type: namespace, containing types and
    /// name, where generic types get their arity appended (<c>Name`1</c>).
    /// </summary>
    /// <param name="namedTypeSymbol">The type symbol.</param>
    /// <returns>The hint name without extension.</returns>
    public static string GetHintName(this INamedTypeSymbol namedTypeSymbol)
    {
        var parts = new List<string>();

        for (var type = namedTypeSymbol;
             type is not null;
             type = type.ContainingType)
        {
            parts.Insert(0, type.MetadataName);
        }

        var namespaceName = namedTypeSymbol.GetNamespaceName();
        if (namespaceName.Length > 0)
        {
            parts.Insert(0, namespaceName);
        }

        // A hint name only takes a limited set of characters; a keyword-escaped namespace
        // ("@event") and a file-local type (whose metadata name has '<' and '>') have others.
        var hintName = new StringBuilder(string.Join(".", parts));
        for (var i = 0; i < hintName.Length; i++)
        {
            var c = hintName[i];
            if (!char.IsLetterOrDigit(c) && c is not ('.' or '_' or '`' or '-' or '+'))
            {
                hintName[i] = '_';
            }
        }

        return hintName.ToString();
    }

    /// <summary>
    /// Narrows a C# access modifier to what it means in a sealed class, where nothing can
    /// derive: <c>protected</c> and <c>private protected</c> are <c>private</c>, and
    /// <c>protected internal</c> is <c>internal</c>. The compiler reports a protected member
    /// in a sealed class (CS0628).
    /// </summary>
    /// <param name="namedTypeSymbol">The class the member is generated in.</param>
    /// <param name="modifier">The modifier; empty for public.</param>
    /// <returns>The modifier to write.</returns>
    public static string NarrowAccessModifier(
        this INamedTypeSymbol namedTypeSymbol,
        string modifier)
        => namedTypeSymbol.IsSealed
            ? modifier switch
            {
                "protected" or "private protected" => "private",
                "protected internal" => "internal",
                _ => modifier,
            }
            : modifier;

    public static string GetAccessModifier(
        this INamedTypeSymbol namedTypeSymbol)
        => namedTypeSymbol.DeclaredAccessibility switch
        {
            Accessibility.Public => "public",
            Accessibility.Private => "private",
            Accessibility.Protected => "protected",
            Accessibility.Internal => "internal",
            _ => string.Empty,
        };

    public static bool HasObservableDtoViewModelAttribute(
        this INamedTypeSymbol namedTypeSymbol)
        => namedTypeSymbol
            .GetAttributes()
            .FirstOrDefault(attr => attr.GetToolkitAttributeName()
                is NameConstants.ObservableDtoViewModelAttribute
                or NameConstants.ObservableDtoViewModel) is not null;

    public static bool HasBaseTypeThePropertyName(
        this INamedTypeSymbol declaringType,
        string propertyName)
    {
        var pascalName = propertyName.EnsureFirstCharacterToUpper();

        for (var baseType = declaringType.BaseType;
             baseType is not null;
             baseType = baseType.BaseType)
        {
            if (baseType
                .GetMembers(pascalName)
                .Any(m => m.Kind == SymbolKind.Property))
            {
                return true;
            }
        }

        return false;
    }

    public static bool InheritsFrom(
        this INamedTypeSymbol namedTypeSymbol,
        params string[] baseClassNames)
    {
        var baseType = namedTypeSymbol.BaseType;
        while (baseType is not null)
        {
            if (baseClassNames.Contains(baseType.Name, StringComparer.Ordinal))
            {
                return true;
            }

            baseType = baseType.BaseType;
        }

        return false;
    }

    /// <summary>
    /// Checks if the class symbol inherits from ViewModelBase or ObservableObject.
    /// Since all partial declarations resolve to the same type symbol, checking
    /// inheritance once is sufficient.
    /// </summary>
    /// <param name="classSymbol">The class symbol to check.</param>
    /// <returns>
    /// A tuple containing:
    /// - HasAnyBase: True if the class inherits from any valid base class
    /// - HasViewModelBase: True if the class inherits from ViewModelBase, MainWindowViewModelBase, or ViewModelDialogBase
    /// </returns>
    public static (bool HasAnyBase, bool HasViewModelBase) CheckBaseClasses(
        this INamedTypeSymbol classSymbol)
    {
        if (classSymbol.InheritsFromToolkitType(
                NameConstants.ViewModelBase,
                NameConstants.MainWindowViewModelBase,
                NameConstants.ViewModelDialogBase))
        {
            return (true, true);
        }

        return classSymbol.InheritsFromToolkitType(NameConstants.ObservableObject)
            ? (true, false)
            : (false, false);
    }

    /// <summary>
    /// Tells whether generated code in the class can call
    /// <c>Broadcast(nameof(Property), oldValue, value)</c>, as <c>BroadcastOnChange</c> does: the
    /// class is a view model, or it declares such a method, or a base class does and the class
    /// can use it.
    /// </summary>
    /// <param name="classSymbol">The class symbol.</param>
    /// <param name="valueType">The type of the property's old and new value.</param>
    /// <returns>True when a Broadcast method is there to call.</returns>
    public static bool CanBroadcast(
        this INamedTypeSymbol classSymbol,
        ITypeSymbol valueType)
    {
        if (classSymbol.CheckBaseClasses().HasViewModelBase)
        {
            return true;
        }

        for (var type = classSymbol; type is not null; type = type.BaseType)
        {
            var isOwn = SymbolEqualityComparer.Default.Equals(type, classSymbol);

            if (type
                .GetMembers(NameConstants.Broadcast)
                .OfType<IMethodSymbol>()
                .Any(x => (isOwn || x.IsVisibleToDerivedClass(classSymbol.ContainingAssembly)) &&
                          TakesBroadcastArguments(x, valueType)))
            {
                return true;
            }
        }

        return false;
    }

    // The generated call passes the property's name, then its old and new value.
    private static bool TakesBroadcastArguments(
        IMethodSymbol method,
        ITypeSymbol valueType)
    {
        var parameters = method.Parameters;

        return parameters.Length >= 3 &&
               parameters.Skip(3).All(x => x.IsOptional || x.IsParams) &&
               parameters.Take(3).All(x => x.RefKind is RefKind.None or RefKind.In) &&
               parameters[0].Type.SpecialType is SpecialType.System_String or SpecialType.System_Object &&
               TakesValue(parameters[1].Type, valueType) &&
               TakesValue(parameters[2].Type, valueType);
    }

    private static bool TakesValue(
        ITypeSymbol parameterType,
        ITypeSymbol valueType)
        => parameterType.SpecialType == SpecialType.System_Object ||
           parameterType is ITypeParameterSymbol { TypeParameterKind: TypeParameterKind.Method } ||
           SymbolEqualityComparer.Default.Equals(parameterType, valueType);

    // Like InheritsFrom, but a same-named base class of another library does not count.
    private static bool InheritsFromToolkitType(
        this INamedTypeSymbol namedTypeSymbol,
        params string[] baseClassNames)
    {
        var baseType = namedTypeSymbol.BaseType;
        while (baseType is not null)
        {
            if (baseClassNames.Contains(baseType.Name, StringComparer.Ordinal) &&
                baseType.IsToolkitTypeOrUnresolved())
            {
                return true;
            }

            baseType = baseType.BaseType;
        }

        return false;
    }

    /// <summary>
    /// Checks if the class symbol is a valid framework element target for source generation.
    /// This checks inheritance, naming conventions, and the presence of one of the toolkit's
    /// framework-element attributes on the class or on a member.
    /// </summary>
    /// <param name="classSymbol">The class symbol to check.</param>
    /// <returns>True if the class is a valid framework element target; otherwise, false.</returns>
    public static bool HasAnythingAroundFrameworkElement(
        this INamedTypeSymbol classSymbol)
    {
        if (classSymbol.InheritsFrom(
                NameConstants.UserControl,
                NameConstants.DependencyObject,
                NameConstants.FrameworkElement))
        {
            return true;
        }

        // An Avalonia control or window (AvaloniaObject), and a WinUI window, which is not a
        // DependencyObject: their [RelayCommand] methods get commands here. A view model among them
        // gets its commands from ViewModelGenerator, so it is left out, or both would generate them.
        if (classSymbol.InheritsFrom(
                NameConstants.AvaloniaObject,
                NameConstants.Window) &&
            !ViewModelGeneratorHelper.CanRaisePropertyChanged(classSymbol))
        {
            return true;
        }

        if (classSymbol.Name.EndsWith(NameConstants.Attach, StringComparison.Ordinal) ||
            classSymbol.Name.EndsWith(NameConstants.Behavior, StringComparison.Ordinal) ||
            classSymbol.Name.EndsWith(NameConstants.Helper, StringComparison.Ordinal))
        {
            return true;
        }

        // One of the toolkit's framework-element attributes says what the class is,
        // whatever it is called and whatever it derives from. [RelayCommand] is not in the
        // list on purpose: on its own it marks a view model, which ViewModelGenerator handles.
        return classSymbol.HasFrameworkElementAttribute();
    }

    /// <summary>
    /// Determines whether the class, or one of its members, carries one of the toolkit's
    /// framework-element attributes.
    /// </summary>
    /// <param name="classSymbol">The class symbol to check.</param>
    /// <returns>True if such an attribute is present; otherwise, false.</returns>
    public static bool HasFrameworkElementAttribute(
        this INamedTypeSymbol classSymbol)
        => classSymbol.GetAttributes().Any(IsFrameworkElementAttribute) ||
           classSymbol.GetMembers().Any(m => m.GetAttributes().Any(IsFrameworkElementAttribute));

    private static bool IsFrameworkElementAttribute(AttributeData attributeData)
        => attributeData.GetToolkitAttributeName()
            is NameConstants.DependencyPropertyAttribute
            or NameConstants.DependencyProperty
            or NameConstants.AttachedPropertyAttribute
            or NameConstants.AttachedProperty
            or NameConstants.StyledPropertyAttribute
            or NameConstants.StyledProperty
            or NameConstants.RoutedEventAttribute
            or NameConstants.RoutedEvent
            or NameConstants.DefaultStyleKeyAttribute
            or NameConstants.DefaultStyleKey
            or NameConstants.TemplatePartFieldAttribute
            or NameConstants.TemplatePartField
            or NameConstants.UseDependencyPropertyTemplateAttribute
            or NameConstants.UseDependencyPropertyTemplate;
}