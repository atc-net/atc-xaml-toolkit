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

    public static string GetImplementationType(
        this RelayCommandToGenerate relayCommandToGenerate)
        => relayCommandToGenerate.UseTask
            ? QualifiedNames.RelayCommandAsync
            : QualifiedNames.RelayCommand;

    public static string GetCommandAsPropertyName(
        this RelayCommandToGenerate relayCommandToGenerate)
        => char.ToUpperInvariant(relayCommandToGenerate.CommandName[0]) + relayCommandToGenerate.CommandName.Substring(1);

    public static string GetCommandAsFieldName(
        this RelayCommandToGenerate relayCommandToGenerate)
        => char.ToLowerInvariant(relayCommandToGenerate.CommandName[0]) + relayCommandToGenerate.CommandName.Substring(1);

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