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

    internal static UiDispatcherMemberInspectorResult Inspect(
        INamedTypeSymbol classSymbol,
        Compilation compilation)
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

        var parameters = GetPrimaryConstructorParameters(classSymbol, uiDispatcherType);

        return parameters.Count switch
        {
            0 => UiDispatcherMemberInspectorResult.None,
            1 => new UiDispatcherMemberInspectorResult(parameters[0].Name.EscapeKeyword(), EquatableArray<string>.Empty),
            _ => new UiDispatcherMemberInspectorResult(null, parameters.Select(x => x.Name).ToArray()),
        };
    }

    // The fields and properties of the type the class can read, its own and those of its base
    // classes, without the compiler's backing fields.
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

        return new UiDispatcherMemberInspectorResult(
            member.IsStatic ? name : $"this.{name}",
            EquatableArray<string>.Empty);
    }

    private static bool IsUiDispatcher(
        ITypeSymbol type,
        INamedTypeSymbol uiDispatcherType)
        => SymbolEqualityComparer.Default.Equals(type, uiDispatcherType) ||
           type.AllInterfaces.Any(x => SymbolEqualityComparer.Default.Equals(x, uiDispatcherType));

    private static bool IsAccessible(
        Compilation compilation,
        ISymbol symbol,
        INamedTypeSymbol classSymbol)
        => SymbolEqualityComparer.Default.Equals(symbol.ContainingType, classSymbol) ||
           compilation.IsSymbolAccessibleWithin(symbol, classSymbol, symbol.IsStatic ? null : classSymbol);

    // A parameter that is also passed to the base class or read in a field or property
    // initializer is left out: reading it in the generated code as well would make the compiler
    // capture it and warn (CS9107, CS9124).
    private static List<IParameterSymbol> GetPrimaryConstructorParameters(
        INamedTypeSymbol classSymbol,
        INamedTypeSymbol uiDispatcherType)
    {
        var parameters = new List<IParameterSymbol>();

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
                    !IsReadOutsideMemberBodies(classSymbol, parameter.Name))
                {
                    parameters.Add(parameter);
                }
            }
        }

        return parameters;
    }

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