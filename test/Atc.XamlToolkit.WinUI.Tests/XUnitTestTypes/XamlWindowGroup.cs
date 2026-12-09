namespace Atc.XamlToolkit.WinUI.Tests.XUnitTestTypes;

/// <summary>
/// Tests that open a WinUI window. They share one UI thread with XAML (<see cref="XamlUiThread"/>)
/// and run one after another, after the parallel tests, so one window is open at a time.
/// </summary>
[CollectionDefinition(nameof(XamlWindowGroup), DisableParallelization = true)]
public sealed class XamlWindowGroup : ICollectionFixture<XamlUiThread>;