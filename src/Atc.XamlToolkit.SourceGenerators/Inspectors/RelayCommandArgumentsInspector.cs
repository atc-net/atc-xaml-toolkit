namespace Atc.XamlToolkit.SourceGenerators.Inspectors;

/// <summary>
/// Works out how the command of a <c>[RelayCommand]</c> uses the attribute's arguments: the command name, the fixed
/// values it passes to the method, and the CanExecute member it calls. An argument the generated code could not use
/// is left out with the reason, so <c>RelayCommandInspector</c> generates the command without it and the diagnostics
/// report the reason at the argument: <c>AtcXamlToolkit0034</c> for CanExecute, <c>AtcXamlToolkit0035</c> for the
/// values and <c>AtcXamlToolkit0036</c> for the name.
/// </summary>
/// <remarks>
/// A value is checked as the generated code has it: the literal a bound constant is written as, so <c>(byte)1</c> is
/// the <c>int</c> constant <c>1</c>, which a <c>sbyte</c> parameter takes. A member a generator adds is not in the
/// compilation: a CanExecute name of one is read like a property, and checked only where its type is known (an
/// <c>[ObservableProperty]</c> field, a property or method of a wrapped DTO). Values copied as written, a
/// <c>params</c> parameter, a field of a delegate type and a generic method whose type arguments can be inferred are
/// not checked.
/// </remarks>
internal static class RelayCommandArgumentsInspector
{
    /// <summary>
    /// Works out the arguments of a <c>[RelayCommand]</c> as its command uses them.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="classSymbol">The class of the command.</param>
    /// <param name="memberSymbols">The members of the class.</param>
    /// <param name="methodSymbol">The [RelayCommand] method.</param>
    /// <param name="attribute">The [RelayCommand] application.</param>
    /// <param name="options">The options of the application.</param>
    /// <returns>The arguments, without those the command cannot use.</returns>
    public static RelayCommandArguments Inspect(
        Compilation compilation,
        INamedTypeSymbol classSymbol,
        ImmutableArray<ISymbol> memberSymbols,
        IMethodSymbol methodSymbol,
        AttributeData attribute,
        RelayCommandOptions options)
    {
        var commandName = ViewModelGeneratorHelper.GetCommandName(methodSymbol.Name, options.CommandName);
        var hasUnusableName = !string.IsNullOrWhiteSpace(options.CommandName) &&
                              !ViewModelGeneratorHelper.IsUsableCommandName(options.CommandName);
        var commandNameProblem = hasUnusableName
            ? $"'{options.CommandName}' gives no C# identifier, so the command is named '{commandName}', after the method"
            : null;

        var context = new InspectionContext(compilation, classSymbol, attribute);
        var parameters = GetParametersWithoutCancellationToken(methodSymbol);

        var parameterValuesProblem = GetParameterValuesProblem(context, methodSymbol, parameters, options);
        var parameterValues = parameterValuesProblem is null
            ? options.ParameterValues
            : [];

        // The command passes its fixed values to CanExecute, or else its own parameters.
        var arguments = parameterValues.Count > 0
            ? parameterValues.Select(x => CommandArgument.OfValue(x, isKnown: !options.ParameterValuesAreCopiedAsWritten)).ToList()
            : parameters.Select(x => CommandArgument.OfType(x.Type)).ToList();

        var canExecute = InspectCanExecute(context, memberSymbols, options.CanExecute, arguments, hasValues: parameterValues.Count > 0);

        return new RelayCommandArguments(
            commandName,
            commandNameProblem,
            parameterValues,
            parameterValuesProblem,
            canExecute.Name,
            canExecute.Problem,
            canExecute.IsInaccessible,
            canExecute.UseProperty,
            canExecute.TakesNoParameters,
            canExecute.UsesLambda);
    }

    /// <summary>
    /// The parameters the command passes its parameter or fixed values to: all but the CancellationToken.
    /// </summary>
    private static List<IParameterSymbol> GetParametersWithoutCancellationToken(
        IMethodSymbol methodSymbol)
        => methodSymbol.Parameters
            .Where(x => !RelayCommandToGenerateExtensions.IsCancellationTokenTypeName(x.Type.ToFullyQualifiedTypeName()))
            .ToList();

    /// <summary>
    /// The command calls the method with the values in order and then, when the method takes one, the token.
    /// </summary>
    private static string? GetParameterValuesProblem(
        InspectionContext context,
        IMethodSymbol methodSymbol,
        List<IParameterSymbol> parameters,
        RelayCommandOptions options)
    {
        var values = options.ParameterValues;
        if (values.Count == 0)
        {
            return null;
        }

        var takesToken = parameters.Count < methodSymbol.Parameters.Length;
        var hasParamsArray = parameters.Count > 0 && parameters[parameters.Count - 1].IsParams;
        var requiredCount = parameters.Count(x => !x.IsOptional && !x.IsParams);

        if (parameters.Count == 0)
        {
            return takesToken
                ? $"'{methodSymbol.Name}' takes no parameters but its CancellationToken"
                : $"'{methodSymbol.Name}' takes no parameters";
        }

        if (takesToken && values.Count != parameters.Count)
        {
            return $"'{methodSymbol.Name}' takes {CountOf(parameters.Count, "parameter")} before its CancellationToken, and the command passes the token after the values, so it needs {CountOf(parameters.Count, "value")}, not {values.Count}";
        }

        if (values.Count < requiredCount)
        {
            return $"'{methodSymbol.Name}' takes {CountOf(requiredCount, "parameter")} without a default value, and {CountOf(values.Count, "value")} {(values.Count == 1 ? "is" : "are")} given";
        }

        if (values.Count > parameters.Count && !hasParamsArray)
        {
            return $"'{methodSymbol.Name}' takes {CountOf(parameters.Count, "parameter")}, and {CountOf(values.Count, "value")} are given";
        }

        if (options.ParameterValuesAreCopiedAsWritten || hasParamsArray)
        {
            return null;
        }

        for (var i = 0; i < values.Count; i++)
        {
            if (context.ConvertsImplicitly(values[i], parameters[i].Type) == false)
            {
                return $"the value {ToDisplayText(values[i])} cannot be passed to the parameter '{parameters[i].Name}' of type '{parameters[i].Type.ToDisplayString()}'";
            }
        }

        return null;
    }

    private static CanExecuteInspection InspectCanExecute(
        InspectionContext context,
        ImmutableArray<ISymbol> memberSymbols,
        string? name,
        List<CommandArgument> arguments,
        bool hasValues)
    {
        if (name is null)
        {
            return CanExecuteInspection.None;
        }

        // A member of a base class the class cannot use is left out, and reported as AtcXamlToolkit0013.
        if (RelayCommandInspector.NamesOnlyMembersTheClassCannotUse(context.ClassSymbol, memberSymbols, name))
        {
            return CanExecuteInspection.None with { IsInaccessible = true };
        }

        var members = GetMembersIncludingInherited(context.ClassSymbol, memberSymbols, name);

        if (members.Count == 0)
        {
            return InspectGeneratedCanExecute(context, name, arguments, hasValues);
        }

        // Name lookup finds the member of the most derived class first; methods of base classes are overloads.
        return members[0] switch
        {
            IMethodSymbol => InspectCanExecuteMethods(
                context,
                name,
                members.OfType<IMethodSymbol>().Where(x => x.MethodKind == MethodKind.Ordinary).ToList(),
                arguments,
                hasValues),
            IPropertySymbol propertySymbol => InspectCanExecuteProperty(context, name, propertySymbol),
            IFieldSymbol { Type.TypeKind: TypeKind.Delegate } => new CanExecuteInspection(name, Problem: null, IsInaccessible: false, UseProperty: false, TakesNoParameters: false, UsesLambda: false),
            IFieldSymbol fieldSymbol => InspectCanExecuteOfType(context, name, fieldSymbol.Type, $"'{name}' is a field of type '{fieldSymbol.Type.ToDisplayString()}', not bool"),
            IEventSymbol => CanExecuteInspection.Unusable($"'{name}' is an event, not a property, field or method that gives a bool"),
            ITypeSymbol => CanExecuteInspection.Unusable($"'{name}' is a type, not a property, field or method that gives a bool"),
            _ => CanExecuteInspection.Unusable($"'{name}' is not a property, field or method that gives a bool"),
        };
    }

    private static CanExecuteInspection InspectCanExecuteProperty(
        InspectionContext context,
        string name,
        IPropertySymbol propertySymbol)
    {
        var isOwn = SymbolEqualityComparer.Default.Equals(propertySymbol.ContainingType, context.ClassSymbol);

        if (propertySymbol.GetMethod is not { } getMethod ||
            (!isOwn && !getMethod.IsVisibleToDerivedClass(context.ClassSymbol.ContainingAssembly)))
        {
            return CanExecuteInspection.Unusable($"'{name}' has no get accessor '{context.ClassSymbol.Name}' can use");
        }

        return InspectCanExecuteOfType(context, name, propertySymbol.Type, $"'{name}' is of type '{propertySymbol.Type.ToDisplayString()}', not bool");
    }

    /// <summary>
    /// A property, or a bool field, is read in a lambda, so it may be of a type that converts to bool.
    /// </summary>
    private static CanExecuteInspection InspectCanExecuteOfType(
        InspectionContext context,
        string name,
        ITypeSymbol type,
        string problem)
        => context.ConvertsToBool(type)
            ? new CanExecuteInspection(name, Problem: null, IsInaccessible: false, UseProperty: true, TakesNoParameters: false, UsesLambda: false)
            : CanExecuteInspection.Unusable(problem);

    /// <summary>
    /// A name no member of the class or its base classes has: a property or method a generator adds, or nothing.
    /// </summary>
    private static CanExecuteInspection InspectGeneratedCanExecute(
        InspectionContext context,
        string name,
        List<CommandArgument> arguments,
        bool hasValues)
    {
        for (var type = context.ClassSymbol; type is not null; type = type.BaseType)
        {
            if (FindObservablePropertyField(type, name) is { } fieldSymbol)
            {
                return InspectCanExecuteOfType(context, name, fieldSymbol.Type, $"'{name}' is of type '{fieldSymbol.Type.ToDisplayString()}', not bool");
            }

            if (FindDtoMembers(type, name) is { Count: > 0 } dtoMembers)
            {
                return dtoMembers[0] is IPropertySymbol dtoProperty
                    ? InspectCanExecuteOfType(context, name, dtoProperty.Type, $"'{name}' is of type '{dtoProperty.Type.ToDisplayString()}', not bool")
                    : InspectCanExecuteMethods(context, name, dtoMembers.OfType<IMethodSymbol>().ToList(), arguments, hasValues);
            }

            // Any other member a generator adds is a property, as of [StyledProperty] or a property template.
            if (GeneratedMemberNames.NamesAGeneratedMember(type, name))
            {
                return new CanExecuteInspection(name, Problem: null, IsInaccessible: false, UseProperty: true, TakesNoParameters: false, UsesLambda: false);
            }
        }

        return CanExecuteInspection.Unusable($"'{context.ClassSymbol.Name}' has no property, field or method named '{name}'");
    }

    /// <summary>
    /// The [ObservableProperty] field that generates the property of the name.
    /// </summary>
    private static IFieldSymbol? FindObservablePropertyField(
        INamedTypeSymbol type,
        string name)
    {
        foreach (var member in type.GetMembers())
        {
            if (member is IFieldSymbol fieldSymbol &&
                ViewModelGeneratorHelper.HasObservablePropertyAttribute(fieldSymbol) &&
                ViewModelGeneratorHelper.GetGeneratedPropertyName(fieldSymbol) == name)
            {
                return fieldSymbol;
            }
        }

        return null;
    }

    /// <summary>
    /// The members of the name of the DTO an [ObservableDtoViewModel] wraps: its public instance properties and
    /// methods, which the view model gets with the same types and parameters.
    /// </summary>
    private static List<ISymbol>? FindDtoMembers(
        INamedTypeSymbol type,
        string name)
    {
        if (type.DeclaringSyntaxReferences.IsEmpty)
        {
            return null;
        }

        foreach (var attribute in type.GetAttributes())
        {
            if (attribute.GetToolkitAttributeName() is not (NameConstants.ObservableDtoViewModel or NameConstants.ObservableDtoViewModelAttribute) ||
                attribute.ConstructorArguments.Length == 0 ||
                attribute.ConstructorArguments[0].Value is not INamedTypeSymbol dtoType)
            {
                continue;
            }

            var options = ObservableDtoViewModelOptions.Read(attribute);

            for (var dto = dtoType; dto is not null && dto.SpecialType != SpecialType.System_Object; dto = dto.BaseType)
            {
                var members = dto
                    .GetMembers(name)
                    .Where(x => x is { DeclaredAccessibility: Accessibility.Public, IsStatic: false } &&
                                x is IPropertySymbol { IsIndexer: false } or IMethodSymbol { MethodKind: MethodKind.Ordinary, IsGenericMethod: false } &&
                                !(x is IPropertySymbol
                                    ? options.IgnorePropertyNames.Contains(name, StringComparer.Ordinal)
                                    : options.IgnoreMethodNames.Contains(name, StringComparer.Ordinal)))
                    .ToList();

                if (members.Count > 0)
                {
                    return members;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// The command calls the method with its arguments, else, when no overload takes them, without arguments. It
    /// passes the method as a method group when an overload has exactly the command's parameter types and returns
    /// bool, else it calls it in a lambda, where the arguments and the result may convert.
    /// </summary>
    private static CanExecuteInspection InspectCanExecuteMethods(
        InspectionContext context,
        string name,
        List<IMethodSymbol> methods,
        List<CommandArgument> arguments,
        bool hasValues)
    {
        var accepting = methods.Where(x => Accepts(context, x, arguments)).ToList();
        var takesNoParameters = false;

        if (accepting.Count == 0 && arguments.Count > 0)
        {
            accepting = methods.Where(x => Accepts(context, x, [])).ToList();
            takesNoParameters = accepting.Count > 0;
        }

        if (accepting.Count == 0)
        {
            return CanExecuteInspection.Unusable(methods.Count > 0 && methods.TrueForAll(HasTypeParameterNotInferable)
                ? $"'{name}' is generic, and the command passes nothing to infer its type arguments from"
                : $"no method '{name}' takes {DescribeArguments(arguments, hasValues)}");
        }

        if (!accepting.Exists(x => !x.ReturnsVoid && context.ConvertsToBool(x.ReturnType)))
        {
            return CanExecuteInspection.Unusable(accepting[0].ReturnsVoid
                ? $"'{name}' returns nothing, not bool"
                : $"'{name}' returns '{accepting[0].ReturnType.ToDisplayString()}', not bool");
        }

        var isMethodGroup = !hasValues &&
                            !takesNoParameters &&
                            accepting.Exists(x => IsMethodGroupFor(x, arguments));

        return new CanExecuteInspection(name, Problem: null, IsInaccessible: false, UseProperty: false, takesNoParameters, UsesLambda: !isMethodGroup);
    }

    /// <summary>
    /// Whether the method can be called with the arguments: a value for each parameter without a default, of a type
    /// that converts to the parameter's. A params parameter, and a generic method whose type arguments the arguments
    /// give, are taken to accept what they are given.
    /// </summary>
    private static bool Accepts(
        InspectionContext context,
        IMethodSymbol method,
        List<CommandArgument> arguments)
    {
        var parameters = method.Parameters;
        var hasParamsArray = parameters.Length > 0 && parameters[parameters.Length - 1].IsParams;
        var fixedCount = hasParamsArray ? parameters.Length - 1 : parameters.Length;

        if ((arguments.Count > fixedCount && !hasParamsArray) ||
            parameters.Skip(arguments.Count).Any(x => !x.IsOptional && !x.IsParams) ||
            parameters.Take(arguments.Count).Any(x => x.RefKind is RefKind.Ref or RefKind.Out))
        {
            return false;
        }

        if (method.IsGenericMethod)
        {
            return !HasTypeParameterNotInferable(method);
        }

        for (var i = 0; i < Math.Min(arguments.Count, fixedCount); i++)
        {
            if (arguments[i].ConvertsTo(context, parameters[i].Type) == false)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// A method group converts to the command's Func or Predicate when the method has exactly its parameter types
    /// and returns bool.
    /// </summary>
    private static bool IsMethodGroupFor(
        IMethodSymbol method,
        List<CommandArgument> arguments)
        => !method.IsGenericMethod &&
           method.ReturnType.SpecialType == SpecialType.System_Boolean &&
           method.Parameters.Length == arguments.Count &&
           arguments
               .Select((x, i) => x.Type is not null &&
                                 method.Parameters[i].RefKind == RefKind.None &&
                                 SymbolEqualityComparer.Default.Equals(x.Type, method.Parameters[i].Type))
               .All(x => x);

    /// <summary>
    /// A type parameter that appears in no parameter cannot be inferred from the arguments.
    /// </summary>
    private static bool HasTypeParameterNotInferable(IMethodSymbol method)
        => method.IsGenericMethod &&
           method.TypeParameters.Any(typeParameter => !method.Parameters.Any(x => ContainsTypeParameter(x.Type, typeParameter)));

    private static bool ContainsTypeParameter(
        ITypeSymbol type,
        ITypeParameterSymbol typeParameter)
        => type switch
        {
            ITypeParameterSymbol => SymbolEqualityComparer.Default.Equals(type, typeParameter),
            IArrayTypeSymbol arrayType => ContainsTypeParameter(arrayType.ElementType, typeParameter),
            INamedTypeSymbol namedType => namedType.TypeArguments.Any(x => ContainsTypeParameter(x, typeParameter)),
            _ => false,
        };

    /// <summary>
    /// The members a CanExecute name can refer to: those of the class, then those of its base
    /// classes it can use.
    /// </summary>
    private static List<ISymbol> GetMembersIncludingInherited(
        INamedTypeSymbol classSymbol,
        ImmutableArray<ISymbol> memberSymbols,
        string name)
    {
        var result = memberSymbols
            .Where(x => x.Name == name)
            .ToList();

        for (var baseType = classSymbol.BaseType;
             baseType is not null;
             baseType = baseType.BaseType)
        {
            result.AddRange(baseType
                .GetMembers(name)
                .Where(x => x.IsVisibleToDerivedClass(classSymbol.ContainingAssembly)));
        }

        return result;
    }

    private static string DescribeArguments(
        List<CommandArgument> arguments,
        bool hasValues)
    {
        if (arguments.Count == 0)
        {
            return "no arguments";
        }

        if (hasValues)
        {
            return $"the {(arguments.Count == 1 ? "value" : "values")} ({string.Join(", ", arguments.Select(x => ToDisplayText(x.Value!)))})";
        }

        return arguments.Count == 1
            ? $"the command's parameter of type '{arguments[0].Type!.ToDisplayString()}'"
            : $"the command's parameters ({string.Join(", ", arguments.Select(x => x.Type!.ToDisplayString()))})";
    }

    private static string CountOf(
        int count,
        string noun)
        => count == 1
            ? $"1 {noun}"
            : $"{count} {noun}s";

    private static string ToDisplayText(string value)
        => value.Replace("global::", string.Empty);

    /// <summary>
    /// What the command passes: a type for its own parameter, or a fixed value, as a C# expression.
    /// </summary>
    private sealed record CommandArgument(
        ITypeSymbol? Type,
        string? Value,
        bool IsKnown)
    {
        public static CommandArgument OfType(ITypeSymbol type)
            => new(type, Value: null, IsKnown: true);

        public static CommandArgument OfValue(
            string value,
            bool isKnown)
            => new(Type: null, value, isKnown);

        /// <summary>
        /// Null when it is not known.
        /// </summary>
        public bool? ConvertsTo(
            InspectionContext context,
            ITypeSymbol type)
        {
            if (!IsKnown)
            {
                return null;
            }

            return Type is not null
                ? context.ConvertsImplicitly(Type, type)
                : context.ConvertsImplicitly(Value!, type);
        }
    }

    private sealed record CanExecuteInspection(
        string? Name,
        string? Problem,
        bool IsInaccessible,
        bool UseProperty,
        bool TakesNoParameters,
        bool UsesLambda)
    {
        public static CanExecuteInspection None { get; } = new(Name: null, Problem: null, IsInaccessible: false, UseProperty: false, TakesNoParameters: false, UsesLambda: false);

        public static CanExecuteInspection Unusable(string problem)
            => None with { Problem = problem };
    }

    /// <summary>
    /// Conversions as the generated code has them. A value is bound where the attribute is written.
    /// </summary>
    private sealed class InspectionContext(
        Compilation compilation,
        INamedTypeSymbol classSymbol,
        AttributeData attribute)
    {
        private SemanticModel? semanticModel;

        public INamedTypeSymbol ClassSymbol { get; } = classSymbol;

        /// <summary>
        /// A type that does not resolve is taken to convert, as the compiler reports it already.
        /// </summary>
        public bool? ConvertsImplicitly(
            ITypeSymbol source,
            ITypeSymbol destination)
        {
            if (source.TypeKind == TypeKind.Error ||
                destination.TypeKind == TypeKind.Error)
            {
                return null;
            }

            return compilation.ClassifyCommonConversion(source, destination).IsImplicit;
        }

        public bool? ConvertsImplicitly(
            string value,
            ITypeSymbol destination)
        {
            if (destination.TypeKind == TypeKind.Error ||
                attribute.ApplicationSyntaxReference is not { } reference)
            {
                return null;
            }

            semanticModel ??= compilation.GetSemanticModel(reference.SyntaxTree);

            return semanticModel
                .ClassifyConversion(reference.Span.Start, SyntaxFactory.ParseExpression(value), destination)
                .IsImplicit;
        }

        public bool ConvertsToBool(ITypeSymbol type)
            => type.SpecialType == SpecialType.System_Boolean ||
               ConvertsImplicitly(type, compilation.GetSpecialType(SpecialType.System_Boolean)) != false;
    }
}