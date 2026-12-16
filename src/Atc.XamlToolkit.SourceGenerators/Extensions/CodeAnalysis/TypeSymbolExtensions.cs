namespace Atc.XamlToolkit.SourceGenerators.Extensions.CodeAnalysis;

internal static class TypeSymbolExtensions
{
    /// <summary>
    /// The short name of the type: C# keywords for the built-in types, no namespace, but
    /// containing types kept. The default value of a property is worked out from it.
    /// </summary>
    private static readonly SymbolDisplayFormat GeneratedCodeTypeNameFormat = new(
        globalNamespaceStyle: SymbolDisplayGlobalNamespaceStyle.Omitted,
        typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypes,
        genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
        miscellaneousOptions: SymbolDisplayMiscellaneousOptions.UseSpecialTypes | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    /// <summary>
    /// The type with global:: and its full namespace, so that no type or namespace of the
    /// consumer can take its place; C# keywords for the built-in types.
    /// </summary>
    private static readonly SymbolDisplayFormat FullyQualifiedTypeNameFormat =
        SymbolDisplayFormat.FullyQualifiedFormat.AddMiscellaneousOptions(
            SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    /// <summary>
    /// Gets the name of the type with <c>global::</c> and its full namespace, as generated code
    /// writes it. A type that cannot be resolved keeps the name it is written with.
    /// </summary>
    /// <param name="typeSymbol">The type.</param>
    /// <returns>The fully qualified type name, including containing types, type arguments and array ranks.</returns>
    public static string ToFullyQualifiedTypeName(this ITypeSymbol typeSymbol)
        => typeSymbol.TypeKind == TypeKind.Error
            ? typeSymbol.ToDisplayString()
            : typeSymbol.ToDisplayString(FullyQualifiedTypeNameFormat);

    /// <summary>
    /// Gets the short name of the type, which the default value of a property is worked out from
    /// (<c>Thickness</c>, <c>Color</c>, ...). Generated code writes the type with
    /// <see cref="ToFullyQualifiedTypeName"/> instead.
    /// </summary>
    /// <param name="typeSymbol">The type.</param>
    /// <returns>The type name without namespace, including containing types, type arguments and array ranks.</returns>
    public static string ToGeneratedCodeTypeName(this ITypeSymbol typeSymbol)
        => typeSymbol.TypeKind == TypeKind.Error
            ? typeSymbol.ToDisplayString().EnsureCSharpAliasIfNeeded() // unresolved: only the written name is known
            : typeSymbol.ToDisplayString(GeneratedCodeTypeNameFormat);

    /// <summary>
    /// Adds the namespaces that must be imported to write the type by its simple name:
    /// the namespace of the type itself, of its type arguments and of an array's element type.
    /// </summary>
    /// <param name="typeSymbol">The type to inspect.</param>
    /// <param name="namespaces">The set the namespaces are added to.</param>
    public static void AddRequiredNamespacesTo(
        this ITypeSymbol typeSymbol,
        ISet<string> namespaces)
    {
        switch (typeSymbol)
        {
            case IArrayTypeSymbol arrayType:
                arrayType.ElementType.AddRequiredNamespacesTo(namespaces);
                return;
            case INamedTypeSymbol namedType:
                foreach (var typeArgument in namedType.TypeArguments)
                {
                    typeArgument.AddRequiredNamespacesTo(namespaces);
                }

                break;
        }

        // Keyword types (int, string, T?, ...) and unresolved types need no import.
        if (typeSymbol.TypeKind is TypeKind.Error or TypeKind.TypeParameter ||
            IsWrittenWithAKeyword(typeSymbol.OriginalDefinition.SpecialType) ||
            typeSymbol.ContainingNamespace is not { IsGlobalNamespace: false } containingNamespace)
        {
            return;
        }

        namespaces.Add(containingNamespace.ToDisplayString());
    }

    /// <summary>
    /// Only some of the compiler's special types have a C# keyword. The others, such as
    /// DateTime, IEnumerable, IList&lt;T&gt; and IDisposable, are written by name and need their
    /// namespace like any other type.
    /// </summary>
    private static bool IsWrittenWithAKeyword(SpecialType specialType)
        => specialType
            is SpecialType.System_Object
            or SpecialType.System_Void
            or SpecialType.System_Boolean
            or SpecialType.System_Char
            or SpecialType.System_SByte
            or SpecialType.System_Byte
            or SpecialType.System_Int16
            or SpecialType.System_UInt16
            or SpecialType.System_Int32
            or SpecialType.System_UInt32
            or SpecialType.System_Int64
            or SpecialType.System_UInt64
            or SpecialType.System_Decimal
            or SpecialType.System_Single
            or SpecialType.System_Double
            or SpecialType.System_String
            or SpecialType.System_Nullable_T;

    /// <summary>
    /// Determines whether the type is declared in an <c>Atc.XamlToolkit</c> namespace.
    /// A type that cannot be resolved is accepted, because only its simple name is known.
    /// </summary>
    /// <param name="typeSymbol">The type to check.</param>
    /// <returns>False for a resolved type of another library; otherwise true.</returns>
    public static bool IsToolkitTypeOrUnresolved(this ITypeSymbol typeSymbol)
    {
        if (typeSymbol.TypeKind == TypeKind.Error ||
            typeSymbol.ContainingNamespace is null)
        {
            return true;
        }

        // Atc.XamlToolkit or a namespace in it: the two outermost namespaces, compared by name, not built into a
        // string, as this is asked for every attribute the generators read.
        INamespaceSymbol? outermost = null;
        INamespaceSymbol? second = null;

        for (var containingNamespace = typeSymbol.ContainingNamespace;
             containingNamespace is { IsGlobalNamespace: false };
             containingNamespace = containingNamespace.ContainingNamespace)
        {
            second = outermost;
            outermost = containingNamespace;
        }

        return outermost?.Name == "Atc" &&
               second?.Name == "XamlToolkit";
    }

    /// <summary>
    /// Tells whether the type is a <c>Nullable&lt;T&gt;</c> value type.
    /// Returns <c>null</c> when the type cannot be resolved, so the caller has to guess.
    /// </summary>
    /// <param name="typeSymbol">The type to check.</param>
    /// <returns>True for <c>Nullable&lt;T&gt;</c>, false for other resolved types, null when unresolved.</returns>
    public static bool? IsNullableValueTypeOrUnknown(
        this ITypeSymbol typeSymbol)
    {
        if (typeSymbol.TypeKind == TypeKind.Error)
        {
            return null;
        }

        if (typeSymbol.OriginalDefinition.SpecialType != SpecialType.System_Nullable_T)
        {
            return false;
        }

        if (typeSymbol is INamedTypeSymbol { TypeArguments.Length: 1 } nullableType &&
            nullableType.TypeArguments[0].TypeKind != TypeKind.Error)
        {
            return true;
        }

        return null;
    }

    /// <summary>
    /// Determines whether two values of the type can be compared with the <c>==</c> operator
    /// in generated code. Structs without a user-defined equality operator and unconstrained
    /// type parameters cannot.
    /// </summary>
    /// <param name="typeSymbol">The type to check.</param>
    /// <returns><see langword="true"/> if <c>==</c> compiles for the type; otherwise <see langword="false"/>.</returns>
    public static bool SupportsEqualityOperator(this ITypeSymbol typeSymbol)
    {
        if (typeSymbol.TypeKind == TypeKind.TypeParameter)
        {
            return false;
        }

        if (!typeSymbol.IsValueType)
        {
            return true;
        }

        if (typeSymbol is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullableType)
        {
            return nullableType.TypeArguments[0].SupportsEqualityOperator();
        }

        if (typeSymbol.SpecialType != SpecialType.None ||
            typeSymbol.TypeKind == TypeKind.Enum)
        {
            return true;
        }

        if (typeSymbol is INamedTypeSymbol { IsTupleType: true } tupleType)
        {
            return tupleType.TupleElements.All(x => x.Type.SupportsEqualityOperator());
        }

        return typeSymbol
            .GetMembers(WellKnownMemberNames.EqualityOperatorName)
            .OfType<IMethodSymbol>()
            .Any();
    }

    /// <summary>
    /// Determines whether the type, as written, takes a <c>?</c> that makes a value of it nullable: a reference
    /// type, or a type parameter not constrained to a value type, written without <c>?</c> where nullable
    /// annotations are on. A value type would become <c>Nullable&lt;T&gt;</c>, another type.
    /// </summary>
    /// <param name="typeSymbol">The type to check.</param>
    /// <returns><see langword="true"/> if <c>T?</c> is the nullable form of the type; otherwise <see langword="false"/>.</returns>
    public static bool CanTakeNullableAnnotation(this ITypeSymbol typeSymbol)
        => typeSymbol.NullableAnnotation == NullableAnnotation.NotAnnotated &&
           (typeSymbol.IsReferenceType ||
            typeSymbol is ITypeParameterSymbol { HasValueTypeConstraint: false, HasUnmanagedTypeConstraint: false });
}