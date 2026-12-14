// ReSharper disable once CheckNamespace
namespace Atc.XamlToolkit;

/// <summary>
/// A message recipient of the <see cref="Messaging.Messenger"/>: its weakly held action, and the token it registered with.
/// </summary>
/// <param name="Action">The action.</param>
/// <param name="Token">The token, or <see langword="null"/> for none.</param>
internal readonly record struct WeakActionAndToken(
    WeakAction? Action,
    object? Token);