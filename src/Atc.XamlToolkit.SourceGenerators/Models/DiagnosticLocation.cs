namespace Atc.XamlToolkit.SourceGenerators.Models;

/// <summary>
/// Where a diagnostic points, as plain values. A pipeline model must not hold a
/// <see cref="Location"/>, which keeps the syntax tree and the compilation alive. Report the
/// diagnostic with <see cref="ToLocation(Compilation)"/>, from an output that is combined with
/// the compilation, so that it points into the syntax tree and #pragma and [SuppressMessage]
/// apply to it.
/// </summary>
/// <param name="FilePath">The path of the source file.</param>
/// <param name="Start">The start of the span in the file.</param>
/// <param name="Length">The length of the span.</param>
/// <param name="StartLine">The zero-based line the span starts on.</param>
/// <param name="StartCharacter">The zero-based character the span starts at.</param>
/// <param name="EndLine">The zero-based line the span ends on.</param>
/// <param name="EndCharacter">The zero-based character the span ends at.</param>
internal sealed record DiagnosticLocation(
    string FilePath,
    int Start,
    int Length,
    int StartLine,
    int StartCharacter,
    int EndLine,
    int EndCharacter)
{
    public static DiagnosticLocation? From(AttributeData attributeData)
    {
        if (attributeData.ApplicationSyntaxReference is not { } syntaxReference)
        {
            return null;
        }

        var lineSpan = syntaxReference.SyntaxTree.GetLineSpan(syntaxReference.Span);

        return new DiagnosticLocation(
            syntaxReference.SyntaxTree.FilePath,
            syntaxReference.Span.Start,
            syntaxReference.Span.Length,
            lineSpan.StartLinePosition.Line,
            lineSpan.StartLinePosition.Character,
            lineSpan.EndLinePosition.Line,
            lineSpan.EndLinePosition.Character);
    }

    public static DiagnosticLocation? From(Location location)
    {
        if (!location.IsInSource)
        {
            return null;
        }

        var lineSpan = location.GetLineSpan();

        return new DiagnosticLocation(
            lineSpan.Path,
            location.SourceSpan.Start,
            location.SourceSpan.Length,
            lineSpan.StartLinePosition.Line,
            lineSpan.StartLinePosition.Character,
            lineSpan.EndLinePosition.Line,
            lineSpan.EndLinePosition.Character);
    }

    /// <summary>
    /// Gets the location in the syntax tree of the file in the compilation, so that
    /// <c>#pragma warning disable</c> and <c>[SuppressMessage]</c> apply to a diagnostic reported
    /// there. When no single tree of the compilation has the path, or the span does not fit in
    /// it, the location is made from the path, which they do not apply to.
    /// </summary>
    /// <param name="compilation">The compilation the diagnostic is reported for.</param>
    /// <returns>The location.</returns>
    public Location ToLocation(Compilation compilation)
    {
        SyntaxTree? syntaxTree = null;

        foreach (var tree in compilation.SyntaxTrees)
        {
            if (!string.Equals(tree.FilePath, FilePath, StringComparison.Ordinal))
            {
                continue;
            }

            if (syntaxTree is not null)
            {
                return ToPathLocation();
            }

            syntaxTree = tree;
        }

        return syntaxTree is not null && Start + Length <= syntaxTree.Length
            ? Location.Create(syntaxTree, new TextSpan(Start, Length))
            : ToPathLocation();
    }

    private Location ToPathLocation()
        => Location.Create(
            FilePath,
            new TextSpan(Start, Length),
            new LinePositionSpan(
                new LinePosition(StartLine, StartCharacter),
                new LinePosition(EndLine, EndCharacter)));
}