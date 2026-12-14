namespace Atc.XamlToolkit.Tests.XUnitTestTypes;

/// <summary>
/// Tests that replace <see cref="Messenger.Default"/>. The default is process-wide, so they
/// run on their own: another test cannot see the messenger one of them put in its place.
/// </summary>
[CollectionDefinition(nameof(DefaultMessengerGroup), DisableParallelization = true)]
public sealed class DefaultMessengerGroup;