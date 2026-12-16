namespace Atc.XamlToolkit.SourceGenerators.Inspectors;

/// <summary>
/// Finds the member of a view model that generated <c>AutoSetIsBusy</c> code reads its
/// <c>IUiDispatcher</c> from: exactly one field of the type (declared, or reachable in a base
/// class); with no such field, exactly one property; with neither, exactly one
/// primary-constructor parameter. Two or more at the level that decides is a conflict.
/// </summary>
internal static class UiDispatcherMemberInspector
{
    private const string UiDispatcherInterfaceName = "Atc.XamlToolkit.Threading.IUiDispatcher";

    /// <summary>
    /// The parameter names of the lambdas the generated command code declares, besides the
    /// parameter names of the command methods.
    /// </summary>
    private static readonly string[] GeneratedLambdaParameterNames = ["x", "cancellationToken"];

    /// <summary>
    /// The prefixes of the locals the generated AutoSetIsBusy code declares, each followed by a number.
    /// </summary>
    private static readonly string[] GeneratedLocalPrefixes = ["dispatcher", "dispatcherQueue", "uiDispatcher"];

    /// <summary>
    /// commandParameterNames are the parameter names of the view model's AutoSetIsBusy command
    /// methods, escaped as the generated code writes them (@event).
    /// </summary>
    /// <param name="classSymbol">The view model whose members are inspected.</param>
    /// <param name="compilation">The compilation that resolves the <c>IUiDispatcher</c> type and member accessibility.</param>
    /// <param name="commandParameterNames">The escaped parameter names of the view model's AutoSetIsBusy command methods.</param>
    /// <returns>The expression that reads the member, the names of the members when more than one qualifies, or <see cref="UiDispatcherMemberInspectorResult.None"/> when none does.</returns>
    internal static UiDispatcherMemberInspectorResult Inspect(
        INamedTypeSymbol classSymbol,
        Compilation compilation,
        IEnumerable<string> commandParameterNames)
    {
        var uiDispatcherType = compilation.GetTypeByMetadataName(UiDispatcherInterfaceName);
        if (uiDispatcherType is null)
        {
            return UiDispatcherMemberInspectorResult.None;
        }

        var fields = new List<ISymbol>();
        var properties = new List<ISymbol>();
        CollectFieldsAndProperties(classSymbol, compilation, uiDispatcherType, fields, properties);

        if (fields.Count > 0)
        {
            return FromMembers(fields);
        }

        if (properties.Count > 0)
        {
            return FromMembers(properties);
        }

        var parameters = GetPrimaryConstructorParameters(classSymbol, uiDispatcherType, commandParameterNames);

        return parameters.Count switch
        {
            0 => UiDispatcherMemberInspectorResult.None,
            1 => new UiDispatcherMemberInspectorResult(parameters[0].Name.EscapeKeyword(), EquatableArray<string>.Empty),
            _ => new UiDispatcherMemberInspectorResult(null, parameters.Select(x => x.Name).ToArray()),
        };
    }

    /// <summary>
    /// The fields and properties of the type the class can read, its own and those of its base
    /// classes, without the compiler's backing fields.
    /// </summary>
    private static void CollectFieldsAndProperties(
        INamedTypeSymbol classSymbol,
        Compilation compilation,
        INamedTypeSymbol uiDispatcherType,
        List<ISymbol> fields,
        List<ISymbol> properties)
    {
        var seenNames = new HashSet<string>(StringComparer.Ordinal);

        for (var type = classSymbol; type is not null; type = type.BaseType)
        {
            var namesInType = new List<string>();

            foreach (var member in type.GetMembers())
            {
                // A member of a base class with the name of one in a derived class is hidden.
                if (!member.CanBeReferencedByName ||
                    member.IsImplicitlyDeclared ||
                    seenNames.Contains(member.Name))
                {
                    continue;
                }

                namesInType.Add(member.Name);

                switch (member)
                {
                    case IFieldSymbol field
                        when IsUiDispatcher(field.Type, uiDispatcherType) &&
                             IsAccessible(compilation, field, classSymbol):
                        fields.Add(field);
                        break;
                    case IPropertySymbol { IsIndexer: false, GetMethod: { } getter } property
                        when IsUiDispatcher(property.Type, uiDispatcherType) &&
                             IsAccessible(compilation, getter, classSymbol):
                        properties.Add(property);
                        break;
                }
            }

            seenNames.UnionWith(namesInType);
        }
    }

    private static UiDispatcherMemberInspectorResult FromMembers(
        List<ISymbol> members)
    {
        if (members.Count > 1)
        {
            return new UiDispatcherMemberInspectorResult(null, members.Select(x => x.Name).ToArray());
        }

        var member = members[0];
        var name = member.Name.EscapeKeyword();

        // A bare name could mean a parameter of the generated command's lambda instead.
        return new UiDispatcherMemberInspectorResult(
            member.IsStatic
                ? $"{member.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}.{name}"
                : $"this.{name}",
            EquatableArray<string>.Empty);
    }

    /// <summary>
    /// A type parameter has no interfaces of its own: it is one when a constraint is.
    /// </summary>
    private static bool IsUiDispatcher(
        ITypeSymbol type,
        INamedTypeSymbol uiDispatcherType)
        => type is ITypeParameterSymbol typeParameter
            ? IsConstrainedToUiDispatcher(typeParameter, uiDispatcherType, new HashSet<ITypeParameterSymbol>(SymbolEqualityComparer.Default))
            : SymbolEqualityComparer.Default.Equals(type, uiDispatcherType) ||
              type.AllInterfaces.Any(x => SymbolEqualityComparer.Default.Equals(x, uiDispatcherType));

    /// <summary>
    /// A constraint can be another type parameter; in code that does not compile, they can name
    /// each other, so each is looked at once.
    /// </summary>
    private static bool IsConstrainedToUiDispatcher(
        ITypeParameterSymbol typeParameter,
        INamedTypeSymbol uiDispatcherType,
        HashSet<ITypeParameterSymbol> seen)
        => seen.Add(typeParameter) &&
           typeParameter.ConstraintTypes.Any(constraint => constraint is ITypeParameterSymbol constraintTypeParameter
               ? IsConstrainedToUiDispatcher(constraintTypeParameter, uiDispatcherType, seen)
               : IsUiDispatcher(constraint, uiDispatcherType));

    private static bool IsAccessible(
        Compilation compilation,
        ISymbol symbol,
        INamedTypeSymbol classSymbol)
        => SymbolEqualityComparer.Default.Equals(symbol.ContainingType, classSymbol) ||
           compilation.IsSymbolAccessibleWithin(symbol, classSymbol, symbol.IsStatic ? null : classSymbol);

    /// <summary>
    /// A parameter is read by its plain name. One that is also passed to the base class or read in
    /// a field or property initializer is left out, because reading it in the generated code as
    /// well would make the compiler capture it and warn about that. One with the name of a
    /// parameter or local of the generated command code is left out too, because there the name
    /// means that parameter or local.
    /// </summary>
    private static List<IParameterSymbol> GetPrimaryConstructorParameters(
        INamedTypeSymbol classSymbol,
        INamedTypeSymbol uiDispatcherType,
        IEnumerable<string> commandParameterNames)
    {
        var parameters = new List<IParameterSymbol>();
        var reservedNames = new HashSet<string>(GeneratedLambdaParameterNames, StringComparer.Ordinal);
        reservedNames.UnionWith(commandParameterNames);

        foreach (var constructor in classSymbol.InstanceConstructors)
        {
            var isPrimary = constructor.DeclaringSyntaxReferences.Any(x => x.GetSyntax() is TypeDeclarationSyntax);
            if (!isPrimary)
            {
                continue;
            }

            foreach (var parameter in constructor.Parameters)
            {
                if (IsUiDispatcher(parameter.Type, uiDispatcherType) &&
                    !reservedNames.Contains(parameter.Name.EscapeKeyword()) &&
                    !IsGeneratedLocalName(parameter.Name) &&
                    !IsReadOutsideMemberBodies(classSymbol, parameter.Name))
                {
                    parameters.Add(parameter);
                }
            }
        }

        return parameters;
    }

    private static bool IsGeneratedLocalName(string name)
        => GeneratedLocalPrefixes.Any(prefix =>
            name.Length > prefix.Length &&
            name.StartsWith(prefix, StringComparison.Ordinal) &&
            name.Substring(prefix.Length).All(char.IsDigit));

    private static bool IsReadOutsideMemberBodies(
        INamedTypeSymbol classSymbol,
        string parameterName)
    {
        foreach (var syntaxReference in classSymbol.DeclaringSyntaxReferences)
        {
            if (syntaxReference.GetSyntax() is not TypeDeclarationSyntax typeDeclaration)
            {
                continue;
            }

            var baseArguments = typeDeclaration.BaseList?.Types
                .OfType<PrimaryConstructorBaseTypeSyntax>()
                .Select(x => (SyntaxNode)x.ArgumentList) ?? [];

            var initializers = typeDeclaration.Members
                .SelectMany(GetInitializers);

            if (baseArguments
                .Concat(initializers)
                .SelectMany(x => x.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>())
                .Any(x => x.Identifier.ValueText == parameterName))
            {
                return true;
            }
        }

        return false;
    }

    private static IEnumerable<SyntaxNode> GetInitializers(
        MemberDeclarationSyntax member)
        => member switch
        {
            BaseFieldDeclarationSyntax field => field.Declaration.Variables
                .Where(x => x.Initializer is not null)
                .Select(x => (SyntaxNode)x.Initializer!),
            PropertyDeclarationSyntax { Initializer: { } initializer } => [initializer],
            _ => [],
        };
}