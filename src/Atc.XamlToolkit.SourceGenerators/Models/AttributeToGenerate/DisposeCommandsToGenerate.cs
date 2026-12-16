// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.SourceGenerators.Models.ToGenerate;

/// <summary>
/// The <c>DisposeCommands()</c> method of a class with async commands, declared as its base classes let it be.
/// </summary>
/// <param name="Modifiers">
/// The modifiers: <c>public virtual</c>, <c>public</c> in a sealed class, an <c>override</c> with the accessibility of
/// the base class's method, or <c>new</c> over a member of the name that cannot be overridden.
/// </param>
/// <param name="CallsBase">Whether it also calls the base class's method, which disposes the base class's commands.</param>
internal sealed record DisposeCommandsToGenerate(
    string Modifiers,
    bool CallsBase);