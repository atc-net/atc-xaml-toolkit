namespace Atc.XamlToolkit.SourceGenerators.Tests.Refactorings;

/// <summary>
/// Two conversions applied at once must not replace the same text twice: a reference that contains another, such as
/// <c>this.next.count</c> around <c>this.next</c>, is built from the text as it was, and would drop the other's change.
/// </summary>
public sealed class FieldConversionsTests
{
    private static readonly DocumentId Document = DocumentId.CreateNewId(ProjectId.CreateNewId());
    private static readonly DocumentId OtherDocument = DocumentId.CreateNewId(ProjectId.CreateNewId());

    /// <summary>
    /// Whether two conversions conflict, by the spans of their declarations and references in one document.
    /// </summary>
    /// <param name="leftDeclaration">The start of one declaration, 10 characters long.</param>
    /// <param name="leftReference">The start of that conversion's reference.</param>
    /// <param name="leftReferenceLength">The length of that conversion's reference.</param>
    /// <param name="rightDeclaration">The start of the other declaration, 10 characters long.</param>
    /// <param name="rightReference">The start of the other conversion's reference.</param>
    /// <param name="rightReferenceLength">The length of the other conversion's reference.</param>
    /// <param name="expected">Whether they conflict.</param>
    [Theory]
    [InlineData(0, 100, 15, 20, 100, 9, true)]
    [InlineData(0, 100, 9, 20, 100, 9, true)]
    [InlineData(0, 100, 9, 20, 104, 9, true)]
    [InlineData(0, 100, 9, 20, 110, 9, false)]
    [InlineData(0, 100, 9, 20, 109, 9, false)]
    [InlineData(0, 22, 4, 20, 100, 9, false)]
    [InlineData(0, 100, 9, 0, 200, 9, true)]
    public void Conflict_ByTheSpansOfOneDocument(
        int leftDeclaration,
        int leftReference,
        int leftReferenceLength,
        int rightDeclaration,
        int rightReference,
        int rightReferenceLength,
        bool expected)
    {
        var left = Conversion(Document, leftDeclaration, leftReference, leftReferenceLength);
        var right = Conversion(Document, rightDeclaration, rightReference, rightReferenceLength);

        FieldConversions.Conflict(left, right).Should().Be(expected);
        FieldConversions.Conflict(right, left).Should().Be(expected);
    }

    [Fact]
    public void Conflict_OfTheSameSpansInTwoDocuments_IsFalse()
    {
        var left = Conversion(Document, 0, 100, 9);
        var right = Conversion(OtherDocument, 0, 100, 9);

        FieldConversions.Conflict(left, right).Should().BeFalse();
    }

    private static FieldConversionStub Conversion(
        DocumentId document,
        int declarationStart,
        int referenceStart,
        int referenceLength)
        => new(
            document,
            new Microsoft.CodeAnalysis.Text.TextSpan(declarationStart, 10),
            [new FieldReferenceReplacement(document, new Microsoft.CodeAnalysis.Text.TextSpan(referenceStart, referenceLength), Microsoft.CodeAnalysis.CSharp.SyntaxFactory.IdentifierName("Name"))]);
}