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

        var duplicateCommands = new List<DuplicateCommandToReport>();
        var relayCommandsToGenerate = RelayCommandInspector.Inspect(
            compilation,
            viewModelClassSymbol,
            memberSymbols,
            duplicateCommands);

        cancellationToken.ThrowIfCancellationRequested();

        var computedPropertiesToGenerate = ComputedPropertyInspector.Inspect(
            viewModelClassSymbol,
            memberSymbols,
            propertiesToGenerate);

        return new ViewModelInspectorResult(
            propertiesToGenerate,
            relayCommandsToGenerate,
            computedPropertiesToGenerate)
        {
            DuplicateCommands = duplicateCommands,
        };
    }
}