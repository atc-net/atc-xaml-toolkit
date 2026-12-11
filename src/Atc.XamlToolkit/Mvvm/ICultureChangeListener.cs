namespace Atc.XamlToolkit.Mvvm;

/// <summary>
/// An object that follows a culture switch: <see cref="CultureChange.NotifyChanged"/> calls it when
/// the language or the formats of the user interface change.
/// </summary>
/// <remarks>
/// The source generator implements this interface on a view model with <see cref="NotifyOnCultureChangeAttribute"/>
/// members. Implement it yourself only for an object the generator does not handle, and register it with
/// <see cref="CultureChange.Register"/> unless it derives from <see cref="ObservableObject"/>, which registers itself.
/// </remarks>
[SuppressMessage("Design", "CA1030:Use events where appropriate", Justification = "OK - called by CultureChange, not an event source.")]
public interface ICultureChangeListener
{
    /// <summary>
    /// Phase 1 of a culture switch: rebuild the state that depends on the culture, such as cached texts.
    /// <see cref="CultureChange.NotifyChanged"/> calls this on every listener before it calls
    /// <see cref="RaiseCultureDependentProperties"/> on any of them, so a property raised in phase 2 can read the
    /// refreshed state of another object.
    /// </summary>
    void RefreshCultureDependentState();

    /// <summary>
    /// Phase 2 of a culture switch: raise <see cref="INotifyPropertyChanged.PropertyChanged"/> for the properties
    /// whose value depends on the culture.
    /// </summary>
    void RaiseCultureDependentProperties();
}