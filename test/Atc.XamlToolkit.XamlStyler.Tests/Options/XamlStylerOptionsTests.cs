namespace Atc.XamlToolkit.XamlStyler.Tests.Options;

public sealed class XamlStylerOptionsTests
{
    [Fact]
    public void DefaultOptions_HasExpectedIndentSize()
    {
        // Arrange & Act
        var options = new XamlStylerOptions();

        // Assert
        options.IndentSize.Should().Be(4);
    }

    [Fact]
    public void DefaultOptions_HasExpectedAttributesTolerance()
    {
        // Arrange & Act
        var options = new XamlStylerOptions();

        // Assert
        options.AttributesTolerance.Should().Be(2);
    }

    [Fact]
    public void DefaultOptions_EnableAttributeReordering_IsTrue()
    {
        // Arrange & Act
        var options = new XamlStylerOptions();

        // Assert
        options.EnableAttributeReordering.Should().BeTrue();
    }

    [Fact]
    public void DefaultOptions_RemoveEndingTagOfEmptyElement_IsTrue()
    {
        // Arrange & Act
        var options = new XamlStylerOptions();

        // Assert
        options.RemoveEndingTagOfEmptyElement.Should().BeTrue();
    }

    [Fact]
    public void DefaultOptions_SpaceBeforeClosingSlash_IsTrue()
    {
        // Arrange & Act
        var options = new XamlStylerOptions();

        // Assert
        options.SpaceBeforeClosingSlash.Should().BeTrue();
    }

    [Fact]
    public void DefaultOptions_ReorderVSM_IsLast()
    {
        // Arrange & Act
        var options = new XamlStylerOptions();

        // Assert
        options.ReorderVSM.Should().Be(VisualStateManagerRule.Last);
    }

    [Fact]
    public void DefaultOptions_LineEnding_IsPreserve()
    {
        // Arrange & Act
        var options = new XamlStylerOptions();

        // Assert
        options.LineEnding.Should().Be(LineEnding.Preserve);
    }

    [Fact]
    public void Clone_ReturnsIndependentCopy()
    {
        // Arrange
        var original = new XamlStylerOptions();
        var clone = original.Clone();

        // Act
        clone.IndentSize = 8;
        clone.AttributesTolerance = 99;

        // Assert
        original.IndentSize.Should().Be(4);
        original.AttributesTolerance.Should().Be(2);
    }

    [Fact]
    public void Clone_CopiesTheRuleGroups_SoAChangeToTheCloneLeavesTheOriginal()
    {
        // Arrange
        var original = new XamlStylerOptions();
        var firstGroup = original.AttributeOrderingRuleGroups[0];

        // Act
        var clone = original.Clone();
        clone.AttributeOrderingRuleGroups[0] = "Changed";

        // Assert
        original.AttributeOrderingRuleGroups[0].Should().Be(firstGroup);
    }

    [Fact]
    public void Parse_EmptyObject_GivesTheDefaults()
    {
        // Act
        var parsed = XamlStylerOptions.Parse("{}");

        // Assert
        XamlStylerConfigFile.CreateJson(parsed).Should().Be(XamlStylerConfigFile.CreateJson(new XamlStylerOptions()));
    }

    [Fact]
    public void Clone_CopiesLineEnding()
    {
        // Arrange
        var original = new XamlStylerOptions { LineEnding = LineEnding.LF };

        // Act
        var clone = original.Clone();

        // Assert
        clone.LineEnding.Should().Be(LineEnding.LF);
    }

    [Fact]
    public void Parse_SettingWrittenWithItsCSharpName_IsRead()
    {
        // Act
        var options = XamlStylerOptions.Parse("""{ "ThicknessStyle": 0, "AttributesTolerance": 5 }""");

        // Assert
        options.ThicknessStyle.Should().Be(ThicknessStyle.None);
        options.AttributesTolerance.Should().Be(5);
    }
}