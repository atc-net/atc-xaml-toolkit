namespace Atc.XamlToolkit.SourceGenerators.Generators.Helpers;

/// <summary>
/// Reports, where it is written, the framework-element input the generator leaves out.
/// </summary>
internal static class FrameworkElementDiagnosticHelper
{
    /// <summary>
    /// Registers the report of the attributed members the generator cannot take as written: a field that is not
    /// private or not camelCase, a routed event field that is not a RoutedEvent or is named with its suffix, a partial
    /// property it cannot implement, and the initializer of a partial property. Each member is reported once, also in
    /// a property template that many classes use. One pipeline for fields and properties, so the attributes are looked
    /// for once on every edit.
    /// </summary>
    /// <param name="context">The initialization context.</param>
    public static void RegisterMemberDiagnostics(
        IncrementalGeneratorInitializationContext context)
    {
        var memberProblems = context
            .ForDeclarationsWithAttributes(
                AttributeMetadataNames.FrameworkElementField,
                getDeclaration: DeclarationOf.FieldOrProperty,
                transform: static (declaration, cancellationToken) => declaration.Node is FieldDeclarationSyntax
                    ? GetFieldProblems(declaration, cancellationToken)
                    : GetPropertyProblems(declaration, cancellationToken))
            .Where(static problems => problems.Count > 0)
            .WithTrackingName("FrameworkElementGenerator.MemberProblems")
            .Combine(context.CompilationProvider);

        context.RegisterSourceOutput(
            memberProblems,
            static (spc, pair) =>
            {
                var (problems, compilation) = pair;
                var platform = compilation.GetXamlPlatform();

                foreach (var problem in problems)
                {
                    // A routed event on another platform is reported as AtcXamlToolkit0010.
                    if (problem.IsRoutedEvent && platform != XamlPlatform.Wpf)
                    {
                        continue;
                    }

                    spc.ReportDiagnostic(CreateDiagnostic(problem, compilation));
                }
            });
    }

    /// <summary>
    /// Registers the report of a <c>DefaultValue</c> that names a <c>PropertyDefaultValueConstants</c>
    /// constant the property type does not have, on a field and on a class attribute such as
    /// <c>[StyledProperty&lt;uint&gt;]</c>, and on WPF of a default value the generated code writes as a
    /// value of another type. It is reported once, where it is written.
    /// </summary>
    /// <param name="context">The initialization context.</param>
    public static void RegisterDefaultValueDiagnostics(
        IncrementalGeneratorInitializationContext context)
    {
        var defaultValueProblems = context
            .ForApplicationsOfAttributes(
                AttributeMetadataNames.FrameworkElementProperty,
                isWanted: static attribute => GetDefaultValueArgument(attribute) is not null ||
                                              GetDefaultValueExpressionArgument(attribute) is not null,
                transform: static (application, cancellationToken) => GetDefaultValueProblem(application, cancellationToken))
            .Where(static problem => problem is not null)
            .WithTrackingName("FrameworkElementGenerator.DefaultValueProblems")
            .Combine(context.CompilationProvider);

        context.RegisterSourceOutput(
            defaultValueProblems,
            static (spc, pair) =>
            {
                var (problem, compilation) = pair;
                var location = problem!.Location?.ToLocation(compilation);

                spc.ReportDiagnostic(
                    problem.Problem == DefaultValueProblem.ConstantNotOnType
                        ? DiagnosticFactory.CreateDefaultValueConstantNotOnType(
                            problem.OptionName,
                            problem.Value,
                            problem.MemberName,
                            problem.TypeName,
                            problem.Constants!,
                            location)
                        : DiagnosticFactory.CreateDefaultValueNotOfThePropertyType(
                            problem.OptionName,
                            problem.Value,
                            problem.MemberName,
                            problem.ValueTypeName!,
                            problem.TypeName,
                            location));
            });
    }

    /// <summary>
    /// Registers the report of what a property template carries besides the fields it gives
    /// the classes that use it: generator attributes on the template, and on its methods and
    /// other fields. Each is reported once, where it is written.
    /// </summary>
    /// <param name="context">The initialization context.</param>
    public static void RegisterPropertyTemplateDiagnostics(
        IncrementalGeneratorInitializationContext context)
    {
        var templateProblems = context
            .ForDeclarationsWithAttributes(
                AttributeMetadataNames.Only(AttributeMetadataNames.DependencyPropertyTemplate),
                getDeclaration: DeclarationOf.Class,
                transform: static (declaration, cancellationToken) => GetPropertyTemplateProblems(declaration, cancellationToken))
            .Where(static problems => problems.Count > 0)
            .WithTrackingName("FrameworkElementGenerator.PropertyTemplateProblems")
            .Combine(context.CompilationProvider);

        context.RegisterSourceOutput(
            templateProblems,
            static (spc, pair) =>
            {
                var (problems, compilation) = pair;

                foreach (var problem in problems)
                {
                    spc.ReportDiagnostic(
                        DiagnosticFactory.CreateIgnoredInPropertyTemplate(
                            problem.AttributeName,
                            problem.TemplateName,
                            problem.Reason,
                            problem.Location?.ToLocation(compilation)));
                }
            });
    }

    private static EquatableArray<TemplateProblemToReport> GetPropertyTemplateProblems(
        DeclarationContext context,
        CancellationToken cancellationToken)
    {
        var classDeclaration = (ClassDeclarationSyntax)context.Node;

        if (context.SemanticModel.GetDeclaredSymbol(classDeclaration, cancellationToken) is not { } templateSymbol ||
            !PropertyTemplateInspector.IsTemplate(templateSymbol))
        {
            return EquatableArray<TemplateProblemToReport>.Empty;
        }

        var problems = new List<TemplateProblemToReport>();
        AddProblemsOfTheTemplate(templateSymbol, problems);
        AddProblemsOfTheMembers(templateSymbol, problems);

        return new EquatableArray<TemplateProblemToReport>(problems.ToArray());
    }

    private static void AddProblem(
        List<TemplateProblemToReport> problems,
        INamedTypeSymbol templateSymbol,
        AttributeData attribute,
        string attributeName,
        string reason)
        => problems.Add(new TemplateProblemToReport(
            attributeName,
            templateSymbol.Name,
            reason,
            DiagnosticLocation.From(attribute)));

    private static void AddProblemsOfTheTemplate(
        INamedTypeSymbol templateSymbol,
        List<TemplateProblemToReport> problems)
    {
        foreach (var attribute in templateSymbol.GetAttributes())
        {
            switch (attribute.GetToolkitAttributeName())
            {
                case NameConstants.DependencyProperty or NameConstants.DependencyPropertyAttribute
                    or NameConstants.StyledProperty or NameConstants.StyledPropertyAttribute
                    or NameConstants.AttachedProperty or NameConstants.AttachedPropertyAttribute:
                    AddProblem(
                        problems,
                        templateSymbol,
                        attribute,
                        WithoutAttributeSuffix(attribute.AttributeClass!.Name),
                        "a template gives the classes that use it its attributed fields, not the attributes on the template. Declare the property as an attributed field of the template, or put the attribute on the classes.");
                    break;
                case NameConstants.UseDependencyPropertyTemplate or NameConstants.UseDependencyPropertyTemplateAttribute:
                    AddProblem(
                        problems,
                        templateSymbol,
                        attribute,
                        NameConstants.UseDependencyPropertyTemplate,
                        "a template does not take the members of other templates. Name the other template on the classes that use this one as well.");
                    break;
                case NameConstants.DefaultStyleKey or NameConstants.DefaultStyleKeyAttribute:
                    AddProblem(
                        problems,
                        templateSymbol,
                        attribute,
                        NameConstants.DefaultStyleKey,
                        "a template gives the classes that use it its attributed fields only. Put the attribute on the classes.");
                    break;
            }
        }
    }

    private static void AddProblemsOfTheMembers(
        INamedTypeSymbol templateSymbol,
        List<TemplateProblemToReport> problems)
    {
        foreach (var member in templateSymbol.GetMembers())
        {
            foreach (var attribute in member.GetAttributes())
            {
                switch (member, attribute.GetToolkitAttributeName())
                {
                    case (IMethodSymbol, NameConstants.RelayCommand or NameConstants.RelayCommandAttribute):
                        AddProblem(
                            problems,
                            templateSymbol,
                            attribute,
                            NameConstants.RelayCommand,
                            $"a template gives the classes that use it its attributed fields only. Put the method '{member.Name}' in the classes.");
                        break;
                    case (IFieldSymbol, NameConstants.TemplatePartField or NameConstants.TemplatePartFieldAttribute):
                        AddProblem(
                            problems,
                            templateSymbol,
                            attribute,
                            NameConstants.TemplatePartField,
                            $"a template gives the classes that use it its property and routed event fields only. Put the field '{member.Name}' in the classes.");
                        break;
                    case (IFieldSymbol or IPropertySymbol, NameConstants.DirectProperty or NameConstants.DirectPropertyAttribute):
                        AddProblem(
                            problems,
                            templateSymbol,
                            attribute,
                            NameConstants.DirectProperty,
                            $"a direct property keeps its value in a field of the class itself, which a template cannot give the classes that use it. Declare '{member.Name}' in the classes.");
                        break;
                    case (IPropertySymbol, NameConstants.DependencyProperty or NameConstants.DependencyPropertyAttribute or NameConstants.StyledProperty or NameConstants.StyledPropertyAttribute):
                        AddProblem(
                            problems,
                            templateSymbol,
                            attribute,
                            WithoutAttributeSuffix(attribute.GetToolkitAttributeName()!),
                            $"a template gives the classes that use it its attributed fields only, and the template itself gets no code. Make the property '{member.Name}' a private field, or declare it in the classes.");
                        break;
                }
            }
        }
    }

    private static string WithoutAttributeSuffix(string attributeClassName)
        => attributeClassName.EndsWith(NameConstants.Attribute, StringComparison.Ordinal)
            ? attributeClassName.Substring(0, attributeClassName.Length - NameConstants.Attribute.Length)
            : attributeClassName;

    /// <summary>
    /// The DefaultValue argument, or the UnsetValue of [DirectProperty], which takes the same values.
    /// </summary>
    private static AttributeArgumentSyntax? GetDefaultValueArgument(
        AttributeSyntax attribute)
        => attribute.ArgumentList?.Arguments.FirstOrDefault(
            static x => x.NameEquals?.Name.Identifier.ValueText is NameConstants.DefaultValue or NameConstants.UnsetValue);

    private static AttributeArgumentSyntax? GetDefaultValueExpressionArgument(
        AttributeSyntax attribute)
        => attribute.ArgumentList?.Arguments.FirstOrDefault(
            static x => x.NameEquals?.Name.Identifier.ValueText is NameConstants.DefaultValueExpression);

    /// <summary>
    /// A constant name the type does not have; else, on WPF, a value of another type. The generated code takes
    /// the default of the type for a missing constant, so a value of another type is looked for only without one.
    /// </summary>
    private static DefaultValueProblemToReport? GetDefaultValueProblem(
        DeclarationContext context,
        CancellationToken cancellationToken)
    {
        var attribute = (AttributeSyntax)context.Node;
        var semanticModel = context.SemanticModel;

        // Only a string can name a constant, and only WPF checks the type of the value: on another platform any
        // other default value is left before the attribute is bound. The transform runs again on every edit.
        var constantArgument = GetDefaultValueArgument(attribute);
        var constantName = GetStringConstant(constantArgument, semanticModel, cancellationToken);
        var isWpf = semanticModel.Compilation.GetXamlPlatform() == XamlPlatform.Wpf;

        if ((constantName is null && !isWpf) ||
            semanticModel.GetSymbolInfo(attribute, cancellationToken).Symbol is not IMethodSymbol { ContainingType: { TypeKind: not TypeKind.Error } attributeClass } ||
            !attributeClass.IsToolkitTypeOrUnresolved() ||
            GetPropertyTypeAndMemberName(attribute, attributeClass, semanticModel, cancellationToken) is not var (propertyType, memberName))
        {
            return null;
        }

        var constantNotOnType = constantName is null
            ? null
            : GetConstantNotOnTypeProblem(constantArgument!, constantName, propertyType, memberName);

        return constantNotOnType ??
               (isWpf ? GetNotOfThePropertyTypeProblem(attribute, propertyType, memberName, semanticModel, cancellationToken) : null);
    }

    private static string? GetStringConstant(
        AttributeArgumentSyntax? argument,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (argument is null ||
            semanticModel.GetConstantValue(argument.Expression, cancellationToken) is not { HasValue: true, Value: string value })
        {
            return null;
        }

        return value;
    }

    /// <summary>
    /// Only a constant name can be missing: a number or any other text is checked as the generated code writes it.
    /// </summary>
    private static DefaultValueProblemToReport? GetConstantNotOnTypeProblem(
        AttributeArgumentSyntax argument,
        string value,
        ITypeSymbol propertyType,
        string memberName)
    {
        if (GetNumericTypeKeyword(propertyType) is not { } typeKeyword ||
            !DefaultValueConstants.IsMissingOn(typeKeyword, value))
        {
            return null;
        }

        return new DefaultValueProblemToReport(
            DefaultValueProblem.ConstantNotOnType,
            argument.NameEquals!.Name.Identifier.ValueText == NameConstants.UnsetValue ? NameConstants.UnsetValue : NameConstants.DefaultValue,
            value,
            memberName,
            typeKeyword,
            DefaultValueConstants.DescribeConstantsOf(typeKeyword),
            ValueTypeName: null,
            DiagnosticLocation.From(argument.Expression.GetLocation()));
    }

    /// <summary>
    /// WPF only: there the default value is boxed into the metadata, and WPF checks its type when it registers
    /// the property. Avalonia takes a value of the property type, which the compiler checks. The text is the one the
    /// generated code writes, so a number fitted to the type (5d on a double) is not reported.
    /// </summary>
    private static DefaultValueProblemToReport? GetNotOfThePropertyTypeProblem(
        AttributeSyntax attribute,
        ITypeSymbol propertyType,
        string memberName,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (propertyType.SpecialType == SpecialType.System_Object ||
            FindAttributeData(attribute, semanticModel, cancellationToken) is not { } attributeData)
        {
            return null;
        }

        var options = FrameworkElementPropertyOptions.Read(attributeData);
        var type = propertyType.ToGeneratedCodeTypeName();
        var argument = options.DefaultValueExpression is null
            ? GetDefaultValueArgument(attribute)
            : GetDefaultValueExpressionArgument(attribute);
        var text = options.DefaultValueExpression ??
                   FrameworkElementInspectorHelper.GetStatedDefaultValueAsWritten(
                       options,
                       type,
                       FrameworkElementInspectorHelper.GetQualifiedTypeName(propertyType, type),
                       XamlPlatform.Wpf);

        if (argument is null ||
            text is null ||
            DefaultValueTypeInspector.GetValueTypeThePropertyCannotHold(semanticModel, attribute, text, propertyType, cancellationToken) is not { } valueType)
        {
            return null;
        }

        return new DefaultValueProblemToReport(
            DefaultValueProblem.NotOfThePropertyType,
            argument.NameEquals!.Name.Identifier.ValueText,
            argument.Expression.ToString(),
            memberName,
            propertyType.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat),
            Constants: null,
            valueType.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat),
            DiagnosticLocation.From(argument.Expression.GetLocation()));
    }

    /// <summary>
    /// The attribute as the compiler binds it, from the field, partial property or class it is on.
    /// </summary>
    private static AttributeData? FindAttributeData(
        AttributeSyntax attribute,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        var owner = attribute.Parent?.Parent switch
        {
            FieldDeclarationSyntax { Declaration.Variables.Count: > 0 } field => semanticModel.GetDeclaredSymbol(field.Declaration.Variables[0], cancellationToken),
            MemberDeclarationSyntax member => semanticModel.GetDeclaredSymbol(member, cancellationToken),
            _ => null,
        };

        return owner?
            .GetAttributes()
            .FirstOrDefault(x => x.ApplicationSyntaxReference is { } reference &&
                                 reference.SyntaxTree == attribute.SyntaxTree &&
                                 reference.Span == attribute.Span);
    }

    /// <summary>
    /// The type argument of an attribute on the class, such as [StyledProperty&lt;uint&gt;("Count")],
    /// or else the type of the field or partial property the attribute is on.
    /// </summary>
    private static (ITypeSymbol PropertyType, string MemberName)? GetPropertyTypeAndMemberName(
        AttributeSyntax attribute,
        INamedTypeSymbol attributeClass,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (attributeClass.TypeArguments.Length == 1)
        {
            var propertyNameArgument = attribute.ArgumentList!.Arguments.FirstOrDefault(static x => x.NameEquals is null);
            var propertyName = propertyNameArgument is null
                ? null
                : semanticModel.GetConstantValue(propertyNameArgument.Expression, cancellationToken).Value as string;

            return (attributeClass.TypeArguments[0], propertyName ?? attributeClass.Name);
        }

        if (attribute.Parent?.Parent is FieldDeclarationSyntax fieldDeclaration &&
            semanticModel.GetTypeInfo(fieldDeclaration.Declaration.Type, cancellationToken).Type is { } fieldType)
        {
            return (fieldType, fieldDeclaration.Declaration.Variables[0].Identifier.ValueText);
        }

        if (attribute.Parent?.Parent is PropertyDeclarationSyntax propertyDeclaration &&
            semanticModel.GetTypeInfo(propertyDeclaration.Type, cancellationToken).Type is { } propertyType)
        {
            return (propertyType, propertyDeclaration.Identifier.ValueText);
        }

        return null;
    }

    /// <summary>
    /// The C# keyword of a numeric type, also inside Nullable&lt;T&gt;; null for any other type.
    /// </summary>
    private static string? GetNumericTypeKeyword(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments.Length: 1 } nullableType)
        {
            type = nullableType.TypeArguments[0];
        }

        return type.SpecialType switch
        {
            SpecialType.System_Byte => "byte",
            SpecialType.System_SByte => "sbyte",
            SpecialType.System_Int16 => "short",
            SpecialType.System_UInt16 => "ushort",
            SpecialType.System_Int32 => "int",
            SpecialType.System_UInt32 => "uint",
            SpecialType.System_Int64 => "long",
            SpecialType.System_UInt64 => "ulong",
            SpecialType.System_IntPtr => "nint",
            SpecialType.System_UIntPtr => "nuint",
            SpecialType.System_Single => "float",
            SpecialType.System_Double => "double",
            SpecialType.System_Decimal => "decimal",
            _ => null,
        };
    }

    /// <summary>
    /// The rules are the ones the inspectors skip a field by.
    /// </summary>
    private static EquatableArray<MemberProblemToReport> GetFieldProblems(
        DeclarationContext context,
        CancellationToken cancellationToken)
    {
        var fieldDeclaration = (FieldDeclarationSyntax)context.Node;
        var problems = new List<MemberProblemToReport>();

        foreach (var variable in fieldDeclaration.Declaration.Variables)
        {
            if (context.SemanticModel.GetDeclaredSymbol(variable, cancellationToken) is not IFieldSymbol fieldSymbol ||
                GetFieldAttributeName(fieldSymbol) is not { } attributeName)
            {
                continue;
            }

            var location = DiagnosticLocation.From(variable.Identifier.GetLocation());
            var className = fieldSymbol.ContainingType.Name;

            if (fieldSymbol.DeclaredAccessibility != Accessibility.Private)
            {
                problems.Add(new MemberProblemToReport(MemberProblem.NotPrivate, fieldSymbol.Name, attributeName, className, Reason: null, location));
            }

            if (char.IsUpper(fieldSymbol.Name[0]))
            {
                problems.Add(new MemberProblemToReport(MemberProblem.NotCamelCase, fieldSymbol.Name, attributeName, className, Reason: null, location));
            }

            AddDirectPropertyProblems(problems, fieldSymbol, attributeName, className, location, cancellationToken);

            if (attributeName != NameConstants.RoutedEvent)
            {
                continue;
            }

            if (fieldSymbol.Name.EndsWith(NameConstants.Event, StringComparison.Ordinal))
            {
                problems.Add(new MemberProblemToReport(MemberProblem.RoutedEventNameEndsWithEvent, fieldSymbol.Name, attributeName, className, Reason: null, location));
            }

            if (!fieldSymbol.Type.ToString().Contains(NameConstants.RoutedEvent))
            {
                problems.Add(new MemberProblemToReport(MemberProblem.NotARoutedEvent, fieldSymbol.Name, attributeName, className, Reason: null, location));
            }
        }

        return new EquatableArray<MemberProblemToReport>(problems.ToArray());
    }

    /// <summary>
    /// A [DependencyProperty], [StyledProperty] or [DirectProperty] property the generator cannot implement
    /// (AtcXamlToolkit0030), the initializer of a dependency or styled property it implements (AtcXamlToolkit0013), and
    /// a direct property before C# 14 (AtcXamlToolkit0031), in a class that is not an AvaloniaObject
    /// (AtcXamlToolkit0039), or beside another property attribute (AtcXamlToolkit0013). The compiler refuses
    /// [AttachedProperty] and [RoutedEvent] on a property.
    /// </summary>
    private static EquatableArray<MemberProblemToReport> GetPropertyProblems(
        DeclarationContext context,
        CancellationToken cancellationToken)
    {
        var declaration = (BasePropertyDeclarationSyntax)context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(declaration, cancellationToken) is not IPropertySymbol propertySymbol ||
            GetFieldAttributeName(propertySymbol) is not { } attributeName ||
            attributeName is not (NameConstants.DependencyProperty or NameConstants.StyledProperty or NameConstants.DirectProperty))
        {
            return EquatableArray<MemberProblemToReport>.Empty;
        }

        var className = propertySymbol.ContainingType.Name;
        var location = DiagnosticLocation.From(
            declaration is IndexerDeclarationSyntax indexerDeclaration
                ? indexerDeclaration.ThisKeyword.GetLocation()
                : ((PropertyDeclarationSyntax)declaration).Identifier.GetLocation());

        var problems = new List<MemberProblemToReport>();
        AddDirectPropertyProblems(problems, propertySymbol, attributeName, className, location, cancellationToken);

        if (attributeName == NameConstants.DirectProperty &&
            PropertyTemplateInspector.IsTemplate(propertySymbol.ContainingType))
        {
            // The template's own report says that it does not give a direct property.
            return EquatableArray<MemberProblemToReport>.Empty;
        }

        if (GetNotImplementableReason(propertySymbol, attributeName) is { } reason)
        {
            problems.Add(new MemberProblemToReport(MemberProblem.PartialPropertyNotImplementable, propertySymbol.Name, attributeName, className, reason, location));
        }
        else if (attributeName == NameConstants.DirectProperty)
        {
            // The implementation keeps the value in the backing field of the 'field' keyword, which an initializer sets.
            if (propertySymbol.GetDeclarationThatCanUseFieldKeyword() is null)
            {
                problems.Add(new MemberProblemToReport(MemberProblem.PartialPropertyNeedsCSharp14, propertySymbol.Name, attributeName, className, Reason: null, location));
            }
        }
        else if (declaration is PropertyDeclarationSyntax { Initializer: { } initializer })
        {
            problems.Add(new MemberProblemToReport(MemberProblem.PartialPropertyInitializer, propertySymbol.Name, attributeName, className, Reason: null, DiagnosticLocation.From(initializer.GetLocation())));
        }

        return new EquatableArray<MemberProblemToReport>(problems.ToArray());
    }

    /// <summary>
    /// What leaves a [DirectProperty] member out: a class that is not an AvaloniaObject (AtcXamlToolkit0039), and a
    /// field its setter cannot write (AtcXamlToolkit0013). [DirectProperty] beside another property attribute is left
    /// out for that one (AtcXamlToolkit0013, at [DirectProperty]). A template's own report covers its members.
    /// </summary>
    private static void AddDirectPropertyProblems(
        List<MemberProblemToReport> problems,
        ISymbol memberSymbol,
        string attributeName,
        string className,
        DiagnosticLocation? location,
        CancellationToken cancellationToken)
    {
        if (attributeName != NameConstants.DirectProperty)
        {
            if (attributeName is not NameConstants.RoutedEvent &&
                memberSymbol.GetAttributes().FirstOrDefault(static x => x.IsAttribute(AttributeMetadataNames.DirectProperty)) is { } directPropertyAttribute)
            {
                problems.Add(new MemberProblemToReport(
                    MemberProblem.DirectPropertyLeftOut,
                    memberSymbol.Name,
                    NameConstants.DirectProperty,
                    className,
                    $"[{attributeName}] makes it {(attributeName == NameConstants.AttachedProperty ? "an attached" : attributeName == NameConstants.StyledProperty ? "a styled" : "a dependency")} property, and a member is one kind of property. Remove one of the attributes.",
                    DiagnosticLocation.From(directPropertyAttribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation() ?? memberSymbol.Locations[0])));
            }

            return;
        }

        if (PropertyTemplateInspector.IsTemplate(memberSymbol.ContainingType))
        {
            return;
        }

        if (!FrameworkElementInspectorHelper.CanOwnDirectProperties(memberSymbol.ContainingType))
        {
            problems.Add(new MemberProblemToReport(MemberProblem.DirectPropertyOwnerNotAvaloniaObject, memberSymbol.Name, attributeName, className, Reason: null, location));
        }

        var reason = memberSymbol switch
        {
            IFieldSymbol { IsConst: true } => "a direct property keeps its value in the field, which the generated setter writes, so the field is left out. Declare it as an instance field, without 'const'.",
            IFieldSymbol { IsStatic: true } => "a direct property belongs to an instance and keeps its value in the field, so the field is left out. Remove 'static'; for a value set on other objects, use [AttachedProperty].",
            IFieldSymbol { IsReadOnly: true } => "the generated setter writes the field with SetAndRaise, so the field is left out. Remove 'readonly'.",
            IFieldSymbol { IsVolatile: true } => "the generated setter passes the field by reference to SetAndRaise, which does not treat it as volatile (CS0420), so the field is left out. Remove 'volatile'.",
            _ => null,
        };

        if (reason is not null)
        {
            problems.Add(new MemberProblemToReport(MemberProblem.DirectPropertyLeftOut, memberSymbol.Name, attributeName, className, reason, location));
        }
    }

    /// <summary>
    /// Why the generator cannot write the implementation of a dependency or styled property; null for a partial
    /// property it can implement.
    /// </summary>
    private static string? GetNotImplementableReason(
        IPropertySymbol propertySymbol,
        string attributeName)
    {
        if (attributeName == NameConstants.DirectProperty)
        {
            return GetNotImplementableDirectPropertyReason(propertySymbol);
        }

        if (propertySymbol.IsImplementableWithoutBackingField())
        {
            return null;
        }

        var kind = attributeName == NameConstants.StyledProperty
            ? "styled"
            : "dependency";

        return propertySymbol switch
        {
            { IsIndexer: true } => "it is an indexer",
            { IsPartialDefinition: false, PartialDefinitionPart: null } => "it is not partial. Declare it 'partial', with no bodies, and the generator writes its implementation",
            { PartialImplementationPart: not null } or { PartialDefinitionPart: not null } => "its implementation is written in the class. Remove the implementation: the generator writes it",
            { IsStatic: true } => $"it is static, and a {kind} property belongs to an instance. For a value set on other objects, put [AttachedProperty] on a private static field",
            { RefKind: not RefKind.None } => "it returns a reference",
            { GetMethod: null } => "it has no get accessor",
            _ => $"its set accessor is 'init', but bindings and styles change a {kind} property at any time. Use 'set', or 'private set' for a property that only the class sets",
        };
    }

    /// <summary>
    /// Why the generator cannot write the implementation of a direct property, which keeps its value in the backing
    /// field of the 'field' keyword, as an [ObservableProperty] partial property does; null for one it can implement.
    /// </summary>
    private static string? GetNotImplementableDirectPropertyReason(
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
            { IsStatic: true } => "it is static, and a direct property belongs to an instance. For a value set on other objects, put [AttachedProperty] on a private static field",
            { RefKind: not RefKind.None } => "it returns a reference",
            { GetMethod: null } => "it has no get accessor",
            { SetMethod: null } => "it has no set accessor, which the implementation sets the value with. Use 'private set', with IsReadOnly = true for a property that only the class sets",
            _ => "its set accessor is 'init', but bindings and SetValue change a direct property at any time. Use 'set', or 'private set' with IsReadOnly = true for a property that only the class sets",
        };
    }

    /// <summary>
    /// The toolkit attribute a property or a routed event is generated from, without the
    /// Attribute suffix; null for none, or for an attribute of another library. [DirectProperty] counts only on a
    /// member without another property attribute, which wins.
    /// </summary>
    private static string? GetFieldAttributeName(ISymbol memberSymbol)
    {
        string? directProperty = null;

        foreach (var attribute in memberSymbol.GetAttributes())
        {
            switch (attribute.GetToolkitAttributeName())
            {
                case NameConstants.DependencyProperty or NameConstants.DependencyPropertyAttribute:
                    return NameConstants.DependencyProperty;
                case NameConstants.StyledProperty or NameConstants.StyledPropertyAttribute:
                    return NameConstants.StyledProperty;
                case NameConstants.AttachedProperty or NameConstants.AttachedPropertyAttribute:
                    return NameConstants.AttachedProperty;
                case NameConstants.RoutedEvent or NameConstants.RoutedEventAttribute:
                    return NameConstants.RoutedEvent;
                case NameConstants.DirectProperty or NameConstants.DirectPropertyAttribute:
                    directProperty = NameConstants.DirectProperty;
                    break;
            }
        }

        return directProperty;
    }

    private static Diagnostic CreateDiagnostic(
        MemberProblemToReport problem,
        Compilation compilation)
    {
        var location = problem.Location?.ToLocation(compilation);

        return problem.Problem switch
        {
            MemberProblem.NotPrivate => DiagnosticFactory.CreateFieldNotPrivate(
                problem.MemberName,
                problem.AttributeName,
                location),
            MemberProblem.NotCamelCase => DiagnosticFactory.CreateFieldNameNotCamelCase(
                problem.MemberName,
                problem.AttributeName,
                location),
            MemberProblem.RoutedEventNameEndsWithEvent => DiagnosticFactory.CreateIgnoredOption(
                $"[{NameConstants.RoutedEvent}]",
                problem.MemberName,
                problem.ClassName,
                $"a field whose name ends with '{NameConstants.Event}' is left out, because the generated field adds it. Rename the field to '{problem.MemberName.Substring(0, problem.MemberName.Length - NameConstants.Event.Length)}'.",
                location),
            MemberProblem.NotARoutedEvent => DiagnosticFactory.CreateIgnoredOption(
                $"[{NameConstants.RoutedEvent}]",
                problem.MemberName,
                problem.ClassName,
                $"the field is left out, because it is not a RoutedEvent. Declare it as 'private static readonly RoutedEvent {problem.MemberName};'.",
                location),
            MemberProblem.PartialPropertyNotImplementable => DiagnosticFactory.CreatePartialPropertyNotImplementable(
                problem.MemberName,
                problem.AttributeName,
                problem.Reason ?? string.Empty,
                location ?? Location.None),
            MemberProblem.PartialPropertyNeedsCSharp14 => DiagnosticFactory.CreatePartialPropertyNeedsCSharp14(
                problem.MemberName,
                problem.AttributeName,
                location ?? Location.None),
            MemberProblem.DirectPropertyLeftOut => DiagnosticFactory.CreateIgnoredOption(
                $"[{NameConstants.DirectProperty}]",
                problem.MemberName,
                problem.ClassName,
                problem.Reason ?? string.Empty,
                location),
            MemberProblem.DirectPropertyOwnerNotAvaloniaObject => DiagnosticFactory.CreateDirectPropertyOwnerNotAvaloniaObject(
                problem.MemberName,
                problem.ClassName,
                location ?? Location.None),
            _ => DiagnosticFactory.CreateIgnoredOption(
                "initializer",
                problem.MemberName,
                problem.ClassName,
                $"the property system keeps the value of a {(problem.AttributeName == NameConstants.StyledProperty ? "styled" : "dependency")} property, so the implementation has no field for an initializer to set, and the compiler refuses it (CS8050). Remove the initializer, and set {NameConstants.DefaultValue} on [{problem.AttributeName}] instead.",
                location),
        };
    }
}