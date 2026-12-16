// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.SourceGenerators.Models.ToGenerate;

internal sealed record RelayCommandToGenerate(
    string CommandName,
    string MethodName,
    EquatableArray<string> ParameterTypes,
    EquatableArray<string> ParameterNames,
    EquatableArray<string> ParameterValues,
    string? CanExecuteName,
    bool InvertCanExecute,
    bool UsePropertyForCanExecute,
    bool IsAsync,
    bool UseTask,
    bool ExecuteOnBackgroundThread,
    bool AutoSetIsBusy,
    bool SupportsCancellation,
    bool GenerateDocumentation)
{
    public EquatableArray<string> DocumentationComments { get; init; } = EquatableArray<string>.Empty;

    /// <summary>
    /// Gets or sets the name of the user's method when it returns a <c>ValueTask</c>.
    /// <see cref="MethodName"/> is then the name of a generated adapter method that returns
    /// a <c>Task</c>, because no command constructor accepts a ValueTask-returning method.
    /// </summary>
    public string? ValueTaskMethodName { get; init; }

    /// <summary>
    /// Gets or sets a value indicating whether the <see cref="CanExecuteName"/> method is called
    /// without arguments, because it has no overload that takes the command's parameters.
    /// </summary>
    public bool CanExecuteTakesNoParameters { get; init; }

    /// <summary>
    /// Gets a value indicating whether the CanExecute method is called in a lambda, as no overload has exactly the
    /// command's parameter types and returns <c>bool</c>, so the method group would not convert.
    /// </summary>
    public bool CanExecuteUsesLambda { get; init; }

    /// <summary>
    /// Gets the name of the command's backing field: the command name in camel case, with a number when the class
    /// has a member of that name.
    /// </summary>
    public string? FieldName { get; init; }

    /// <summary>
    /// Gets the name of the backing field of the cancel command; null without one.
    /// </summary>
    public string? CancelFieldName { get; init; }

    /// <summary>
    /// Gets a value indicating whether the command property hides a member of a base class, so it is declared with
    /// <c>new</c>.
    /// </summary>
    public bool HidesInheritedCommand { get; init; }

    /// <summary>
    /// Gets a value indicating whether the cancel command property hides a member of a base class.
    /// </summary>
    public bool HidesInheritedCancelCommand { get; init; }

    /// <summary>
    /// Gets a value indicating whether the cancel method hides a member of a base class.
    /// </summary>
    public bool HidesInheritedCancelMethod { get; init; }

    /// <summary>
    /// Gets or sets a value indicating whether the method of a command that is not asynchronous
    /// returns a value. The command then calls it from a lambda, because a method group that
    /// returns a value does not convert to the command's <c>Action</c>.
    /// </summary>
    public bool ReturnsValue { get; init; }
}