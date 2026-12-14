namespace Atc.XamlToolkit.Wpf.Tests.XUnitTestTypes;

/// <summary>
/// Tests that set <see cref="CommandErrorHandler.Default"/>. It is process-wide, so they run on their own: another
/// test cannot send its exceptions to the handler one of them set.
/// </summary>
[CollectionDefinition(nameof(DefaultErrorHandlerGroup), DisableParallelization = true)]
public sealed class DefaultErrorHandlerGroup;