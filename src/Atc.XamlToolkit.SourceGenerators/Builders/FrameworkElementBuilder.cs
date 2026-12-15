namespace Atc.XamlToolkit.SourceGenerators.Builders;

internal sealed class FrameworkElementBuilder : CommandBuilderBase
{
    /// <summary>
    /// The suffix of the static field that keeps the subscription of a property's changed handler on Avalonia.
    /// </summary>
    public const string SubscriptionFieldSuffix = "PropertyChangedSubscription";

    /// <summary>
    /// Gets the names a subscription field must not take: those of members of the class, and those
    /// given to the subscription fields generated so far.
    /// </summary>
    public ISet<string> TakenSubscriptionFieldNames { get; } = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>
    /// Gets the name of the field that keeps the subscription of a property's changed handler: the
    /// property name and the suffix, with a number added while the name is taken. The name is then taken.
    /// </summary>
    /// <param name="propertyName">The name of the property.</param>
    /// <returns>The name of the field.</returns>
    public string TakeSubscriptionFieldName(string propertyName)
    {
        var name = propertyName.EnsureFirstCharacterToLower() + SubscriptionFieldSuffix;
        var candidate = name;
        var number = 1;

        while (!TakenSubscriptionFieldNames.Add(candidate))
        {
            number++;
            candidate = name + number.ToString(CultureInfo.InvariantCulture);
        }

        return candidate;
    }
}