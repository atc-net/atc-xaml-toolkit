namespace Atc.XamlToolkit.SourceGenerators.Models.AttributeOptions;

/// <summary>
/// The options of a <c>[RelayCommand]</c>, read with <see cref="AttributeArguments"/>, so the inspector and
/// the diagnostics read them the same way.
/// </summary>
/// <param name="CommandName">The name given to the constructor; <c>null</c> when there is none.</param>
/// <param name="CanExecute">The member named by <c>CanExecute</c>; <c>null</c> when not set, <c>null</c> or only white space.</param>
/// <param name="InvertCanExecute">Whether <c>InvertCanExecute</c> is <c>true</c>.</param>
/// <param name="ParameterValues">The values the command passes to the method, as C# expressions.</param>
/// <param name="ParameterValuesAreCopiedAsWritten">Whether the values are copied as written, as they do not bind, so what they convert to is not known.</param>
/// <param name="ExecuteOnBackgroundThread">Whether <c>ExecuteOnBackgroundThread</c> is <c>true</c>.</param>
/// <param name="AutoSetIsBusy">Whether <c>AutoSetIsBusy</c> is <c>true</c>.</param>
/// <param name="SupportsCancellation">Whether <c>SupportsCancellation</c> is <c>true</c>.</param>
/// <param name="GenerateDocumentation"><c>GenerateDocumentation</c>; <c>null</c> when not set.</param>
internal sealed record RelayCommandOptions(
    string? CommandName,
    string? CanExecute,
    bool InvertCanExecute,
    IReadOnlyList<string> ParameterValues,
    bool ParameterValuesAreCopiedAsWritten,
    bool ExecuteOnBackgroundThread,
    bool AutoSetIsBusy,
    bool SupportsCancellation,
    bool? GenerateDocumentation)
{
    /// <summary>
    /// Reads the options of a <c>[RelayCommand]</c>.
    /// </summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>The options.</returns>
    public static RelayCommandOptions Read(AttributeData attribute)
    {
        var arguments = AttributeArguments.Of(attribute);
        var canExecute = arguments.GetString(NameConstants.CanExecute);
        var (parameterValues, parameterValuesAreCopiedAsWritten) = ReadParameterValues(arguments);

        return new RelayCommandOptions(
            arguments.GetConstructorString(),
            string.IsNullOrWhiteSpace(canExecute) ? null : canExecute!.ExtractInnerContent(),
            arguments.GetBool(NameConstants.InvertCanExecute) == true,
            parameterValues,
            parameterValuesAreCopiedAsWritten,
            arguments.GetBool(NameConstants.ExecuteOnBackgroundThread) == true,
            arguments.GetBool(NameConstants.AutoSetIsBusy) == true,
            arguments.GetBool(NameConstants.SupportsCancellation) == true,
            arguments.GetBool(NameConstants.GenerateDocumentation));
    }

    /// <summary>
    /// ParameterValue, else ParameterValues, as C# expressions. A bound constant is rendered as a literal (a
    /// quoted string, true or false, an enum value with global:: and its type's namespace). A value that does
    /// not resolve, as while its name is typed, is copied as written; then the compiler has no typed array
    /// either, so every element is copied as written. A null array has no values.
    /// </summary>
    private static (IReadOnlyList<string> Values, bool AreCopiedAsWritten) ReadParameterValues(
        AttributeArguments arguments)
    {
        if (arguments.TryGetConstant(NameConstants.ParameterValue, out var parameterValue) &&
            parameterValue.Kind != TypedConstantKind.Array)
        {
            return ([parameterValue.ToQualifiedCSharpString()], false);
        }

        if (arguments.FindExpression(NameConstants.ParameterValue) is { } parameterValueExpression)
        {
            return ([parameterValueExpression.ToString()], true);
        }

        if (arguments.TryGetConstant(NameConstants.ParameterValues, out var parameterValues) &&
            parameterValues.Kind == TypedConstantKind.Array &&
            (parameterValues.IsNull || parameterValues.Values.All(x => x.Kind is not (TypedConstantKind.Error or TypedConstantKind.Array))))
        {
            return parameterValues.IsNull
                ? ([], false)
                : (parameterValues.Values
                    .Select(x => x.ToQualifiedCSharpString())
                    .ToList(), false);
        }

        return arguments.FindExpression(NameConstants.ParameterValues) is { } parameterValuesExpression
            ? (AttributeArguments.GetElementExpressions(parameterValuesExpression)
                .Select(x => x.ToString())
                .ToList(), true)
            : ([], false);
    }
}