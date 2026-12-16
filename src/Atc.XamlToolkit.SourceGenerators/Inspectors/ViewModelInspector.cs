namespace Atc.XamlToolkit.SourceGenerators.Inspectors;

internal static class ViewModelInspector
{
    internal static ViewModelInspectorResult Inspect(
        Compilation compilation,
        INamedTypeSymbol viewModelClassSymbol,
        bool inheritFromViewModel,
        CancellationToken cancellationToken)
    {
        var memberSymbols = viewModelClassSymbol.GetMembers();

        cancellationToken.ThrowIfCancellationRequested();

        var propertiesToGenerate = ObservablePropertyInspector.Inspect(
            compilation,
            viewModelClassSymbol,
            memberSymbols,
            inheritFromViewModel);

        cancellationToken.ThrowIfCancellationRequested();

        var relayCommands = RelayCommandInspector.Inspect(
            compilation,
            viewModelClassSymbol,
            memberSymbols);

        cancellationToken.ThrowIfCancellationRequested();

        var computedPropertiesToGenerate = ComputedPropertyInspector.Inspect(
            viewModelClassSymbol,
            memberSymbols,
            propertiesToGenerate);

        return new ViewModelInspectorResult(
            propertiesToGenerate,
            relayCommands.Commands,
            computedPropertiesToGenerate)
        {
            DuplicateCommands = relayCommands.DuplicateCommands,
            InheritedCommands = relayCommands.InheritedCommands,
            DisposeCommands = relayCommands.DisposeCommands,
        };
    }
}