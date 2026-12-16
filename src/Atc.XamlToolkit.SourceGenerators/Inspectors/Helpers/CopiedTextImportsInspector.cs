namespace Atc.XamlToolkit.SourceGenerators.Inspectors.Helpers;

/// <summary>
/// Finds the using directives generated code needs for text it copies from an attribute as written: a changed
/// callback, a default value or a default value expression. The text was written under the using directives of
/// its own file, and the generated file has others. The generated file imports the using directives in scope where
/// the attribute was written, with the namespaces that enclose the type that declares the attribute (a property
/// template elsewhere), when the text names something the generated file does not see otherwise: a name that is
/// not a member of the class or its base classes (also one the generators add), nor in a namespace that encloses
/// the class, a namespace the generated file imports or a global using; or a name after a dot that an extension
/// member brought in by the attribute's file can stand for.
/// </summary>
/// <remarks>
/// Names relative to a namespace that encloses the attribute (<c>Support.Titles</c> for
/// <c>Consumer.Support.Titles</c> in <c>namespace Consumer</c>), and directives that name an extern alias or need
/// <c>unsafe</c>, are not imported.
/// </remarks>
internal static class CopiedTextImportsInspector
{
    private static readonly HashSet<string> NamesThatNeedNoImport = new(StringComparer.Ordinal)
    {
        "_",
        "dynamic",
        "global",
        "nameof",
        "value",
        "var",
    };

    /// <summary>
    /// Adds the namespaces and the <c>using static</c> and alias directives the copied texts need.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="attribute">The attribute the texts come from.</param>
    /// <param name="classSymbol">The class the generated code is for.</param>
    /// <param name="declaringType">The type that declares the attribute: the class, or a property template.</param>
    /// <param name="copiedTexts">The texts copied as written: statements, expressions or method names.</param>
    /// <param name="requiredNamespaces">The namespaces the generated file imports, to add to.</param>
    /// <param name="usingDirectives">The <c>using static</c> and alias directives, without <c>using</c>, to add to.</param>
    public static void AddImportsFor(
        Compilation compilation,
        AttributeData attribute,
        INamedTypeSymbol classSymbol,
        INamedTypeSymbol declaringType,
        IEnumerable<string?> copiedTexts,
        ISet<string> requiredNamespaces,
        ISet<string> usingDirectives)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        var memberNames = new HashSet<string>(StringComparer.Ordinal);

        foreach (var copiedText in copiedTexts)
        {
            if (!string.IsNullOrWhiteSpace(copiedText))
            {
                CollectNames(copiedText!, names, memberNames);
            }
        }

        if (names.Count == 0 &&
            memberNames.Count == 0)
        {
            return;
        }

        var importedNamespaces = requiredNamespaces
            .Select(x => FindNamespace(compilation, x))
            .OfType<INamespaceSymbol>()
            .ToList();

        // Most copied texts name members of the class only: then the file is not looked at.
        var unseenNames = names
            .Where(x => !IsSeenWithoutGlobalUsings(x, compilation, classSymbol, importedNamespaces))
            .ToList();

        if ((unseenNames.Count == 0 && memberNames.Count == 0) ||
            attribute.ApplicationSyntaxReference is not { } reference ||
            !compilation.ContainsSyntaxTree(reference.SyntaxTree))
        {
            return;
        }

        var imports = FileImports.Read(
            compilation
                .GetSemanticModel(reference.SyntaxTree)
                .GetImportScopes(reference.Span.Start));

        var declaringNamespaces = GetContainingNamespaces(compilation, declaringType);

        if (unseenNames.TrueForAll(imports.SeeThroughGlobalUsings) &&
            !imports.BringsExtensionMember(memberNames, declaringNamespaces, GetReachableNamespaceNames(compilation, classSymbol, requiredNamespaces, imports)))
        {
            return;
        }

        imports.AddTo(requiredNamespaces, usingDirectives, declaringNamespaces);
    }

    /// <summary>
    /// The names a lookup starts with, neither after a dot nor declared in the text, and the names after a dot,
    /// which an extension member can stand for.
    /// </summary>
    private static void CollectNames(
        string text,
        ISet<string> names,
        ISet<string> memberNames)
    {
        var block = SyntaxFactory.ParseStatement("{\n" + text + "\n}");

        var declaredNames = new HashSet<string>(StringComparer.Ordinal);

        foreach (var node in block.DescendantNodes())
        {
            var identifier = node switch
            {
                ParameterSyntax x => x.Identifier,
                VariableDeclaratorSyntax x => x.Identifier,
                SingleVariableDesignationSyntax x => x.Identifier,
                ForEachStatementSyntax x => x.Identifier,
                CatchDeclarationSyntax x => x.Identifier,
                _ => default,
            };

            if (identifier.IsKind(SyntaxKind.IdentifierToken))
            {
                declaredNames.Add(identifier.ValueText);
            }
        }

        foreach (var simpleName in block.DescendantNodes().OfType<SimpleNameSyntax>())
        {
            var name = simpleName.Identifier.ValueText;
            if (name.Length == 0)
            {
                continue;
            }

            if (IsMemberName(simpleName))
            {
                memberNames.Add(name);
            }
            else if (!IsQualified(simpleName) &&
                     !declaredNames.Contains(name) &&
                     !NamesThatNeedNoImport.Contains(name))
            {
                names.Add(name);
            }
        }
    }

    private static bool IsMemberName(SimpleNameSyntax name)
        => name.Parent switch
        {
            MemberAccessExpressionSyntax x => x.Name == name,
            MemberBindingExpressionSyntax => true,
            _ => false,
        };

    private static bool IsQualified(SimpleNameSyntax name)
        => name.Parent switch
        {
            QualifiedNameSyntax x => x.Right == name,
            AliasQualifiedNameSyntax => true,
            NameColonSyntax => true,
            NameEqualsSyntax => true,
            AssignmentExpressionSyntax { Parent: InitializerExpressionSyntax } x => x.Left == name,
            _ => false,
        };

    private static bool IsSeenWithoutGlobalUsings(
        string name,
        Compilation compilation,
        INamedTypeSymbol classSymbol,
        List<INamespaceSymbol> importedNamespaces)
    {
        for (var type = classSymbol; type is not null; type = type.ContainingType)
        {
            if (type.TypeParameters.Any(x => x.Name == name))
            {
                return true;
            }

            for (var baseType = type; baseType is not null; baseType = baseType.BaseType)
            {
                if (!baseType.GetMembers(name).IsEmpty ||
                    GeneratedMemberNames.NamesAGeneratedMember(baseType, name))
                {
                    return true;
                }
            }
        }

        // The namespaces that enclose the class, and the global namespace: their namespaces and types.
        return GetContainingNamespaces(compilation, classSymbol)
                   .Append(compilation.GlobalNamespace)
                   .Any(x => x.GetMembers(name).Any()) ||
               importedNamespaces.Exists(x => !x.GetTypeMembers(name).IsEmpty);
    }

    /// <summary>
    /// The namespaces that enclose the type, innermost first, without the global namespace. Each is the namespace of
    /// the compilation, which also holds what references declare in it; the namespace of a symbol holds only what its
    /// own assembly declares.
    /// </summary>
    private static List<INamespaceSymbol> GetContainingNamespaces(
        Compilation compilation,
        INamedTypeSymbol type)
    {
        var namespaces = new List<INamespaceSymbol>();

        for (var containingNamespace = type.ContainingNamespace;
             containingNamespace is { IsGlobalNamespace: false };
             containingNamespace = containingNamespace.ContainingNamespace)
        {
            if (FindNamespace(compilation, containingNamespace.ToDisplayString()) is { } compilationNamespace)
            {
                namespaces.Add(compilationNamespace);
            }
        }

        return namespaces;
    }

    /// <summary>
    /// The namespaces whose extension members the generated file sees without the imports of the attribute's file.
    /// </summary>
    private static HashSet<string> GetReachableNamespaceNames(
        Compilation compilation,
        INamedTypeSymbol classSymbol,
        IEnumerable<string> requiredNamespaces,
        FileImports imports)
    {
        var namespaceNames = new HashSet<string>(requiredNamespaces, StringComparer.Ordinal);
        namespaceNames.UnionWith(imports.GlobalNamespaceNames);
        namespaceNames.UnionWith(GetContainingNamespaces(compilation, classSymbol).Select(x => x.ToDisplayString()));
        return namespaceNames;
    }

    private static INamespaceSymbol? FindNamespace(
        Compilation compilation,
        string namespaceName)
    {
        var namespaceSymbol = compilation.GlobalNamespace;

        foreach (var part in namespaceName.Split('.'))
        {
            namespaceSymbol = namespaceSymbol
                .GetMembers(part)
                .OfType<INamespaceSymbol>()
                .FirstOrDefault();

            if (namespaceSymbol is null)
            {
                return null;
            }
        }

        return namespaceSymbol;
    }

    private sealed class FileImports
    {
        private readonly List<INamespaceSymbol> globalNamespaces = [];
        private readonly List<ITypeSymbol> globalStaticTypes = [];
        private readonly HashSet<string> globalAliasNames = new(StringComparer.Ordinal);
        private readonly List<INamespaceSymbol> namespaceSymbols = [];
        private readonly List<INamedTypeSymbol> staticTypes = [];

        public List<string> Namespaces { get; } = [];

        public List<string> Directives { get; } = [];

        public IEnumerable<string> GlobalNamespaceNames
            => globalNamespaces.Select(x => x.ToDisplayString());

        /// <summary>
        /// The scopes come innermost first, so an alias in a namespace comes before one of the same name outside it.
        /// </summary>
        public static FileImports Read(
            ImmutableArray<IImportScope> importScopes)
        {
            var imports = new FileImports();
            var aliases = new List<(string Name, string Target)>();

            foreach (var importScope in importScopes)
            {
                foreach (var import in importScope.Imports)
                {
                    imports.Add(import);
                }

                foreach (var alias in importScope.Aliases)
                {
                    var directive = alias.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() as UsingDirectiveSyntax;
                    if (IsGlobal(directive))
                    {
                        imports.globalAliasNames.Add(alias.Name);
                    }
                    else if (CanCopy(directive!) &&
                             alias.Target is not ITypeSymbol { TypeKind: TypeKind.Error })
                    {
                        aliases.Add((alias.Name, alias.Target.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)));
                    }
                }
            }

            imports.Namespaces.RemoveAll(imports.IsGlobalNamespace);

            var aliasNames = new HashSet<string>(StringComparer.Ordinal);

            foreach (var (name, target) in aliases)
            {
                if (!imports.globalAliasNames.Contains(name) &&
                    aliasNames.Add(name))
                {
                    imports.Directives.Add($"{name} = {target}");
                }
            }

            return imports;
        }

        /// <summary>
        /// The namespaces and directives of the file, and the namespaces that enclose the type that declares the
        /// attribute, as a property template elsewhere sees the names in them.
        /// </summary>
        public void AddTo(
            ISet<string> requiredNamespaces,
            ISet<string> usingDirectives,
            IEnumerable<INamespaceSymbol> declaringNamespaces)
        {
            foreach (var namespaceName in Namespaces)
            {
                requiredNamespaces.Add(namespaceName);
            }

            foreach (var declaringNamespace in declaringNamespaces)
            {
                var namespaceName = declaringNamespace.ToDisplayString();
                if (!IsGlobalNamespace(namespaceName))
                {
                    requiredNamespaces.Add(namespaceName);
                }
            }

            foreach (var directive in Directives)
            {
                usingDirectives.Add(directive);
            }
        }

        public bool IsGlobalNamespace(string namespaceName)
            => globalNamespaces.Exists(x => x.ToDisplayString() == namespaceName);

        public bool SeeThroughGlobalUsings(string name)
            => globalAliasNames.Contains(name) ||
               globalNamespaces.Exists(x => !x.GetTypeMembers(name).IsEmpty) ||
               globalStaticTypes.Exists(x => !x.GetMembers(name).IsEmpty);

        /// <summary>
        /// An extension member of one of the names, in a static class this file imports (or that encloses the type
        /// that declares the attribute) and the generated file does not reach otherwise.
        /// </summary>
        public bool BringsExtensionMember(
            ISet<string> memberNames,
            IEnumerable<INamespaceSymbol> declaringNamespaces,
            ISet<string> reachableNamespaceNames)
        {
            if (memberNames.Count == 0)
            {
                return false;
            }

            if (staticTypes.Exists(x => HasExtensionMember(x, memberNames)))
            {
                return true;
            }

            return namespaceSymbols
                .Concat(declaringNamespaces)
                .Where(x => !reachableNamespaceNames.Contains(x.ToDisplayString()))
                .Any(x => x.GetTypeMembers().Any(type => HasExtensionMember(type, memberNames)));
        }

        /// <summary>
        /// A classic extension method, or a member of an extension block, which is a type nested in the static class.
        /// </summary>
        private static bool HasExtensionMember(
            INamedTypeSymbol type,
            ISet<string> memberNames)
            => type.IsStatic &&
               memberNames.Any(name =>
                   type.GetMembers(name).OfType<IMethodSymbol>().Any(x => x.IsExtensionMethod) ||
                   type.GetTypeMembers().Any(x => !x.GetMembers(name).IsEmpty));

        /// <summary>
        /// A global using, or a using that is not written in a file, is in scope in the generated file already.
        /// </summary>
        private static bool IsGlobal(UsingDirectiveSyntax? directive)
            => directive is null ||
               directive.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword);

        /// <summary>
        /// A directive that names an extern alias, or needs unsafe, is not copied.
        /// </summary>
        private static bool CanCopy(UsingDirectiveSyntax directive)
            => !directive.UnsafeKeyword.IsKind(SyntaxKind.UnsafeKeyword) &&
               !directive.NamespaceOrType
                   .DescendantNodesAndSelf()
                   .OfType<AliasQualifiedNameSyntax>()
                   .Any(x => !x.Alias.Identifier.IsKind(SyntaxKind.GlobalKeyword));

        private void Add(ImportedNamespaceOrType import)
        {
            var directive = import.DeclaringSyntaxReference?.GetSyntax() as UsingDirectiveSyntax;
            var isGlobal = IsGlobal(directive);

            switch (import.NamespaceOrType)
            {
                case INamespaceSymbol namespaceSymbol when isGlobal:
                    globalNamespaces.Add(namespaceSymbol);
                    break;
                case INamespaceSymbol namespaceSymbol when CanCopy(directive!):
                    namespaceSymbols.Add(namespaceSymbol);
                    Namespaces.Add(namespaceSymbol.ToDisplayString());
                    break;
                case ITypeSymbol typeSymbol when isGlobal:
                    globalStaticTypes.Add(typeSymbol);
                    break;
                case INamedTypeSymbol { TypeKind: not TypeKind.Error } typeSymbol when CanCopy(directive!):
                    staticTypes.Add(typeSymbol);
                    Directives.Add("static " + typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
                    break;
            }
        }
    }
}