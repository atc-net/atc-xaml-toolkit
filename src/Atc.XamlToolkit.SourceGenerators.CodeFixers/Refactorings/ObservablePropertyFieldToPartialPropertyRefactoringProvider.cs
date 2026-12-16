namespace Atc.XamlToolkit.SourceGenerators.CodeFixers.Refactorings;

/// <summary>
/// Turns an <c>[ObservableProperty]</c> field into a partial property (C# 14): <c>private string name =
/// string.Empty;</c> becomes <c>public partial string Name { get; set; } = string.Empty;</c>, and every reference to
/// the field becomes the property.
/// </summary>
/// <remarks>
/// The name, <c>SetterAccessModifier</c> and <c>IsRequired</c> of the attribute become the property's name, the
/// modifier of its <c>set</c> accessor and <c>required</c>; an attribute not valid on a property stays on the backing
/// field (<c>[field: NonSerialized]</c>). Where the conversion cannot compile or would change what the code does, it is
/// not offered (see <see cref="PartialPropertyConversion"/>).
/// </remarks>
[ExportCodeRefactoringProvider(LanguageNames.CSharp, Name = nameof(ObservablePropertyFieldToPartialPropertyRefactoringProvider))]
[Shared]
public sealed class ObservablePropertyFieldToPartialPropertyRefactoringProvider : CodeRefactoringProvider
{
    /// <inheritdoc />
    public override async Task ComputeRefactoringsAsync(
        CodeRefactoringContext context)
    {
        var document = context.Document;
        var root = await document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root?.FindNode(context.Span).FirstAncestorOrSelf<FieldDeclarationSyntax>() is not { } fieldDeclaration ||
            fieldDeclaration.Declaration.Variables.Any(x => x.Initializer?.Span.Contains(context.Span) == true) ||
            fieldDeclaration.SyntaxTree.Options is not CSharpParseOptions { LanguageVersion: >= LanguageVersion.CSharp14 })
        {
            return;
        }

        var semanticModel = await document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
        if (semanticModel is null ||
            await PartialPropertyConversion.CreateAsync(document, semanticModel, fieldDeclaration, context.CancellationToken).ConfigureAwait(false) is not { } conversion)
        {
            return;
        }

        var solution = document.Project.Solution;
        context.RegisterRefactoring(
            CodeAction.Create(
                $"Convert to partial property '{conversion.PropertyName}'",
                cancellationToken => conversion.ApplyAsync(solution, cancellationToken),
                nameof(ObservablePropertyFieldToPartialPropertyRefactoringProvider)));
    }
}