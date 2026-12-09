namespace Atc.XamlToolkit.Wpf.Tests.XUnitTestTypes;

/// <summary>
/// Tests that listen to the process-wide WPF data binding trace source. They run on their own,
/// after the parallel tests, so a binding error raised by another test cannot reach them.
/// </summary>
[CollectionDefinition(nameof(ProcessWideTraceGroup), DisableParallelization = true)]
public sealed class ProcessWideTraceGroup;