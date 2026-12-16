namespace Atc.XamlToolkit.XamlStyler.Tests.Processing;

public sealed class XamlFileFormatterTests
{
    private const string UnformattedXaml =
        "<Window xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" Title=\"Test\" Height=\"450\" Width=\"800\">\n" +
        "<Grid><TextBlock Text=\"Hello\" Margin=\"10\" /></Grid>\n" +
        "</Window>";

    [Fact]
    public void FormatText_UnformattedXaml_ReturnsChanged()
    {
        // Arrange
        var formatter = new XamlFileFormatter();

        // Act
        var result = formatter.FormatText(UnformattedXaml, new XamlStylerSettings(new XamlStylerOptions()));

        // Assert
        result.Status.Should().Be(XamlFormatStatus.Changed);
        result.FormattedText.Should().NotBe(UnformattedXaml);
        result.Written.Should().BeFalse();
    }

    [Fact]
    public void FormatText_FormattedOutput_IsUnchangedOnTheNextRun()
    {
        // Arrange
        var formatter = new XamlFileFormatter();
        var settings = new XamlStylerSettings(new XamlStylerOptions());
        var formatted = formatter.FormatText(UnformattedXaml, settings).FormattedText!;

        // Act
        var result = formatter.FormatText(formatted, settings);

        // Assert
        result.Status.Should().Be(XamlFormatStatus.Unchanged);
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void FormatText_FormattedOutputWithEitherLineBreak_IsUnchangedOnTheNextRun(
        string lineBreak)
    {
        // Arrange
        var formatter = new XamlFileFormatter();
        var settings = new XamlStylerSettings(new XamlStylerOptions());
        var input = UnformattedXaml.Replace("\n", lineBreak, StringComparison.Ordinal);
        var formatted = formatter.FormatText(input, settings).FormattedText!;

        // Act
        var result = formatter.FormatText(formatted, settings);

        // Assert
        result.Status.Should().Be(XamlFormatStatus.Unchanged);
        result.FormattedText.Should().Be(formatted);
    }

    /// <summary>
    /// A formatted document whose line breaks are mixed is formatted already, but its line breaks still become
    /// those of its first line.
    /// </summary>
    [Fact]
    public void FormatText_FormattedTextWithMixedLineBreaks_GetsTheLineBreakOfItsFirstLine()
    {
        // Arrange
        var formatter = new XamlFileFormatter();
        var settings = new XamlStylerSettings(new XamlStylerOptions());
        var formatted = formatter.FormatText(UnformattedXaml, settings).FormattedText!;
        var firstLineFeed = formatted.IndexOf('\n', StringComparison.Ordinal);
        var mixed = formatted[..(firstLineFeed + 1)] + formatted[(firstLineFeed + 1)..].Replace("\n", "\r\n", StringComparison.Ordinal);

        // Act
        var result = formatter.FormatText(mixed, settings);

        // Assert
        result.Status.Should().Be(XamlFormatStatus.Changed);
        result.FormattedText.Should().Be(formatted);
    }

    /// <summary>
    /// The styler puts a comment on a line of its own, which in xml:space="preserve" content adds
    /// text that is shown, once more on every run.
    /// </summary>
    [Fact]
    public void FormatText_CommentInPreservedContent_ReturnsErrorAndNoText()
    {
        // Arrange
        var formatter = new XamlFileFormatter();
        const string xaml = "<TextBlock xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xml:space=\"preserve\"><Run Text=\"a\" /> <!-- c --> <Run Text=\"b\" /></TextBlock>";

        // Act
        var result = formatter.FormatText(xaml, new XamlStylerSettings(new XamlStylerOptions()));

        // Assert
        result.Status.Should().Be(XamlFormatStatus.Error);
        result.ErrorMessage.Should().Contain("text");
        result.FormattedText.Should().BeNull();
    }

    [Fact]
    public void FormatText_PreservedContentWithoutAComment_IsFormatted()
    {
        // Arrange
        var formatter = new XamlFileFormatter();
        const string xaml = "<Grid xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"><TextBlock Margin=\"1\" xml:space=\"preserve\">a  <Run Text=\"b\" />  c\n   d</TextBlock><Button Width=\"10\" Content=\"A\" /></Grid>";

        // Act
        var result = formatter.FormatText(xaml, new XamlStylerSettings(new XamlStylerOptions()));

        // Assert
        result.Status.Should().Be(XamlFormatStatus.Changed, result.ErrorMessage);
        result.FormattedText.Should().Contain("a  <Run Text=\"b\" />  c\n   d</TextBlock>");
    }

    [Fact]
    public void FormatText_InvalidXaml_ReturnsErrorWithLineAndColumn()
    {
        // Arrange
        var formatter = new XamlFileFormatter();

        // Act
        var result = formatter.FormatText("<Grid>\n  <Button>\n</Grid>", new XamlStylerSettings(new XamlStylerOptions()));

        // Assert
        result.Status.Should().Be(XamlFormatStatus.Error);
        result.ErrorMessage.Should().NotBeNullOrEmpty();
        result.ErrorLine.Should().Be(3);
        result.ErrorColumn.Should().BeGreaterThan(0);
        result.FormattedText.Should().BeNull();
    }

    /// <summary>
    /// The styler masks entity references and xmlns prefixes before it parses; an error after one
    /// on the same line must still point at the column of the file, and quote the file's text.
    /// </summary>
    /// <param name="xaml">The invalid XAML, with an entity reference or an xmlns prefix before the error.</param>
    /// <param name="sameLengthWithoutMaskedText">The same XAML with that text replaced by text of the same length, which gives the expected position.</param>
    [Theory]
    [InlineData("<Grid xmlns=\"urn:a\">\n  <TextBlock Text=\"a &amp; b\" Tag=x />\n</Grid>", "<Grid xmlns=\"urn:a\">\n  <TextBlock Text=\"a XXXXX b\" Tag=x />\n</Grid>")]
    [InlineData("<Grid xmlns=\"urn:a\">\n  <TextBlock Text=\"&#x2014;&lt;&gt;\" Tag=x />\n</Grid>", "<Grid xmlns=\"urn:a\">\n  <TextBlock Text=\"XXXXXXXXXXXXXXXX\" Tag=x />\n</Grid>")]
    [InlineData("<Grid xmlns=\"urn:a\" xmlns:local=\"urn:b\" Tag=x />", "<Grid xmlns=\"urn:a\" xmlns_local=\"urn:b\" Tag=x />")]
    public void FormatText_InvalidXamlAfterAMaskedText_ReportsTheColumnOfTheFile(
        string xaml,
        string sameLengthWithoutMaskedText)
    {
        // Arrange
        var formatter = new XamlFileFormatter();
        var settings = new XamlStylerSettings(new XamlStylerOptions());
        var expected = formatter.FormatText(sameLengthWithoutMaskedText, settings);

        // Act
        var result = formatter.FormatText(xaml, settings);

        // Assert
        result.Status.Should().Be(XamlFormatStatus.Error);
        result.ErrorLine.Should().Be(expected.ErrorLine);
        result.ErrorColumn.Should().Be(expected.ErrorColumn);
    }

    [Fact]
    public void FormatText_InvalidXamlWithAnEntityInTheQuotedText_QuotesTheTextOfTheFile()
    {
        // Arrange
        var formatter = new XamlFileFormatter();

        // Act
        var result = formatter.FormatText("<Grid xmlns=\"urn:a\"><a&amp;b></c></Grid>", new XamlStylerSettings(new XamlStylerOptions()));

        // Assert
        result.Status.Should().Be(XamlFormatStatus.Error);
        result.ErrorMessage.Should().Contain("a&amp;b").And.NotContain("__amp__").And.NotContain("__scln__");
    }

    /// <summary>
    /// The styler formats an undeclared entity reference as text, but the content guard cannot
    /// read the original to check the result, so nothing is written.
    /// </summary>
    [Fact]
    public void FormatText_UndeclaredEntityReference_ReturnsErrorAndNoText()
    {
        // Arrange
        var formatter = new XamlFileFormatter();
        const string xaml = "<Grid xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"><TextBlock>a&nbsp;b</TextBlock></Grid>";

        // Act
        var result = formatter.FormatText(xaml, new XamlStylerSettings(new XamlStylerOptions()));

        // Assert
        result.Status.Should().Be(XamlFormatStatus.Error);
        result.ErrorMessage.Should().Contain("nbsp");
        result.FormattedText.Should().BeNull();
    }

    /// <summary>
    /// The styler puts a comment on a line of its own; next to inline content without white space that
    /// adds a space that is shown. (An element that is not inline stays where it is, as text does.)
    /// </summary>
    /// <param name="content">The content of the TextBlock, with a comment next to inline content.</param>
    [Theory]
    [InlineData("<Run Text=\"x\" /><!-- c -->world")]
    public void FormatText_LineBreakAddedInInlineContent_ReturnsErrorAndNoText(
        string content)
    {
        // Arrange
        var formatter = new XamlFileFormatter();
        var xaml = $"<TextBlock xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\">{content}</TextBlock>";

        // Act
        var result = formatter.FormatText(xaml, new XamlStylerSettings(new XamlStylerOptions()));

        // Assert
        result.Status.Should().Be(XamlFormatStatus.Error);
        result.ErrorMessage.Should().Contain("inline content");
        result.FormattedText.Should().BeNull();
    }

    /// <summary>
    /// Before, the styler put the Button on a line of its own and the content check stopped the file.
    /// </summary>
    /// <param name="content">The content of the TextBlock, inline content with a Button in it.</param>
    [Theory]
    [InlineData("a<Run Text=\"x\" />b<Button />c")]
    [InlineData("<Run Text=\"x\" /><Button /><Button />")]
    public void FormatText_InlineContentWithAnElementThatIsNotInline_IsFormattedAndKeepsItsSpacing(
        string content)
    {
        // Arrange
        var formatter = new XamlFileFormatter();
        var xaml = $"<TextBlock xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\">{content}</TextBlock>";

        // Act
        var result = formatter.FormatText(xaml, new XamlStylerSettings(new XamlStylerOptions()));

        // Assert
        result.Status.Should().NotBe(XamlFormatStatus.Error, result.ErrorMessage);
        result.FormattedText.Should().Contain(content);
    }

    [Fact]
    public void FormatText_LfInput_KeepsLfLineEndings()
    {
        // Arrange
        var formatter = new XamlFileFormatter();

        // Act
        var result = formatter.FormatText(UnformattedXaml, new XamlStylerSettings(new XamlStylerOptions()));

        // Assert
        result.FormattedText.Should().Contain("\n").And.NotContain("\r\n");
    }

    [Fact]
    public void FormatText_CrlfInput_KeepsCrlfLineEndings()
    {
        // Arrange
        var formatter = new XamlFileFormatter();
        var crlfInput = UnformattedXaml.Replace("\n", "\r\n", StringComparison.Ordinal);

        // Act
        var result = formatter.FormatText(crlfInput, new XamlStylerSettings(new XamlStylerOptions()));

        // Assert
        result.FormattedText!.Replace("\r\n", string.Empty, StringComparison.Ordinal).Should().NotContain("\n");
    }

    [Fact]
    public void FormatText_FinalNewlinePreserve_KeepsTheTrailingNewline()
    {
        // Arrange
        var formatter = new XamlFileFormatter();

        // Act
        var withNewline = formatter.FormatText(UnformattedXaml + "\n", new XamlStylerSettings(new XamlStylerOptions()));
        var withoutNewline = formatter.FormatText(UnformattedXaml, new XamlStylerSettings(new XamlStylerOptions()));

        // Assert
        withNewline.FormattedText.Should().EndWith(">\n");
        withoutNewline.FormattedText.Should().EndWith(">");
    }

    [Fact]
    public void FormatText_FinalNewlineInsertAndRemove_AreApplied()
    {
        // Arrange
        var formatter = new XamlFileFormatter();
        var insert = new XamlStylerSettings(new XamlStylerOptions()) { FinalNewline = FinalNewlineHandling.Insert };
        var remove = new XamlStylerSettings(new XamlStylerOptions()) { FinalNewline = FinalNewlineHandling.Remove };

        // Act
        var inserted = formatter.FormatText(UnformattedXaml, insert);
        var removed = formatter.FormatText(UnformattedXaml + "\n\n", remove);

        // Assert
        inserted.FormattedText.Should().EndWith(">\n");
        removed.FormattedText.Should().EndWith(">");
    }

    [Fact]
    public void FormatFile_CheckMode_DoesNotWrite()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot();
        var path = temp.WriteText("MainWindow.xaml", UnformattedXaml);

        // Act
        var result = new XamlFileFormatter().FormatFile(path, write: false);

        // Assert
        result.Status.Should().Be(XamlFormatStatus.Changed);
        result.Written.Should().BeFalse();
        File.ReadAllText(path).Should().Be(UnformattedXaml);
    }

    [Fact]
    public void FormatFile_WriteMode_WritesAndTheNextRunIsUnchanged()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot();
        var path = temp.WriteText("MainWindow.xaml", UnformattedXaml);
        var formatter = new XamlFileFormatter();

        // Act
        var first = formatter.FormatFile(path, write: true);
        var second = formatter.FormatFile(path, write: false);

        // Assert
        first.Written.Should().BeTrue();
        File.ReadAllText(path).Should().Be(first.FormattedText);
        second.Status.Should().Be(XamlFormatStatus.Unchanged);
        Directory.GetFiles(temp.Root).Should().HaveCount(2, "only the XAML file and .editorconfig remain; no temp file is left behind");
    }

    [Fact]
    public void FormatFile_CharsetUtf8_RemovesTheBom()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot("[*]\ncharset = utf-8\n");
        var path = temp.WriteBytes("MainWindow.xaml", WithBom(UnformattedXaml));

        // Act
        var result = new XamlFileFormatter().FormatFile(path, write: true);

        // Assert
        result.Written.Should().BeTrue();
        HasBom(File.ReadAllBytes(path)).Should().BeFalse();
    }

    [Fact]
    public void FormatFile_CharsetUtf8Bom_AddsTheBom()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot("[*]\ncharset = utf-8-bom\n");
        var path = temp.WriteText("MainWindow.xaml", UnformattedXaml);

        // Act
        new XamlFileFormatter().FormatFile(path, write: true);

        // Assert
        HasBom(File.ReadAllBytes(path)).Should().BeTrue();
    }

    [Fact]
    public void FormatFile_OnlyTheBomIsWrong_ReportsChanged()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot("[*]\ncharset = utf-8\n");
        var formatter = new XamlFileFormatter();
        var formatted = formatter.FormatText(UnformattedXaml, new XamlStylerSettings(new XamlStylerOptions())).FormattedText!;
        var path = temp.WriteBytes("MainWindow.xaml", WithBom(formatted));

        // Act
        var result = formatter.FormatFile(path, write: false);

        // Assert
        result.Status.Should().Be(XamlFormatStatus.Changed);
    }

    [Fact]
    public void FormatFile_PreserveEncoding_KeepsTheBom()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot();
        var path = temp.WriteBytes("MainWindow.xaml", WithBom(UnformattedXaml));

        // Act
        new XamlFileFormatter().FormatFile(path, write: true);

        // Assert
        HasBom(File.ReadAllBytes(path)).Should().BeTrue();
    }

    [Fact]
    public void FormatFile_PreserveEncoding_AddsNoBom()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot();
        var path = temp.WriteBytes("MainWindow.xaml", Encoding.UTF8.GetBytes(UnformattedXaml));

        // Act
        var result = new XamlFileFormatter().FormatFile(path, write: true);

        // Assert
        result.Written.Should().BeTrue();
        HasBom(File.ReadAllBytes(path)).Should().BeFalse();
    }

    [Fact]
    public void FormatFile_NotUtf8_ReturnsErrorAndDoesNotWrite()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot();
        var latin1 = Encoding.Latin1.GetBytes("<TextBlock Text=\"Blåbær\"   />");
        var path = temp.WriteBytes("MainWindow.xaml", latin1);

        // Act
        var result = new XamlFileFormatter().FormatFile(path, write: true);

        // Assert
        result.Status.Should().Be(XamlFormatStatus.Error);
        result.Written.Should().BeFalse();
        File.ReadAllBytes(path).Should().Equal(latin1);
    }

    [Fact]
    public void FormatFile_InvalidConfig_ReturnsError()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot();
        temp.WriteText("Settings.XamlStyler", "{ not json");
        var path = temp.WriteText("MainWindow.xaml", UnformattedXaml);

        // Act
        var result = new XamlFileFormatter().FormatFile(path, write: true);

        // Assert
        result.Status.Should().Be(XamlFormatStatus.Error);
        result.ErrorMessage.Should().Contain("Settings.XamlStyler");
        File.ReadAllText(path).Should().Be(UnformattedXaml);
    }

    [Fact]
    public void FormatFile_InvalidEditorConfig_ReturnsErrorInsteadOfThrowing()
    {
        // Arrange
        using var temp = new TempDirectory().AsRepositoryRoot("[*.[z-a]]\nindent_size = 2\n");
        var path = temp.WriteText("MainWindow.xaml", UnformattedXaml);

        // Act
        var result = new XamlFileFormatter().FormatFile(path, write: true);

        // Assert
        result.Status.Should().Be(XamlFormatStatus.Error);
        result.ErrorMessage.Should().Contain("[*.[z-a]]");
        File.ReadAllText(path).Should().Be(UnformattedXaml);
    }

    [Fact]
    public void FormatFile_SuppressProcessing_LeavesTheFileUntouched()
    {
        // Arrange: without SuppressProcessing, .editorconfig would remove both the byte order
        // mark and the final newline.
        using var temp = new TempDirectory().AsRepositoryRoot("[*]\ncharset = utf-8\ninsert_final_newline = false\n");
        temp.WriteText("Settings.XamlStyler", "{ \"SuppressProcessing\": true }");
        var original = WithBom(UnformattedXaml + "\n");
        var path = temp.WriteBytes("MainWindow.xaml", original);

        // Act
        var result = new XamlFileFormatter().FormatFile(path, write: true);

        // Assert
        result.Status.Should().Be(XamlFormatStatus.Unchanged, result.ErrorMessage);
        result.Written.Should().BeFalse();
        File.ReadAllBytes(path).Should().Equal(original);
    }

    [Fact]
    public void FormatText_SuppressProcessing_ReturnsTheTextUnchanged()
    {
        // Arrange
        var options = new XamlStylerOptions { SuppressProcessing = true };
        var settings = new XamlStylerSettings(options) { FinalNewline = FinalNewlineHandling.Insert };

        // Act
        var result = new XamlFileFormatter().FormatText(UnformattedXaml, settings);

        // Assert
        result.Status.Should().Be(XamlFormatStatus.Unchanged);
        result.FormattedText.Should().Be(UnformattedXaml);
    }

    [Fact]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Major Code Smell", "S2925:\"Thread.Sleep\" should not be used in tests", Justification = "The other program holds the file for a while, on a thread of its own, so a busy thread pool cannot delay the release.")]
    public void FormatFile_FileBrieflyOpenInAnotherProgram_IsWrittenAfterARetry()
    {
        // Arrange: an editor, file watcher or virus scanner that opens the file without delete
        // sharing makes File.Replace fail for as long as it holds the file.
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows blocks a replace while the file is open.");
        using var temp = new TempDirectory().AsRepositoryRoot();
        var path = temp.WriteText("MainWindow.xaml", UnformattedXaml);
        using var holder = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

        // A thread of its own releases the file: a thread-pool task can start too late when
        // tests running in parallel keep the pool busy, after the formatter has given up.
        var release = new Thread(
            () =>
            {
                Thread.Sleep(200);
                holder.Dispose();
            })
        {
            IsBackground = true,
        };
        release.Start();

        // Act
        var result = new XamlFileFormatter().FormatFile(path, write: true);
        release.Join();

        // Assert
        result.Status.Should().Be(XamlFormatStatus.Changed, result.ErrorMessage);
        result.Written.Should().BeTrue();
        File.ReadAllText(path).Should().Be(result.FormattedText);
        Directory.GetFiles(temp.Root, "*.tmp").Should().BeEmpty();
    }

    [Fact]
    public void FormatFile_FileOpenInAnotherProgramThroughout_ReturnsErrorAndKeepsTheFile()
    {
        // Arrange
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows blocks a replace while the file is open.");
        using var temp = new TempDirectory().AsRepositoryRoot();
        var path = temp.WriteText("MainWindow.xaml", UnformattedXaml);
        var original = File.ReadAllBytes(path);
        using var holder = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

        // Act
        var result = new XamlFileFormatter().FormatFile(path, write: true);

        // Assert
        result.Status.Should().Be(XamlFormatStatus.Error);
        result.Written.Should().BeFalse();
        result.ErrorMessage.Should().Contain("could not be written");
        File.ReadAllBytes(path).Should().Equal(original);
        Directory.GetFiles(temp.Root, "*.tmp").Should().BeEmpty();
    }

    [Fact]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Major Code Smell", "S2925:\"Thread.Sleep\" should not be used in tests", Justification = "The editor polls the folder on a thread of its own, so a busy thread pool cannot delay it.")]
    public void FormatFile_FileSavedByAnotherProgramWhileTheWriteWaits_KeepsThatSave()
    {
        // Arrange: an editor holds the file without delete sharing, so the formatter waits to
        // replace it, and saves new text into it while the formatter waits.
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows blocks a replace while the file is open.");
        using var temp = new TempDirectory().AsRepositoryRoot();
        var path = temp.WriteText("MainWindow.xaml", UnformattedXaml);
        var saved = Encoding.UTF8.GetBytes("<Grid xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" />");
        var holder = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var editor = new Thread(
            () =>
            {
                // The formatter writes its temporary file after it has read the file, and
                // before its first attempt to replace it: from then on it is waiting.
                var waitUntil = DateTime.UtcNow.AddSeconds(30);
                while (Directory.GetFiles(temp.Root, "*.tmp").Length == 0 &&
                       DateTime.UtcNow < waitUntil)
                {
                    Thread.Sleep(5);
                }

                using (var save = new FileStream(path, FileMode.Truncate, FileAccess.Write, FileShare.ReadWrite))
                {
                    save.Write(saved, 0, saved.Length);
                }

                holder.Dispose();
            })
        {
            IsBackground = true,
        };
        editor.Start();

        // The default retries end after about 0.75 s, which a slow first run of the editor thread can miss (a
        // virus scan of the new files). Retrying for as long as the editor waits makes the test independent of
        // how fast that thread runs; the formatter stops retrying as soon as the editor has saved.
        var formatter = new XamlFileFormatter
        {
            ReplaceRetryDelaysInMilliseconds = Enumerable.Repeat(20, 1500).ToArray(),
        };

        // Act
        var result = formatter.FormatFile(path, write: true);
        editor.Join();
        holder.Dispose();

        // Assert
        result.Status.Should().Be(XamlFormatStatus.Error);
        result.Written.Should().BeFalse();
        result.ErrorMessage.Should().Contain("changed by another program");
        File.ReadAllBytes(path).Should().Equal(saved);
        Directory.GetFiles(temp.Root, "*.tmp").Should().BeEmpty();
    }

    private static byte[] WithBom(string text)
        => [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(text)];

    private static bool HasBom(byte[] bytes)
        => bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
}