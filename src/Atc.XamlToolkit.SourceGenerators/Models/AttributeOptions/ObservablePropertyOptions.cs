namespace Atc.XamlToolkit.SourceGenerators.Models.AttributeOptions;

/// <summary>
/// The options of an <c>[ObservableProperty]</c>, read with <see cref="AttributeArguments"/>, so the inspector
/// and the diagnostics read them the same way.
/// </summary>
/// <param name="PropertyName">The name given to the constructor; <c>null</c> when there is none.</param>
/// <param name="DependentPropertyNames"><c>DependentPropertyNames</c>; <c>null</c> when not set or <c>null</c>.</param>
/// <param name="DependentCommandNames"><c>DependentCommandNames</c>; <c>null</c> when not set or <c>null</c>.</param>
/// <param name="BeforeChangedCallback">The code of <c>BeforeChangedCallback</c>; <c>null</c> when not set, <c>null</c> or only white space.</param>
/// <param name="AfterChangedCallback">The code of <c>AfterChangedCallback</c>; <c>null</c> when not set, <c>null</c> or only white space.</param>
/// <param name="BroadcastOnChange">Whether <c>BroadcastOnChange</c> is <c>true</c>.</param>
/// <param name="UseIsDirty"><c>UseIsDirty</c>; <c>null</c> when not set.</param>
/// <param name="IsRequired">Whether <c>IsRequired</c> is <c>true</c>.</param>
/// <param name="GeneratePartialHooks">Whether <c>GeneratePartialHooks</c> is <c>true</c>.</param>
/// <param name="GenerateDocumentation"><c>GenerateDocumentation</c>; <c>null</c> when not set.</param>
/// <param name="SetterAccessModifier"><c>SetterAccessModifier</c> as a C# modifier; empty for public and when not set.</param>
internal sealed record ObservablePropertyOptions(
    string? PropertyName,
    IReadOnlyList<string>? DependentPropertyNames,
    IReadOnlyList<string>? DependentCommandNames,
    string? BeforeChangedCallback,
    string? AfterChangedCallback,
    bool BroadcastOnChange,
    bool? UseIsDirty,
    bool IsRequired,
    bool GeneratePartialHooks,
    bool? GenerateDocumentation,
    string SetterAccessModifier)
{
    /// <summary>
    /// Reads the options of an <c>[ObservableProperty]</c>.
    /// </summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>The options.</returns>
    public static ObservablePropertyOptions Read(AttributeData attribute)
    {
        var arguments = AttributeArguments.Of(attribute);
        var dependentPropertyNames = arguments.GetStrings(NameConstants.DependentPropertyNames)?
            .Select(x => x.Trim().ExtractInnerContent())
            .ToList();
        var dependentCommandNames = arguments.GetStrings(NameConstants.DependentCommandNames)?
            .Select(x => x.Trim())
            .ToList();

        return new ObservablePropertyOptions(
            arguments.GetConstructorString(),
            dependentPropertyNames,
            dependentCommandNames,
            GetCode(arguments, NameConstants.BeforeChangedCallback),
            GetCode(arguments, NameConstants.AfterChangedCallback),
            arguments.GetBool(NameConstants.BroadcastOnChange) == true,
            arguments.GetBool(NameConstants.UseIsDirty),
            arguments.GetBool(NameConstants.IsRequired) == true,
            arguments.GetBool(NameConstants.GeneratePartialHooks) == true,
            arguments.GetBool(NameConstants.GenerateDocumentation),
            arguments.GetAccessModifier(NameConstants.SetterAccessModifier));
    }

    /// <summary>
    /// Reads the names of a <c>[NotifyPropertyChangedFor]</c> or a <c>[NotifyCanExecuteChangedFor]</c>.
    /// </summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>The names.</returns>
    public static IReadOnlyList<string> ReadNotifyNames(AttributeData attribute)
        => AttributeArguments.Of(attribute).GetConstructorStrings();

    /// <summary>
    /// A callback that is empty or only white space has no code to run.
    /// </summary>
    private static string? GetCode(
        AttributeArguments arguments,
        string name)
        => arguments.GetString(name) is { } code && !string.IsNullOrWhiteSpace(code)
            ? code
            : null;
}