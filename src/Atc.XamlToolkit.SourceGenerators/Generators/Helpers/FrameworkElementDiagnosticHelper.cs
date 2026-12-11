namespace Atc.XamlToolkit.SourceGenerators.Generators.Helpers;

/// <summary>
/// Reports, where it is written, the framework-element input the generator leaves out.
/// </summary>
internal static class FrameworkElementDiagnosticHelper
{
    /// <summary>
    /// Registers the report of the attributed fields the generator cannot take: not private,
    /// not camelCase, or, for a routed event, not a RoutedEvent or named with its suffix.
    /// Each field is reported once, also in a property template that many classes use.
    /// </summary>
    /// <param name="context">The initialization context.</param>
    public static void RegisterFieldDiagnostics(
        IncrementalGeneratorInitializationContext context)
    {
        var fieldProblems = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (syntaxNode, _) => IsFieldCandidate(syntaxNode),
                transform: static (ctx, cancellationToken) => GetFieldProblems(ctx, cancellationToken))
            .Where(static problems => problems.Count > 0)
            .WithTrackingName("FrameworkElementGenerator.FieldProblems")
            .Combine(context.CompilationProvider);

        context.RegisterSourceOutput(
            fieldProblems,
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
    /// <c>[StyledProperty&lt;uint&gt;]</c>. It is reported once, where it is written.
    /// </summary>
    /// <param name="context">The initialization context.</param>
    public static void RegisterDefaultValueDiagnostics(
        IncrementalGeneratorInitializationContext context)
    {
        var defaultValueProblems = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (syntaxNode, _) => IsDefaultValueCandidate(syntaxNode),
                transform: static (ctx, cancellationToken) => GetDefaultValueProblem(ctx, cancellationToken))
            .Where(static problem => problem is not null)
            .WithTrackingName("FrameworkElementGenerator.DefaultValueProblems")
            .Combine(context.CompilationProvider);

        context.RegisterSourceOutput(
            defaultValueProblems,
            static (spc, pair) =>
            {
                var (problem, compilation) = pair;

                spc.ReportDiagnostic(
                    DiagnosticFactory.CreateDefaultValueConstantNotOnType(
                        problem!.Value,
                        problem.MemberName,
                        problem.TypeName,
                        problem.Constants,
                        problem.Location?.ToLocation(compilation)));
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
        var templateProblems = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (syntaxNode, _) => IsPropertyTemplateCandidate(syntaxNode),
                transform: static (ctx, cancellationToken) => GetPropertyTemplateProblems(ctx, cancellationToken))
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

    // The declaration that carries [DependencyPropertyTemplate], so a template declared in
    // parts is looked at once.
    private static bool IsPropertyTemplateCandidate(SyntaxNode syntaxNode)
        => syntaxNode is ClassDeclarationSyntax { AttributeLists.Count: > 0 } classDeclaration &&
           classDeclaration.AttributeLists
               .SelectMany(x => x.Attributes)
               .Any(x => x.GetSimpleAttributeName()
                   is NameConstants.DependencyPropertyTemplate
                   or NameConstants.DependencyPropertyTemplateAttribute);

    private static EquatableArray<TemplateProblemToReport> GetPropertyTemplateProblems(
        GeneratorSyntaxContext context,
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
                }
            }
        }
    }

    private static string WithoutAttributeSuffix(string attributeClassName)
        => attributeClassName.EndsWith(NameConstants.Attribute, StringComparison.Ordinal)
            ? attributeClassName.Substring(0, attributeClassName.Length - NameConstants.Attribute.Length)
            : attributeClassName;

    private static bool IsDefaultValueCandidate(SyntaxNode syntaxNode)
    {
        if (syntaxNode is not AttributeSyntax { ArgumentList.Arguments.Count: > 0 } attribute ||
            attribute.GetSimpleAttributeName()
                is not (NameConstants.DependencyProperty or NameConstants.DependencyPropertyAttribute
                or NameConstants.StyledProperty or NameConstants.StyledPropertyAttribute
                or NameConstants.AttachedProperty or NameConstants.AttachedPropertyAttribute))
        {
            return false;
        }

        return GetDefaultValueArgument(attribute) is not null;
    }

    private static AttributeArgumentSyntax? GetDefaultValueArgument(
        AttributeSyntax attribute)
        => attribute.ArgumentList?.Arguments.FirstOrDefault(
            static x => x.NameEquals?.Name.Identifier.ValueText == NameConstants.DefaultValue);

    // Only a constant name can be missing: a number or any other text is the generator's
    // business elsewhere.
    private static DefaultValueProblemToReport? GetDefaultValueProblem(
        GeneratorSyntaxContext context,
        CancellationToken cancellationToken)
    {
        var attribute = (AttributeSyntax)context.Node;
        var semanticModel = context.SemanticModel;

        if (GetDefaultValueArgument(attribute) is not { } argument ||
            semanticModel.GetConstantValue(argument.Expression, cancellationToken) is not { HasValue: true, Value: string value } ||
            semanticModel.GetSymbolInfo(attribute, cancellationToken).Symbol is not IMethodSymbol { ContainingType: { TypeKind: not TypeKind.Error } attributeClass } ||
            !attributeClass.IsToolkitTypeOrUnresolved() ||
            GetPropertyTypeAndMemberName(attribute, attributeClass, semanticModel, cancellationToken) is not var (propertyType, memberName) ||
            GetNumericTypeKeyword(propertyType) is not { } typeKeyword ||
            !DefaultValueConstants.IsMissingOn(typeKeyword, value))
        {
            return null;
        }

        return new DefaultValueProblemToReport(
            value,
            memberName,
            typeKeyword,
            DefaultValueConstants.DescribeConstantsOf(typeKeyword),
            DiagnosticLocation.From(argument.Expression.GetLocation()));
    }

    // The type argument of an attribute on the class, such as [StyledProperty<uint>("Count")],
    // or else the type of the field the attribute is on.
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

        return null;
    }

    // The C# keyword of a numeric type, also inside Nullable<T>; null for any other type.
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

    private static bool IsFieldCandidate(SyntaxNode syntaxNode)
    {
        if (syntaxNode is not FieldDeclarationSyntax { AttributeLists.Count: > 0 } fieldDeclaration)
        {
            return false;
        }

        foreach (var attributeList in fieldDeclaration.AttributeLists)
        {
            foreach (var attribute in attributeList.Attributes)
            {
                if (attribute.GetSimpleAttributeName()
                    is NameConstants.DependencyProperty or NameConstants.DependencyPropertyAttribute
                    or NameConstants.StyledProperty or NameConstants.StyledPropertyAttribute
                    or NameConstants.AttachedProperty or NameConstants.AttachedPropertyAttribute
                    or NameConstants.RoutedEvent or NameConstants.RoutedEventAttribute)
                {
                    return true;
                }
            }
        }

        return false;
    }

    // The rules are the ones the inspectors skip a field by.
    private static EquatableArray<FieldProblemToReport> GetFieldProblems(
        GeneratorSyntaxContext context,
        CancellationToken cancellationToken)
    {
        var fieldDeclaration = (FieldDeclarationSyntax)context.Node;
        var problems = new List<FieldProblemToReport>();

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
                problems.Add(new FieldProblemToReport(FieldProblem.NotPrivate, fieldSymbol.Name, attributeName, className, location));
            }

            if (char.IsUpper(fieldSymbol.Name[0]))
            {
                problems.Add(new FieldProblemToReport(FieldProblem.NotCamelCase, fieldSymbol.Name, attributeName, className, location));
            }

            if (attributeName != NameConstants.RoutedEvent)
            {
                continue;
            }

            if (fieldSymbol.Name.EndsWith(NameConstants.Event, StringComparison.Ordinal))
            {
                problems.Add(new FieldProblemToReport(FieldProblem.RoutedEventNameEndsWithEvent, fieldSymbol.Name, attributeName, className, location));
            }

            if (!fieldSymbol.Type.ToString().Contains(NameConstants.RoutedEvent))
            {
                problems.Add(new FieldProblemToReport(FieldProblem.NotARoutedEvent, fieldSymbol.Name, attributeName, className, location));
            }
        }

        return new EquatableArray<FieldProblemToReport>(problems.ToArray());
    }

    // The toolkit attribute a property or a routed event is generated from, without the
    // Attribute suffix; null for none, or for an attribute of another library.
    private static string? GetFieldAttributeName(IFieldSymbol fieldSymbol)
    {
        foreach (var attribute in fieldSymbol.GetAttributes())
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
            }
        }

        return null;
    }

    private static Diagnostic CreateDiagnostic(
        FieldProblemToReport problem,
        Compilation compilation)
    {
        var location = problem.Location?.ToLocation(compilation);

        return problem.Problem switch
        {
            FieldProblem.NotPrivate => DiagnosticFactory.CreateFieldNotPrivate(
                problem.FieldName,
                problem.AttributeName,
                location),
            FieldProblem.NotCamelCase => DiagnosticFactory.CreateFieldNameNotCamelCase(
                problem.FieldName,
                problem.AttributeName,
                location),
            FieldProblem.RoutedEventNameEndsWithEvent => DiagnosticFactory.CreateIgnoredOption(
                $"[{NameConstants.RoutedEvent}]",
                problem.FieldName,
                problem.ClassName,
                $"a field whose name ends with '{NameConstants.Event}' is left out, because the generated field adds it. Rename the field to '{problem.FieldName.Substring(0, problem.FieldName.Length - NameConstants.Event.Length)}'.",
                location),
            _ => DiagnosticFactory.CreateIgnoredOption(
                $"[{NameConstants.RoutedEvent}]",
                problem.FieldName,
                problem.ClassName,
                $"the field is left out, because it is not a RoutedEvent. Declare it as 'private static readonly RoutedEvent {problem.FieldName};'.",
                location),
        };
    }
}