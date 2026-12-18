namespace Atc.XamlToolkit.SourceGenerators.Inspectors;

/// <summary>
/// Works out what the members a class's commands generate meet in its base classes: members of the same names, which
/// the generated ones hide, and <c>DisposeCommands()</c>, which the generated one overrides or hides.
/// </summary>
/// <remarks>
/// A base class from a reference, and a member written by hand, are in the compilation. A base class in this
/// compilation gets its commands and its <c>DisposeCommands()</c> from the generators, which the compilation does not
/// contain yet: they are predicted by inspecting that class as its generator does. The prediction has to be exact, as
/// a <c>new</c> that hides nothing is a warning (CS0109), and an <c>override</c> of nothing an error (CS0115).
/// </remarks>
internal sealed class InheritedCommandsInspector
{
    /// <summary>
    /// What the generators give a base class for its commands depends on the compilation alone, so the transforms of
    /// one compilation share it: a base class is inspected once per edit, not once for each class derived from it.
    /// </summary>
    private static readonly ConditionalWeakTable<Compilation, ConcurrentDictionary<INamedTypeSymbol, GeneratedMembers>> GeneratedMembersByCompilation = new();

    private readonly Compilation compilation;
    private readonly ConcurrentDictionary<INamedTypeSymbol, GeneratedMembers> generatedMembers;

    public InheritedCommandsInspector(Compilation compilation)
    {
        this.compilation = compilation;
        generatedMembers = GeneratedMembersByCompilation.GetValue(
            compilation,
            static _ => new ConcurrentDictionary<INamedTypeSymbol, GeneratedMembers>(SymbolEqualityComparer.Default));
    }

    /// <summary>
    /// Leaves out a command whose method overrides the method of a base class's command of the same name, as that
    /// command calls the override, and one that would hide an abstract member, which a generated member cannot
    /// implement; marks the members of the other commands that hide a member of a base class, which are generated
    /// with <c>new</c>.
    /// </summary>
    /// <param name="classSymbol">The class of the commands.</param>
    /// <param name="commands">The commands, with their methods and attributes.</param>
    /// <param name="inheritedCommands">Gets what is reported as <c>AtcXamlToolkit0038</c>; null to report nothing.</param>
    /// <returns>The commands to generate.</returns>
    public List<RelayCommandToGenerate> Apply(
        INamedTypeSymbol classSymbol,
        List<(RelayCommandToGenerate Command, IMethodSymbol Method, AttributeData Attribute)> commands,
        ICollection<InheritedCommandToReport>? inheritedCommands)
    {
        var result = new List<RelayCommandToGenerate>(commands.Count);

        foreach (var (command, method, attribute) in commands)
        {
            var commandName = command.GetCommandAsPropertyName();
            var hiddenByCommand = FindHiddenMembers(classSymbol, commandName, isParameterlessMethod: false);

            if (GetLeftOutReason(method, commandName, hiddenByCommand) is { } leftOutBecause)
            {
                inheritedCommands?.Add(new InheritedCommandToReport(
                    commandName,
                    method.Name,
                    Describe(hiddenByCommand),
                    leftOutBecause,
                    DiagnosticLocation.From(attribute)));
                continue;
            }

            var hiddenByCancelCommand = new List<HiddenMember>();
            var hiddenByCancelMethod = new List<HiddenMember>();

            if (command is { SupportsCancellation: true, UseTask: true })
            {
                hiddenByCancelCommand = FindHiddenMembers(classSymbol, RelayCommandToGenerateExtensions.ToCancelCommandName(commandName), isParameterlessMethod: false);
                hiddenByCancelMethod = FindHiddenMembers(classSymbol, command.GetCancelMethodName(), isParameterlessMethod: true);
            }

            var hidden = hiddenByCommand
                .Concat(hiddenByCancelCommand)
                .Concat(hiddenByCancelMethod)
                .ToList();

            if (hidden.Count > 0)
            {
                inheritedCommands?.Add(new InheritedCommandToReport(
                    commandName,
                    method.Name,
                    Describe(hidden),
                    "so it is generated with 'new'. Code that uses the base class gets its member, not this one; give the command another name if that is not meant",
                    DiagnosticLocation.From(attribute)));
            }

            result.Add(command with
            {
                HidesInheritedCommand = hiddenByCommand.Count > 0,
                HidesInheritedCancelCommand = hiddenByCancelCommand.Count > 0,
                HidesInheritedCancelMethod = hiddenByCancelMethod.Count > 0,
            });
        }

        return result;
    }

    /// <summary>
    /// Gets how <c>DisposeCommands()</c> is declared in a class with the commands given: as an <c>override</c> of the
    /// nearest base class's one that can be overridden, with its accessibility, hiding one that cannot be, and else
    /// <c>virtual</c> in a class that can be derived from.
    /// </summary>
    /// <param name="classSymbol">The class.</param>
    /// <param name="commands">The commands generated in the class.</param>
    /// <returns>The method to generate; null without async commands, or when the class declares a member of the name.</returns>
    public DisposeCommandsToGenerate? GetDisposeCommands(
        INamedTypeSymbol classSymbol,
        IReadOnlyCollection<RelayCommandToGenerate> commands)
        => !commands.Any(static x => x.UseTask) || DeclaresDisposeCommands(classSymbol)
            ? null
            : GetGeneratedDisposeCommands(classSymbol).Method;

    /// <summary>
    /// Gets how the generators declare <c>DisposeCommands()</c> in a class they make one for. A base class's one that
    /// the generators make is not in the compilation, so it is worked out the same way, and overridden with its
    /// accessibility.
    /// </summary>
    /// <returns>The accessibility of the method, and the method.</returns>
    private (string Accessibility, DisposeCommandsToGenerate Method) GetGeneratedDisposeCommands(
        INamedTypeSymbol classSymbol)
    {
        var canBeDerivedFrom = !classSymbol.IsSealed && !classSymbol.IsStatic;

        for (var type = classSymbol.BaseType; type is not null; type = type.BaseType)
        {
            foreach (var member in type.GetMembers(NameConstants.DisposeCommands))
            {
                if (!member.IsVisibleToDerivedClass(classSymbol.ContainingAssembly) ||
                    IsOverloadOfParameterlessMethod(member))
                {
                    continue;
                }

                if (member is IMethodSymbol { ReturnsVoid: true, IsStatic: false, IsSealed: false } method &&
                    (method.IsVirtual || method.IsOverride || method.IsAbstract))
                {
                    var accessibility = GetOverrideAccessModifier(method, classSymbol.ContainingAssembly);
                    return (accessibility, new DisposeCommandsToGenerate(accessibility + " override", CallsBase: !method.IsAbstract));
                }

                // A method that cannot be overridden, or another member of the name, is hidden. Called through the
                // base class, it does not dispose the commands of this class.
                return ("public", new DisposeCommandsToGenerate(
                    canBeDerivedFrom ? "public new virtual" : "public new",
                    CallsBase: member is IMethodSymbol { ReturnsVoid: true, IsStatic: false, IsAbstract: false }));
            }

            if (GetGeneratedMembers(type).DisposeCommands)
            {
                var accessibility = GetGeneratedDisposeCommands(type).Accessibility;
                return (accessibility, new DisposeCommandsToGenerate(accessibility + " override", CallsBase: true));
            }
        }

        return ("public", new DisposeCommandsToGenerate(
            canBeDerivedFrom ? "public virtual" : "public",
            CallsBase: false));
    }

    /// <summary>
    /// A command that would hide an abstract member is left out, as a generated member cannot implement it; so is one
    /// whose method overrides the method of the hidden command.
    /// </summary>
    private static string? GetLeftOutReason(
        IMethodSymbol method,
        string commandName,
        List<HiddenMember> hiddenByCommand)
    {
        if (hiddenByCommand.Exists(static x => x.IsAbstract))
        {
            return "which is abstract, so the command is not generated: a generated member cannot implement it. Implement it by hand, and remove [RelayCommand]";
        }

        return hiddenByCommand.Count > 0 && OverridesTheMethodOfACommandNamed(method, commandName)
            ? "the command of the method it overrides, so it is not generated: that command calls the override. Remove [RelayCommand] from the override"
            : null;
    }

    // A DisposeCommands() of the class's own, or another member of the name, takes the place of the generated one;
    // an overload does not.
    private static bool DeclaresDisposeCommands(INamedTypeSymbol type)
        => type.GetMembers(NameConstants.DisposeCommands).Any(static x => !IsOverloadOfParameterlessMethod(x));

    /// <summary>
    /// A method with parameters or type parameters has another signature than a parameterless one.
    /// </summary>
    private static bool IsOverloadOfParameterlessMethod(ISymbol member)
        => member is IMethodSymbol { Parameters.Length: > 0 } or IMethodSymbol { IsGenericMethod: true };

    /// <summary>
    /// An override has the accessibility of the method it overrides; a protected internal method of another assembly is
    /// overridden as protected.
    /// </summary>
    private static string GetOverrideAccessModifier(
        IMethodSymbol method,
        IAssemblySymbol assembly)
        => method.DeclaredAccessibility switch
        {
            Accessibility.Protected => "protected",
            Accessibility.ProtectedOrInternal => SymbolEqualityComparer.Default.Equals(method.ContainingAssembly, assembly)
                ? "protected internal"
                : "protected",
            Accessibility.Internal => "internal",
            Accessibility.ProtectedAndInternal => "private protected",
            _ => "public",
        };

    /// <summary>
    /// A command whose method overrides one with a [RelayCommand] of the same command name: the base class's command
    /// calls the method, so the override runs.
    /// </summary>
    private static bool OverridesTheMethodOfACommandNamed(
        IMethodSymbol method,
        string commandName)
    {
        for (var overridden = method.OverriddenMethod; overridden is not null; overridden = overridden.OverriddenMethod)
        {
            foreach (var attribute in overridden.GetAttributes())
            {
                if (attribute.GetToolkitAttributeName() is NameConstants.RelayCommand or NameConstants.RelayCommandAttribute &&
                    ViewModelGeneratorHelper.GetCommandName(overridden.Name, RelayCommandOptions.Read(attribute).CommandName) == commandName)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static string Describe(List<HiddenMember> hidden)
    {
        var names = hidden.Select(static x => $"'{x.Name}'").ToList();
        return names.Count == 1
            ? names[0]
            : string.Join(", ", names.Take(names.Count - 1)) + " and " + names[names.Count - 1];
    }

    /// <summary>
    /// The members of the nearest base class that has any with the name: a member it declares that the class can see
    /// (any member for a property; for a parameterless method a parameterless method or any member that is no method),
    /// and a member the generators give it for its commands.
    /// </summary>
    private List<HiddenMember> FindHiddenMembers(
        INamedTypeSymbol classSymbol,
        string name,
        bool isParameterlessMethod)
    {
        var hidden = new List<HiddenMember>();

        for (var type = classSymbol.BaseType; type is not null && hidden.Count == 0; type = type.BaseType)
        {
            foreach (var member in type.GetMembers(name))
            {
                if (member.IsImplicitlyDeclared ||
                    !member.IsVisibleToDerivedClass(classSymbol.ContainingAssembly) ||
                    (isParameterlessMethod && IsOverloadOfParameterlessMethod(member)))
                {
                    continue;
                }

                hidden.Add(new HiddenMember(
                    member.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat),
                    member.IsAbstract));
            }

            if (hidden.Count == 0 &&
                GetGeneratedMembers(type).Names.TryGetValue(name, out var isMethod))
            {
                var typeName = type.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat);
                hidden.Add(new HiddenMember(
                    isMethod ? $"{typeName}.{name}()" : $"{typeName}.{name}",
                    IsAbstract: false));
            }
        }

        return hidden;
    }

    /// <summary>
    /// What the generators give a base class in this compilation for its commands, worked out as its generator works it
    /// out: for a partial class one of them handles, the public members of each command (the command, and its cancel
    /// command and cancel method, true for a method), and DisposeCommands() for async commands.
    /// </summary>
    private GeneratedMembers GetGeneratedMembers(INamedTypeSymbol type)
    {
        var definition = type.OriginalDefinition;

        if (generatedMembers.TryGetValue(definition, out var members))
        {
            return members;
        }

        // Base classes form no cycle, so the inspection of a base class, which looks at its own base classes, ends.
        // Two transforms may inspect the same class at once; both get the same members.
        members = GeneratedMembers.None;

        if (definition is { TypeKind: TypeKind.Class, IsRecord: false, IsFileLocal: false } &&
            IsPartialInSource(definition) &&
            !compilation.LacksRelayCommandTypes() &&
            ViewModelGeneratorHelper.GeneratesCommandsFor(compilation, definition))
        {
            var found = RelayCommandInspector.Collect(compilation, definition, definition.GetMembers(), duplicateCommands: null, out _);
            var commands = Apply(definition, found, inheritedCommands: null);
            var names = new Dictionary<string, bool>(StringComparer.Ordinal);

            foreach (var command in commands)
            {
                var commandName = command.GetCommandAsPropertyName();
                names[commandName] = false;

                if (command is { SupportsCancellation: true, UseTask: true })
                {
                    names[RelayCommandToGenerateExtensions.ToCancelCommandName(commandName)] = false;
                    names[command.GetCancelMethodName()] = true;
                }
            }

            members = new GeneratedMembers(
                names,
                DisposeCommands: commands.Exists(static x => x.UseTask) && !DeclaresDisposeCommands(definition));
        }

        return generatedMembers.GetOrAdd(definition, members);
    }

    private static bool IsPartialInSource(INamedTypeSymbol type)
        => type.DeclaringSyntaxReferences.Any(static reference =>
            reference.GetSyntax() is ClassDeclarationSyntax declaration &&
            declaration.Modifiers.Any(SyntaxKind.PartialKeyword));

    private sealed record HiddenMember(
        string Name,
        bool IsAbstract);

    private sealed record GeneratedMembers(
        Dictionary<string, bool> Names,
        bool DisposeCommands)
    {
        public static readonly GeneratedMembers None = new(new Dictionary<string, bool>(StringComparer.Ordinal), DisposeCommands: false);
    }
}