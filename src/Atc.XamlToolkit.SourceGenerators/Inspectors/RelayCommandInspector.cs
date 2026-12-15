namespace Atc.XamlToolkit.SourceGenerators.Inspectors;

internal static class RelayCommandInspector
{
    private const string TasksNamespace = "System.Threading.Tasks";

    public static List<RelayCommandToGenerate> Inspect(
        INamedTypeSymbol classSymbol,
        ImmutableArray<ISymbol> memberSymbols,
        ICollection<DuplicateCommandToReport>? duplicateCommands = null)
    {
        var result = new List<RelayCommandToGenerate>();
        var generatedNames = new HashSet<string>(StringComparer.Ordinal);

        // Project-level default for the GenerateDocumentation flag, opted in via
        // [assembly: GenerateDocumentationDefault]. When present, methods that
        // don't set the flag explicitly still emit the default summary.
        var generateDocumentationDefault = HasGenerateDocumentationDefaultAttribute(classSymbol);

        foreach (var memberSymbol in memberSymbols)
        {
            // A method that cannot be a command gets AtcXamlToolkit0016 and no command.
            if (memberSymbol is not IMethodSymbol methodSymbol ||
                GetUnsupportedSignatureReason(methodSymbol) is not null)
            {
                continue;
            }

            foreach (var attr in methodSymbol.GetAttributes())
            {
                if (attr.GetToolkitAttributeName()
                    is not NameConstants.RelayCommandAttribute
                    and not NameConstants.RelayCommand)
                {
                    continue;
                }

                var count = result.Count;

                AppendRelayCommandToGenerate(
                    classSymbol,
                    methodSymbol,
                    memberSymbols,
                    attr,
                    generateDocumentationDefault,
                    result);

                // A [RelayCommand] after the first that generates a name one before it generates
                // (the command, or with SupportsCancellation its cancel command and cancel method)
                // is left out, so the class still compiles, and reported as AtcXamlToolkit0001.
                if (result.Count > count)
                {
                    var names = GetGeneratedNames(result[result.Count - 1]);
                    var takenName = Array.Find(names, generatedNames.Contains);
                    if (takenName is null)
                    {
                        generatedNames.UnionWith(names);
                    }
                    else
                    {
                        result.RemoveAt(result.Count - 1);
                        duplicateCommands?.Add(new DuplicateCommandToReport(
                            takenName,
                            DiagnosticLocation.From(attr)));
                    }
                }
            }
        }

        return result;
    }

    // The names a command generates in its class: the command, and with SupportsCancellation its
    // cancel command and the method that cancels it.
    private static string[] GetGeneratedNames(RelayCommandToGenerate command)
        => command.SupportsCancellation
            ? [command.CommandName, RelayCommandToGenerateExtensions.ToCancelCommandName(command.CommandName), command.GetCancelMethodName()]
            : [command.CommandName];

    /// <summary>
    /// Tells why a method cannot be made a command, or returns null when it can. A command calls
    /// its method with the command's parameter and, last, the cancellation token. The generator
    /// skips such a method, and reports <c>AtcXamlToolkit0016</c> with the reason.
    /// </summary>
    /// <param name="methodSymbol">The [RelayCommand] method.</param>
    /// <returns>The reason, or null for a method that can be a command.</returns>
    public static string? GetUnsupportedSignatureReason(
        IMethodSymbol methodSymbol)
    {
        if (methodSymbol.IsGenericMethod)
        {
            return "it is generic, so the command cannot tell which type arguments to call it with";
        }

        foreach (var parameterSymbol in methodSymbol.Parameters)
        {
            if (parameterSymbol.RefKind != RefKind.None)
            {
                return $"its parameter '{parameterSymbol.Name}' is a ref, out or in parameter, which the command cannot pass";
            }
        }

        var cancellationTokenOrdinals = methodSymbol.Parameters
            .Where(x => RelayCommandToGenerateExtensions.IsCancellationTokenTypeName(x.Type.ToFullyQualifiedTypeName()))
            .Select(x => x.Ordinal)
            .ToList();

        if (cancellationTokenOrdinals.Count > 1)
        {
            return "it has more than one CancellationToken parameter, and the command passes one, as the last argument";
        }

        if (cancellationTokenOrdinals.Count == 1 &&
            cancellationTokenOrdinals[0] != methodSymbol.Parameters.Length - 1)
        {
            return "its CancellationToken parameter is not the last parameter, and the command passes the token as the last argument";
        }

        return null;
    }

    /// <summary>
    /// Tells whether the method returns a Task or a ValueTask of System.Threading.Tasks, which
    /// makes the command asynchronous. A type of another namespace with one of those names does not.
    /// </summary>
    /// <param name="methodSymbol">The [RelayCommand] method.</param>
    /// <returns>True for an asynchronous command.</returns>
    public static bool ReturnsTask(IMethodSymbol methodSymbol)
        => IsTaskType(methodSymbol.ReturnType, NameConstants.Task) ||
           ReturnsValueTask(methodSymbol);

    /// <summary>
    /// Tells whether the method returns a ValueTask of System.Threading.Tasks, which the command
    /// calls through a generated adapter that returns a Task.
    /// </summary>
    /// <param name="methodSymbol">The [RelayCommand] method.</param>
    /// <returns>True for a ValueTask.</returns>
    public static bool ReturnsValueTask(IMethodSymbol methodSymbol)
        => IsTaskType(methodSymbol.ReturnType, NameConstants.ValueTask);

    // A return type that cannot be resolved, such as Task without its using directive, is taken
    // by its name, as the code means it.
    private static bool IsTaskType(
        ITypeSymbol type,
        string name)
        => type.Name == name &&
           (type.TypeKind == TypeKind.Error ||
            (type.ContainingType is null &&
             type.ContainingNamespace?.ToDisplayString() == TasksNamespace));

    private static bool HasGenerateDocumentationDefaultAttribute(
        INamedTypeSymbol classSymbol)
    {
        var assemblySymbol = classSymbol.ContainingAssembly;
        if (assemblySymbol is null)
        {
            return false;
        }

        foreach (var attribute in assemblySymbol.GetAttributes())
        {
            if (attribute.GetToolkitAttributeName()
                is NameConstants.GenerateDocumentationDefault
                or NameConstants.GenerateDocumentationDefaultAttribute)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Tells whether the class has an <c>IsBusy</c> that <c>AutoSetIsBusy</c> code can set: a property with a setter,
    /// or a field, of the class or of a base class where the class can use it, or a property a generator adds.
    /// Without one the command is generated without the <c>IsBusy</c> code, and <c>AtcXamlToolkit0013</c> is
    /// reported.
    /// </summary>
    /// <param name="classSymbol">The class of the command.</param>
    /// <returns>True when generated code can set <c>IsBusy</c>.</returns>
    public static bool HasIsBusyToSet(INamedTypeSymbol classSymbol)
    {
        for (var type = classSymbol; type is not null; type = type.BaseType)
        {
            var isOwn = SymbolEqualityComparer.Default.Equals(type, classSymbol);

            foreach (var member in type.GetMembers(NameConstants.IsBusy))
            {
                if (GetSetter(member) is { } setter &&
                    (isOwn || setter.IsVisibleToDerivedClass(classSymbol.ContainingAssembly)))
                {
                    return true;
                }
            }

            if (GeneratedMemberNames.NamesAGeneratedMember(type, NameConstants.IsBusy) &&
                !WrapsADtoIsBusyWithoutASetter(type))
            {
                return true;
            }
        }

        return false;
    }

    // [ObservableDtoViewModel(typeof(Job))] wraps Job.IsBusy without a setter when the view model cannot set it.
    private static bool WrapsADtoIsBusyWithoutASetter(INamedTypeSymbol type)
    {
        foreach (var attribute in type.GetAttributes())
        {
            if (attribute.GetToolkitAttributeName() is not (NameConstants.ObservableDtoViewModel or NameConstants.ObservableDtoViewModelAttribute) ||
                attribute.ConstructorArguments.Length == 0 ||
                attribute.ConstructorArguments[0].Value is not INamedTypeSymbol dtoType)
            {
                continue;
            }

            var ignorePropertyNames = ObservableDtoViewModelOptions.Read(attribute).IgnorePropertyNames.ToList();

            if (dtoType
                .ExtractProperties(ignorePropertyNames, type.ContainingAssembly)
                .Exists(x => x.Name == NameConstants.IsBusy && x.IsReadOnly))
            {
                return true;
            }
        }

        return false;
    }

    // What an assignment to the member goes through: the set accessor of a property (not init), or the field.
    private static ISymbol? GetSetter(ISymbol member)
        => member switch
        {
            IPropertySymbol { SetMethod: { IsInitOnly: false } setMethod } => setMethod,
            IFieldSymbol { IsReadOnly: false, IsConst: false } field => field,
            _ => null,
        };

    /// <summary>
    /// Tells whether a CanExecute name refers only to members of base classes that the class
    /// cannot use: private ones, or internal ones of another assembly. The command is then
    /// generated without it, and <c>AtcXamlToolkit0013</c> is reported.
    /// </summary>
    /// <param name="classSymbol">The class of the command.</param>
    /// <param name="memberSymbols">The members of the class.</param>
    /// <param name="name">The CanExecute name.</param>
    /// <returns>True when the class cannot use any member of that name.</returns>
    public static bool NamesOnlyMembersTheClassCannotUse(
        INamedTypeSymbol classSymbol,
        ImmutableArray<ISymbol> memberSymbols,
        string name)
    {
        if (memberSymbols.Any(x => x.Name == name) ||
            memberSymbols.HasObservablePropertyOrFieldName(name))
        {
            return false;
        }

        var found = false;

        for (var baseType = classSymbol.BaseType;
             baseType is not null;
             baseType = baseType.BaseType)
        {
            // An [ObservableProperty] field generates a public property of that name.
            if (baseType.GetMembers().Any(x => x is IFieldSymbol fieldSymbol &&
                                               ViewModelGeneratorHelper.FieldHasObservablePropertyAttribute(fieldSymbol) &&
                                               ViewModelGeneratorHelper.GetGeneratedPropertyName(fieldSymbol) == name))
            {
                return false;
            }

            foreach (var member in baseType.GetMembers(name))
            {
                if (member.IsVisibleToDerivedClass(classSymbol.ContainingAssembly))
                {
                    return false;
                }

                found = true;
            }
        }

        return found;
    }

    // The members a CanExecute name can refer to: those of the class, then those of its base
    // classes it can use.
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

    // True when the CanExecute method can only be called without arguments: it has no overload
    // that takes the arguments the command passes, but one that takes none.
    private static bool TakesNoArguments(
        List<IMethodSymbol> canExecuteMethods,
        int argumentCount)
        => argumentCount > 0 &&
           canExecuteMethods.TrueForAll(x => x.Parameters.Length != argumentCount) &&
           canExecuteMethods.Exists(x => x.Parameters.Length == 0);

    // True when a base class declares the property, or an [ObservableProperty] field for it.
    private static bool HasInheritedPropertyName(
        INamedTypeSymbol classSymbol,
        string name)
    {
        for (var baseType = classSymbol.BaseType;
             baseType is not null;
             baseType = baseType.BaseType)
        {
            var baseMemberSymbols = baseType.GetMembers();
            if (baseMemberSymbols.HasPropertyName(name) ||
                baseMemberSymbols.HasObservablePropertyOrFieldName(name))
            {
                return true;
            }
        }

        return false;
    }

    [SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK.")]
    private static void AppendRelayCommandToGenerate(
        INamedTypeSymbol classSymbol,
        IMethodSymbol methodSymbol,
        ImmutableArray<ISymbol> memberSymbols,
        AttributeData relayCommandAttribute,
        bool generateDocumentationDefault,
        List<RelayCommandToGenerate> relayCommandsToGenerate)
    {
        var options = RelayCommandOptions.Read(relayCommandAttribute);

        // The diagnostics name the command with the same method.
        var commandName = ViewModelGeneratorHelper.GetCommandName(methodSymbol.Name, options.CommandName);

        // CanExecute = null, or only white space, names nothing.
        var canExecuteName = options.CanExecute;

        // A member of a base class the class cannot use is left out, and reported as AtcXamlToolkit0013.
        if (canExecuteName is not null &&
            NamesOnlyMembersTheClassCannotUse(classSymbol, memberSymbols, canExecuteName))
        {
            canExecuteName = null;
        }

        var parameterValues = options.ParameterValues;

        var usePropertyForCanExecute = false;
        var canExecuteTakesNoParameters = false;

        if (canExecuteName is not null)
        {
            var canExecuteMembers = GetMembersIncludingInherited(classSymbol, memberSymbols, canExecuteName);

            // A bool field is read like a property; a field of a delegate type is the delegate.
            usePropertyForCanExecute = memberSymbols.HasPropertyName(canExecuteName) ||
                                       memberSymbols.HasObservablePropertyOrFieldName(canExecuteName) ||
                                       HasInheritedPropertyName(classSymbol, canExecuteName) ||
                                       canExecuteMembers.Any(x => x is IFieldSymbol { Type.SpecialType: SpecialType.System_Boolean });

            // The command passes its fixed values, or else its parameters without the token.
            var argumentCount = parameterValues.Count > 0
                ? parameterValues.Count
                : methodSymbol.Parameters.Count(x => !RelayCommandToGenerateExtensions.IsCancellationTokenTypeName(x.Type.ToFullyQualifiedTypeName()));

            canExecuteTakesNoParameters = TakesNoArguments(
                canExecuteMembers.OfType<IMethodSymbol>().ToList(),
                argumentCount);
        }

        List<string>? parameterTypes = null;
        List<string>? parameterNames = null;

        if (methodSymbol.Parameters.Length > 0)
        {
            parameterTypes = methodSymbol.Parameters
                .Select(parameterSymbol => parameterSymbol.Type.ToFullyQualifiedTypeName())
                .ToList();
            parameterNames = methodSymbol.Parameters
                .Select(parameterSymbol => parameterSymbol.Name.EscapeKeyword())
                .ToList();
        }

        var useTask = ReturnsTask(methodSymbol);

        // Only a command that runs a Task can be cancelled: on any other method the option has
        // no effect, and is reported as AtcXamlToolkit0013.
        var supportsCancellation = useTask && options.SupportsCancellation;

        // Three-state resolution mirrors ObservablePropertyInspector: explicit per-attribute
        // value wins; otherwise fall back to assembly-level [GenerateDocumentationDefault].
        var generateDocumentation = options.GenerateDocumentation ?? generateDocumentationDefault;

        var documentationComments = methodSymbol.ExtractDocumentationComments();

        // A ValueTask-returning method is called through a generated Task-returning adapter.
        var returnsValueTask = ReturnsValueTask(methodSymbol);

        relayCommandsToGenerate.Add(
            new RelayCommandToGenerate(
                commandName,
                returnsValueTask ? methodSymbol.Name + "AsTask" : methodSymbol.Name.EscapeKeyword(),
                new EquatableArray<string>(parameterTypes?.ToArray() ?? []),
                new EquatableArray<string>(parameterNames?.ToArray() ?? []),
                new EquatableArray<string>(parameterValues.ToArray()),
                canExecuteName,
                options.InvertCanExecute,
                usePropertyForCanExecute,
                methodSymbol.IsAsync,
                useTask,
                options.ExecuteOnBackgroundThread,
                options.AutoSetIsBusy && HasIsBusyToSet(classSymbol),
                supportsCancellation,
                generateDocumentation)
            {
                DocumentationComments = new EquatableArray<string>(documentationComments?.ToArray() ?? []),
                ValueTaskMethodName = returnsValueTask ? methodSymbol.Name.EscapeKeyword() : null,
                CanExecuteTakesNoParameters = canExecuteTakesNoParameters,
                ReturnsValue = !useTask && !methodSymbol.ReturnsVoid,
            });
    }
}