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
    /// Registers every diagnostic pipeline on the given initialization context. Call once
    /// from <c>ViewModelGenerator.Initialize</c>.
    /// </summary>
    /// <param name="context">The incremental generator initialization context.</param>
    public static void RegisterAll(
        IncrementalGeneratorInitializationContext context)
    {
        RegisterMissingPartialDiagnostic(context);
        RegisterObservablePropertyMemberDiagnostics(context);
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

    /// <summary>
    /// The Metadata attributes, without the Attribute suffix as written in [PropertyDisplay].
    /// </summary>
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
        var metadataAttributesOnFields = context
            .ForDeclarationsWithAttributes(
                AttributeMetadataNames.Metadata,
                getDeclaration: DeclarationOf.Field,
                transform: static (declaration, cancellationToken) => GetMetadataAttributesOnField(declaration, cancellationToken))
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

    private static EquatableArray<MetadataAttributeOnFieldToReport> GetMetadataAttributesOnField(
        DeclarationContext context,
        CancellationToken cancellationToken)
    {
        var fieldDeclaration = (FieldDeclarationSyntax)context.Node;
        var problems = new List<MetadataAttributeOnFieldToReport>();

        foreach (var variable in fieldDeclaration.Declaration.Variables)
        {
            if (context.SemanticModel.GetDeclaredSymbol(variable, cancellationToken) is not IFieldSymbol fieldSymbol ||
                ViewModelGeneratorHelper.HasObservablePropertyAttribute(fieldSymbol))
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

    /// <summary>
    /// The Metadata attribute name without the Attribute suffix; null for any other name.
    /// </summary>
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
        var notifyOnCultureChangeDiagnostics = context
            .ForDeclarationsWithAttributes(
                AttributeMetadataNames.Only(AttributeMetadataNames.NotifyOnCultureChange),
                getDeclaration: DeclarationOf.Class,
                transform: static (declaration, cancellationToken) => ToEquatableArray(GetNotifyOnCultureChangeDiagnostics(declaration, cancellationToken)))
            .Where(static diagnostics => !diagnostics.IsEmpty)
            .WithTrackingName("ViewModelGenerator.NotifyOnCultureChangeDiagnostics");

        context.RegisterSourceOutput(
            notifyOnCultureChangeDiagnostics,
            static (spc, diagnostics) => ReportAll(spc, diagnostics));
    }

    private static List<Diagnostic>? GetNotifyOnCultureChangeDiagnostics(
        DeclarationContext context,
        CancellationToken cancellationToken)
    {
        var classDeclaration = (ClassDeclarationSyntax)context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(classDeclaration, cancellationToken) is not { } classSymbol)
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

        // The class is reported once, at the first of its declarations that uses the attribute.
        if (context.IsFirstFoundDeclarationOf(classSymbol) &&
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

    /// <summary>
    /// The fields and properties a member declaration declares, with the location of their name.
    /// </summary>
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
            IFieldSymbol field when !ViewModelGeneratorHelper.HasObservablePropertyAttribute(field)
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

    private static void RegisterINotifyPropertyChangedDiagnostics(
        IncrementalGeneratorInitializationContext context)
    {
        // [INotifyPropertyChanged] on a class it does not apply to as written: a static class,
        // a record, or a class whose base class already implements INotifyPropertyChanged.
        var notAppliedClasses = context
            .ForDeclarationsWithAttributes(
                AttributeMetadataNames.INotifyPropertyChangedClass,
                getDeclaration: GetINotifyPropertyChangedDeclaration,
                transform: static (declaration, cancellationToken) => GetINotifyPropertyChangedNotAppliedDiagnostic(declaration, cancellationToken))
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
        var missingPartialClasses = context
            .ForDeclarationsWithAttributes(
                AttributeMetadataNames.ViewModelNeedingPartial,
                getDeclaration: DeclarationOf.ClassNotPartial,
                transform: static (declaration, cancellationToken) => GetMissingPartialDiagnostic(declaration, cancellationToken))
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

    private static void RegisterObservablePropertyMemberDiagnostics(
        IncrementalGeneratorInitializationContext context)
    {
        // [ObservableProperty] on a member the generator skips: a field that is not private or is
        // PascalCase, a property it cannot implement, a member of a class that cannot raise
        // PropertyChanged, or an option with no effect. One pipeline for fields and properties, so
        // the attribute is looked for once on every edit.
        var invalidObservablePropertyMembers = context
            .ForDeclarationsWithAttributes(
                AttributeMetadataNames.Only(AttributeMetadataNames.ObservableProperty),
                getDeclaration: DeclarationOf.FieldOrProperty,
                transform: static (declaration, cancellationToken) => ToEquatableArray(
                    GetObservablePropertyMemberDiagnostics(declaration, cancellationToken)))
            .Where(static diagnostics => !diagnostics.IsEmpty)
            .WithTrackingName("ViewModelGenerator.ObservablePropertyMemberDiagnostics");

        context.RegisterSourceOutput(
            invalidObservablePropertyMembers,
            static (spc, diagnostics) => ReportAll(spc, diagnostics));
    }

    private static void RegisterNotifyPropertyChangedForDiagnostics(
        IncrementalGeneratorInitializationContext context)
    {
        // Validate [NotifyPropertyChangedFor("X")] references.
        // Catches typos and renames that today produce a confusing
        // 'CS0103: name X does not exist' inside the generated file.
        var notifyForRefDiagnostics = context
            .ForDeclarationsWithAttributes(
                AttributeMetadataNames.Only(AttributeMetadataNames.NotifyPropertyChangedFor),
                getDeclaration: DeclarationOf.Class,
                transform: static (declaration, cancellationToken) => ToEquatableArray(GetNotifyPropertyChangedForDiagnostics(declaration, cancellationToken)))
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
        var notifyCanExecForRefDiagnostics = context
            .ForDeclarationsWithAttributes(
                AttributeMetadataNames.Only(AttributeMetadataNames.NotifyCanExecuteChangedFor),
                getDeclaration: DeclarationOf.Class,
                transform: static (declaration, cancellationToken) => ToEquatableArray(GetNotifyCanExecuteChangedForDiagnostics(declaration, cancellationToken)))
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
        var computedPropertyDiagnostics = context
            .ForDeclarationsWithAttributes(
                AttributeMetadataNames.Only(AttributeMetadataNames.ComputedProperty),
                getDeclaration: DeclarationOf.Class,
                transform: static (declaration, cancellationToken) => ToEquatableArray(GetComputedPropertyDiagnostics(declaration, cancellationToken)))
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
        var notifyDataErrorInfoDiagnostics = context
            .ForDeclarationsWithAttributes(
                AttributeMetadataNames.Only(AttributeMetadataNames.NotifyDataErrorInfo),
                getDeclaration: DeclarationOf.Class,
                transform: static (declaration, cancellationToken) => ToEquatableArray(GetNotifyDataErrorInfoDiagnostics(declaration, cancellationToken)))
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
        var relayCommandDiagnostics = context
            .ForDeclarationsWithAttributes(
                AttributeMetadataNames.Only(AttributeMetadataNames.RelayCommand),
                getDeclaration: DeclarationOf.Method,
                transform: static (declaration, cancellationToken) => ToEquatableArray(GetRelayCommandDiagnostics(declaration, cancellationToken)))
            .Where(static diagnostics => !diagnostics.IsEmpty)
            .WithTrackingName("ViewModelGenerator.RelayCommandDiagnostics");

        context.RegisterSourceOutput(
            relayCommandDiagnostics,
            static (spc, diagnostics) => ReportAll(spc, diagnostics));
    }

    /// <summary>
    /// A list has reference equality, which would make the pipeline re-run its output on every
    /// compilation change. Diagnostic itself compares by descriptor, message and location, and the
    /// location of a file that was not edited stays equal. These pipelines only report, so they keep
    /// Diagnostic: a record without a location would need the compilation to make one in the output,
    /// and combining with it runs the output on every edit.
    /// </summary>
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
        var observableDtoViewModelDiagnostics = context
            .ForDeclarationsWithAttributes(
                AttributeMetadataNames.ObservableDtoViewModelClass,
                getDeclaration: DeclarationOf.ClassPartial,
                transform: static (declaration, cancellationToken) => ToEquatableArray(GetObservableDtoViewModelDiagnostics(declaration, cancellationToken)))
            .Where(static diagnostics => !diagnostics.IsEmpty)
            .WithTrackingName("ViewModelGenerator.ObservableDtoViewModelDiagnostics");

        context.RegisterSourceOutput(
            observableDtoViewModelDiagnostics,
            static (spc, diagnostics) => ReportAll(spc, diagnostics));
    }

    private static List<Diagnostic>? GetObservableDtoViewModelDiagnostics(
        DeclarationContext context,
        CancellationToken cancellationToken)
    {
        var classDeclaration = (ClassDeclarationSyntax)context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(classDeclaration, cancellationToken) is not { } classSymbol ||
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

    private static List<Diagnostic>? GetRelayCommandDiagnostics(
        DeclarationContext context,
        CancellationToken cancellationToken)
    {
        var methodDeclaration = (MethodDeclarationSyntax)context.Node;

        if (context.SemanticModel.GetDeclaredSymbol(methodDeclaration, cancellationToken) is not IMethodSymbol methodSymbol)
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

        List<Diagnostic> asyncVoidDiagnostics = methodSymbol is { IsAsync: true, ReturnsVoid: true }
            ? [DiagnosticFactory.CreateAsyncVoidRelayCommand(methodSymbol.Name, methodDeclaration.Identifier.GetLocation())]
            : [];

        var diagnostics = asyncVoidDiagnostics
            .Concat(supportsCancellationDiagnostics ?? [])
            .Concat(GetRelayCommandArgumentDiagnostics(context, methodSymbol, relayCommandAttributes) ?? [])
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

    /// <summary>
    /// The arguments of each [RelayCommand] that RelayCommandArgumentsInspector, and so RelayCommandInspector, leaves
    /// out, at the argument: the name (AtcXamlToolkit0036), the values (AtcXamlToolkit0035) and CanExecute
    /// (AtcXamlToolkit0034, or AtcXamlToolkit0013 when it names only base members the class cannot use). Also a name
    /// the class declares (AtcXamlToolkit0036, at the name or else the attribute), and a CanExecute or
    /// InvertCanExecute with no effect (AtcXamlToolkit0013).
    /// </summary>
    private static List<Diagnostic>? GetRelayCommandArgumentDiagnostics(
        DeclarationContext context,
        IMethodSymbol methodSymbol,
        List<AttributeData> relayCommandAttributes)
    {
        var diagnostics = new List<Diagnostic>();
        var classSymbol = methodSymbol.ContainingType;
        var memberSymbols = classSymbol.GetMembers();

        foreach (var attribute in relayCommandAttributes)
        {
            if (attribute.ApplicationSyntaxReference?.GetSyntax() is not AttributeSyntax attributeSyntax)
            {
                continue;
            }

            var options = RelayCommandOptions.Read(attribute);
            var arguments = RelayCommandArgumentsInspector.Inspect(
                context.SemanticModel.Compilation,
                classSymbol,
                memberSymbols,
                methodSymbol,
                attribute,
                options);

            var nameLocation = FindRelayCommandArgument(attributeSyntax, name: null)?.GetLocation() ?? attributeSyntax.GetLocation();

            if (arguments.CommandNameProblem is { } commandNameProblem)
            {
                diagnostics.Add(DiagnosticFactory.CreateCommandNameNotUsable(options.CommandName!, methodSymbol.Name, commandNameProblem, nameLocation));
            }

            var supportsCancellation = options.SupportsCancellation && RelayCommandInspector.ReturnsTask(methodSymbol);
            if (RelayCommandInspector.GetDeclaredNameReason(classSymbol, arguments.CommandName, supportsCancellation, out _) is { } declaredNameReason)
            {
                diagnostics.Add(DiagnosticFactory.CreateCommandNameNotUsable(arguments.CommandName, methodSymbol.Name, declaredNameReason, nameLocation));
            }

            if (arguments.ParameterValuesProblem is { } parameterValuesProblem &&
                (FindRelayCommandArgument(attributeSyntax, NameConstants.ParameterValue) ?? FindRelayCommandArgument(attributeSyntax, NameConstants.ParameterValues)) is { } valuesArgument)
            {
                diagnostics.Add(DiagnosticFactory.CreateParameterValuesNotUsable(valuesArgument.NameEquals!.Name.Identifier.ValueText, arguments.CommandName, parameterValuesProblem, valuesArgument.GetLocation()));
            }

            diagnostics.AddRange(GetCanExecuteDiagnostics(methodSymbol, attribute, attributeSyntax, options, arguments));
        }

        return diagnostics.Count > 0
            ? diagnostics
            : null;
    }

    private static IEnumerable<Diagnostic> GetCanExecuteDiagnostics(
        IMethodSymbol methodSymbol,
        AttributeData attribute,
        AttributeSyntax attributeSyntax,
        RelayCommandOptions options,
        RelayCommandArguments arguments)
    {
        var classSymbol = methodSymbol.ContainingType;
        var canExecuteLocation = FindRelayCommandArgument(attributeSyntax, NameConstants.CanExecute)?.GetLocation() ?? attributeSyntax.GetLocation();

        if (arguments.CanExecuteIsInaccessible)
        {
            yield return DiagnosticFactory.CreateIgnoredOption(
                NameConstants.CanExecute,
                methodSymbol.Name,
                classSymbol.Name,
                $"'{options.CanExecute}' is declared only in a base class, where '{classSymbol.Name}' cannot use it",
                canExecuteLocation);
        }

        if (arguments.CanExecuteProblem is { } canExecuteProblem)
        {
            yield return DiagnosticFactory.CreateCanExecuteNotUsable(options.CanExecute!, arguments.CommandName, canExecuteProblem, canExecuteLocation);
        }

        if (AttributeArguments.Of(attribute).GetString(NameConstants.CanExecute) is { } canExecuteText &&
            string.IsNullOrWhiteSpace(canExecuteText))
        {
            yield return DiagnosticFactory.CreateIgnoredOption(
                NameConstants.CanExecute,
                methodSymbol.Name,
                classSymbol.Name,
                "it is empty, so it names no member",
                canExecuteLocation);
        }

        if (options is { InvertCanExecute: true, CanExecute: null } &&
            FindRelayCommandArgument(attributeSyntax, NameConstants.InvertCanExecute) is { } invertArgument)
        {
            yield return DiagnosticFactory.CreateIgnoredOption(
                NameConstants.InvertCanExecute,
                methodSymbol.Name,
                classSymbol.Name,
                "no CanExecute is given, so there is nothing to invert",
                invertArgument.GetLocation());
        }
    }

    /// <summary>
    /// The named argument of an attribute; with no name, the first argument without one, the constructor's.
    /// </summary>
    private static AttributeArgumentSyntax? FindRelayCommandArgument(
        AttributeSyntax attributeSyntax,
        string? name)
        => attributeSyntax.ArgumentList?.Arguments.FirstOrDefault(x => name is null
            ? x.NameEquals is null
            : x.NameEquals?.Name.Identifier.ValueText == name);

    /// <summary>
    /// SupportsCancellation = true on a method that returns no Task: the location is the argument.
    /// </summary>
    private static List<Diagnostic>? GetIgnoredSupportsCancellationDiagnostics(
        DeclarationContext context,
        IMethodSymbol methodSymbol,
        List<AttributeData> relayCommandAttributes)
        => GetIgnoredTrueOptionDiagnostics(
            context,
            relayCommandAttributes,
            NameConstants.SupportsCancellation,
            methodSymbol,
            "the method returns no Task or ValueTask, so the command has nothing to cancel");

    /// <summary>
    /// AutoSetIsBusy = true in a class without an IsBusy that generated code can set: the location is the argument.
    /// The same check makes RelayCommandInspector leave the IsBusy code out.
    /// </summary>
    private static List<Diagnostic>? GetIgnoredAutoSetIsBusyDiagnostics(
        DeclarationContext context,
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

    /// <summary>
    /// BroadcastOnChange calls Broadcast, a method of ViewModelBase. In a class that can raise
    /// PropertyChanged but has no Broadcast method, the generator leaves the call out.
    /// </summary>
    private static List<Diagnostic>? GetIgnoredBroadcastOnChangeDiagnostics(
        DeclarationContext context,
        ISymbol memberSymbol)
    {
        if (memberSymbol.ContainingType is not { TypeKind: TypeKind.Class } classSymbol ||
            GetObservablePropertyAttributesNaming(memberSymbol, NameConstants.BroadcastOnChange) is not { Count: > 0 } observablePropertyAttributes ||
            !classSymbol.DeclaringSyntaxReferences.Any(x => x.GetSyntax().HasPartialClassDeclaration()) ||
            !ViewModelGeneratorHelper.CanRaisePropertyChanged(classSymbol) ||
            classSymbol.CanBroadcast(GetMemberType(memberSymbol)))
        {
            return null;
        }

        return GetIgnoredTrueOptionDiagnostics(
            context,
            observablePropertyAttributes,
            NameConstants.BroadcastOnChange,
            memberSymbol,
            "the class has no Broadcast method that takes the property's name, old value and new value: it does not inherit ViewModelBase");
    }

    /// <summary>
    /// UseIsDirty sets the IsDirty property of ViewModelBase; another class has none to set.
    /// </summary>
    private static List<Diagnostic>? GetIgnoredUseIsDirtyDiagnostics(
        DeclarationContext context,
        ISymbol memberSymbol)
    {
        if (memberSymbol.ContainingType is not { TypeKind: TypeKind.Class } classSymbol ||
            GetObservablePropertyAttributesNaming(memberSymbol, NameConstants.UseIsDirty) is not { Count: > 0 } observablePropertyAttributes ||
            !classSymbol.DeclaringSyntaxReferences.Any(x => x.GetSyntax().HasPartialClassDeclaration()) ||
            !ViewModelGeneratorHelper.CanRaisePropertyChanged(classSymbol) ||
            classSymbol.CheckBaseClasses().HasViewModelBase)
        {
            return null;
        }

        return GetIgnoredTrueOptionDiagnostics(
            context,
            observablePropertyAttributes,
            NameConstants.UseIsDirty,
            memberSymbol,
            ObservableDtoViewModelInspectorHelper.IsDirtyNotSupportedReason);
    }

    private static IFieldSymbol? GetFieldSymbol(
        DeclarationContext context,
        FieldDeclarationSyntax fieldDeclaration)
        => fieldDeclaration.Declaration.Variables.FirstOrDefault() is { } variable
            ? context.SemanticModel.GetDeclaredSymbol(variable) as IFieldSymbol
            : null;

    /// <summary>
    /// The field (its first variable: the attributes are on each) or the property a member declaration declares, when it
    /// has attributes; for the checks of the attributes that go with [ObservableProperty]. A member without attributes is
    /// not bound.
    /// </summary>
    private static ISymbol? GetAttributedFieldOrProperty(
        DeclarationContext context,
        MemberDeclarationSyntax member,
        CancellationToken cancellationToken)
        => member switch
        {
            FieldDeclarationSyntax { AttributeLists.Count: > 0, Declaration.Variables: { Count: > 0 } variables }
                => context.SemanticModel.GetDeclaredSymbol(variables[0], cancellationToken),
            PropertyDeclarationSyntax { AttributeLists.Count: > 0 } propertyDeclaration
                => context.SemanticModel.GetDeclaredSymbol(propertyDeclaration, cancellationToken),
            _ => null,
        };

    private static ITypeSymbol GetMemberType(ISymbol memberSymbol)
        => memberSymbol is IPropertySymbol propertySymbol
            ? propertySymbol.Type
            : ((IFieldSymbol)memberSymbol).Type;

    /// <summary>
    /// The member's [ObservableProperty] attributes that name the option, as written; null for none. Most name none,
    /// and then neither the class is looked at nor anything allocated: this runs for each member on every edit.
    /// </summary>
    private static List<AttributeData>? GetObservablePropertyAttributesNaming(
        ISymbol memberSymbol,
        string option)
    {
        List<AttributeData>? attributes = null;

        foreach (var attribute in memberSymbol.GetAttributes())
        {
            if (attribute.ApplicationSyntaxReference?.GetSyntax() is AttributeSyntax { ArgumentList: { } argumentList } &&
                NamesOption(argumentList, option) &&
                attribute.IsAttribute(AttributeMetadataNames.ObservableProperty))
            {
                attributes ??= [];
                attributes.Add(attribute);
            }
        }

        return attributes;
    }

    private static bool NamesOption(
        AttributeArgumentListSyntax argumentList,
        string option)
    {
        foreach (var argument in argumentList.Arguments)
        {
            if (argument.NameEquals?.Name.Identifier.Text == option)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// AtcXamlToolkit0013 at each 'option = true' argument of the attributes: the option has no effect.
    /// </summary>
    private static List<Diagnostic>? GetIgnoredTrueOptionDiagnostics(
        DeclarationContext context,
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

    /// <summary>
    /// A class or a record class with [INotifyPropertyChanged]. On a struct or a record struct,
    /// the compiler reports the attribute itself.
    /// </summary>
    private static SyntaxNode? GetINotifyPropertyChangedDeclaration(
        SyntaxNode syntaxNode)
        => syntaxNode switch
        {
            ClassDeclarationSyntax => syntaxNode,
            RecordDeclarationSyntax recordDeclaration when !recordDeclaration.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) => syntaxNode,
            _ => null,
        };

    private static Diagnostic? GetINotifyPropertyChangedNotAppliedDiagnostic(
        DeclarationContext context,
        CancellationToken cancellationToken)
    {
        var typeDeclaration = (TypeDeclarationSyntax)context.Node;

        // Reported once per class: at the first declaration that carries the attribute.
        if (context.SemanticModel.GetDeclaredSymbol(typeDeclaration, cancellationToken) is not { } classSymbol ||
            ViewModelGeneratorHelper.GetINotifyPropertyChangedNotApplied(classSymbol) is not { } notApplied ||
            !context.IsFirstFoundDeclarationOf(classSymbol))
        {
            return null;
        }

        var attribute = classSymbol
            .GetAttributes()
            .Where(x => x.IsAttribute(AttributeMetadataNames.INotifyPropertyChanged))
            .Select(x => x.GetSyntaxIn(typeDeclaration, cancellationToken))
            .FirstOrDefault(x => x is not null);

        if (attribute is null)
        {
            return null;
        }

        return DiagnosticFactory.CreateINotifyPropertyChangedNotApplied(
            classSymbol.Name,
            notApplied.Reason,
            attribute.GetLocation());
    }

    private static Diagnostic? GetMissingPartialDiagnostic(
        DeclarationContext context,
        CancellationToken cancellationToken)
    {
        var classDeclaration = (ClassDeclarationSyntax)context.Node;

        // A property template need not be partial; what it carries besides its fields is
        // reported as AtcXamlToolkit0020. A class with a framework-element attribute is reported by
        // FrameworkElementGenerator, so a class with both kinds of attributes is reported once.
        // [NotifyDataErrorInfo] on the class adds nothing to it: the members it validates are generated
        // where they are declared, in the class or in a derived class.
        if (context.SemanticModel.GetDeclaredSymbol(classDeclaration, cancellationToken) is { } classSymbol &&
            (PropertyTemplateInspector.IsTemplate(classSymbol) ||
             classSymbol.HasFrameworkElementAttribute() ||
             !CarriesAnAttributeThatNeedsPartial(classSymbol, context.AttributeMetadataNames)))
        {
            return null;
        }

        return DiagnosticFactory.CreateMissingPartialKeyword(
            classDeclaration.Identifier.Text,
            classDeclaration.Identifier.GetLocation());
    }

    private static bool CarriesAnAttributeThatNeedsPartial(
        INamedTypeSymbol classSymbol,
        ImmutableArray<string> attributeMetadataNames)
    {
        foreach (var symbol in GeneratorPipelineHelper.GetClassAndMembers(classSymbol))
        {
            foreach (var attribute in symbol.GetAttributes())
            {
                if (GeneratorPipelineHelper.IsOneOf(attribute, attributeMetadataNames) &&
                    !(symbol is INamedTypeSymbol && attribute.IsAttribute(AttributeMetadataNames.NotifyDataErrorInfo)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static List<Diagnostic>? GetObservablePropertyFieldDiagnostics(
        DeclarationContext context,
        IFieldSymbol? fieldSymbol,
        CancellationToken cancellationToken)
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

            if (GetClassThatCannotRaisePropertyChanged(context.SemanticModel.GetDeclaredSymbol(variable, cancellationToken), cancellationToken) is { } className)
            {
                diagnostics ??= [];
                diagnostics.Add(DiagnosticFactory.CreateObservablePropertyWithoutNotification(
                    fieldName,
                    className,
                    variable.Identifier.GetLocation()));
            }
        }

        if (fieldSymbol is not null &&
            GetIgnoredOptionDiagnostics(context, fieldSymbol) is { } ignoredOptionDiagnostics)
        {
            diagnostics ??= [];
            diagnostics.AddRange(ignoredOptionDiagnostics);
        }

        return diagnostics;
    }

    /// <summary>
    /// [ObservableProperty] on a property: AtcXamlToolkit0030 for a property the generator cannot implement and
    /// AtcXamlToolkit0031 for a partial property in a file before C# 14, which get nothing more; then, as for a field,
    /// AtcXamlToolkit0014 for a class that cannot raise PropertyChanged and AtcXamlToolkit0013 for an option with no
    /// effect, among them the ones a partial property declares itself.
    /// </summary>
    private static List<Diagnostic>? GetObservablePropertyPropertyDiagnostics(
        DeclarationContext context,
        IPropertySymbol propertySymbol,
        CancellationToken cancellationToken)
    {
        var declaration = (BasePropertyDeclarationSyntax)context.Node;
        var location = declaration is IndexerDeclarationSyntax indexerDeclaration
            ? indexerDeclaration.ThisKeyword.GetLocation()
            : ((PropertyDeclarationSyntax)declaration).Identifier.GetLocation();

        if (GetNotImplementableReason(propertySymbol) is { } reason)
        {
            return [DiagnosticFactory.CreatePartialPropertyNotImplementable(propertySymbol.Name, NameConstants.ObservableProperty, reason, location)];
        }

        if (propertySymbol.GetDeclarationThatCanUseFieldKeyword() is null)
        {
            return [DiagnosticFactory.CreatePartialPropertyNeedsCSharp14(propertySymbol.Name, NameConstants.ObservableProperty, location)];
        }

        List<Diagnostic>? diagnostics = GetClassThatCannotRaisePropertyChanged(propertySymbol, cancellationToken) is { } className
            ? [DiagnosticFactory.CreateObservablePropertyWithoutNotification(propertySymbol.Name, className, location)]
            : null;

        if (GetIgnoredOptionDiagnostics(context, propertySymbol) is { } ignoredOptionDiagnostics)
        {
            diagnostics ??= [];
            diagnostics.AddRange(ignoredOptionDiagnostics);
        }

        if (GetIgnoredPartialPropertyOptionDiagnostics(context, propertySymbol) is { } ignoredPartialPropertyOptionDiagnostics)
        {
            diagnostics ??= [];
            diagnostics.AddRange(ignoredPartialPropertyOptionDiagnostics);
        }

        return diagnostics;
    }

    /// <summary>
    /// [ObservableProperty] on a field or property: beside a framework-element property attribute it is reported alone,
    /// else a field and a property have checks of their own. The member is bound once, here.
    /// </summary>
    private static List<Diagnostic>? GetObservablePropertyMemberDiagnostics(
        DeclarationContext context,
        CancellationToken cancellationToken)
    {
        var memberSymbol = context.Node is FieldDeclarationSyntax fieldDeclaration
            ? GetFieldSymbol(context, fieldDeclaration)
            : context.SemanticModel.GetDeclaredSymbol(context.Node, cancellationToken);

        if (memberSymbol is not null &&
            GetObservablePropertyBesideFrameworkElementProperty(memberSymbol, cancellationToken) is { } besideDiagnostic)
        {
            return [besideDiagnostic];
        }

        return memberSymbol switch
        {
            IPropertySymbol propertySymbol => GetObservablePropertyPropertyDiagnostics(context, propertySymbol, cancellationToken),
            _ when context.Node is FieldDeclarationSyntax => GetObservablePropertyFieldDiagnostics(context, memberSymbol as IFieldSymbol, cancellationToken),
            _ => null,
        };
    }

    /// <summary>
    /// [ObservableProperty] beside [DependencyProperty], [StyledProperty] or [AttachedProperty] (AtcXamlToolkit0013):
    /// FrameworkElementGenerator generates the member, and the property system notifies its changes. It is the only
    /// diagnostic of the member here; FrameworkElementDiagnosticHelper reports what that generator leaves out.
    /// </summary>
    private static Diagnostic? GetObservablePropertyBesideFrameworkElementProperty(
        ISymbol memberSymbol,
        CancellationToken cancellationToken)
    {
        if (ViewModelGeneratorHelper.GetFrameworkElementPropertyAttributeName(memberSymbol) is not { } attributeName)
        {
            return null;
        }

        var observablePropertyAttribute = memberSymbol
            .GetAttributes()
            .FirstOrDefault(static x => x.IsAttribute(AttributeMetadataNames.ObservableProperty));

        var kind = attributeName switch
        {
            NameConstants.StyledProperty => "a styled property",
            NameConstants.DirectProperty => "a direct property",
            NameConstants.AttachedProperty => "an attached property",
            _ => "a dependency property",
        };

        return DiagnosticFactory.CreateIgnoredOption(
            $"[{NameConstants.ObservableProperty}]",
            memberSymbol.Name,
            memberSymbol.ContainingType.Name,
            $"[{attributeName}] makes it {kind}, which the property system notifies the changes of. Remove [{NameConstants.ObservableProperty}].",
            observablePropertyAttribute?.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation() ?? memberSymbol.Locations[0]);
    }

    /// <summary>
    /// Why the generator cannot write the implementation of a property; null for a partial property it can implement.
    /// </summary>
    private static string? GetNotImplementableReason(
        IPropertySymbol propertySymbol)
    {
        if (propertySymbol.IsImplementablePartialDefinition())
        {
            return null;
        }

        return propertySymbol switch
        {
            { IsIndexer: true } => "it is an indexer",
            { IsPartialDefinition: false, PartialDefinitionPart: null } => "it is not partial. Declare it 'partial', with a get and a set accessor and no bodies, and the generator writes its implementation",
            { PartialImplementationPart: not null } or { PartialDefinitionPart: not null } => "its implementation is written in the class. Remove the implementation: the generator writes it",
            { IsStatic: true } => "it is static, and an observable property belongs to an instance",
            { RefKind: not RefKind.None } => "it returns a reference",
            { GetMethod: null } => "it has no get accessor",
            { SetMethod: null } => "it has no set accessor. Use 'private set' for a property that only the class changes",
            _ => "its set accessor is 'init', so the value does not change after the object is created",
        };
    }

    /// <summary>
    /// PropertyName, SetterAccessModifier and IsRequired = true on a partial property (AtcXamlToolkit0013): its
    /// declaration gives it its name, the accessibility of its setter and the 'required' modifier.
    /// </summary>
    private static List<Diagnostic>? GetIgnoredPartialPropertyOptionDiagnostics(
        DeclarationContext context,
        IPropertySymbol propertySymbol)
    {
        List<Diagnostic>? diagnostics = null;

        foreach (var attribute in propertySymbol.GetAttributes())
        {
            if (attribute.ApplicationSyntaxReference?.GetSyntax() is not AttributeSyntax { ArgumentList: { } argumentList } ||
                !attribute.IsAttribute(AttributeMetadataNames.ObservableProperty))
            {
                continue;
            }

            foreach (var argument in argumentList.Arguments)
            {
                if (GetIgnoredPartialPropertyOption(context, argument) is not { } ignoredOption)
                {
                    continue;
                }

                diagnostics ??= [];
                diagnostics.Add(
                    DiagnosticFactory.CreateIgnoredOption(
                        ignoredOption.Option,
                        propertySymbol.Name,
                        propertySymbol.ContainingType.Name,
                        ignoredOption.Reason,
                        argument.GetLocation()));
            }
        }

        return diagnostics;
    }

    private static (string Option, string Reason)? GetIgnoredPartialPropertyOption(
        DeclarationContext context,
        AttributeArgumentSyntax argument)
        => argument.NameEquals?.Name.Identifier.Text switch
        {
            null => (NameConstants.PropertyName, "a partial property keeps the name it is declared with"),
            NameConstants.SetterAccessModifier => (NameConstants.SetterAccessModifier, "the setter of a partial property has the accessibility written on its set accessor, such as 'private set'"),
            NameConstants.IsRequired when context.SemanticModel.GetConstantValue(argument.Expression) is { HasValue: true, Value: true }
                => (NameConstants.IsRequired, "a partial property is required when it is declared with the 'required' modifier"),
            _ => null,
        };

    /// <summary>
    /// BroadcastOnChange and UseIsDirty set to true where they have no effect; null for none, the usual case.
    /// </summary>
    private static List<Diagnostic>? GetIgnoredOptionDiagnostics(
        DeclarationContext context,
        ISymbol memberSymbol)
    {
        var broadcastOnChangeDiagnostics = GetIgnoredBroadcastOnChangeDiagnostics(context, memberSymbol);
        var useIsDirtyDiagnostics = GetIgnoredUseIsDirtyDiagnostics(context, memberSymbol);

        if (broadcastOnChangeDiagnostics is null)
        {
            return useIsDirtyDiagnostics;
        }

        if (useIsDirtyDiagnostics is not null)
        {
            broadcastOnChangeDiagnostics.AddRange(useIsDirtyDiagnostics);
        }

        return broadcastOnChangeDiagnostics;
    }

    /// <summary>
    /// The name of the member's class when it is partial (a class that is not is reported on
    /// its own) but has neither a toolkit base class nor [INotifyPropertyChanged] on itself or
    /// a base class, so the generator emits nothing for it.
    /// </summary>
    private static string? GetClassThatCannotRaisePropertyChanged(
        ISymbol? memberSymbol,
        CancellationToken cancellationToken)
    {
        if (memberSymbol is not { ContainingType: { TypeKind: TypeKind.Class } classSymbol } ||
            !classSymbol.DeclaringSyntaxReferences.Any(x => x.GetSyntax(cancellationToken).HasPartialClassDeclaration()) ||
            ViewModelGeneratorHelper.CanRaisePropertyChanged(classSymbol))
        {
            return null;
        }

        return classSymbol.Name;
    }

    private static List<Diagnostic>? GetNotifyPropertyChangedForDiagnostics(
        DeclarationContext context,
        CancellationToken cancellationToken)
        => GetNotifyForReferenceDiagnostics(
            context,
            HasPropertyNamed,
            CollectKnownPropertyNames,
            new NotifyAttribute(AttributeMetadataNames.NotifyPropertyChangedFor, "NotifyPropertyChangedFor"),
            DiagnosticFactory.CreateNotifyPropertyChangedForNonExistentTarget,
            cancellationToken);

    private static List<Diagnostic>? GetNotifyCanExecuteChangedForDiagnostics(
        DeclarationContext context,
        CancellationToken cancellationToken)
        => GetNotifyForReferenceDiagnostics(
            context,
            static (classSymbol, name) => name.EndsWith(NameConstants.Command, StringComparison.Ordinal) &&
                                          HasPropertyNamed(classSymbol, name),
            CollectKnownCommandNames,
            new NotifyAttribute(AttributeMetadataNames.NotifyCanExecuteChangedFor, "NotifyCanExecuteChangedFor"),
            DiagnosticFactory.CreateNotifyCanExecuteChangedForNonExistentTarget,
            cancellationToken);

    /// <summary>
    /// The metadata name of a [NotifyXxxFor] attribute, and its name as written without the suffix.
    /// </summary>
    private readonly record struct NotifyAttribute(
        string MetadataName,
        string Name);

    /// <summary>
    /// Shared core for the <c>[NotifyPropertyChangedFor("X")]</c> and
    /// <c>[NotifyCanExecuteChangedFor("X")]</c> diagnostic transforms — they have identical
    /// shape (build a known-name set, walk fields and properties, validate per-argument string
    /// references) and only differ in the attribute, the known-name source, and the diagnostic
    /// factory. The attribute on a member without <c>[ObservableProperty]</c> is
    /// AtcXamlToolkit0032 instead: nothing reads its names.
    /// </summary>
    [SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK — single-pass diagnostic emission across all NotifyXxxFor members.")]
    private static List<Diagnostic>? GetNotifyForReferenceDiagnostics(
        DeclarationContext context,
        Func<INamedTypeSymbol, string, bool> isDeclaredName,
        Func<INamedTypeSymbol, HashSet<string>> collectKnownNames,
        NotifyAttribute notifyAttribute,
        Func<string, string, Location, Diagnostic> diagnosticFactory,
        CancellationToken cancellationToken)
    {
        var classDeclaration = (ClassDeclarationSyntax)context.Node;
        var classSymbol = context.SemanticModel.GetDeclaredSymbol(classDeclaration, cancellationToken);
        if (classSymbol is null)
        {
            return null;
        }

        HashSet<string>? knownNames = null;
        List<Diagnostic>? diagnostics = null;

        foreach (var member in classDeclaration.Members)
        {
            // The member's attributes are bound once per compilation, and the generators bind them anyway.
            if (GetAttributedFieldOrProperty(context, member, cancellationToken) is not { } memberSymbol)
            {
                continue;
            }

            foreach (var attributeData in memberSymbol.GetAttributes())
            {
                if (!attributeData.IsAttribute(notifyAttribute.MetadataName) ||
                    attributeData.GetSyntaxIn(member, cancellationToken) is not { } attributeSyntax)
                {
                    continue;
                }

                if (!ViewModelGeneratorHelper.HasObservablePropertyAttribute(memberSymbol))
                {
                    diagnostics ??= [];
                    diagnostics.Add(DiagnosticFactory.CreateNotifyAttributeWithoutObservableProperty(
                        notifyAttribute.Name,
                        memberSymbol.Name,
                        ViewModelGeneratorHelper.GetFrameworkElementPropertyAttributeName(memberSymbol),
                        attributeSyntax.GetLocation()));
                    continue;
                }

                if (attributeSyntax.ArgumentList is not { } argumentList)
                {
                    continue;
                }

                foreach (var argument in argumentList.Arguments)
                {
                    // Most names are of a property declared by hand, found without collecting every known name.
                    if (ViewModelGeneratorHelper.ExtractAttributeStringArgument(argument) is not { } referencedName ||
                        isDeclaredName(classSymbol, referencedName) ||
                        (knownNames ??= collectKnownNames(classSymbol)).Contains(referencedName))
                    {
                        continue;
                    }

                    diagnostics ??= [];
                    diagnostics.Add(diagnosticFactory(memberSymbol.Name, referencedName, argument.GetLocation()));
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
                ViewModelGeneratorHelper.HasObservablePropertyAttribute(fieldSymbol))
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

    /// <summary>
    /// A property of the name, declared in the class or a base class: one of the known names.
    /// </summary>
    private static bool HasPropertyNamed(
        INamedTypeSymbol classSymbol,
        string name)
    {
        for (var type = classSymbol;
             type is not null;
             type = type.BaseType)
        {
            if (type.GetMembers(name).Any(static member => member is IPropertySymbol))
            {
                return true;
            }
        }

        return false;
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

    [SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK — single-pass diagnostic emission across all [ComputedProperty] members.")]
    private static List<Diagnostic>? GetComputedPropertyDiagnostics(
        DeclarationContext context,
        CancellationToken cancellationToken)
    {
        var classDeclaration = (ClassDeclarationSyntax)context.Node;
        var classSymbol = context.SemanticModel.GetDeclaredSymbol(classDeclaration, cancellationToken);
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
                ViewModelGeneratorHelper.HasObservablePropertyAttribute(fieldSymbol))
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
                HasComputedPropertyAttribute(propertyDeclaration, context.SemanticModel, cancellationToken))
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
        PropertyDeclarationSyntax propertyDeclaration,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
        => propertyDeclaration.AttributeLists.Count > 0 &&
           semanticModel.GetDeclaredSymbol(propertyDeclaration, cancellationToken) is { } propertySymbol &&
           propertySymbol
               .GetAttributes()
               .Any(x => x.IsAttribute(AttributeMetadataNames.ComputedProperty));

    private static bool HasComputedPropertyDependency(
        PropertyDeclarationSyntax propertyDeclaration,
        HashSet<string> knownPropertyNames)
        => GetGetterIdentifiers(propertyDeclaration).Any(knownPropertyNames.Contains);

    /// <summary>
    /// Mirror ComputedPropertyInspector.AnalyzePropertyDependencies — the IdentifierName
    /// references of the getter (expression body or `get { ... }`).
    /// </summary>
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

    /// <summary>
    /// The generated properties of base classes that the getter reads on this object. A name after
    /// a dot or ?. is a member of another object, unless it follows this or base; a name in nameof
    /// is not read. A property generated from a field is not in the compilation yet, so a name that
    /// resolves to a symbol (a local, a parameter, a member of another type) is something else,
    /// unless it is the [ObservableProperty] partial property itself, which is declared.
    /// </summary>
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
            .Where(x => semanticModel.GetSymbolInfo(x).Symbol switch
            {
                null => true,
                IPropertySymbol { IsPartialDefinition: true } propertySymbol => ViewModelGeneratorHelper.HasObservablePropertyAttribute(propertySymbol),
                _ => false,
            })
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

    /// <summary>
    /// The properties generated from [ObservableProperty] fields of the base classes declared in
    /// this project, and the [ObservableProperty] partial properties implemented there, by the name
    /// of the class that declares the member. A property the class has itself hides one of the same name.
    /// </summary>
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

            foreach (var member in type.GetMembers())
            {
                // The property generated from an [ObservableProperty] field, or implemented for a partial property.
                var name = member switch
                {
                    IFieldSymbol fieldSymbol when ViewModelGeneratorHelper.HasObservablePropertyAttribute(fieldSymbol)
                        => ViewModelGeneratorHelper.GetGeneratedPropertyName(fieldSymbol),
                    IPropertySymbol { IsPartialDefinition: true } propertySymbol when ViewModelGeneratorHelper.HasObservablePropertyAttribute(propertySymbol)
                        => propertySymbol.Name,
                    _ => null,
                };

                if (name is not null && !ownPropertyNames.Contains(name) && !result.ContainsKey(name))
                {
                    result[name] = type.Name;
                }
            }
        }

        return result;
    }

    /// <summary>
    /// [NotifyDataErrorInfo] on a member without [ObservableProperty] (AtcXamlToolkit0032), and on an
    /// [ObservableProperty] member of a class without ValidateProperty (AtcXamlToolkit0009).
    /// </summary>
    [SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK — single-pass diagnostic emission across all members with [NotifyDataErrorInfo].")]
    private static List<Diagnostic>? GetNotifyDataErrorInfoDiagnostics(
        DeclarationContext context,
        CancellationToken cancellationToken)
    {
        var classDeclaration = (ClassDeclarationSyntax)context.Node;
        var classSymbol = context.SemanticModel.GetDeclaredSymbol(classDeclaration, cancellationToken);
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
        var canValidate = ViewModelGeneratorHelper.CanValidate(classSymbol);

        List<Diagnostic>? diagnostics = null;

        // On the class, the attribute validates the members with a validation attribute; in a class that cannot
        // validate it does nothing, so it is reported once, where this declaration of the class carries it.
        if (!canValidate &&
            classSymbol
                .GetAttributes()
                .FirstOrDefault(x => x.IsAttribute(AttributeMetadataNames.NotifyDataErrorInfo))?
                .GetSyntaxIn(classDeclaration, cancellationToken) is { } classAttributeSyntax)
        {
            diagnostics = [];
            diagnostics.Add(DiagnosticFactory.CreateClassNotifyDataErrorInfoRequiresObservableValidator(
                classSymbol.Name,
                classAttributeSyntax.GetLocation()));
        }

        foreach (var member in classDeclaration.Members)
        {
            if (GetAttributedFieldOrProperty(context, member, cancellationToken) is not { } memberSymbol ||
                memberSymbol
                    .GetAttributes()
                    .FirstOrDefault(x => x.IsAttribute(AttributeMetadataNames.NotifyDataErrorInfo))?
                    .GetSyntaxIn(member, cancellationToken) is not { } attributeSyntax)
            {
                continue;
            }

            if (!ViewModelGeneratorHelper.HasObservablePropertyAttribute(memberSymbol))
            {
                diagnostics ??= [];
                diagnostics.Add(DiagnosticFactory.CreateNotifyAttributeWithoutObservableProperty(
                    "NotifyDataErrorInfo",
                    memberSymbol.Name,
                    ViewModelGeneratorHelper.GetFrameworkElementPropertyAttributeName(memberSymbol),
                    attributeSyntax.GetLocation()));
                continue;
            }

            if (canValidate)
            {
                continue;
            }

            if (member is PropertyDeclarationSyntax propertyDeclaration)
            {
                diagnostics ??= [];
                diagnostics.Add(DiagnosticFactory.CreateNotifyDataErrorInfoRequiresObservableValidator(
                    propertyDeclaration.Identifier.Text,
                    classSymbol.Name,
                    propertyDeclaration.Identifier.GetLocation()));
                continue;
            }

            foreach (var variable in ((FieldDeclarationSyntax)member).Declaration.Variables)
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
}