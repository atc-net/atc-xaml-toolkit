// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.Mvvm;

/// <summary>
/// Marks a property whose value depends on the culture, so the source generator raises
/// <see cref="INotifyPropertyChanged.PropertyChanged"/> for it when <see cref="CultureChange.NotifyChanged"/> is called.
/// </summary>
/// <remarks>
/// <para>
/// On an <see cref="ObservablePropertyAttribute"/> field, the generated property is raised. On a property declared
/// in the class (a hand-written getter or a <see cref="ComputedPropertyAttribute"/>), that property is raised. On
/// the class, the class follows the culture even when no member is marked: use it for a view model that keeps its
/// texts in fields and makes them again in <c>OnCultureChanged()</c>.
/// </para>
/// <para>
/// The class must be <see langword="partial"/>. Add a <c>partial void OnCultureChanged()</c> method to rebuild
/// texts the view model keeps in fields; it runs before any property is raised.
/// </para>
/// </remarks>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class NotifyOnCultureChangeAttribute : Attribute;