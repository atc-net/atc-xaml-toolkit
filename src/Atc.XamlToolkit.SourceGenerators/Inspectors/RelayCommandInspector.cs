namespace Atc.XamlToolkit.SourceGenerators.Inspectors;

internal static class RelayCommandInspector
{
    private const string TasksNamespace = "System.Threading.Tasks";

    /// <summary>
    /// Inspects the <c>[RelayCommand]</c> methods of a class for the commands to generate, and its
    /// <c>DisposeCommands()</c>.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="classSymbol">The class.</param>
    /// <param name="memberSymbols">The members of the class.</param>
    /// <returns>The commands, what is reported about them, and the <c>DisposeCommands()</c> method.</returns>
    public static RelayCommandInspectorResult Inspect(
        Compilation compilation,
        INamedTypeSymbol classSymbol,
        ImmutableArray<ISymbol> memberSymbols)
    {
        var duplicateCommands = new List<DuplicateCommandToReport>();
        var found = Collect(compilation, classSymbol, memberSymbols, duplicateCommands, out var generatedNames);

        // A member of a base class with the name of a generated member is hidden with 'new', or keeps the command
        // from being generated (AtcXamlToolkit0038).
        var inheritedCommandsInspector = new InheritedCommandsInspector(compilation);
        var inheritedCommands = new List<InheritedCommandToReport>();
        var commands = GiveFreeNames(
            classSymbol,
            inheritedCommandsInspector.Apply(classSymbol, found, inheritedCommands),
            generatedNames);

        return new RelayCommandInspectorResult(commands)
        {
            DuplicateCommands = duplicateCommands,
            InheritedCommands = inheritedCommands,
            DisposeCommands = inheritedCommandsInspector.GetDisposeCommands(classSymbol, commands),
        };
    }

    /// <summary>
    /// Gets the commands of the class's <c>[RelayCommand]</c> methods, with the methods and attributes they are made
    /// from, before the members of base classes are looked at: a method that cannot be a command, a command whose
    /// name the class declares and a command with the name of one before it are left out.
    /// </summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="classSymbol">The class.</param>
    /// <param name="memberSymbols">The members of the class.</param>
    /// <param name="duplicateCommands">Gets the commands left out for the name of one before them; null to report nothing.</param>
    /// <param name="generatedNames">The names the commands generate.</param>
    /// <returns>The commands, with their methods and attributes.</returns>
    public static List<(RelayCommandToGenerate Command, IMethodSymbol Method, AttributeData Attribute)> Collect(
        Compilation compilation,
        INamedTypeSymbol classSymbol,
        ImmutableArray<ISymbol> memberSymbols,
        ICollection<DuplicateCommandToReport>? duplicateCommands,
        out HashSet<string> generatedNames)
    {
        var result = new List<(RelayCommandToGenerate Command, IMethodSymbol Method, AttributeData Attribute)>();
        generatedNames = new HashSet<string>(StringComparer.Ordinal);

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

                // A command whose name the class declares is left out, and reported as AtcXamlToolkit0036.
                if (CreateRelayCommandToGenerate(
                        compilation,
                        classSymbol,
                        methodSymbol,
                        memberSymbols,
                        attr,
                        generateDocumentationDefault) is not { } command)
                {
                    continue;
                }

                // A [RelayCommand] after the first that generates a name one before it generates
                // (the command, or with SupportsCancellation its cancel command and cancel method)
                // is left out, so the class still compiles, and reported as AtcXamlToolkit0001.
                var names = GetGeneratedNames(command);
                var takenName = Array.Find(names, generatedNames.Contains);
                if (takenName is null)
                {
                    generatedNames.UnionWith(names);
                    result.Add((command, methodSymbol, attr));
                }
                else
                {
                    duplicateCommands?.Add(new DuplicateCommandToReport(
                        takenName,
                        DiagnosticLocation.From(attr)));
                }
            }
        }

        return result;
    }

    /// <summary>
    /// The names a command generates in its class: the command, and with SupportsCancellation its
    /// cancel command and the method that cancels it.
    /// </summary>
    private static string[] GetGeneratedNames(RelayCommandToGenerate command)
        => command.SupportsCancellation
            ? [command.CommandName, RelayCommandToGenerateExtensions.ToCancelCommandName(command.CommandName), command.GetCancelMethodName()]
            : [command.CommandName];

    /// <summary>
    /// Tells why the class keeps a command from being generated as it is: it declares a member with the command's
    /// name, so no command is generated, or with SupportsCancellation a member with the name of the cancel command, or
    /// a parameterless method with the name of the cancel method, so the command is generated without cancellation.
    /// The generator does so, and the diagnostics report <c>AtcXamlToolkit0036</c> with the reason.
    /// </summary>
    /// <param name="classSymbol">The class of the command.</param>
    /// <param name="commandName">The command name.</param>
    /// <param name="supportsCancellation">Whether the command is generated with cancellation.</param>
    /// <param name="dropsCommand">True when no command is generated; false when it is generated without cancellation.</param>
    /// <returns>The reason, or null when the class declares none of those names.</returns>
    public static string? GetDeclaredNameReason(
        INamedTypeSymbol classSymbol,
        string commandName,
        bool supportsCancellation,
        out bool dropsCommand)
    {
        dropsCommand = true;

        if (!classSymbol.GetMembers(commandName).IsEmpty)
        {
            return $"'{classSymbol.Name}' declares a member named '{commandName}', so no command is generated";
        }

        dropsCommand = false;

        if (!supportsCancellation)
        {
            return null;
        }

        var cancelCommandName = RelayCommandToGenerateExtensions.ToCancelCommandName(commandName);
        var cancelMethodName = RelayCommandToGenerateExtensions.ToCancelMethodName(commandName);

        var takenName = !classSymbol.GetMembers(cancelCommandName).IsEmpty
            ? cancelCommandName
            : classSymbol.GetMembers(cancelMethodName).Any(x => x is not IMethodSymbol { Parameters.Length: > 0 } and not IMethodSymbol { IsGenericMethod: true })
                ? cancelMethodName
                : null;

        return takenName is null
            ? null
            : $"'{classSymbol.Name}' declares a member named '{takenName}', which SupportsCancellation generates, so the command is generated without cancellation";
    }

    /// <summary>
    /// The backing fields and the ValueTask adapters are named after the command and the method; a name the class
    /// has, or can use from a base class, gets a number, so the generated member neither clashes with nor hides it.
    /// </summary>
    private static List<RelayCommandToGenerate> GiveFreeNames(
        INamedTypeSymbol classSymbol,
        List<RelayCommandToGenerate> commands,
        HashSet<string> generatedNames)
    {
        var takenNames = new HashSet<string>(generatedNames, StringComparer.Ordinal);
        var adapterNames = new Dictionary<string, string>(StringComparer.Ordinal);

        for (var i = 0; i < commands.Count; i++)
        {
            var command = commands[i];
            var fieldName = GetFreeName(classSymbol, command.GetCommandAsFieldName(), takenNames);
            var cancelFieldName = command is { SupportsCancellation: true, UseTask: true }
                ? GetFreeName(classSymbol, RelayCommandToGenerateExtensions.ToCancelCommandName(command.GetCommandAsFieldName()), takenNames)
                : null;

            var methodName = command.MethodName;

            // Overloads of one method share the adapter's name, as each has its own parameters.
            if (command.ValueTaskMethodName is { } valueTaskMethodName &&
                !adapterNames.TryGetValue(valueTaskMethodName, out methodName))
            {
                methodName = GetFreeName(classSymbol, command.MethodName, takenNames);
                adapterNames.Add(valueTaskMethodName, methodName);
            }

            commands[i] = command with
            {
                MethodName = methodName,
                FieldName = fieldName,
                CancelFieldName = cancelFieldName,
            };
        }

        return commands;
    }

    private static string GetFreeName(
        INamedTypeSymbol classSymbol,
        string name,
        HashSet<string> takenNames)
    {
        var freeName = name;
        var number = 2;

        while (takenNames.Contains(freeName) ||
               HasMemberNamed(classSymbol, freeName))
        {
            freeName = name + number.ToString(CultureInfo.InvariantCulture);
            number++;
        }

        takenNames.Add(freeName);
        return freeName;
    }

    /// <summary>
    /// A member of the class, or one of a base class the class can use.
    /// </summary>
    private static bool HasMemberNamed(
        INamedTypeSymbol classSymbol,
        string name)
    {
        if (!classSymbol.GetMembers(name).IsEmpty)
        {
            return true;
        }

        for (var baseType = classSymbol.BaseType; baseType is not null; baseType = baseType.BaseType)
        {
            if (baseType.GetMembers(name).Any(x => x.IsVisibleToDerivedClass(classSymbol.ContainingAssembly)))
            {
                return true;
            }
        }

        return false;
    }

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

    /// <summary>
    /// A return type that cannot be resolved, such as Task without its using directive, is taken
    /// by its name, as the code means it.
    /// </summary>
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

    /// <summary>
    /// [ObservableDtoViewModel(typeof(Job))] wraps Job.IsBusy without a setter when the view model cannot set it.
    /// </summary>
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

    /// <summary>
    /// What an assignment to the member goes through: the set accessor of a property (not init), or the field.
    /// </summary>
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
                                               ViewModelGeneratorHelper.HasObservablePropertyAttribute(fieldSymbol) &&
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

    [SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK.")]
    private static RelayCommandToGenerate? CreateRelayCommandToGenerate(
        Compilation compilation,
        INamedTypeSymbol classSymbol,
        IMethodSymbol methodSymbol,
        ImmutableArray<ISymbol> memberSymbols,
        AttributeData relayCommandAttribute,
        bool generateDocumentationDefault)
    {
        var options = RelayCommandOptions.Read(relayCommandAttribute);

        // The name, the values and CanExecute are worked out as the diagnostics work them out: an argument
        // the command cannot use is left out, and reported as AtcXamlToolkit0034, 0035, 0036 or 0013.
        var arguments = RelayCommandArgumentsInspector.Inspect(
            compilation,
            classSymbol,
            memberSymbols,
            methodSymbol,
            relayCommandAttribute,
            options);

        var useTask = ReturnsTask(methodSymbol);

        // Only a command that runs a Task can be cancelled: on any other method the option has
        // no effect, and is reported as AtcXamlToolkit0013.
        var supportsCancellation = useTask && options.SupportsCancellation;

        if (GetDeclaredNameReason(classSymbol, arguments.CommandName, supportsCancellation, out var dropsCommand) is not null)
        {
            if (dropsCommand)
            {
                return null;
            }

            supportsCancellation = false;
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

        // Three-state resolution mirrors ObservablePropertyInspector: explicit per-attribute
        // value wins; otherwise fall back to assembly-level [GenerateDocumentationDefault].
        var generateDocumentation = options.GenerateDocumentation ?? generateDocumentationDefault;

        var documentationComments = methodSymbol.ExtractDocumentationComments();

        // A ValueTask-returning method is called through a generated Task-returning adapter.
        var returnsValueTask = ReturnsValueTask(methodSymbol);

        return new RelayCommandToGenerate(
            arguments.CommandName,
            returnsValueTask ? methodSymbol.Name + "AsTask" : methodSymbol.Name.EscapeKeyword(),
            new EquatableArray<string>(parameterTypes?.ToArray() ?? []),
            new EquatableArray<string>(parameterNames?.ToArray() ?? []),
            new EquatableArray<string>(arguments.ParameterValues.ToArray()),
            arguments.CanExecuteName,
            options.InvertCanExecute,
            arguments.UsePropertyForCanExecute,
            methodSymbol.IsAsync,
            useTask,
            options.ExecuteOnBackgroundThread,
            options.AutoSetIsBusy && HasIsBusyToSet(classSymbol),
            supportsCancellation,
            generateDocumentation)
        {
            DocumentationComments = new EquatableArray<string>(documentationComments?.ToArray() ?? []),
            ValueTaskMethodName = returnsValueTask ? methodSymbol.Name.EscapeKeyword() : null,
            CanExecuteTakesNoParameters = arguments.CanExecuteTakesNoParameters,
            CanExecuteUsesLambda = arguments.CanExecuteUsesLambda,
            ReturnsValue = !useTask && !methodSymbol.ReturnsVoid,
        };
    }
}