namespace Atc.XamlToolkit.Wpf.Tests.XUnitTestTypes;

/// <summary>
/// Tests that call <see cref="CultureChange.NotifyChanged"/>. The registry is process-wide, so they
/// run on their own: a notification from one test cannot reach the listeners of another.
/// </summary>
[CollectionDefinition(nameof(CultureChangeGroup), DisableParallelization = true)]
public sealed class CultureChangeGroup;