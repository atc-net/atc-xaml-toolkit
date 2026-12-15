namespace Atc.XamlToolkit.SourceGenerators.Extensions;

[SuppressMessage("Design", "MA0076:Do not use implicit culture-sensitive ToString in interpolated strings", Justification = "OK.")]
internal static class RelayCommandToGenerateExtensions
{
    /// <summary>
    /// Tells whether a parameter type, as the inspector writes it, is the cancellation token the
    /// command passes: <c>System.Threading.CancellationToken</c>, or a type written
    /// <c>CancellationToken</c> that cannot be resolved. A type whose name only ends in
    /// CancellationToken is an ordinary parameter.
    /// </summary>
    /// <param name="typeName">The parameter type, as the inspector writes it.</param>
    /// <returns>True for the cancellation token.</returns>
    public static bool IsCancellationTokenTypeName(string typeName)
        => typeName is QualifiedNames.CancellationToken or NameConstants.CancellationToken;

    public static bool HasParameterTypesOfCancellationToken(
        this RelayCommandToGenerate relayCommandToGenerate)
        => relayCommandToGenerate.ParameterTypes.Any(IsCancellationTokenTypeName);

    public static string GetInterfaceType(
        this RelayCommandToGenerate relayCommandToGenerate)
        => relayCommandToGenerate.UseTask
            ? QualifiedNames.IRelayCommandAsync
            : QualifiedNames.IRelayCommand;

    /// <summary>
    /// Gets the class that implements the command: the <c>RelayCommand</c> types of the platform package, or the
    /// portable ones of the core package when the compilation has no platform package.
    /// </summary>
    /// <param name="relayCommandToGenerate">The command.</param>
    /// <param name="usesPortableRelayCommands">True when the compilation has no platform package.</param>
    /// <returns>The fully qualified name of the class, without its type argument.</returns>
    public static string GetImplementationType(
        this RelayCommandToGenerate relayCommandToGenerate,
        bool usesPortableRelayCommands)
        => (relayCommandToGenerate.UseTask, usesPortableRelayCommands) switch
        {
            (true, true) => QualifiedNames.PortableRelayCommandAsync,
            (true, false) => QualifiedNames.RelayCommandAsync,
            (false, true) => QualifiedNames.PortableRelayCommand,
            (false, false) => QualifiedNames.RelayCommand,
        };

    public static string GetCommandAsPropertyName(
        this RelayCommandToGenerate relayCommandToGenerate)
        => char.ToUpperInvariant(relayCommandToGenerate.CommandName[0]) + relayCommandToGenerate.CommandName.Substring(1);

    public static string GetCommandAsFieldName(
        this RelayCommandToGenerate relayCommandToGenerate)
        => char.ToLowerInvariant(relayCommandToGenerate.CommandName[0]) + relayCommandToGenerate.CommandName.Substring(1);

    /// <summary>
    /// Gets the name of the command's backing field, as the inspector gave it.
    /// </summary>
    /// <param name="relayCommandToGenerate">The command.</param>
    /// <returns>The field name.</returns>
    public static string GetFieldName(
        this RelayCommandToGenerate relayCommandToGenerate)
        => relayCommandToGenerate.FieldName ?? relayCommandToGenerate.GetCommandAsFieldName();

    /// <summary>
    /// Gets the name of the backing field of the command's cancel command, as the inspector gave it.
    /// </summary>
    /// <param name="relayCommandToGenerate">The command.</param>
    /// <returns>The field name.</returns>
    public static string GetCancelFieldName(
        this RelayCommandToGenerate relayCommandToGenerate)
        => relayCommandToGenerate.CancelFieldName ?? ToCancelCommandName(relayCommandToGenerate.GetCommandAsFieldName());

    /// <summary>
    /// Gets the name of the cancel command of a command: "Cancel" goes before the last
    /// "Command" in the name, so <c>SendCommandsAsyncCommand</c> gives
    /// <c>SendCommandsAsyncCancelCommand</c>.
    /// </summary>
    /// <param name="commandName">The command name, as a property or as a field name.</param>
    /// <returns>The name of the cancel command.</returns>
    public static string ToCancelCommandName(string commandName)
    {
        var index = commandName.LastIndexOf(NameConstants.Command, StringComparison.Ordinal);
        return index < 0
            ? commandName + "Cancel" + NameConstants.Command
            : commandName.Insert(index, "Cancel");
    }

    /// <summary>
    /// Gets the name of the method that cancels a command: "Cancel", then the command name
    /// without its last "Command", so <c>SendCommandsAsyncCommand</c> gives
    /// <c>CancelSendCommandsAsync</c>.
    /// </summary>
    /// <param name="relayCommandToGenerate">The command.</param>
    /// <returns>The name of the cancel method.</returns>
    public static string GetCancelMethodName(
        this RelayCommandToGenerate relayCommandToGenerate)
        => ToCancelMethodName(relayCommandToGenerate.CommandName);

    /// <summary>
    /// Gets the name of the method that cancels the command of the given name.
    /// </summary>
    /// <param name="commandName">The command name.</param>
    /// <returns>The name of the cancel method.</returns>
    public static string ToCancelMethodName(string commandName)
    {
        var index = commandName.LastIndexOf(NameConstants.Command, StringComparison.Ordinal);
        return "Cancel" + (index < 0
            ? commandName
            : commandName.Remove(index, NameConstants.Command.Length));
    }

    public static string GetGenericArgAsString(
        this RelayCommandToGenerate relayCommandToGenerate)
    {
        if (!relayCommandToGenerate.ParameterValues.IsEmpty)
        {
            return string.Empty;
        }

        var filteredParameterTypes = relayCommandToGenerate.GetParameterTypesWithoutCancellationToken();

        return filteredParameterTypes.Length switch
        {
            0 => string.Empty,
            1 => $"<{filteredParameterTypes[0]}>",
            _ => $"<({string.Join(", ", filteredParameterTypes)})>",
        };
    }

    public static string[] GetParameterTypesWithoutCancellationToken(
        this RelayCommandToGenerate relayCommandToGenerate)
        => relayCommandToGenerate.ParameterTypes
            .Where(t => !IsCancellationTokenTypeName(t))
            .ToArray();

    public static string[] GetParameterNamesWithoutCancellationToken(
        this RelayCommandToGenerate relayCommandToGenerate)
    {
        var parameterTypes = relayCommandToGenerate.ParameterTypes;
        var parameterNames = relayCommandToGenerate.ParameterNames;

        var result = new List<string>();

        for (var i = 0; i < parameterTypes.Count; i++)
        {
            if (!IsCancellationTokenTypeName(parameterTypes[i]))
            {
                result.Add(parameterNames[i]);
            }
        }

        return result.ToArray();
    }

    public static string? GetParameterValuesAsCommaSeparated(
        this RelayCommandToGenerate relayCommandToGenerate)
        => relayCommandToGenerate.ParameterValues.IsEmpty
            ? null
            : string.Join(", ", relayCommandToGenerate.ParameterValues);

    public static string? GetParameterTypesWithoutCancellationTokenAsItemNumberArgsAsCommaSeparated(
        this RelayCommandToGenerate relayCommandToGenerate)
    {
        var filteredParameterTypes = relayCommandToGenerate.GetParameterTypesWithoutCancellationToken();
        return filteredParameterTypes.Length > 0
            ? string.Join(", ", filteredParameterTypes.Select((_, i) => $"x.Item{i + 1}"))
            : null;
    }
}