// ReSharper disable ForeachCanBeConvertedToQueryUsingAnotherGetEnumerator
namespace Atc.XamlToolkit.SourceGenerators.Generators.Helpers;

/// <summary>
/// Predicate, transform, and diagnostic-pipeline helpers for <see cref="FrameworkElementGenerator"/>.
/// Lives apart from the generator class so the generator only carries the main flow
/// (Initialize / Execute).
/// </summary>
internal static class FrameworkElementGeneratorHelper
{
    /// <summary>
    /// Determines if a given syntax node is a valid target for code generation (predicate phase).
    /// </summary>
    /// <param name="syntaxNode">The syntax node to check.</param>
    /// <returns>True if the node is a valid target; otherwise, false.</returns>
    /// <remarks>
    /// Performs early filtering to optimize performance by checking:
    /// <list type="bullet">
    /// <item><description>The node is a partial class declaration (required for source generation)</description></item>
    /// <item><description>The class name ends with "Attach", "Behavior", or "Helper" (common patterns), OR</description></item>
    /// <item><description>The class contains fields, properties, or methods that might have framework element attributes</description></item>
    /// <item><description>The class has attribute lists that might contain DependencyProperty, AttachedProperty, StyledProperty, RoutedEvent, or RelayCommand attributes</description></item>
    /// </list>
    /// Semantic analysis (in <see cref="GetSemanticTarget"/>) then checks for fields/properties with
    /// AttachedProperty, DependencyProperty, RoutedEvent, or methods with RelayCommand.
    /// </remarks>
    public static bool IsSyntaxTarget(SyntaxNode syntaxNode)
    {
        if (syntaxNode is not ClassDeclarationSyntax classDeclaration)
        {
            return false;
        }

        // Must be partial (required for source generation)
        if (!classDeclaration.Modifiers.Any(m => m.IsKind(SyntaxKind.PartialKeyword)))
        {
            return false;
        }

        // A file-local type cannot have a partial declaration in a generated file
        if (classDeclaration.Modifiers.Any(m => m.Text == "file"))
        {
            return false;
        }

        // Quick check: class names ending with common patterns
        var className = classDeclaration.Identifier.Text;
        if (className.EndsWith(NameConstants.Attach, StringComparison.Ordinal) ||
            className.EndsWith(NameConstants.Behavior, StringComparison.Ordinal) ||
            className.EndsWith(NameConstants.Helper, StringComparison.Ordinal))
        {
            return true;
        }

        // Check if class itself has framework element attributes (like [DependencyProperty<T>])
        if (classDeclaration.AttributeLists.Count > 0 && HasRelevantAttribute(classDeclaration.AttributeLists))
        {
            return true;
        }

        // Check if class has any members with attributes
        // This filters out empty partial classes or those without any attributed members
        return classDeclaration.Members.Any(member => member switch
        {
            // Fields with attributes (for DependencyProperty, AttachedProperty, StyledProperty)
            FieldDeclarationSyntax { AttributeLists.Count: > 0 } field =>
                HasRelevantAttribute(field.AttributeLists),

            // Properties with attributes (for DependencyProperty, AttachedProperty, StyledProperty)
            PropertyDeclarationSyntax { AttributeLists.Count: > 0 } property =>
                HasRelevantAttribute(property.AttributeLists),

            // Methods with attributes (for RelayCommand, event handlers, callbacks)
            MethodDeclarationSyntax { AttributeLists.Count: > 0 } method =>
                HasRelevantAttribute(method.AttributeLists),

            _ => false,
        });
    }

    /// <summary>
    /// Extracts the semantic target for code generation (transform phase).
    /// </summary>
    /// <param name="context">The generator syntax context.</param>
    /// <param name="cancellationToken">The token the generator driver cancels when the run is no longer needed.</param>
    /// <returns>A <see cref="FrameworkElementToGenerate"/> object if valid; otherwise, null.</returns>
    /// <remarks>
    /// Uses <c>HasAnythingAroundFrameworkElement</c> to ensure the element inherits from a valid
    /// base class or follows a recognized naming convention.
    ///
    /// Valid base classes or naming conventions are:
    /// <list type="bullet">
    /// <item><description>UserControl</description></item>
    /// <item><description>DependencyObject</description></item>
    /// <item><description>FrameworkElement</description></item>
    /// <item><description>Class name ending with "Attach"</description></item>
    /// <item><description>Class name ending with "Behavior"</description></item>
    /// <item><description>Class name ending with "Helper"</description></item>
    /// </list>
    /// </remarks>
    [SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK.")]
    public static FrameworkElementToGenerate? GetSemanticTarget(
        GeneratorSyntaxContext context,
        CancellationToken cancellationToken)
    {
        var classDeclarationSyntax = (ClassDeclarationSyntax)context.Node;
        var classSymbol = context.SemanticModel.GetDeclaredSymbol(classDeclarationSyntax, cancellationToken);

        if (classSymbol is null)
        {
            return null;
        }

        // Only the first declaration that qualifies does the full semantic analysis.
        if (classSymbol.HasEarlierQualifyingDeclaration(classDeclarationSyntax, IsSyntaxTarget))
        {
            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();

        // A property template only declares members for other classes; it gets no code itself.
        if (PropertyTemplateInspector.IsTemplate(classSymbol) ||
            !classSymbol.HasAnythingAroundFrameworkElement())
        {
            return null;
        }

        var allAttachedProperties = new List<AttachedPropertyToGenerate>();
        var allDependencyProperties = new List<DependencyPropertyToGenerate>();
        var allRoutedEvents = new List<RoutedEventToGenerate>();
        var allRelayCommands = new List<RelayCommandToGenerate>();
        var isStatic = false;
        var duplicateMembers = new List<DuplicateMemberToReport>();
        var duplicateCommands = new List<DuplicateCommandToReport>();

        var xamlPlatform = context.SemanticModel.Compilation.GetXamlPlatform();

        // The symbol covers every partial declaration of the class, so one inspection is enough.
        var unusableTemplates = new List<UnusableTemplateToReport>();
        var documentationValues = new Dictionary<string, string[]>(StringComparer.Ordinal);
        var ignoredTemplateOptions = new List<IgnoredOptionToReport>();
        var templateMembers = PropertyTemplateInspector.GetTemplateMembers(classSymbol, unusableTemplates, documentationValues, ignoredTemplateOptions);

        var result = FrameworkElementInspector.Inspect(context.SemanticModel.Compilation, xamlPlatform, classSymbol, templateMembers, cancellationToken);

        if (result.FoundAnythingToGenerate)
        {
            result.ApplyCommandsAndPropertiesAndEvents(
                allAttachedProperties,
                allDependencyProperties,
                allRoutedEvents,
                allRelayCommands);

            isStatic = result.IsStatic;
            duplicateMembers = result.DuplicateMembers;
            duplicateCommands = result.DuplicateCommands;
        }

        // Without any command types there are no commands to generate (AtcXamlToolkit0026); a project
        // without a platform package gets the portable ones of the core package.
        if (context.SemanticModel.Compilation.LacksRelayCommandTypes())
        {
            allRelayCommands.Clear();
        }

        // The documentation of a template's fields can have placeholders for what the class is about
        for (var i = 0; i < allAttachedProperties.Count; i++)
        {
            if (documentationValues.TryGetValue(allAttachedProperties[i].Name, out var values))
            {
                allAttachedProperties[i] = allAttachedProperties[i] with { DocumentationComments = PropertyTemplateInspector.FillPlaceholders(allAttachedProperties[i].DocumentationComments, values) };
            }
        }

        for (var i = 0; i < allDependencyProperties.Count; i++)
        {
            if (documentationValues.TryGetValue(allDependencyProperties[i].Name, out var values))
            {
                allDependencyProperties[i] = allDependencyProperties[i] with { DocumentationComments = PropertyTemplateInspector.FillPlaceholders(allDependencyProperties[i].DocumentationComments, values) };
            }
        }

        for (var i = 0; i < allRoutedEvents.Count; i++)
        {
            if (documentationValues.TryGetValue(allRoutedEvents[i].Name, out var values))
            {
                allRoutedEvents[i] = allRoutedEvents[i] with { DocumentationComments = PropertyTemplateInspector.FillPlaceholders(allRoutedEvents[i].DocumentationComments, values) };
            }
        }

        // The commands of a view model class are emitted by ViewModelGenerator
        // (or by ObservableDtoViewModelGenerator), even when the class is named like a helper.
        if (allRelayCommands.Count > 0 &&
            ViewModelGeneratorHelper.CanRaisePropertyChanged(classSymbol))
        {
            allRelayCommands.Clear();
            duplicateCommands.Clear();
        }

        cancellationToken.ThrowIfCancellationRequested();

        var defaultStyleKey = GetDefaultStyleKey(xamlPlatform, classSymbol);
        var templateParts = TemplatePartInspector.Inspect(classSymbol);

        if (allAttachedProperties.Count == 0 &&
            allDependencyProperties.Count == 0 &&
            allRoutedEvents.Count == 0 &&
            allRelayCommands.Count == 0 &&
            defaultStyleKey is null &&
            templateParts.Count == 0 &&
            unusableTemplates.Count == 0 &&
            ignoredTemplateOptions.Count == 0)
        {
            return null;
        }

        return new FrameworkElementToGenerate(
            XamlPlatform: xamlPlatform,
            NamespaceName: classSymbol.GetNamespaceName(),
            ClassName: classSymbol.Name,
            ClassAccessModifier: classSymbol.GetAccessModifier(),
            IsStatic: isStatic,
            AttachedPropertiesToGenerate: new EquatableArray<AttachedPropertyToGenerate>(allAttachedProperties.ToArray()),
            DependencyPropertiesToGenerate: new EquatableArray<DependencyPropertyToGenerate>(allDependencyProperties.ToArray()),
            RoutedEventsToGenerate: new EquatableArray<RoutedEventToGenerate>(allRoutedEvents.ToArray()),
            RelayCommandsToGenerate: new EquatableArray<RelayCommandToGenerate>(allRelayCommands.ToArray()))
        {
            TypeParameterList = classSymbol.GetTypeParameterList(),
            ContainingTypeDeclarations = classSymbol.GetContainingTypeDeclarations(),
            HintName = classSymbol.GetHintName(),
            DefaultStyleKey = defaultStyleKey,
            UsesPortableRelayCommands = context.SemanticModel.Compilation.UsesPortableRelayCommands(),
            HasOwnStaticConstructor = classSymbol.StaticConstructors.Any(x => !x.IsImplicitlyDeclared),
            TakenSubscriptionFieldNames = GetTakenSubscriptionFieldNames(xamlPlatform, classSymbol, allAttachedProperties, allDependencyProperties),
            TemplatePartsToGenerate = new EquatableArray<TemplatePartToGenerate>(templateParts.ToArray()),
            UnusablePropertyTemplates = new EquatableArray<UnusableTemplateToReport>(unusableTemplates.ToArray()),
            DuplicateMembers = new EquatableArray<DuplicateMemberToReport>(duplicateMembers.ToArray()),
            DuplicateCommands = new EquatableArray<DuplicateCommandToReport>(duplicateCommands.ToArray()),
            IgnoredTemplateOptions = new EquatableArray<IgnoredOptionToReport>(ignoredTemplateOptions.ToArray()),
            ClassAttributes = new EquatableArray<string>(
                TemplatePartInspector.GetClassAttributes(xamlPlatform, classSymbol, templateParts).ToArray()),
        };
    }

    // The names a generated subscription field must not take: those that contain its suffix among
    // the members of the class and the members of its base classes it can use. Only Avalonia
    // generates such a field, for a property with a changed handler.
    private static EquatableArray<string> GetTakenSubscriptionFieldNames(
        XamlPlatform xamlPlatform,
        INamedTypeSymbol classSymbol,
        List<AttachedPropertyToGenerate> attachedProperties,
        List<DependencyPropertyToGenerate> dependencyProperties)
    {
        if (xamlPlatform != XamlPlatform.Avalonia ||
            (!attachedProperties.Exists(static x => !string.IsNullOrEmpty(x.PropertyChangedCallback)) &&
             !dependencyProperties.Exists(static x => !string.IsNullOrEmpty(x.PropertyChangedCallback))))
        {
            return EquatableArray<string>.Empty;
        }

        var names = new SortedSet<string>(StringComparer.Ordinal);
        AddSubscriptionNames(names, classSymbol.GetMembers().Where(static x => !x.IsImplicitlyDeclared));

        for (var baseType = classSymbol.BaseType; baseType is not null; baseType = baseType.BaseType)
        {
            AddSubscriptionNames(names, baseType.GetMembers().Where(x => x.IsVisibleToDerivedClass(classSymbol.ContainingAssembly)));
        }

        return new EquatableArray<string>(names.ToArray());
    }

    private static void AddSubscriptionNames(
        SortedSet<string> names,
        IEnumerable<ISymbol> members)
    {
        foreach (var member in members)
        {
            if (member.Name.IndexOf(FrameworkElementBuilder.SubscriptionFieldSuffix, StringComparison.Ordinal) >= 0)
            {
                names.Add(member.Name);
            }
        }
    }

    // Reads [DefaultStyleKey] from the class. WinUI sets the style key in the instance
    // constructor, which generated code cannot add to, so the attribute only exists for
    // WPF and Avalonia.
    private static DefaultStyleKeyToGenerate? GetDefaultStyleKey(
        XamlPlatform xamlPlatform,
        INamedTypeSymbol classSymbol)
    {
        if (xamlPlatform == XamlPlatform.WinUI)
        {
            return null;
        }

        var attribute = classSymbol
            .GetAttributes()
            .FirstOrDefault(x => x.GetToolkitAttributeName()
                is NameConstants.DefaultStyleKeyAttribute
                or NameConstants.DefaultStyleKey);

        if (attribute is null)
        {
            return null;
        }

        string? styleTypeName = null;
        var requiredNamespaces = new HashSet<string>(StringComparer.Ordinal);

        if (attribute.ConstructorArguments.Length == 1 &&
            attribute.ConstructorArguments[0].Value is ITypeSymbol styleType)
        {
            styleTypeName = styleType.ToFullyQualifiedTypeName();
            styleType.AddRequiredNamespacesTo(requiredNamespaces);
        }
        else if (attribute.ApplicationSyntaxReference?.GetSyntax() is AttributeSyntax { ArgumentList.Arguments: { Count: > 0 } arguments } &&
                 arguments[0].Expression is TypeOfExpressionSyntax typeOfExpression)
        {
            // The attribute class cannot be resolved, so only the text as written is known.
            styleTypeName = typeOfExpression.Type.ToString();
        }

        var ownStaticConstructor = classSymbol.StaticConstructors.FirstOrDefault(x => !x.IsImplicitlyDeclared);

        var callsOverride = ownStaticConstructor is not null &&
                            ownStaticConstructor.DeclaringSyntaxReferences.Any(reference => reference
                                .GetSyntax()
                                .DescendantNodes()
                                .OfType<InvocationExpressionSyntax>()
                                .Any(invocation => invocation.Expression is IdentifierNameSyntax { Identifier.ValueText: NameConstants.OverrideDefaultStyleKey }));

        return new DefaultStyleKeyToGenerate(
            styleTypeName,
            new EquatableArray<string>(requiredNamespaces.OrderBy(x => x, StringComparer.Ordinal).ToArray()),
            HasOwnStaticConstructor: ownStaticConstructor is not null,
            OwnStaticConstructorCallsOverride: callsOverride)
        {
            // Only a method is generated then, and unless the constructor calls it, the style
            // key is never overridden.
            OverrideNotCalledLocation = xamlPlatform == XamlPlatform.Wpf && ownStaticConstructor is not null && !callsOverride
                ? DiagnosticLocation.From(ownStaticConstructor.Locations[0])
                : null,
        };
    }

    /// <summary>
    /// Registers the <c>AtcXamlToolkit0002</c> diagnostic for a class that carries a
    /// framework-element attribute but is not declared partial. The generator cannot add
    /// members to such a class, and without the diagnostic nothing says why nothing is generated.
    /// </summary>
    /// <param name="context">The initialization context.</param>
    public static void RegisterMissingPartialDiagnostic(
        IncrementalGeneratorInitializationContext context)
    {
        var missingPartialClasses = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (syntaxNode, _) =>
                    syntaxNode is ClassDeclarationSyntax classDeclaration &&
                    !classDeclaration.Modifiers.Any(m => m.IsKind(SyntaxKind.PartialKeyword)) &&
                    (classDeclaration.AttributeLists.Count > 0 ||
                     classDeclaration.Members.Any(m => m.AttributeLists.Count > 0)),
                transform: static (ctx, _) => GetMissingPartialDiagnostic(ctx))
            .Where(static diagnostic => diagnostic is not null)
            .WithTrackingName("FrameworkElementGenerator.MissingPartialDiagnostic");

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

    private static Diagnostic? GetMissingPartialDiagnostic(
        GeneratorSyntaxContext context)
    {
        var classDeclaration = (ClassDeclarationSyntax)context.Node;

        // A property template only declares members for other classes, so it need not be partial.
        if (context.SemanticModel.GetDeclaredSymbol(classDeclaration) is not { } classSymbol ||
            PropertyTemplateInspector.IsTemplate(classSymbol) ||
            !classSymbol.HasFrameworkElementAttribute())
        {
            return null;
        }

        return DiagnosticFactory.CreateMissingPartialKeywordOnFrameworkElement(
            classDeclaration.Identifier.Text,
            classDeclaration.Identifier.GetLocation());
    }

    /// <summary>
    /// Registers the <c>AtcXamlToolkit0010</c> diagnostic pipeline that surfaces a build-time
    /// warning when <c>[RoutedEvent]</c> is detected on a WinUI 3 or Avalonia compilation.
    /// Without this, the generator would silently emit no code — the developer would expect the
    /// routed event to materialize and find nothing, with no build-time clue. WPF supports
    /// RoutedEvent natively; the other platforms have no EventManager equivalent.
    /// </summary>
    /// <param name="context">The incremental generator initialization context.</param>
    public static void RegisterRoutedEventOnNonWpfDiagnostic(
        IncrementalGeneratorInitializationContext context)
    {
        var routedEventCandidates = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (syntaxNode, _) => IsRoutedEventCandidate(syntaxNode),
                transform: static (ctx, _) => GetRoutedEventLocations(ctx))
            .Where(static result => result is not null && result.Locations.Length > 0)
            .WithTrackingName("FrameworkElementGenerator.RoutedEventLocations")
            .Combine(context.CompilationProvider.Select(static (c, _) => c.GetXamlPlatform()))
            .Where(static pair => pair.Right != XamlPlatform.Wpf);

        context.RegisterSourceOutput(
            routedEventCandidates,
            static (spc, pair) =>
            {
                var (candidate, platform) = pair;
                if (candidate is null)
                {
                    return;
                }

                var platformName = platform switch
                {
                    XamlPlatform.WinUI => "WinUI 3",
                    XamlPlatform.Avalonia => "Avalonia",
                    _ => platform.ToString(),
                };

                foreach (var (fieldName, location) in candidate.Locations)
                {
                    spc.ReportDiagnostic(
                        DiagnosticFactory.CreateRoutedEventOnNonWpf(
                            fieldName,
                            platformName,
                            location));
                }
            });
    }

    /// <summary>
    /// Checks if the attribute lists contain any framework element-related attributes.
    /// This performs a fast syntax-only check for attribute names.
    /// </summary>
    /// <remarks>
    /// Platform-specific attributes (checked in the predicate, filtered in transform):
    /// <list type="bullet">
    /// <item><description><b>DependencyProperty</b> - WPF, WinUI (generates DependencyProperty)</description></item>
    /// <item><description><b>AttachedProperty</b> - WPF, WinUI (generates attached DependencyProperty)</description></item>
    /// <item><description><b>StyledProperty</b> - Avalonia only (generates StyledProperty, Avalonia's equivalent to DependencyProperty)</description></item>
    /// <item><description><b>RoutedEvent</b> - WPF only (generates RoutedEvent via EventManager)</description></item>
    /// <item><description><b>RelayCommand</b> - All platforms (generates IRelayCommand)</description></item>
    /// </list>
    /// Note: The predicate accepts all attributes; platform-specific filtering happens in the transform phase
    /// where SemanticModel is available to call GetXamlPlatform().
    /// </remarks>
    private static bool HasRelevantAttribute(
        SyntaxList<AttributeListSyntax> attributeLists)
    {
        foreach (var attributeList in attributeLists)
        {
            foreach (var attribute in attributeList.Attributes)
            {
                // Get the attribute name - for generic attributes like DependencyProperty<T>,
                // we need to check the base identifier name
                var attributeName = attribute.GetSimpleAttributeName();

                // Check for framework element attributes (with or without "Attribute" suffix)
                // Note: We check all attributes here; platform-specific filtering happens in GetSemanticTarget
                if (attributeName is

                    // WPF & WinUI: DependencyProperty for regular and attached properties
                    NameConstants.DependencyProperty or NameConstants.DependencyPropertyAttribute or
                    NameConstants.AttachedProperty or NameConstants.AttachedPropertyAttribute or

                    // Avalonia only: StyledProperty (Avalonia's equivalent to DependencyProperty)
                    NameConstants.StyledProperty or NameConstants.StyledPropertyAttribute or

                    // WPF only: RoutedEvent
                    NameConstants.RoutedEvent or NameConstants.RoutedEventAttribute or

                    // WPF & Avalonia: DefaultStyleKey (class level)
                    NameConstants.DefaultStyleKey or NameConstants.DefaultStyleKeyAttribute or

                    // All platforms: TemplatePartField
                    NameConstants.TemplatePartField or NameConstants.TemplatePartFieldAttribute or

                    // All platforms: a property template applied to the class
                    NameConstants.UseDependencyPropertyTemplate or NameConstants.UseDependencyPropertyTemplateAttribute or

                    // All platforms: RelayCommand
                    NameConstants.RelayCommand or NameConstants.RelayCommandAttribute)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool IsRoutedEventCandidate(SyntaxNode syntaxNode)
    {
        if (syntaxNode is not ClassDeclarationSyntax classDeclaration)
        {
            return false;
        }

        foreach (var member in classDeclaration.Members)
        {
            if (member is not FieldDeclarationSyntax field)
            {
                continue;
            }

            foreach (var attributeList in field.AttributeLists)
            {
                foreach (var attribute in attributeList.Attributes)
                {
                    var attributeName = attribute.GetSimpleAttributeName();

                    if (attributeName is NameConstants.RoutedEvent or NameConstants.RoutedEventAttribute)
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private static RoutedEventLocations? GetRoutedEventLocations(
        GeneratorSyntaxContext context)
    {
        var classDeclaration = (ClassDeclarationSyntax)context.Node;
        var locations = new List<(string FieldName, Location Location)>();

        foreach (var member in classDeclaration.Members)
        {
            if (member is not FieldDeclarationSyntax field)
            {
                continue;
            }

            foreach (var attributeList in field.AttributeLists)
            {
                foreach (var attribute in attributeList.Attributes)
                {
                    var attributeName = attribute.GetSimpleAttributeName();

                    if (attributeName is not (NameConstants.RoutedEvent or NameConstants.RoutedEventAttribute))
                    {
                        continue;
                    }

                    foreach (var variable in field.Declaration.Variables)
                    {
                        locations.Add((variable.Identifier.Text, variable.Identifier.GetLocation()));
                    }
                }
            }
        }

        return locations.Count == 0
            ? null
            : new RoutedEventLocations(new EquatableArray<(string, Location)>(locations.ToArray()));
    }
}