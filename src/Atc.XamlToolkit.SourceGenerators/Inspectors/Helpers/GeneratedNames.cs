namespace Atc.XamlToolkit.SourceGenerators.Inspectors.Helpers;

/// <summary>
/// The names the members of a class generate, across its attached properties, dependency or
/// styled properties and routed events, so that a member of a later kind is not generated with a
/// name a member of an earlier kind generates already.
/// </summary>
internal sealed class GeneratedNames
{
    private readonly Dictionary<string, string> owners = new(StringComparer.Ordinal);

    /// <summary>
    /// Gets the names an attached property generates: its identifier field and its accessors.
    /// </summary>
    /// <param name="name">The name of the attached property.</param>
    /// <returns>The names.</returns>
    public static string[] OfAttachedProperty(string name)
        => [name + "Property", "Get" + name, "Set" + name];

    /// <summary>
    /// Gets the names a dependency or styled property generates: its identifier field and the property.
    /// </summary>
    /// <param name="name">The name of the property.</param>
    /// <returns>The names.</returns>
    public static string[] OfProperty(string name)
        => [name + "Property", name];

    /// <summary>
    /// Gets the names a routed event generates: its identifier field and the event.
    /// </summary>
    /// <param name="name">The name of the routed event.</param>
    /// <returns>The names.</returns>
    public static string[] OfRoutedEvent(string name)
        => [name + "Event", name];

    /// <summary>
    /// Adds the names one member generates.
    /// </summary>
    /// <param name="names">The names.</param>
    /// <param name="owner">The member, as the diagnostic describes it.</param>
    public void Add(
        IEnumerable<string> names,
        string owner)
    {
        foreach (var name in names)
        {
            if (!owners.ContainsKey(name))
            {
                owners.Add(name, owner);
            }
        }
    }

    /// <summary>
    /// Finds the first of the names that a member added before generates.
    /// </summary>
    /// <param name="names">The names another member would generate.</param>
    /// <returns>The name and the member that generates it, or <see langword="null"/>.</returns>
    public (string Name, string Owner)? FindClash(IEnumerable<string> names)
    {
        foreach (var name in names)
        {
            if (owners.TryGetValue(name, out var owner))
            {
                return (name, owner);
            }
        }

        return null;
    }
}