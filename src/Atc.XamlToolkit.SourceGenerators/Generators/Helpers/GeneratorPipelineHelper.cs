namespace Atc.XamlToolkit.SourceGenerators.Generators.Helpers;

/// <summary>
/// The parts of the generators' pipelines that are the same in each generator.
/// </summary>
internal static class GeneratorPipelineHelper
{
    /// <summary>
    /// Gets one model per class from the classes that carry one of the attributes, on the class or on a member
    /// declared in it, each model with a hint name that no other class of the generator has. A class is found by
    /// the metadata names alone, so a class without one of the attributes costs the generator nothing.
    /// </summary>
    /// <typeparam name="T">The type of the models.</typeparam>
    /// <param name="syntaxProvider">The syntax provider of the generator's context.</param>
    /// <param name="attributeMetadataNames">The fully qualified metadata names of the attributes.</param>
    /// <param name="transform">Gets the model of a class; <c>null</c> when there is nothing to generate.</param>
    /// <param name="targetTrackingName">The tracking name of the models, before they are made one per class.</param>
    /// <param name="deduplicatedTrackingName">The tracking name of the models per class.</param>
    /// <param name="getHintName">Gets the hint name of a model, without extension.</param>
    /// <param name="withHintName">Copies a model with another hint name.</param>
    /// <returns>One model per class.</returns>
    public static IncrementalValuesProvider<T> CreateOnePerClass<T>(
        this SyntaxValueProvider syntaxProvider,
        ImmutableArray<string> attributeMetadataNames,
        Func<INamedTypeSymbol, Compilation, CancellationToken, T?> transform,
        string targetTrackingName,
        string deduplicatedTrackingName,
        Func<T, string> getHintName,
        Func<T, string, T> withHintName)
        where T : class
    {
        IncrementalValueProvider<ImmutableArray<T?>>? targets = null;

        foreach (var attributeMetadataName in attributeMetadataNames)
        {
            var targetsOfAttribute = syntaxProvider
                .ForAttributeWithMetadataName(
                    attributeMetadataName,
                    static (_, _) => true,
                    (context, cancellationToken) => GetClassOfFirstApplication(context, attributeMetadataNames) is { } classSymbol
                        ? transform(classSymbol, context.SemanticModel.Compilation, cancellationToken)
                        : null)
                .Where(static target => target is not null)
                .Collect();

            targets = targets is { } earlierTargets
                ? earlierTargets
                    .Combine(targetsOfAttribute)
                    .Select(static (pair, _) => pair.Left.AddRange(pair.Right))
                : targetsOfAttribute;
        }

        return (targets ?? throw new ArgumentException("No attribute names given.", nameof(attributeMetadataNames)))
            .SelectMany(static (all, _) => all)
            .WithTrackingName(targetTrackingName)
            .Collect()
            .Select((all, _) => HintNameHelper.ToOnePerClassWithUniqueHintNames(all, getHintName, withHintName))
            .WithTrackingName(deduplicatedTrackingName)
            .SelectMany(static (all, _) => all);
    }

    /// <summary>
    /// Gets the class an attribute application is in, when it is the first application of one of the attributes in
    /// the class: in the class's first declaration that has one, the first one written, an attribute of the class
    /// before those of its members. A class with many attributed members is then looked at once, not once per member.
    /// </summary>
    /// <param name="context">The attribute application at hand.</param>
    /// <param name="attributeMetadataNames">The fully qualified metadata names of the attributes.</param>
    /// <returns>The class, or <c>null</c> when it is no partial class or an application of the attributes comes first.</returns>
    private static INamedTypeSymbol? GetClassOfFirstApplication(
        GeneratorAttributeSyntaxContext context,
        ImmutableArray<string> attributeMetadataNames)
    {
        var classSymbol = context.TargetSymbol as INamedTypeSymbol ?? context.TargetSymbol.ContainingType;

        // A file-local type cannot have a partial declaration in a generated file.
        if (classSymbol is not { TypeKind: TypeKind.Class, IsRecord: false, IsFileLocal: false } ||
            !classSymbol.DeclaringSyntaxReferences.Any(static reference =>
                reference.GetSyntax() is ClassDeclarationSyntax declaration &&
                declaration.Modifiers.Any(SyntaxKind.PartialKeyword)))
        {
            return null;
        }

        var declarations = classSymbol.DeclaringSyntaxReferences;
        var own = context.Attributes
            .Select(attribute => GetPosition(attribute, declarations))
            .Min();

        foreach (var symbol in GetClassAndMembers(classSymbol))
        {
            foreach (var attribute in symbol.GetAttributes())
            {
                if (attribute.AttributeClass is { } attributeClass &&
                    AttributeMetadataNames.IsOneOf(attributeClass, attributeMetadataNames) &&
                    GetPosition(attribute, declarations).CompareTo(own) < 0)
                {
                    return null;
                }
            }
        }

        return classSymbol;
    }

    /// <summary>
    /// The class and the members declared in it, not the classes nested in it: they are classes of their own.
    /// </summary>
    /// <param name="classSymbol">The class whose attributes and members' attributes are looked at.</param>
    /// <returns>The class, followed by its members other than nested types.</returns>
    internal static IEnumerable<ISymbol> GetClassAndMembers(
        INamedTypeSymbol classSymbol)
        => classSymbol
            .GetMembers()
            .Where(static member => member is not INamedTypeSymbol)
            .Prepend(classSymbol);

    /// <summary>
    /// Where an attribute is written: the index of the class's declaration it is in, then its place in the file.
    /// An attribute the compiler made, with no syntax, comes last.
    /// </summary>
    private static (int DeclarationIndex, int Position) GetPosition(
        AttributeData attribute,
        ImmutableArray<SyntaxReference> declarations)
    {
        if (attribute.ApplicationSyntaxReference is not { } application)
        {
            return (int.MaxValue, int.MaxValue);
        }

        for (var i = 0; i < declarations.Length; i++)
        {
            if (declarations[i].SyntaxTree == application.SyntaxTree &&
                declarations[i].Span.Contains(application.Span))
            {
                return (i, application.Span.Start);
            }
        }

        return (int.MaxValue, application.Span.Start);
    }

    /// <summary>
    /// Gets the values of a pipeline that only reports, one per declaration that carries one of the attributes, on
    /// itself or on a member. A declaration is found by the metadata names alone, and looked at once: for the first
    /// application of the attributes written in it, however many it carries.
    /// </summary>
    /// <typeparam name="T">The type of the values.</typeparam>
    /// <param name="context">The generator's context.</param>
    /// <param name="attributeMetadataNames">The fully qualified metadata names of the attributes.</param>
    /// <param name="getDeclaration">Gets the declaration to look at for the node an attribute is on; <c>null</c> for none.</param>
    /// <param name="transform">Gets the value of a declaration.</param>
    /// <returns>The values, one per declaration.</returns>
    /// <remarks>
    /// The value is made in the transform of <c>ForAttributeWithMetadataName</c>, with the semantic model it is given,
    /// as the models of the generated code are. It runs again on each change of the compilation; a value equal to the
    /// last one leaves the output alone. <paramref name="getDeclaration"/> only reads syntax, so it is also the
    /// predicate: a node without a declaration to look at is never bound, on any change.
    /// </remarks>
    public static IncrementalValuesProvider<T> ForDeclarationsWithAttributes<T>(
        this IncrementalGeneratorInitializationContext context,
        ImmutableArray<string> attributeMetadataNames,
        Func<SyntaxNode, SyntaxNode?> getDeclaration,
        Func<DeclarationContext, CancellationToken, T> transform)
        => context.ForEachApplication(
            attributeMetadataNames,
            (node, _) => IsFirstVariable(node) && getDeclaration(node) is not null,
            (attributeContext, cancellationToken) =>
                getDeclaration(attributeContext.TargetNode) is { } declaration &&
                IsFirstApplicationIn(declaration, attributeContext, attributeMetadataNames, cancellationToken)
                    ? new EquatableArray<T>([transform(new DeclarationContext(declaration, attributeContext.SemanticModel, attributeMetadataNames), cancellationToken)])
                    : EquatableArray<T>.Empty);

    /// <summary>
    /// Gets the values of a pipeline that only reports, one per application of one of the attributes, as written: the
    /// <see cref="DeclarationContext.Node"/> is its <see cref="AttributeSyntax"/>.
    /// </summary>
    /// <typeparam name="T">The type of the values.</typeparam>
    /// <param name="context">The generator's context.</param>
    /// <param name="attributeMetadataNames">The fully qualified metadata names of the attributes.</param>
    /// <param name="isWanted">Tells whether the pipeline looks at an application.</param>
    /// <param name="transform">Gets the value of an application.</param>
    /// <returns>The values, one per application the pipeline looks at.</returns>
    /// <remarks>An attribute on a field of several variables is on each of them, and looked at for the first.</remarks>
    public static IncrementalValuesProvider<T> ForApplicationsOfAttributes<T>(
        this IncrementalGeneratorInitializationContext context,
        ImmutableArray<string> attributeMetadataNames,
        Func<AttributeSyntax, bool> isWanted,
        Func<DeclarationContext, CancellationToken, T> transform)
        => context.ForEachApplication(
            attributeMetadataNames,
            static (node, _) => IsFirstVariable(node),
            (attributeContext, cancellationToken) =>
            {
                List<T>? values = null;

                foreach (var attribute in attributeContext.Attributes)
                {
                    if (attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken) is AttributeSyntax attributeSyntax &&
                        isWanted(attributeSyntax))
                    {
                        values ??= [];
                        values.Add(transform(new DeclarationContext(attributeSyntax, attributeContext.SemanticModel, attributeMetadataNames), cancellationToken));
                    }
                }

                return values is null
                    ? EquatableArray<T>.Empty
                    : new EquatableArray<T>(values.ToArray());
            });

    /// <summary>
    /// The values of each application of the attributes, of one registration per attribute name. The predicate only
    /// reads syntax, and a node it turns down is not bound.
    /// </summary>
    private static IncrementalValuesProvider<T> ForEachApplication<T>(
        this IncrementalGeneratorInitializationContext context,
        ImmutableArray<string> attributeMetadataNames,
        Func<SyntaxNode, CancellationToken, bool> predicate,
        Func<GeneratorAttributeSyntaxContext, CancellationToken, EquatableArray<T>> transform)
    {
        IncrementalValuesProvider<T>? single = null;
        IncrementalValueProvider<ImmutableArray<T>>? all = null;

        foreach (var attributeMetadataName in attributeMetadataNames)
        {
            var values = context.SyntaxProvider
                .ForAttributeWithMetadataName(attributeMetadataName, predicate, transform)
                .SelectMany(static (values, _) => values);

            if (attributeMetadataNames.Length == 1)
            {
                single = values;
                break;
            }

            var collected = values.Collect();
            all = all is { } earlier
                ? earlier
                    .Combine(collected)
                    .Select(static (pair, _) => pair.Left.AddRange(pair.Right))
                : collected;
        }

        return single
            ?? all?.SelectMany(static (values, _) => values)
            ?? throw new ArgumentException("No attribute names given.", nameof(attributeMetadataNames));
    }

    /// <summary>
    /// A field of several variables is one declaration, with its attributes on each variable.
    /// </summary>
    private static bool IsFirstVariable(SyntaxNode targetNode)
        => targetNode is not VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax variableDeclaration } ||
           variableDeclaration.Variables[0] == targetNode;

    /// <summary>
    /// Whether the application at hand is the first, in the declaration, of the attributes of the names, so that a
    /// declaration that carries several is looked at once.
    /// </summary>
    private static bool IsFirstApplicationIn(
        SyntaxNode declaration,
        GeneratorAttributeSyntaxContext context,
        ImmutableArray<string> attributeMetadataNames,
        CancellationToken cancellationToken)
    {
        // Every application of one name on the node at hand is in the context.
        if (attributeMetadataNames.Length == 1 &&
            (declaration == context.TargetNode || declaration == context.TargetNode.Parent?.Parent))
        {
            return true;
        }

        var own = context.Attributes.Min(static x => x.ApplicationSyntaxReference?.Span.Start ?? int.MaxValue);

        foreach (var symbol in GetSymbolsDeclaredIn(declaration, context.SemanticModel, cancellationToken))
        {
            foreach (var attribute in symbol.GetAttributes())
            {
                if (attribute.ApplicationSyntaxReference is { } application &&
                    application.Span.Start < own &&
                    application.SyntaxTree == declaration.SyntaxTree &&
                    declaration.Span.Contains(application.Span) &&
                    IsOneOf(attribute, attributeMetadataNames))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static IEnumerable<ISymbol> GetSymbolsDeclaredIn(
        SyntaxNode declaration,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
        => declaration switch
        {
            TypeDeclarationSyntax typeDeclaration when semanticModel.GetDeclaredSymbol(typeDeclaration, cancellationToken) is { } typeSymbol =>
                GetClassAndMembers(typeSymbol),
            FieldDeclarationSyntax fieldDeclaration when semanticModel.GetDeclaredSymbol(fieldDeclaration.Declaration.Variables[0], cancellationToken) is { } fieldSymbol =>
                [fieldSymbol],
            _ when semanticModel.GetDeclaredSymbol(declaration, cancellationToken) is { } symbol =>
                [symbol],
            _ => [],
        };

    /// <summary>
    /// Determines whether the attribute is one of the attributes of the names. An attribute that does not resolve is none.
    /// </summary>
    /// <param name="attribute">The attribute.</param>
    /// <param name="attributeMetadataNames">The fully qualified metadata names of the attributes.</param>
    /// <returns><c>true</c> when it is one of them.</returns>
    internal static bool IsOneOf(
        AttributeData attribute,
        ImmutableArray<string> attributeMetadataNames)
        => attribute.AttributeClass is { TypeKind: not TypeKind.Error } attributeClass &&
           AttributeMetadataNames.IsOneOf(attributeClass, attributeMetadataNames);

    /// <summary>
    /// Reports the problems of the models that have something to report. The diagnostics point into the syntax
    /// trees of the compilation, so that <c>#pragma</c> applies to them. Only those models are combined with
    /// the compilation, so an edit does not regenerate the files of the others.
    /// </summary>
    /// <typeparam name="T">The type of the models.</typeparam>
    /// <param name="context">The generator's context.</param>
    /// <param name="models">The models.</param>
    /// <param name="hasAnythingToReport">Whether a model has something to report.</param>
    /// <param name="report">Reports the problems of a model.</param>
    public static void RegisterProblemsOutput<T>(
        this IncrementalGeneratorInitializationContext context,
        IncrementalValuesProvider<T> models,
        Func<T, bool> hasAnythingToReport,
        Action<SourceProductionContext, T, Compilation> report)
        => context.RegisterSourceOutput(
            models
                .Where(hasAnythingToReport)
                .Combine(context.CompilationProvider),
            (spc, pair) => report(spc, pair.Left, pair.Right));
}