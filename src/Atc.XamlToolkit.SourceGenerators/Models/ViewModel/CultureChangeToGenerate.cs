// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.SourceGenerators.Models.ViewModel;

/// <summary>
/// The culture-change part of a view model: the properties raised on a culture switch, in
/// declaration order.
/// </summary>
/// <param name="PropertyNames">The names of the properties to raise.</param>
/// <param name="OverridesBase">
/// True when a base class already implements <c>ICultureChangeListener</c> with the generated
/// virtual methods: the class overrides them and calls the base class first.
/// </param>
/// <param name="IsSealed">True when the class is sealed: the methods are private.</param>
internal sealed record CultureChangeToGenerate(
    EquatableArray<string> PropertyNames,
    bool OverridesBase,
    bool IsSealed);