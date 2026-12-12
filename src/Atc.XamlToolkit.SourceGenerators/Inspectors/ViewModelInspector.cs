namespace Atc.XamlToolkit.SourceGenerators.Inspectors;

internal static class ViewModelInspector
{
    internal static ViewModelInspectorResult Inspect(
        Compilation compilation,
        INamedTypeSymbol viewModelClassSymbol,
        bool inheritFromViewModel)
    {
        var memberSymbols = viewModelClassSymbol.GetMembers();

        var propertiesToGenerate = ObservablePropertyInspector.Inspect(
            compilation,
            viewModelClassSymbol,
            memberSymbols,
            inheritFromViewModel);

        var duplicateCommands = new List<DuplicateCommandToReport>();
        var relayCommandsToGenerate = RelayCommandInspector.Inspect(
            viewModelClassSymbol,
            memberSymbols,
            duplicateCommands);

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