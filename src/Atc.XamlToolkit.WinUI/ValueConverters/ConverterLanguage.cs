// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.ValueConverters;

/// <summary>
/// Turns the language a WinUI binding passes to its converter into a culture.
/// </summary>
internal static class ConverterLanguage
{
    /// <summary>
    /// Gets the culture the <c>ConverterLanguage</c> of the binding names.
    /// </summary>
    /// <param name="language">The language tag the binding passed, such as <c>da-DK</c>.</param>
    /// <returns>
    /// The culture of the language tag, or <see cref="CultureInfo.CurrentCulture"/> when the binding
    /// sets no <c>ConverterLanguage</c> (WinUI then passes an empty string) or the tag names no culture.
    /// </returns>
    public static CultureInfo ToCulture(string? language)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            return CultureInfo.CurrentCulture;
        }

        try
        {
            return CultureInfo.GetCultureInfo(language);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.CurrentCulture;
        }
    }
}