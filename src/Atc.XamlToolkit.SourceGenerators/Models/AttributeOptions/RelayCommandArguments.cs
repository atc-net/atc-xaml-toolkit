namespace Atc.XamlToolkit.SourceGenerators.Models.AttributeOptions;

/// <summary>
/// The arguments of a <c>[RelayCommand]</c> as the generated command uses them, worked out by
/// <c>RelayCommandArgumentsInspector</c>. An argument the generated code could not use is left out, with the reason,
/// so the inspector generates the command without it and the diagnostics report it at the argument.
/// </summary>
/// <param name="CommandName">The command name: the method's when the given name gives no C# identifier.</param>
/// <param name="CommandNameProblem">Why the given name is not used (<c>AtcXamlToolkit0036</c>); <c>null</c> when it is.</param>
/// <param name="ParameterValues">The values the command passes to the method, as C# expressions; empty when they do not fit it.</param>
/// <param name="ParameterValuesProblem">Why the values are left out (<c>AtcXamlToolkit0035</c>); <c>null</c> when they are used.</param>
/// <param name="CanExecuteName">The CanExecute member; <c>null</c> when there is none, or it is left out.</param>
/// <param name="CanExecuteProblem">Why CanExecute is left out (<c>AtcXamlToolkit0034</c>); <c>null</c> when it is used, or names only members the class cannot use.</param>
/// <param name="CanExecuteIsInaccessible">Whether CanExecute names only members of base classes the class cannot use (<c>AtcXamlToolkit0013</c>).</param>
/// <param name="UsePropertyForCanExecute">Whether CanExecute is read like a property: a property, a <c>bool</c> field, or a property a generator adds.</param>
/// <param name="CanExecuteTakesNoParameters">Whether the CanExecute method is called without arguments, as no overload takes what the command passes.</param>
/// <param name="CanExecuteUsesLambda">Whether the CanExecute method is called in a lambda, as no overload has exactly the command's parameter types and returns <c>bool</c>, so a method group would not convert.</param>
internal sealed record RelayCommandArguments(
    string CommandName,
    string? CommandNameProblem,
    IReadOnlyList<string> ParameterValues,
    string? ParameterValuesProblem,
    string? CanExecuteName,
    string? CanExecuteProblem,
    bool CanExecuteIsInaccessible,
    bool UsePropertyForCanExecute,
    bool CanExecuteTakesNoParameters,
    bool CanExecuteUsesLambda);