namespace Atc.XamlToolkit.Tests.XUnitTestTypes;

/// <summary>
/// Tests that set <see cref="Atc.XamlToolkit.Command.CommandErrorHandler.Default"/>. The default is process-wide,
/// so they run on their own: no other test's command can send its exception to the handler one of them set.
/// </summary>
[CollectionDefinition(nameof(DefaultErrorHandlerGroup), DisableParallelization = true)]
public sealed class DefaultErrorHandlerGroup;