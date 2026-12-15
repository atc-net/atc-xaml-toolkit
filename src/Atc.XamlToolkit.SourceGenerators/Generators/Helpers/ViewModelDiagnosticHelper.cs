// ReSharper disable InvertIf
namespace Atc.XamlToolkit.SourceGenerators.Generators.Helpers;

/// <summary>
/// Wires up the diagnostic-only pipelines for <see cref="ViewModelGenerator"/>: missing-partial,
/// invalid <c>[ObservableProperty]</c> field shapes, dangling <c>[NotifyPropertyChangedFor]</c> /
/// <c>[NotifyCanExecuteChangedFor]</c> references, <c>[ComputedProperty]</c> dependency analysis
/// (no-deps + cycles), and <c>[NotifyDataErrorInfo]</c> base-class requirement. Each pipeline
/// translates a footgun the generator otherwise silently skips into a build-time warning.
/// </summary>
internal static class ViewModelDiagnosticHelper
{
    /// <summary>
    /// Registers all eight diagnostic pipelines on the given initialization context. Call once
    /// from <c>ViewModelGenerator.Initialize</c>.
    /// </summary>
    /// <param name="context">The incremental generator initialization context.</param>
    public static void RegisterAll(
        IncrementalGeneratorInitializationContext context)
    {
        RegisterMissingPartialDiagnostic(context);
        RegisterObservablePropertyFieldDiagnostics(context);
        RegisterNotifyPropertyChangedForDiagnostics(context);
        RegisterNotifyCanExecuteChangedForDiagnostics(context);
        RegisterComputedPropertyDiagnostics(context);
        RegisterNotifyDataErrorInfoDiagnostics(context);
        RegisterRelayCommandDiagnostics(context);
        RegisterObservableDtoViewModelDiagnostics(context);
        RegisterINotifyPropertyChangedDiagnostics(context);
        RegisterNotifyOnCultureChangeDiagnostics(context);
        RegisterMetadataAttributeOnFieldDiagnostics(context);
    }

    // The Metadata attributes, without the Attribute suffix as written in [PropertyDisplay].
    private static readonly string[] MetadataAttributeNames =
    [
        "PropertyBrowsable",
        "PropertyDisplay",
        "PropertyEditorHint",
        "PropertyRange",
    ];

    private static void RegisterMetadataAttributeOnFieldDiagnostics(
        IncrementalGeneratorInitializationContext context)
    {
        // A Metadata attribute on a field without [ObservableProperty] (AtcXamlToolkit0029):
        // only that field's attributes are copied to a property, where they are read.
        var metadataAttributesOnFields = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (syntaxNode, _) => IsMetadataAttributeOnFieldTarget(syntaxNode),
                transform: static (ctx, cancellationToken) => GetMetadataAttributesOnField(ctx, cancellationToken))
            .Where(static problems => problems.Count > 0)
            .WithTrackingName("ViewModelGenerator.MetadataAttributeOnFieldDiagnostics")
            .Combine(context.CompilationProvider);

        context.RegisterSourceOutput(
            metadataAttributesOnFields,
            static (spc, pair) =>
            {
                var (problems, compilation) = pair;

                foreach (var problem in problems)
                {
                    spc.ReportDiagnostic(
                        DiagnosticFactory.CreateMetadataAttributeOnField(
                            problem.AttributeName,
                            problem.FieldName,
                            problem.Location?.ToLocation(compilation)));
                }
            });
    }

    private static bool IsMetadataAttributeOnFieldTarget(SyntaxNode syntaxNode)
    {
        if (syntaxNode is not FieldDeclarationSyntax { AttributeLists.Count: > 0 } fieldDeclaration)
        {
            return false;
        }

        foreach (var attributeList in fieldDeclaration.AttributeLists)
        {
            foreach (var attribute in attributeList.Attributes)
            {
                if (GetMetadataAttributeName(attribute.GetSimpleAttributeName()) is not null)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static EquatableArray<MetadataAttributeOnFieldToReport> GetMetadataAttributesOnField(
        GeneratorSyntaxContext context,
        CancellationToken cancellationToken)
    {
        var fieldDeclaration = (FieldDeclarationSyntax)context.Node;
        var problems = new List<MetadataAttributeOnFieldToReport>();

        foreach (var variable in fieldDeclaration.Declaration.Variables)
        {
            if (context.SemanticModel.GetDeclaredSymbol(variable, cancellationToken) is not IFieldSymbol fieldSymbol ||
                ViewModelGeneratorHelper.FieldHasObservablePropertyAttribute(fieldSymbol))
            {
                continue;
            }

            foreach (var attribute in fieldSymbol.GetAttributes())
            {
                if (attribute.AttributeClass is not { TypeKind: not TypeKind.Error } attributeClass ||
                    attributeClass.ContainingNamespace?.ToDisplayString() != "Atc.XamlToolkit.Metadata" ||
                    GetMetadataAttributeName(attributeClass.Name) is not { } attributeName)
                {
                    continue;
                }

                problems.Add(new MetadataAttributeOnFieldToReport(attributeName, fieldSymbol.Name, DiagnosticLocation.From(attribute)));
            }
        }

        return new EquatableArray<MetadataAttributeOnFieldToReport>(problems.ToArray());
    }

    // The Metadata attribute name without the Attribute suffix; null for any other name.
    private static string? GetMetadataAttributeName(string name)
    {
        var withoutSuffix = name.EndsWith(NameConstants.Attribute, StringComparison.Ordinal)
            ? name.Substring(0, name.Length - NameConstants.Attribute.Length)
            : name;

        return Array.IndexOf(MetadataAttributeNames, withoutSuffix) >= 0
            ? withoutSuffix
            : null;
    }

    private static void RegisterNotifyOnCultureChangeDiagnostics(
        IncrementalGeneratorInitializationContext context)
    {
        // [NotifyOnCultureChange] on a member that has no property to raise (AtcXamlToolkit0022),
        // or in a class that cannot follow the culture (AtcXamlToolkit0023).
        var notifyOnCultureChangeDiagnostics = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (syntaxNode, _) => IsNotifyOnCultureChangeDiagnosticTarget(syntaxNode),
                transform: static (ctx, _) => ToEquatableArray(GetNotifyOnCultureChangeDiagnostics(ctx)))
            .Where(static diagnostics => !diagnostics.IsEmpty)
            .WithTrackingName("ViewModelGenerator.NotifyOnCultureChangeDiagnostics");

        context.RegisterSourceOutput(
            notifyOnCultureChangeDiagnostics,
            static (spc, diagnostics) => ReportAll(spc, diagnostics));
    }

    private static bool IsNotifyOnCultureChangeDiagnosticTarget(
        SyntaxNode syntaxNode)
        => syntaxNode is ClassDeclarationSyntax classDeclaration &&
           (ViewModelGeneratorHelper.HasNotifyOnCultureChangeAttribute(classDeclaration.AttributeLists) ||
            classDeclaration.Members.Any(member => member is BasePropertyDeclarationSyntax or FieldDeclarationSyntax &&
                                                   ViewModelGeneratorHelper.HasNotifyOnCultureChangeAttribute(member.AttributeLists)));

    private static List<Diagnostic>? GetNotifyOnCultureChangeDiagnostics(
        GeneratorSyntaxContext context)
    {
        var classDeclaration = (ClassDeclarationSyntax)context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(classDeclaration) is not { } classSymbol)
        {
            return null;
        }

        List<Diagnostic>? diagnostics = null;

        foreach (var member in classDeclaration.Members)
        {
            foreach (var (symbol, location) in GetDeclaredMembers(context.SemanticModel, member))
            {
                if (GetNotRaisedReason(symbol) is { } reason)
                {
                    diagnostics ??= [];
                    diagnostics.Add(DiagnosticFactory.CreateNotifyOnCultureChangeMemberNotRaised(symbol.Name, reason, location));
                }
            }
        }

        if (IsFirstNotifyOnCultureChangeDeclaration(classSymbol, classDeclaration) &&
            CultureChangeInspector.FollowsCulture(classSymbol) &&
            GetNotFollowingReason(context.SemanticModel.Compilation, classSymbol) is { } classReason)
        {
            diagnostics ??= [];
            diagnostics.Add(DiagnosticFactory.CreateNotifyOnCultureChangeClassNotFollowing(
                classSymbol.Name,
                classReason,
                classDeclaration.Identifier.GetLocation()));
        }

        return diagnostics;
    }

    // The fields and properties a member declaration declares, with the location of their name.
    private static IEnumerable<(ISymbol Symbol, Location Location)> GetDeclaredMembers(
        SemanticModel semanticModel,
        MemberDeclarationSyntax member)
    {
        switch (member)
        {
            case FieldDeclarationSyntax field:
                foreach (var variable in field.Declaration.Variables)
                {
                    if (semanticModel.GetDeclaredSymbol(variable) is { } fieldSymbol)
                    {
                        yield return (fieldSymbol, variable.Identifier.GetLocation());
                    }
                }

                break;
            case PropertyDeclarationSyntax property when semanticModel.GetDeclaredSymbol(property) is { } propertySymbol:
                yield return (propertySymbol, property.Identifier.GetLocation());
                break;
            case IndexerDeclarationSyntax indexer when semanticModel.GetDeclaredSymbol(indexer) is { } indexerSymbol:
                yield return (indexerSymbol, indexer.ThisKeyword.GetLocation());
                break;
        }
    }

    private static string? GetNotRaisedReason(ISymbol symbol)
    {
        if (!symbol.GetAttributes().Any(x => x.GetToolkitAttributeName()
                is NameConstants.NotifyOnCultureChange
                or NameConstants.NotifyOnCultureChangeAttribute))
        {
            return null;
        }

        if (symbol.IsStatic)
        {
            return "it is static";
        }

        return symbol switch
        {
            IFieldSymbol field when !ViewModelGeneratorHelper.FieldHasObservablePropertyAttribute(field)
                => "it is a field without [ObservableProperty]",
            IPropertySymbol { IsIndexer: true }
                => "it is an indexer",
            IPropertySymbol { GetMethod: null }
                => "the property has no getter",
            _ => null,
        };
    }

    private static string? GetNotFollowingReason(
        Compilation compilation,
        INamedTypeSymbol classSymbol)
    {
        if (ObservableDtoViewModelGeneratorHelper.EmitsClass(compilation, classSymbol))
        {
            return "it is generated by [ObservableDtoViewModel], which does not support it";
        }

        if (!ViewModelGeneratorHelper.CanRaisePropertyChanged(classSymbol))
        {
            return "it neither derives from ObservableObject nor has [INotifyPropertyChanged]";
        }

        return CultureChangeInspector.GetChainProblem(compilation, classSymbol);
    }

    // The class is reported once, at the first of its declarations that uses the attribute.
    private static bool IsFirstNotifyOnCultureChangeDeclaration(
        INamedTypeSymbol classSymbol,
        ClassDeclarationSyntax classDeclaration)
        => !classSymbol.HasEarlierQualifyingDeclaration(classDeclaration, IsNotifyOnCultureChangeDiagnosticTarget);

    private static void RegisterINotifyPropertyChangedDiagnostics(
        IncrementalGeneratorInitializationContext context)
    {
        // [INotifyPropertyChanged] on a class it does not apply to as written: a static class,
        // a record, or a class whose base class already implements INotifyPropertyChanged.
        var notAppliedClasses = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (syntaxNode, _) => IsINotifyPropertyChangedDiagnosticTarget(syntaxNode),
                transform: static (ctx, _) => GetINotifyPropertyChangedNotAppliedDiagnostic(ctx))
            .Where(static d => d is not null)
            .WithTrackingName("ViewModelGenerator.INotifyPropertyChangedDiagnostics");

        context.RegisterSourceOutput(
            notAppliedClasses,
            static (spc, diagnostic) =>
            {
                if (diagnostic is not null)
                {
                    spc.ReportDiagnostic(diagnostic);
                }
            });
    }

    private static void RegisterMissingPartialDiagnostic(
        IncrementalGeneratorInitializationContext context)
    {
        // Surface a diagnostic on classes that contain [ObservableProperty] /
        // [RelayCommand] / [ComputedProperty] but are NOT declared partial — the
        // generator silently skips them, which is hard to diagnose for first-time users.
        var missingPartialClasses = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (syntaxNode, _) => IsMissingPartialTarget(syntaxNode),
                transform: static (ctx, _) => UsesGeneratorAttributesOfAnotherLibrary(ctx) ? null : GetMissingPartialDiagnostic(ctx))
            .Where(static d => d is not null)
            .WithTrackingName("ViewModelGenerator.MissingPartialDiagnostic");

        context.RegisterSourceOutput(
            missingPartialClasses,
            static (spc, diagnostic) =>
            {
                if (diagnostic is not null)
                {
                    spc.ReportDiagnostic(diagnostic);
                }
            });
    }

    private static void RegisterObservablePropertyFieldDiagnostics(
        IncrementalGeneratorInitializationContext context)
    {
        // [ObservableProperty] field-level validation — surface diagnostics for fields the
        // generator currently skips silently (non-private, PascalCase). Catches a class of
        // footguns where the user expects a property but the generator emits nothing.
        var invalidObservablePropertyFields = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (syntaxNode, _) => IsObservablePropertyFieldTarget(syntaxNode),
                transform: static (ctx, _) => ToEquatableArray(UsesGeneratorAttributesOfAnotherLibrary(ctx) ? null : GetObservablePropertyFieldDiagnostics(ctx)))
            .Where(static diagnostics => !diagnostics.IsEmpty)
            .WithTrackingName("ViewModelGenerator.ObservablePropertyFieldDiagnostics");

        context.RegisterSourceOutput(
            invalidObservablePropertyFields,
            static (spc, diagnostics) => ReportAll(spc, diagnostics));
    }

    private static void RegisterNotifyPropertyChangedForDiagnostics(
        IncrementalGeneratorInitializationContext context)
    {
        // Validate [NotifyPropertyChangedFor("X")] references.
        // Catches typos and renames that today produce a confusing
        // 'CS0103: name X does not exist' inside the generated file.
        var notifyForRefDiagnostics = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (syntaxNode, _) => IsClassWithNotifyPropertyChangedForUsage(syntaxNode),
                transform: static (ctx, _) => ToEquatableArray(UsesGeneratorAttributesOfAnotherLibrary(ctx) ? null : GetNotifyPropertyChangedForDiagnostics(ctx)))
            .Where(static diagnostics => !diagnostics.IsEmpty)
            .WithTrackingName("ViewModelGenerator.NotifyPropertyChangedForDiagnostics");

        context.RegisterSourceOutput(
            notifyForRefDiagnostics,
            static (spc, diagnostics) => ReportAll(spc, diagnostics));
    }

    private static void RegisterNotifyCanExecuteChangedForDiagnostics(
        IncrementalGeneratorInitializationContext context)
    {
        // Same shape as NotifyPropertyChangedFor but for command references.
        var notifyCanExecForRefDiagnostics = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (syntaxNode, _) => IsClassWithNotifyCanExecuteChangedForUsage(syntaxNode),
                transform: static (ctx, _) => ToEquatableArray(UsesGeneratorAttributesOfAnotherLibrary(ctx) ? null : GetNotifyCanExecuteChangedForDiagnostics(ctx)))
            .Where(static diagnostics => !diagnostics.IsEmpty)
            .WithTrackingName("ViewModelGenerator.NotifyCanExecuteChangedForDiagnostics");

        context.RegisterSourceOutput(
            notifyCanExecForRefDiagnostics,
            static (spc, diagnostics) => ReportAll(spc, diagnostics));
    }

    private static void RegisterComputedPropertyDiagnostics(
        IncrementalGeneratorInitializationContext context)
    {
        // Validate [ComputedProperty] dependency detection.
        // Surfaces diagnostics for properties whose getter doesn't reference any other property
        // (the inspector silently filters them out so the user gets nothing) and for circular
        // [ComputedProperty]→[ComputedProperty] graphs that would infinite-recurse at runtime.
        var computedPropertyDiagnostics = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (syntaxNode, _) => IsClassWithComputedPropertyUsage(syntaxNode),
                transform: static (ctx, _) => ToEquatableArray(UsesGeneratorAttributesOfAnotherLibrary(ctx) ? null : GetComputedPropertyDiagnostics(ctx)))
            .Where(static diagnostics => !diagnostics.IsEmpty)
            .WithTrackingName("ViewModelGenerator.ComputedPropertyDiagnostics");

        context.RegisterSourceOutput(
            computedPropertyDiagnostics,
            static (spc, diagnostics) => ReportAll(spc, diagnostics));
    }

    private static void RegisterNotifyDataErrorInfoDiagnostics(
        IncrementalGeneratorInitializationContext context)
    {
        // Validate [NotifyDataErrorInfo] inheritance requirement. The generator emits
        // ValidateProperty(...) in the setter, which only exists on ObservableValidator
        // (and ViewModelBase via inheritance). Surface a diagnostic up-front so the user
        // gets a friendly message instead of CS0103 inside the generated file.
        var notifyDataErrorInfoDiagnostics = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (syntaxNode, _) => IsClassWithNotifyDataErrorInfoUsage(syntaxNode),
                transform: static (ctx, _) => ToEquatableArray(UsesGeneratorAttributesOfAnotherLibrary(ctx) ? null : GetNotifyDataErrorInfoDiagnostics(ctx)))
            .Where(static diagnostics => !diagnostics.IsEmpty)
            .WithTrackingName("ViewModelGenerator.NotifyDataErrorInfoDiagnostics");

        context.RegisterSourceOutput(
            notifyDataErrorInfoDiagnostics,
            static (spc, diagnostics) => ReportAll(spc, diagnostics));
    }

    private static void RegisterRelayCommandDiagnostics(
        IncrementalGeneratorInitializationContext context)
    {
        // [RelayCommand] methods no command can be generated for (AtcXamlToolkit0016), and
        // SupportsCancellation on a method that returns no Task, where it has no effect
        // (AtcXamlToolkit0013). Commands in view models and in controls both get them from here.
        var relayCommandDiagnostics = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (syntaxNode, _) => IsRelayCommandMethodTarget(syntaxNode),
                transform: static (ctx, _) => ToEquatableArray(UsesGeneratorAttributesOfAnotherLibrary(ctx) ? null : GetRelayCommandDiagnostics(ctx)))
            .Where(static diagnostics => !diagnostics.IsEmpty)
            .WithTrackingName("ViewModelGenerator.RelayCommandDiagnostics");

        context.RegisterSourceOutput(
            relayCommandDiagnostics,
            static (spc, diagnostics) => ReportAll(spc, diagnostics));
    }

    // Other MVVM libraries use the same attribute names (ObservableProperty, RelayCommand, ...).
    // The candidate nodes are found by name only, so this resolves the attributes on the class
    // and tells whether every one of them belongs to another library. An attribute that cannot
    // be resolved counts as the toolkit's own, because only its name is known.
    private static bool UsesGeneratorAttributesOfAnotherLibrary(
        GeneratorSyntaxContext context)
    {
        var typeDeclaration = context.Node.FirstAncestorOrSelf<TypeDeclarationSyntax>();
        if (typeDeclaration is null)
        {
            return false;
        }

        var foundAttributeOfAnotherLibrary = false;

        foreach (var attribute in typeDeclaration.DescendantNodes().OfType<AttributeSyntax>())
        {
            if (attribute.FirstAncestorOrSelf<TypeDeclarationSyntax>() != typeDeclaration ||
                !IsGeneratorAttributeName(attribute))
            {
                continue;
            }

            var attributeType = context.SemanticModel.GetTypeInfo(attribute).Type;
            if (attributeType is null || attributeType.IsToolkitTypeOrUnresolved())
            {
                return false;
            }

            foundAttributeOfAnotherLibrary = true;
        }

        return foundAttributeOfAnotherLibrary;
    }

    // The name as the syntax predicates read it, so a using alias of the same file counts too.
    private static bool IsGeneratorAttributeName(AttributeSyntax attribute)
    {
        var name = attribute.GetSimpleAttributeName();

        const string attributeSuffix = "Attribute";
        if (name.EndsWith(attributeSuffix, StringComparison.Ordinal))
        {
            name = name.Substring(0, name.Length - attributeSuffix.Length);
        }

        return name
            is "ObservableProperty"
            or "RelayCommand"
            or "ComputedProperty"
            or "NotifyPropertyChangedFor"
            or "NotifyCanExecuteChangedFor"
            or "NotifyDataErrorInfo"
            or "INotifyPropertyChanged";
    }

    // A list has reference equality, which would make the pipeline re-run its output on every
    // compilation change. Diagnostic itself compares by descriptor, message and location, and the
    // location of a file that was not edited stays equal. These pipelines only report, so they keep
    // Diagnostic: a record without a location would need the compilation to make one in the output,
    // and combining with it runs the output on every edit.
    private static EquatableArray<Diagnostic> ToEquatableArray(
        List<Diagnostic>? diagnostics)
        => diagnostics is null
            ? EquatableArray<Diagnostic>.Empty
            : new EquatableArray<Diagnostic>(diagnostics.ToArray());

    private static void ReportAll(
        SourceProductionContext spc,
        EquatableArray<Diagnostic> diagnostics)
    {
        foreach (var diagnostic in diagnostics)
        {
            spc.ReportDiagnostic(diagnostic);
        }
    }

    // No command is generated for the method: the project has no command types, neither a platform package's
    // nor the portable ones of the core package (AtcXamlToolkit0026), or no generator makes commands for its
    // class (AtcXamlToolkit0024).
    private static Diagnostic? GetNoCommandGeneratedDiagnostic(
        Compilation compilation,
        IMethodSymbol methodSymbol,
        MethodDeclarationSyntax methodDeclaration)
    {
        if (compilation.LacksRelayCommandTypes())
        {
            return DiagnosticFactory.CreateRelayCommandWithoutPlatformPackage(
                methodSymbol.Name,
                methodDeclaration.Identifier.GetLocation());
        }

        return GetClassWithoutCommands(compilation, methodSymbol) is { } className
            ? DiagnosticFactory.CreateRelayCommandInClassWithoutCommands(
                methodSymbol.Name,
                className,
                methodDeclaration.Identifier.GetLocation())
            : null;
    }

    // The name of the method's class when no generator makes its commands (AtcXamlToolkit0024).
    // A class that is not partial is reported as AtcXamlToolkit0002, and an [ObservableDtoViewModel]
    // class without a toolkit base class as AtcXamlToolkit0025.
    private static string? GetClassWithoutCommands(
        Compilation compilation,
        IMethodSymbol methodSymbol)
    {
        if (methodSymbol.ContainingType is not { TypeKind: TypeKind.Class } classSymbol ||
            !classSymbol.DeclaringSyntaxReferences.Any(x => x.GetSyntax().HasPartialClassDeclaration()) ||
            classSymbol.HasObservableDtoViewModelAttribute() ||
            ViewModelGeneratorHelper.GeneratesCommandsFor(compilation, classSymbol))
        {
            return null;
        }

        return classSymbol.Name;
    }

    private static void RegisterObservableDtoViewModelDiagnostics(
        IncrementalGeneratorInitializationContext context)
    {
        // [ObservableDtoViewModel] on a partial class without a toolkit base class, for which
        // nothing is generated (AtcXamlToolkit0025). A class that is not partial is AtcXamlToolkit0002.
        var observableDtoViewModelDiagnostics = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (syntaxNode, _) => syntaxNode is ClassDeclarationSyntax classDeclaration &&
                                                     classDeclaration.Modifiers.Any(m => m.IsKind(SyntaxKind.PartialKeyword)) &&
                                                     ObservableDtoViewModelGeneratorHelper.HasObservableDtoViewModelAttribute(classDeclaration.AttributeLists),
                transform: static (ctx, _) => ToEquatableArray(GetObservableDtoViewModelDiagnostics(ctx)))
            .Where(static diagnostics => !diagnostics.IsEmpty)
            .WithTrackingName("ViewModelGenerator.ObservableDtoViewModelDiagnostics");

        context.RegisterSourceOutput(
            observableDtoViewModelDiagnostics,
            static (spc, diagnostics) => ReportAll(spc, diagnostics));
    }

    private static List<Diagnostic>? GetObservableDtoViewModelDiagnostics(
        GeneratorSyntaxContext context)
    {
        var classDeclaration = (ClassDeclarationSyntax)context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(classDeclaration) is not { } classSymbol ||
            !classSymbol.HasObservableDtoViewModelAttribute() ||
            classSymbol.CheckBaseClasses().HasAnyBase)
        {
            return null;
        }

        return
        [
            DiagnosticFactory.CreateObservableDtoViewModelWithoutBase(
                classSymbol.Name,
                classDeclaration.Identifier.GetLocation()),
        ];
    }

    private static bool IsRelayCommandMethodTarget(SyntaxNode syntaxNode)
        => syntaxNode is MethodDeclarationSyntax { AttributeLists.Count: > 0 } methodDeclaration &&
           methodDeclaration.AttributeLists
               .SelectMany(x => x.Attributes)
               .Any(x => x.GetSimpleAttributeName()
                   is NameConstants.RelayCommand
                   or NameConstants.RelayCommandAttribute);

    private static List<Diagnostic>? GetRelayCommandDiagnostics(
        GeneratorSyntaxContext context)
    {
        var methodDeclaration = (MethodDeclarationSyntax)context.Node;

        if (context.SemanticModel.GetDeclaredSymbol(methodDeclaration) is not IMethodSymbol methodSymbol)
        {
            return null;
        }

        var relayCommandAttributes = methodSymbol
            .GetAttributes()
            .Where(x => x.GetToolkitAttributeName()
                is NameConstants.RelayCommand
                or NameConstants.RelayCommandAttribute)
            .ToList();

        if (relayCommandAttributes.Count == 0)
        {
            return null;
        }

        if (GetNoCommandGeneratedDiagnostic(context.SemanticModel.Compilation, methodSymbol, methodDeclaration) is { } noCommandDiagnostic)
        {
            return [noCommandDiagnostic];
        }

        // The same check makes RelayCommandInspector skip the method.
        if (RelayCommandInspector.GetUnsupportedSignatureReason(methodSymbol) is { } reason)
        {
            return
            [
                DiagnosticFactory.CreateUnsupportedRelayCommandSignature(
                    methodSymbol.Name,
                    reason,
                    methodDeclaration.Identifier.GetLocation()),
            ];
        }

        var supportsCancellationDiagnostics = RelayCommandInspector.ReturnsTask(methodSymbol)
            ? GetTokenNeverCancelledDiagnostics(methodSymbol, relayCommandAttributes)
            : GetIgnoredSupportsCancellationDiagnostics(context, methodSymbol, relayCommandAttributes);

        var diagnostics = (supportsCancellationDiagnostics ?? [])
            .Concat(GetIgnoredCanExecuteDiagnostics(context, methodSymbol, relayCommandAttributes) ?? [])
            .Concat(GetIgnoredAutoSetIsBusyDiagnostics(context, methodSymbol, relayCommandAttributes) ?? [])
            .ToList();

        return diagnostics.Count > 0
            ? diagnostics
            : null;
    }

    // A Task method with a CancellationToken parameter, under a [RelayCommand] without
    // SupportsCancellation = true: the command passes CancellationToken.None (AtcXamlToolkit0027,
    // at the attribute).
    private static List<Diagnostic>? GetTokenNeverCancelledDiagnostics(
        IMethodSymbol methodSymbol,
        List<AttributeData> relayCommandAttributes)
    {
        if (!methodSymbol.Parameters.Any(x => RelayCommandToGenerateExtensions.IsCancellationTokenTypeName(x.Type.ToFullyQualifiedTypeName())))
        {
            return null;
        }

        List<Diagnostic>? diagnostics = null;

        foreach (var attribute in relayCommandAttributes)
        {
            if (RelayCommandOptions.Read(attribute).SupportsCancellation ||
                attribute.ApplicationSyntaxReference?.GetSyntax() is not AttributeSyntax attributeSyntax)
            {
                continue;
            }

            diagnostics ??= [];
            diagnostics.Add(DiagnosticFactory.CreateCancellationTokenNeverCancelled(
                methodSymbol.Name,
                attributeSyntax.GetLocation()));
        }

        return diagnostics;
    }

    // CanExecute that names only members of base classes the class cannot use: the location is
    // the argument. The same check makes RelayCommandInspector leave it out.
    private static List<Diagnostic>? GetIgnoredCanExecuteDiagnostics(
        GeneratorSyntaxContext context,
        IMethodSymbol methodSymbol,
        List<AttributeData> relayCommandAttributes)
    {
        List<Diagnostic>? diagnostics = null;
        var classSymbol = methodSymbol.ContainingType;

        foreach (var attribute in relayCommandAttributes)
        {
            if (attribute.ApplicationSyntaxReference?.GetSyntax() is not AttributeSyntax { ArgumentList: { } argumentList })
            {
                continue;
            }

            foreach (var argument in argumentList.Arguments)
            {
                if (argument.NameEquals?.Name.Identifier.Text != NameConstants.CanExecute ||
                    context.SemanticModel.GetConstantValue(argument.Expression) is not { HasValue: true, Value: string name } ||
                    string.IsNullOrWhiteSpace(name) ||
                    !RelayCommandInspector.NamesOnlyMembersTheClassCannotUse(classSymbol, classSymbol.GetMembers(), name))
                {
                    continue;
                }

                diagnostics ??= [];
                diagnostics.Add(
                    DiagnosticFactory.CreateIgnoredOption(
                        NameConstants.CanExecute,
                        methodSymbol.Name,
                        classSymbol.Name,
                        $"'{name}' is declared only in a base class, where '{classSymbol.Name}' cannot use it",
                        argument.GetLocation()));
            }
        }

        return diagnostics;
    }

    // SupportsCancellation = true on a method that returns no Task: the location is the argument.
    private static List<Diagnostic>? GetIgnoredSupportsCancellationDiagnostics(
        GeneratorSyntaxContext context,
        IMethodSymbol methodSymbol,
        List<AttributeData> relayCommandAttributes)
        => GetIgnoredTrueOptionDiagnostics(
            context,
            relayCommandAttributes,
            NameConstants.SupportsCancellation,
            methodSymbol,
            "the method returns no Task or ValueTask, so the command has nothing to cancel");

    // AutoSetIsBusy = true in a class without an IsBusy that generated code can set: the location is the argument.
    // The same check makes RelayCommandInspector leave the IsBusy code out.
    private static List<Diagnostic>? GetIgnoredAutoSetIsBusyDiagnostics(
        GeneratorSyntaxContext context,
        IMethodSymbol methodSymbol,
        List<AttributeData> relayCommandAttributes)
    {
        if (!relayCommandAttributes.Exists(x => RelayCommandOptions.Read(x).AutoSetIsBusy) ||
            RelayCommandInspector.HasIsBusyToSet(methodSymbol.ContainingType))
        {
            return null;
        }

        return GetIgnoredTrueOptionDiagnostics(
            context,
            relayCommandAttributes,
            NameConstants.AutoSetIsBusy,
            methodSymbol,
            $"'{methodSymbol.ContainingType.Name}' has no IsBusy property with a setter it can use");
    }

    // BroadcastOnChange calls Broadcast, a method of ViewModelBase. In a class that can raise
    // PropertyChanged but has no Broadcast method, the generator leaves the call out.
    private static List<Diagnostic>? GetIgnoredBroadcastOnChangeDiagnostics(
        GeneratorSyntaxContext context,
        FieldDeclarationSyntax fieldDeclaration)
    {
        var variable = fieldDeclaration.Declaration.Variables.FirstOrDefault();

        if (variable is null ||
            context.SemanticModel.GetDeclaredSymbol(variable) is not IFieldSymbol { ContainingType: { TypeKind: TypeKind.Class } classSymbol } fieldSymbol ||
            !classSymbol.DeclaringSyntaxReferences.Any(x => x.GetSyntax().HasPartialClassDeclaration()) ||
            !ViewModelGeneratorHelper.CanRaisePropertyChanged(classSymbol) ||
            classSymbol.CanBroadcast(fieldSymbol.Type))
        {
            return null;
        }

        var observablePropertyAttributes = fieldSymbol
            .GetAttributes()
            .Where(x => x.GetToolkitAttributeName()
                is NameConstants.ObservableProperty
                or NameConstants.ObservablePropertyAttribute);

        return GetIgnoredTrueOptionDiagnostics(
            context,
            observablePropertyAttributes,
            NameConstants.BroadcastOnChange,
            fieldSymbol,
            "the class has no Broadcast method that takes the property's name, old value and new value: it does not inherit ViewModelBase");
    }

    // UseIsDirty sets the IsDirty property of ViewModelBase; another class has none to set.
    private static List<Diagnostic>? GetIgnoredUseIsDirtyDiagnostics(
        GeneratorSyntaxContext context,
        FieldDeclarationSyntax fieldDeclaration)
    {
        var variable = fieldDeclaration.Declaration.Variables.FirstOrDefault();

        if (variable is null ||
            context.SemanticModel.GetDeclaredSymbol(variable) is not IFieldSymbol { ContainingType: { TypeKind: TypeKind.Class } classSymbol } fieldSymbol ||
            !classSymbol.DeclaringSyntaxReferences.Any(x => x.GetSyntax().HasPartialClassDeclaration()) ||
            !ViewModelGeneratorHelper.CanRaisePropertyChanged(classSymbol) ||
            classSymbol.CheckBaseClasses().HasViewModelBase)
        {
            return null;
        }

        var observablePropertyAttributes = fieldSymbol
            .GetAttributes()
            .Where(x => x.GetToolkitAttributeName()
                is NameConstants.ObservableProperty
                or NameConstants.ObservablePropertyAttribute);

        return GetIgnoredTrueOptionDiagnostics(
            context,
            observablePropertyAttributes,
            NameConstants.UseIsDirty,
            fieldSymbol,
            ObservableDtoViewModelInspectorHelper.IsDirtyNotSupportedReason);
    }

    // AtcXamlToolkit0013 at each 'option = true' argument of the attributes: the option has no effect.
    private static List<Diagnostic>? GetIgnoredTrueOptionDiagnostics(
        GeneratorSyntaxContext context,
        IEnumerable<AttributeData> attributes,
        string option,
        ISymbol member,
        string reason)
    {
        List<Diagnostic>? diagnostics = null;

        foreach (var attribute in attributes)
        {
            if (attribute.ApplicationSyntaxReference?.GetSyntax() is not AttributeSyntax { ArgumentList: { } argumentList })
            {
                continue;
            }

            foreach (var argument in argumentList.Arguments)
            {
                if (argument.NameEquals?.Name.Identifier.Text != option ||
                    context.SemanticModel.GetConstantValue(argument.Expression) is not { HasValue: true, Value: true })
                {
                    continue;
                }

                diagnostics ??= [];
                diagnostics.Add(
                    DiagnosticFactory.CreateIgnoredOption(
                        option,
                        member.Name,
                        member.ContainingType.Name,
                        reason,
                        argument.GetLocation()));
            }
        }

        return diagnostics;
    }

    // A class or a record class with [INotifyPropertyChanged]. On a struct or a record struct,
    // the compiler reports the attribute itself.
    private static bool IsINotifyPropertyChangedDiagnosticTarget(
        SyntaxNode syntaxNode)
        => syntaxNode switch
        {
            ClassDeclarationSyntax classDeclaration =>
                ViewModelGeneratorHelper.HasINotifyPropertyChangedAttribute(classDeclaration.AttributeLists),
            RecordDeclarationSyntax recordDeclaration when !recordDeclaration.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) =>
                ViewModelGeneratorHelper.HasINotifyPropertyChangedAttribute(recordDeclaration.AttributeLists),
            _ => false,
        };

    private static Diagnostic? GetINotifyPropertyChangedNotAppliedDiagnostic(
        GeneratorSyntaxContext context)
    {
        var typeDeclaration = (TypeDeclarationSyntax)context.Node;

        if (context.SemanticModel.GetDeclaredSymbol(typeDeclaration) is not { } classSymbol ||
            !ViewModelGeneratorHelper.ClassHasINotifyPropertyChangedAttribute(classSymbol) ||
            ViewModelGeneratorHelper.GetINotifyPropertyChangedNotApplied(classSymbol) is not { } notApplied)
        {
            return null;
        }

        // Report once per class: at the first declaration that carries the attribute.
        if (classSymbol.HasEarlierQualifyingDeclaration(
                typeDeclaration,
                static x => x is TypeDeclarationSyntax priorDeclaration &&
                            ViewModelGeneratorHelper.HasINotifyPropertyChangedAttribute(priorDeclaration.AttributeLists)))
        {
            return null;
        }

        var attribute = typeDeclaration.AttributeLists
            .SelectMany(x => x.Attributes)
            .First(x => x.GetSimpleAttributeName()
                is NameConstants.INotifyPropertyChanged
                or NameConstants.INotifyPropertyChangedAttribute);

        return DiagnosticFactory.CreateINotifyPropertyChangedNotApplied(
            classSymbol.Name,
            notApplied.Reason,
            attribute.GetLocation());
    }

    private static bool IsMissingPartialTarget(SyntaxNode syntaxNode)
    {
        if (syntaxNode is not ClassDeclarationSyntax classDeclaration)
        {
            return false;
        }

        // Only flag classes that are NOT partial.
        if (classDeclaration.Modifiers.Any(m => m.IsKind(SyntaxKind.PartialKeyword)))
        {
            return false;
        }

        // Class-level [INotifyPropertyChanged], [NotifyOnCultureChange] and [ObservableDtoViewModel]
        // attributes also require partial.
        if (ViewModelGeneratorHelper.HasINotifyPropertyChangedAttribute(classDeclaration.AttributeLists) ||
            ViewModelGeneratorHelper.HasNotifyOnCultureChangeAttribute(classDeclaration.AttributeLists) ||
            ObservableDtoViewModelGeneratorHelper.HasObservableDtoViewModelAttribute(classDeclaration.AttributeLists))
        {
            return true;
        }

        // …or DO have at least one member tagged with one of the generator-relevant attributes.
        return classDeclaration.Members.Any(member => member switch
        {
            FieldDeclarationSyntax { AttributeLists.Count: > 0 } field =>
                ViewModelGeneratorHelper.HasRelevantAttribute(field.AttributeLists),
            PropertyDeclarationSyntax { AttributeLists.Count: > 0 } property =>
                ViewModelGeneratorHelper.HasRelevantAttribute(property.AttributeLists),
            MethodDeclarationSyntax { AttributeLists.Count: > 0 } method =>
                ViewModelGeneratorHelper.HasRelevantAttribute(method.AttributeLists),
            _ => false,
        });
    }

    private static Diagnostic? GetMissingPartialDiagnostic(
        GeneratorSyntaxContext context)
    {
        var classDeclaration = (ClassDeclarationSyntax)context.Node;

        // A property template need not be partial; what it carries besides its fields is
        // reported as AtcXamlToolkit0020. A class with a framework-element attribute is reported by
        // FrameworkElementGenerator, so a class with both kinds of attributes is reported once.
        if (context.SemanticModel.GetDeclaredSymbol(classDeclaration) is { } classSymbol &&
            (PropertyTemplateInspector.IsTemplate(classSymbol) ||
             classSymbol.HasFrameworkElementAttribute()))
        {
            return null;
        }

        return DiagnosticFactory.CreateMissingPartialKeyword(
            classDeclaration.Identifier.Text,
            classDeclaration.Identifier.GetLocation());
    }

    private static bool IsObservablePropertyFieldTarget(SyntaxNode syntaxNode)
    {
        if (syntaxNode is not FieldDeclarationSyntax fieldDeclaration)
        {
            return false;
        }

        if (fieldDeclaration.AttributeLists.Count == 0)
        {
            return false;
        }

        foreach (var attributeList in fieldDeclaration.AttributeLists)
        {
            foreach (var attribute in attributeList.Attributes)
            {
                var attributeName = attribute.GetSimpleAttributeName();

                if (attributeName is
                    NameConstants.ObservableProperty or
                    NameConstants.ObservablePropertyAttribute)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static List<Diagnostic>? GetObservablePropertyFieldDiagnostics(
        GeneratorSyntaxContext context)
    {
        var fieldDeclaration = (FieldDeclarationSyntax)context.Node;
        List<Diagnostic>? diagnostics = null;

        // The accessibility check is on the declaration's modifiers; default
        // to private when no modifier is present.
        var hasPrivateModifier = fieldDeclaration.Modifiers
            .Any(m => m.IsKind(SyntaxKind.PrivateKeyword));
        var hasNonPrivateModifier = fieldDeclaration.Modifiers
            .Any(m => m.IsKind(SyntaxKind.PublicKeyword)
                || m.IsKind(SyntaxKind.InternalKeyword)
                || m.IsKind(SyntaxKind.ProtectedKeyword));

        foreach (var variable in fieldDeclaration.Declaration.Variables)
        {
            var fieldName = variable.Identifier.Text;
            if (string.IsNullOrEmpty(fieldName))
            {
                continue;
            }

            if (!hasPrivateModifier && hasNonPrivateModifier)
            {
                diagnostics ??= [];
                diagnostics.Add(DiagnosticFactory.CreateFieldNotPrivate(
                    fieldName,
                    NameConstants.ObservableProperty,
                    variable.Identifier.GetLocation()));
            }

            if (char.IsUpper(fieldName[0]))
            {
                diagnostics ??= [];
                diagnostics.Add(DiagnosticFactory.CreateFieldNameNotCamelCase(
                    fieldName,
                    NameConstants.ObservableProperty,
                    variable.Identifier.GetLocation()));
            }

            if (GetClassThatCannotRaisePropertyChanged(context, variable) is { } className)
            {
                diagnostics ??= [];
                diagnostics.Add(DiagnosticFactory.CreateObservablePropertyWithoutNotification(
                    fieldName,
                    className,
                    variable.Identifier.GetLocation()));
            }
        }

        var ignoredOptionDiagnostics = (GetIgnoredBroadcastOnChangeDiagnostics(context, fieldDeclaration) ?? [])
            .Concat(GetIgnoredUseIsDirtyDiagnostics(context, fieldDeclaration) ?? [])
            .ToList();

        if (ignoredOptionDiagnostics.Count > 0)
        {
            diagnostics ??= [];
            diagnostics.AddRange(ignoredOptionDiagnostics);
        }

        return diagnostics;
    }

    // The name of the field's class when it is partial (a class that is not is reported on
    // its own) but has neither a toolkit base class nor [INotifyPropertyChanged] on itself or
    // a base class, so the generator emits nothing for it.
    private static string? GetClassThatCannotRaisePropertyChanged(
        GeneratorSyntaxContext context,
        VariableDeclaratorSyntax variable)
    {
        if (context.SemanticModel.GetDeclaredSymbol(variable) is not IFieldSymbol { ContainingType: { TypeKind: TypeKind.Class } classSymbol } ||
            !classSymbol.DeclaringSyntaxReferences.Any(x => x.GetSyntax().HasPartialClassDeclaration()) ||
            ViewModelGeneratorHelper.CanRaisePropertyChanged(classSymbol))
        {
            return null;
        }

        return classSymbol.Name;
    }

    private static bool IsClassWithNotifyPropertyChangedForUsage(
        SyntaxNode syntaxNode)
        => HasFieldWithAttribute(
            syntaxNode,
            NameConstants.NotifyPropertyChangedFor,
            NameConstants.NotifyPropertyChangedForAttribute);

    private static List<Diagnostic>? GetNotifyPropertyChangedForDiagnostics(
        GeneratorSyntaxContext context)
        => GetNotifyForReferenceDiagnostics(
            context,
            CollectKnownPropertyNames,
            NameConstants.NotifyPropertyChangedFor,
            NameConstants.NotifyPropertyChangedForAttribute,
            DiagnosticFactory.CreateNotifyPropertyChangedForNonExistentTarget);

    private static bool IsClassWithNotifyCanExecuteChangedForUsage(
        SyntaxNode syntaxNode)
        => HasFieldWithAttribute(
            syntaxNode,
            NameConstants.NotifyCanExecuteChangedFor,
            NameConstants.NotifyCanExecuteChangedForAttribute);

    private static List<Diagnostic>? GetNotifyCanExecuteChangedForDiagnostics(
        GeneratorSyntaxContext context)
        => GetNotifyForReferenceDiagnostics(
            context,
            CollectKnownCommandNames,
            NameConstants.NotifyCanExecuteChangedFor,
            NameConstants.NotifyCanExecuteChangedForAttribute,
            DiagnosticFactory.CreateNotifyCanExecuteChangedForNonExistentTarget);

    /// <summary>
    /// Shared core for the <c>[NotifyPropertyChangedFor("X")]</c> and
    /// <c>[NotifyCanExecuteChangedFor("X")]</c> diagnostic transforms — they have identical
    /// shape (build a known-name set, walk fields, validate per-argument string references)
    /// and only differ in the attribute name, the known-name source, and the diagnostic factory.
    /// </summary>
    [SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK — single-pass diagnostic emission across all NotifyXxxFor fields.")]
    private static List<Diagnostic>? GetNotifyForReferenceDiagnostics(
        GeneratorSyntaxContext context,
        Func<INamedTypeSymbol, HashSet<string>> collectKnownNames,
        string attributeName,
        string attributeNameWithSuffix,
        Func<string, string, Location, Diagnostic> diagnosticFactory)
    {
        var classDeclaration = (ClassDeclarationSyntax)context.Node;
        var classSymbol = context.SemanticModel.GetDeclaredSymbol(classDeclaration);
        if (classSymbol is null)
        {
            return null;
        }

        var knownNames = collectKnownNames(classSymbol);
        List<Diagnostic>? diagnostics = null;

        foreach (var member in classDeclaration.Members)
        {
            if (member is not FieldDeclarationSyntax fieldDeclaration)
            {
                continue;
            }

            foreach (var attributeList in fieldDeclaration.AttributeLists)
            {
                foreach (var attribute in attributeList.Attributes)
                {
                    var name = attribute.GetSimpleAttributeName();
                    if (name != attributeName && name != attributeNameWithSuffix)
                    {
                        continue;
                    }

                    if (attribute.ArgumentList is null)
                    {
                        continue;
                    }

                    var fieldName = fieldDeclaration.Declaration.Variables
                        .FirstOrDefault()?.Identifier.Text
                        ?? string.Empty;

                    foreach (var argument in attribute.ArgumentList.Arguments)
                    {
                        var referencedName = ViewModelGeneratorHelper.ExtractAttributeStringArgument(argument);
                        if (referencedName is null || knownNames.Contains(referencedName))
                        {
                            continue;
                        }

                        diagnostics ??= [];
                        diagnostics.Add(diagnosticFactory(fieldName, referencedName, argument.GetLocation()));
                    }
                }
            }
        }

        return diagnostics;
    }

    /// <summary>
    /// Builds the set of property names that will exist on the final type:
    /// declared properties across all partial halves, plus properties that will be generated
    /// from <c>[ObservableProperty]</c> fields.
    /// </summary>
    private static HashSet<string> CollectKnownPropertyNames(
        INamedTypeSymbol classSymbol)
    {
        var knownPropertyNames = new HashSet<string>(StringComparer.Ordinal);

        // Members inherited from the base classes exist on the final type too
        foreach (var member in GetMembersIncludingInherited(classSymbol))
        {
            if (member is IPropertySymbol propertySymbol)
            {
                knownPropertyNames.Add(propertySymbol.Name);
                continue;
            }

            if (member is IFieldSymbol fieldSymbol &&
                ViewModelGeneratorHelper.FieldHasObservablePropertyAttribute(fieldSymbol))
            {
                knownPropertyNames.Add(ViewModelGeneratorHelper.GetGeneratedPropertyName(fieldSymbol));
            }
        }

        return knownPropertyNames;
    }

    /// <summary>
    /// Builds the set of command names that will exist on the final type:
    /// declared properties whose name ends in <c>"Command"</c>, plus commands that will be
    /// generated from <c>[RelayCommand]</c> methods.
    /// </summary>
    private static HashSet<string> CollectKnownCommandNames(
        INamedTypeSymbol classSymbol)
    {
        var knownCommandNames = new HashSet<string>(StringComparer.Ordinal);

        // Members inherited from the base classes exist on the final type too
        foreach (var member in GetMembersIncludingInherited(classSymbol))
        {
            // User-declared property whose name ends in "Command" — covers
            // hand-written IRelayCommand properties without forcing us to
            // load the type symbol.
            if (member is IPropertySymbol propertySymbol &&
                propertySymbol.Name.EndsWith(NameConstants.Command, StringComparison.Ordinal))
            {
                knownCommandNames.Add(propertySymbol.Name);
                continue;
            }

            if (member is IMethodSymbol methodSymbol &&
                ViewModelGeneratorHelper.MethodHasRelayCommandAttribute(methodSymbol))
            {
                knownCommandNames.Add(ViewModelGeneratorHelper.GetGeneratedCommandName(methodSymbol));
            }
        }

        return knownCommandNames;
    }

    private static IEnumerable<ISymbol> GetMembersIncludingInherited(
        INamedTypeSymbol classSymbol)
    {
        for (var type = classSymbol;
             type is not null;
             type = type.BaseType)
        {
            foreach (var member in type.GetMembers())
            {
                yield return member;
            }
        }
    }

    private static bool IsClassWithComputedPropertyUsage(SyntaxNode syntaxNode)
    {
        if (syntaxNode is not ClassDeclarationSyntax classDeclaration)
        {
            return false;
        }

        foreach (var member in classDeclaration.Members)
        {
            if (member is not PropertyDeclarationSyntax propertyDeclaration ||
                propertyDeclaration.AttributeLists.Count == 0)
            {
                continue;
            }

            foreach (var attributeList in propertyDeclaration.AttributeLists)
            {
                foreach (var attribute in attributeList.Attributes)
                {
                    var attributeName = attribute.GetSimpleAttributeName();

                    if (attributeName is
                        NameConstants.ComputedProperty or
                        NameConstants.ComputedPropertyAttribute)
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    [SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK — single-pass diagnostic emission across all [ComputedProperty] members.")]
    private static List<Diagnostic>? GetComputedPropertyDiagnostics(
        GeneratorSyntaxContext context)
    {
        var classDeclaration = (ClassDeclarationSyntax)context.Node;
        var classSymbol = context.SemanticModel.GetDeclaredSymbol(classDeclaration);
        if (classSymbol is null)
        {
            return null;
        }

        // Build the set of identifiers a getter might reference and that
        // count as a tracked dependency: declared properties + properties
        // generated from [ObservableProperty] fields.
        var knownPropertyNames = new HashSet<string>(StringComparer.Ordinal);

        foreach (var member in classSymbol.GetMembers())
        {
            if (member is IPropertySymbol propertySymbol)
            {
                knownPropertyNames.Add(propertySymbol.Name);
                continue;
            }

            if (member is IFieldSymbol fieldSymbol &&
                ViewModelGeneratorHelper.FieldHasObservablePropertyAttribute(fieldSymbol))
            {
                knownPropertyNames.Add(ViewModelGeneratorHelper.GetGeneratedPropertyName(fieldSymbol));
            }
        }

        // Map each [ComputedProperty] to its declaration and to the set of
        // OTHER [ComputedProperty] names referenced in its getter — used for
        // cycle detection below.
        var computedPropertyDeclarations = new Dictionary<string, PropertyDeclarationSyntax>(StringComparer.Ordinal);

        foreach (var member in classDeclaration.Members)
        {
            if (member is PropertyDeclarationSyntax propertyDeclaration &&
                HasComputedPropertyAttribute(propertyDeclaration))
            {
                computedPropertyDeclarations[propertyDeclaration.Identifier.Text] = propertyDeclaration;
            }
        }

        List<Diagnostic>? diagnostics = null;
        var baseClassPropertyNames = GetPropertiesGeneratedInBaseClasses(classSymbol, knownPropertyNames);

        foreach (var entry in computedPropertyDeclarations)
        {
            // A generated property of a base class is read but not wired up: that is reported
            // instead of a getter without dependencies.
            var readBaseClassProperties = GetBaseClassPropertiesReadOnThisObject(
                    entry.Value,
                    context.SemanticModel,
                    baseClassPropertyNames)
                .Distinct(StringComparer.Ordinal)
                .ToList();

            foreach (var basePropertyName in readBaseClassProperties)
            {
                diagnostics ??= [];
                diagnostics.Add(DiagnosticFactory.CreateComputedPropertyReadsBaseClassProperty(
                    entry.Key,
                    basePropertyName,
                    baseClassPropertyNames[basePropertyName],
                    entry.Value.Identifier.GetLocation()));
            }

            if (readBaseClassProperties.Count == 0 &&
                !HasComputedPropertyDependency(entry.Value, knownPropertyNames))
            {
                diagnostics ??= [];
                diagnostics.Add(DiagnosticFactory.CreateComputedPropertyNoDependencies(
                    entry.Key,
                    entry.Value.Identifier.GetLocation()));
            }
        }

        // Detect cycles in the [ComputedProperty] → [ComputedProperty]
        // sub-graph. Linear dependency chains and references to
        // [ObservableProperty] don't participate.
        var computedDependencyEdges = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        foreach (var entry in computedPropertyDeclarations)
        {
            var edges = new HashSet<string>(StringComparer.Ordinal);

            foreach (var referenced in CollectIdentifierReferences(entry.Value))
            {
                if (referenced != entry.Key &&
                    computedPropertyDeclarations.ContainsKey(referenced))
                {
                    edges.Add(referenced);
                }
            }

            computedDependencyEdges[entry.Key] = edges;
        }

        var participantsInCycles = FindCycleParticipants(computedDependencyEdges);
        foreach (var propertyName in participantsInCycles)
        {
            var declaration = computedPropertyDeclarations[propertyName];
            var cyclePath = BuildCyclePath(propertyName, computedDependencyEdges);

            diagnostics ??= [];
            diagnostics.Add(DiagnosticFactory.CreateComputedPropertyCycle(
                propertyName,
                cyclePath,
                declaration.Identifier.GetLocation()));
        }

        return diagnostics;
    }

    private static IEnumerable<string> CollectIdentifierReferences(
        PropertyDeclarationSyntax propertyDeclaration)
    {
        IEnumerable<IdentifierNameSyntax> identifiers;

        if (propertyDeclaration.ExpressionBody is not null)
        {
            identifiers = propertyDeclaration
                .ExpressionBody
                .DescendantNodes()
                .OfType<IdentifierNameSyntax>();
        }
        else
        {
            var getter = propertyDeclaration.AccessorList?.Accessors
                .FirstOrDefault(a => a.IsKind(SyntaxKind.GetAccessorDeclaration));
            if (getter is null)
            {
                yield break;
            }

            identifiers = getter
                .DescendantNodes()
                .OfType<IdentifierNameSyntax>();
        }

        foreach (var node in identifiers)
        {
            yield return node.Identifier.ValueText;
        }
    }

    private static HashSet<string> FindCycleParticipants(
        Dictionary<string, HashSet<string>> edges)
    {
        var participants = new HashSet<string>(StringComparer.Ordinal);

        // A node participates in a cycle iff it is reachable from itself via
        // its own out-edges. Run a DFS from each node.
        foreach (var start in edges.Keys)
        {
            if (CanReachSelf(start, edges))
            {
                participants.Add(start);
            }
        }

        return participants;
    }

    private static bool CanReachSelf(
        string start,
        Dictionary<string, HashSet<string>> edges)
    {
        var visited = new HashSet<string>(StringComparer.Ordinal);
        var stack = new Stack<string>();

        if (!edges.TryGetValue(start, out var initialEdges))
        {
            return false;
        }

        foreach (var first in initialEdges)
        {
            stack.Push(first);
        }

        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (current == start)
            {
                return true;
            }

            if (!visited.Add(current))
            {
                continue;
            }

            if (edges.TryGetValue(current, out var nextEdges))
            {
                foreach (var next in nextEdges)
                {
                    stack.Push(next);
                }
            }
        }

        return false;
    }

    private static string BuildCyclePath(
        string start,
        Dictionary<string, HashSet<string>> edges)
    {
        // BFS to find the shortest cycle starting and ending at `start`,
        // for a more useful diagnostic message.
        var queue = new Queue<List<string>>();

        if (edges.TryGetValue(start, out var startEdges))
        {
            foreach (var first in startEdges)
            {
                queue.Enqueue([start, first]);
            }
        }

        var visited = new HashSet<string>(StringComparer.Ordinal) { start };

        while (queue.Count > 0)
        {
            var path = queue.Dequeue();
            var tail = path[path.Count - 1];

            if (tail == start && path.Count > 2)
            {
                return string.Join(" → ", path);
            }

            if (!visited.Add(tail))
            {
                continue;
            }

            if (!edges.TryGetValue(tail, out var nextEdges))
            {
                continue;
            }

            foreach (var next in nextEdges)
            {
                if (next == start || !visited.Contains(next))
                {
                    var newPath = new List<string>(path) { next };
                    queue.Enqueue(newPath);
                }
            }
        }

        return start;
    }

    private static bool HasComputedPropertyAttribute(
        PropertyDeclarationSyntax propertyDeclaration)
    {
        foreach (var attributeList in propertyDeclaration.AttributeLists)
        {
            foreach (var attribute in attributeList.Attributes)
            {
                var attributeName = attribute.GetSimpleAttributeName();

                if (attributeName is
                    NameConstants.ComputedProperty or
                    NameConstants.ComputedPropertyAttribute)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool HasComputedPropertyDependency(
        PropertyDeclarationSyntax propertyDeclaration,
        HashSet<string> knownPropertyNames)
        => GetGetterIdentifiers(propertyDeclaration).Any(knownPropertyNames.Contains);

    // Mirror ComputedPropertyInspector.AnalyzePropertyDependencies — the IdentifierName
    // references of the getter (expression body or `get { ... }`).
    private static IEnumerable<string> GetGetterIdentifiers(
        PropertyDeclarationSyntax propertyDeclaration)
    {
        SyntaxNode? getter = propertyDeclaration.ExpressionBody;

        getter ??= propertyDeclaration.AccessorList?.Accessors
            .FirstOrDefault(a => a.IsKind(SyntaxKind.GetAccessorDeclaration));

        return getter is null
            ? []
            : getter
                .DescendantNodes()
                .OfType<IdentifierNameSyntax>()
                .Select(x => x.Identifier.ValueText);
    }

    // The generated properties of base classes that the getter reads on this object. A name after
    // a dot or ?. is a member of another object, unless it follows this or base; a name in nameof
    // is not read. Such a property is not in the compilation yet, so a name that resolves to a
    // symbol (a local, a parameter, a member of another type) is something else.
    private static IEnumerable<string> GetBaseClassPropertiesReadOnThisObject(
        PropertyDeclarationSyntax propertyDeclaration,
        SemanticModel semanticModel,
        Dictionary<string, string> baseClassPropertyNames)
    {
        SyntaxNode? getter = propertyDeclaration.ExpressionBody;

        getter ??= propertyDeclaration.AccessorList?.Accessors
            .FirstOrDefault(a => a.IsKind(SyntaxKind.GetAccessorDeclaration));

        if (getter is null)
        {
            return [];
        }

        return getter
            .DescendantNodes()
            .OfType<IdentifierNameSyntax>()
            .Where(x => baseClassPropertyNames.ContainsKey(x.Identifier.ValueText))
            .Where(IsReadOnThisObject)
            .Where(x => !IsInNameof(x))
            .Where(x => semanticModel.GetSymbolInfo(x).Symbol is null)
            .Select(x => x.Identifier.ValueText);
    }

    private static bool IsReadOnThisObject(IdentifierNameSyntax identifier)
        => identifier.Parent switch
        {
            MemberAccessExpressionSyntax memberAccess when memberAccess.Name == identifier
                => memberAccess.Expression is ThisExpressionSyntax or BaseExpressionSyntax,
            MemberBindingExpressionSyntax => false,
            _ => true,
        };

    private static bool IsInNameof(IdentifierNameSyntax identifier)
        => identifier
            .Ancestors()
            .OfType<InvocationExpressionSyntax>()
            .Any(x => x.Expression is IdentifierNameSyntax { Identifier.ValueText: "nameof" });

    // The properties generated from [ObservableProperty] fields of the base classes declared in
    // this project, by the name of the class that declares the field. A property the class has
    // itself hides one of the same name.
    private static Dictionary<string, string> GetPropertiesGeneratedInBaseClasses(
        INamedTypeSymbol classSymbol,
        HashSet<string> ownPropertyNames)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);

        for (var type = classSymbol.BaseType; type is not null; type = type.BaseType)
        {
            if (!SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, classSymbol.ContainingAssembly))
            {
                break;
            }

            foreach (var fieldSymbol in type.GetMembers().OfType<IFieldSymbol>())
            {
                if (!ViewModelGeneratorHelper.FieldHasObservablePropertyAttribute(fieldSymbol))
                {
                    continue;
                }

                var name = ViewModelGeneratorHelper.GetGeneratedPropertyName(fieldSymbol);
                if (!ownPropertyNames.Contains(name) && !result.ContainsKey(name))
                {
                    result[name] = type.Name;
                }
            }
        }

        return result;
    }

    private static bool IsClassWithNotifyDataErrorInfoUsage(
        SyntaxNode syntaxNode)
        => HasFieldWithAttribute(
            syntaxNode,
            NameConstants.NotifyDataErrorInfo,
            NameConstants.NotifyDataErrorInfoAttribute);

    [SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK — single-pass diagnostic emission across all fields with [NotifyDataErrorInfo].")]
    private static List<Diagnostic>? GetNotifyDataErrorInfoDiagnostics(
        GeneratorSyntaxContext context)
    {
        var classDeclaration = (ClassDeclarationSyntax)context.Node;
        var classSymbol = context.SemanticModel.GetDeclaredSymbol(classDeclaration);
        if (classSymbol is null)
        {
            return null;
        }

        // ObservableValidator and the framework base classes that derive from it
        // (ViewModelBase, MainWindowViewModelBase, ViewModelDialogBase) all provide
        // the protected ValidateProperty method the generator emits. Match by the
        // framework's own type names — the user's compilation may not have a metadata
        // reference to the runtime assembly, in which case the symbol's BaseType.BaseType
        // chain is not walkable past the first hop.
        if (classSymbol.InheritsFrom(
                NameConstants.ObservableValidator,
                NameConstants.ViewModelBase,
                NameConstants.MainWindowViewModelBase,
                NameConstants.ViewModelDialogBase))
        {
            return null;
        }

        List<Diagnostic>? diagnostics = null;

        foreach (var member in classDeclaration.Members)
        {
            if (member is not FieldDeclarationSyntax fieldDeclaration)
            {
                continue;
            }

            var hasNotifyDataErrorInfo = false;

            foreach (var attributeList in fieldDeclaration.AttributeLists)
            {
                foreach (var attribute in attributeList.Attributes)
                {
                    var attributeName = attribute.GetSimpleAttributeName();

                    if (attributeName is
                        NameConstants.NotifyDataErrorInfo or
                        NameConstants.NotifyDataErrorInfoAttribute)
                    {
                        hasNotifyDataErrorInfo = true;
                        break;
                    }
                }

                if (hasNotifyDataErrorInfo)
                {
                    break;
                }
            }

            if (!hasNotifyDataErrorInfo)
            {
                continue;
            }

            foreach (var variable in fieldDeclaration.Declaration.Variables)
            {
                diagnostics ??= [];
                diagnostics.Add(DiagnosticFactory.CreateNotifyDataErrorInfoRequiresObservableValidator(
                    variable.Identifier.Text,
                    classSymbol.Name,
                    variable.Identifier.GetLocation()));
            }
        }

        return diagnostics;
    }

    private static bool HasFieldWithAttribute(
        SyntaxNode syntaxNode,
        string attributeName,
        string attributeNameWithSuffix)
    {
        if (syntaxNode is not ClassDeclarationSyntax classDeclaration)
        {
            return false;
        }

        foreach (var member in classDeclaration.Members)
        {
            if (member is not FieldDeclarationSyntax fieldDeclaration ||
                fieldDeclaration.AttributeLists.Count == 0)
            {
                continue;
            }

            foreach (var attributeList in fieldDeclaration.AttributeLists)
            {
                foreach (var attribute in attributeList.Attributes)
                {
                    var name = attribute.GetSimpleAttributeName();

                    if (name == attributeName || name == attributeNameWithSuffix)
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }
}