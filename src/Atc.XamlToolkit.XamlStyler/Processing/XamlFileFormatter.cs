namespace Atc.XamlToolkit.XamlStyler.Processing;

/// <summary>
/// Checks and formats XAML files and text for command-line tools, editors and agents.
/// </summary>
/// <remarks>
/// <para>On top of <see cref="XamlStylerService"/> it:</para>
/// <list type="bullet">
///   <item>resolves the settings per file (<see cref="XamlStylerSettingsResolver"/>);</item>
///   <item>leaves a document untouched when its settings set <c>SuppressProcessing</c>, also for
///   line endings, final newline and byte order mark;</item>
///   <item>formats until the output stops changing (at most three passes), so a file it wrote is reported as unchanged next time;</item>
///   <item>keeps the document's line endings unless <c>.editorconfig</c> sets <c>end_of_line</c>;</item>
///   <item>applies <c>insert_final_newline</c> and <c>charset</c> (byte order mark);</item>
///   <item>refuses to write when <see cref="XamlContentGuard"/> finds lost content;</item>
///   <item>reports errors per file (with line and column for XAML errors) instead of throwing;</item>
///   <item>writes through a temporary file, so a failed write never leaves half a file, and retries
///   for up to a second while another program (an editor, a file watcher, a virus scanner) has the
///   file open.</item>
/// </list>
/// <para>An instance is not thread-safe.</para>
/// </remarks>
public sealed class XamlFileFormatter
{
    private const int MaxPasses = 3;

    // HRESULTs of the Win32 errors File.Replace reports while another process has the file open.
    private const int SharingViolation = unchecked((int)0x80070020);
    private const int UnableToRemoveReplaced = unchecked((int)0x80070497);

    // ReplaceFile errors after which the original is gone and the text is only in the temporary file.
    private const int UnableToMoveReplacement = unchecked((int)0x80070498);
    private const int UnableToMoveReplacement2 = unchecked((int)0x80070499);

    private static readonly int[] ReplaceRetryDelaysInMilliseconds = [50, 100, 200, 400];

    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    private static readonly UTF8Encoding Utf8WithBom = new(encoderShouldEmitUTF8Identifier: true);
    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);

    private readonly Dictionary<XamlStylerSettings, XamlStylerService> services = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="XamlFileFormatter"/> class with the default
    /// settings resolution.
    /// </summary>
    public XamlFileFormatter()
        : this(new XamlStylerSettingsResolver())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="XamlFileFormatter"/> class.
    /// </summary>
    /// <param name="resolver">Finds the settings for each file.</param>
    public XamlFileFormatter(XamlStylerSettingsResolver resolver)
    {
        Resolver = resolver ?? throw new ArgumentNullException(nameof(resolver));
    }

    /// <summary>
    /// Gets the resolver that finds the settings for each file.
    /// </summary>
    public XamlStylerSettingsResolver Resolver { get; }

    /// <summary>
    /// Formats XAML text.
    /// </summary>
    /// <param name="text">The XAML text.</param>
    /// <param name="settings">The settings, for example from <see cref="XamlStylerSettingsResolver.Resolve"/>.</param>
    /// <returns>The result; <see cref="XamlFormatResult.Written"/> is always <see langword="false"/>.</returns>
    public XamlFormatResult FormatText(
        string text,
        XamlStylerSettings settings)
    {
        if (text is null)
        {
            throw new ArgumentNullException(nameof(text));
        }

        if (settings is null)
        {
            throw new ArgumentNullException(nameof(settings));
        }

        if (settings.ConfigFileError is not null)
        {
            return Error(filePath: null, text, settings.ConfigFileError, settings);
        }

        return settings.Options.SuppressProcessing
            ? Suppressed(filePath: null, text, settings)
            : Format(filePath: null, text, settings);
    }

    /// <summary>
    /// Checks or formats a XAML file.
    /// </summary>
    /// <param name="filePath">The file.</param>
    /// <param name="write">
    /// <see langword="true"/> to write the formatted file when it changed; <see langword="false"/>
    /// to only report whether it would change.
    /// </param>
    /// <returns>The result.</returns>
    public XamlFormatResult FormatFile(
        string filePath,
        bool write)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("A file path is required.", nameof(filePath));
        }

        var fullPath = Path.GetFullPath(filePath);
        var settings = Resolver.Resolve(fullPath);
        if (settings.ConfigFileError is not null)
        {
            return Error(fullPath, string.Empty, settings.ConfigFileError, settings);
        }

        if (!TryRead(fullPath, out var content, out var readError))
        {
            return Error(fullPath, string.Empty, readError!, settings);
        }

        if (settings.Options.SuppressProcessing)
        {
            return Suppressed(fullPath, content!.Text, settings);
        }

        var formatted = Format(fullPath, content!.Text, settings);
        if (formatted.Status == XamlFormatStatus.Error)
        {
            return formatted;
        }

        var writeBom = WantsBom(content, settings);
        var result = formatted.Status == XamlFormatStatus.Unchanged && writeBom == content.HasBom
            ? formatted
            : new XamlFormatResult(fullPath, XamlFormatStatus.Changed, content.Text)
            {
                FormattedText = formatted.FormattedText,
                Warnings = formatted.Warnings,
                Settings = settings,
            };

        return write && result.Status == XamlFormatStatus.Changed
            ? Write(result, content, writeBom)
            : result;
    }

    private static bool WantsBom(
        FileContent content,
        XamlStylerSettings settings)
        => content.Encoding is UTF8Encoding
            ? settings.Encoding switch
            {
                XamlEncodingHandling.Utf8 => false,
                XamlEncodingHandling.Utf8Bom => true,
                _ => content.HasBom,
            }
            : content.HasBom;

    private static XamlFormatResult Write(
        XamlFormatResult result,
        FileContent content,
        bool writeBom)
    {
        var encoding = content.Encoding is UTF8Encoding
            ? writeBom ? Utf8WithBom : Utf8WithoutBom
            : content.Encoding;

        try
        {
            if (!WriteAtomically(result.FilePath!, result.FormattedText!, encoding, content.Bytes))
            {
                return Error(result.FilePath, content.Text, "The file was changed by another program while it was formatted, and was left as that program saved it. Format it again.", result.Settings);
            }

            result.Written = true;
            return result;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Error(result.FilePath, content.Text, $"The file could not be written: {ex.Message}", result.Settings);
        }
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "A formatter run over many files reports a styler failure for that file and continues.")]
    private XamlFormatResult Format(
        string? filePath,
        string original,
        XamlStylerSettings settings)
    {
        var service = GetService(settings);
        string formatted;
        var warnings = new List<string>();

        try
        {
            formatted = FormatUntilStable(service, original, warnings);
        }
        catch (XmlException ex)
        {
            return new XamlFormatResult(filePath, XamlFormatStatus.Error, original)
            {
                ErrorMessage = $"Invalid XAML: {ex.Message}",
                ErrorLine = ex.LineNumber > 0 ? ex.LineNumber : null,
                ErrorColumn = ex.LinePosition > 0 ? ex.LinePosition : null,
                Settings = settings,
            };
        }
        catch (Exception ex)
        {
            return Error(filePath, original, $"The styler failed ({ex.GetType().Name}): {ex.Message}", settings);
        }

        var lineBreak = GetLineBreak(original, settings.Options.LineEnding);
        formatted = NormalizeLineBreaks(formatted, lineBreak);
        formatted = ApplyFinalNewline(formatted, original, settings.FinalNewline, lineBreak);

        // Text that comes back as it was has lost nothing, so the guard has nothing to check.
        var isUnchanged = string.Equals(original, formatted, StringComparison.Ordinal);
        if (!isUnchanged)
        {
            var difference = XamlContentGuard.FindDifference(original, formatted, settings.Options);
            if (difference is not null)
            {
                return Error(filePath, original, $"Formatting was stopped by the content check: {difference}.", settings);
            }
        }

        var status = isUnchanged
            ? XamlFormatStatus.Unchanged
            : XamlFormatStatus.Changed;

        return new XamlFormatResult(filePath, status, original)
        {
            FormattedText = formatted,
            Warnings = warnings,
            Settings = settings,
        };
    }

    private static string FormatUntilStable(
        XamlStylerService service,
        string original,
        List<string> warnings)
    {
        var formatted = service.StyleDocument(original);

        // A document that is already formatted comes back as it was, line breaks aside: the parser reads every
        // line break as "\n", so a second pass would give the same text again.
        if (EqualsIgnoringLineBreaks(formatted, original))
        {
            return formatted;
        }

        for (var pass = 2; pass <= MaxPasses; pass++)
        {
            var next = service.StyleDocument(formatted);
            if (string.Equals(next, formatted, StringComparison.Ordinal))
            {
                return formatted;
            }

            formatted = next;
        }

        warnings.Add($"The output still changed after {MaxPasses} passes; the file may change again on the next run.");
        return formatted;
    }

    private XamlStylerService GetService(XamlStylerSettings settings)
    {
        if (!services.TryGetValue(settings, out var service))
        {
            service = new XamlStylerService(settings.Options);
            services[settings] = service;
        }

        return service;
    }

    private static string GetLineBreak(
        string original,
        LineEnding lineEnding)
    {
        switch (lineEnding)
        {
            case LineEnding.LF:
                return "\n";
            case LineEnding.CRLF:
                return "\r\n";
        }

        var firstLineFeed = original.IndexOf("\n", StringComparison.Ordinal);
        if (firstLineFeed < 0)
        {
            return Environment.NewLine;
        }

        return firstLineFeed > 0 && original[firstLineFeed - 1] == '\r'
            ? "\r\n"
            : "\n";
    }

    private static string NormalizeLineBreaks(
        string text,
        string lineBreak)
    {
        var normalized = text.ReplaceOrdinal("\r\n", "\n");
        return string.Equals(lineBreak, "\n", StringComparison.Ordinal)
            ? normalized
            : normalized.ReplaceOrdinal("\n", lineBreak);
    }

    // "\r\n", "\r" and "\n" each count as one line break, and any line break equals any other.
    private static bool EqualsIgnoringLineBreaks(
        string first,
        string second)
    {
        var i = 0;
        var j = 0;

        while (i < first.Length && j < second.Length)
        {
            var isFirstLineBreak = first[i] is '\r' or '\n';
            var isSecondLineBreak = second[j] is '\r' or '\n';

            if (isFirstLineBreak && isSecondLineBreak)
            {
                i += first[i] == '\r' && i + 1 < first.Length && first[i + 1] == '\n' ? 2 : 1;
                j += second[j] == '\r' && j + 1 < second.Length && second[j + 1] == '\n' ? 2 : 1;
                continue;
            }

            if (first[i] != second[j])
            {
                return false;
            }

            i++;
            j++;
        }

        return i == first.Length && j == second.Length;
    }

    private static string ApplyFinalNewline(
        string formatted,
        string original,
        FinalNewlineHandling handling,
        string lineBreak)
    {
        var trimmed = formatted.TrimEnd('\r', '\n');
        var endWithNewline = handling switch
        {
            FinalNewlineHandling.Insert => true,
            FinalNewlineHandling.Remove => false,
            _ => original.EndsWith("\n", StringComparison.Ordinal),
        };

        return endWithNewline
            ? trimmed + lineBreak
            : trimmed;
    }

    private static bool TryRead(
        string path,
        out FileContent? content,
        out string? error)
    {
        content = null;
        byte[] bytes;

        try
        {
            bytes = File.ReadAllBytes(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            error = $"The file could not be read: {ex.Message}";
            return false;
        }

        var (encoding, preambleLength) = DetectByteOrderMark(bytes);

        try
        {
            var text = (encoding ?? StrictUtf8).GetString(bytes, preambleLength, bytes.Length - preambleLength);
            content = new FileContent(text, encoding ?? StrictUtf8, preambleLength > 0, bytes);
            error = null;
            return true;
        }
        catch (DecoderFallbackException)
        {
            error = "The file is not UTF-8 encoded and has no byte order mark. Save it as UTF-8 first; it was left unchanged.";
            return false;
        }
    }

    private static (Encoding? Encoding, int PreambleLength) DetectByteOrderMark(
        byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            return (StrictUtf8, 3);
        }

        if (bytes.Length >= 4 && bytes[0] == 0xFF && bytes[1] == 0xFE && bytes[2] == 0x00 && bytes[3] == 0x00)
        {
            return (new UTF32Encoding(bigEndian: false, byteOrderMark: true, throwOnInvalidCharacters: true), 4);
        }

        if (bytes.Length >= 4 && bytes[0] == 0x00 && bytes[1] == 0x00 && bytes[2] == 0xFE && bytes[3] == 0xFF)
        {
            return (new UTF32Encoding(bigEndian: true, byteOrderMark: true, throwOnInvalidCharacters: true), 4);
        }

        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
        {
            return (new UnicodeEncoding(bigEndian: false, byteOrderMark: true, throwOnInvalidBytes: true), 2);
        }

        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
        {
            return (new UnicodeEncoding(bigEndian: true, byteOrderMark: true, throwOnInvalidBytes: true), 2);
        }

        return (null, 0);
    }

    /// <summary>
    /// Writes the text to a temporary file and replaces the file with it, unless the file no
    /// longer holds the bytes that were read, for example because an editor saved it meanwhile.
    /// </summary>
    /// <returns><see langword="false"/> when the file was changed by someone else and was left as it is.</returns>
    private static bool WriteAtomically(
        string path,
        string text,
        Encoding encoding,
        byte[] bytesRead)
    {
        var directory = Path.GetDirectoryName(path) ?? ".";
        var tempPath = Path.Combine(directory, $".{Path.GetFileName(path)}.{Guid.NewGuid():N}.tmp");

        try
        {
            using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write))
            using (var writer = new StreamWriter(stream, encoding))
            {
                writer.Write(text);
            }

            return ReplaceWithRetry(tempPath, path, bytesRead);
        }
        catch (IOException ex) when (ex.HResult is UnableToMoveReplacement or UnableToMoveReplacement2 && !File.Exists(path))
        {
            // Without a backup file, ReplaceFile can remove the original and then fail to rename the
            // temporary file into its place; finish that rename so the file is not lost.
            File.Move(tempPath, path);
            return true;
        }
        finally
        {
            // Never delete the temporary file while the original is missing: it may be the only copy.
            if (File.Exists(tempPath) && File.Exists(path))
            {
                File.Delete(tempPath);
            }
        }
    }

    private static bool ReplaceWithRetry(
        string tempPath,
        string path,
        byte[] bytesRead)
    {
        foreach (var delay in ReplaceRetryDelaysInMilliseconds)
        {
            try
            {
                return ReplaceIfUnchanged(tempPath, path, bytesRead);
            }
            catch (IOException ex) when (ex.HResult is SharingViolation or UnableToRemoveReplaced)
            {
                Thread.Sleep(delay);
            }
        }

        return ReplaceIfUnchanged(tempPath, path, bytesRead);
    }

    // The check runs right before each attempt, so a save made while the formatter waited for the
    // file is kept. A save in the moment between the check and the replace is not seen.
    private static bool ReplaceIfUnchanged(
        string tempPath,
        string path,
        byte[] bytesRead)
    {
        if (!HoldsBytes(path, bytesRead))
        {
            return false;
        }

        File.Replace(tempPath, path, destinationBackupFileName: null);
        return true;
    }

    private static bool HoldsBytes(
        string path,
        byte[] expected)
    {
        // Every sharing flag, so a program that has the file open does not stop the check.
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        if (stream.Length != expected.Length)
        {
            return false;
        }

        var actual = new byte[expected.Length];
        var count = 0;
        while (count < actual.Length)
        {
            var read = stream.Read(actual, count, actual.Length - count);
            if (read == 0)
            {
                return false;
            }

            count += read;
        }

        return actual.SequenceEqual(expected);
    }

    private static XamlFormatResult Suppressed(
        string? filePath,
        string text,
        XamlStylerSettings settings)
        => new(filePath, XamlFormatStatus.Unchanged, text)
        {
            FormattedText = text,
            Settings = settings,
        };

    private static XamlFormatResult Error(
        string? filePath,
        string original,
        string message,
        XamlStylerSettings? settings)
        => new(filePath, XamlFormatStatus.Error, original)
        {
            ErrorMessage = message,
            Settings = settings,
        };

    private sealed class FileContent
    {
        public FileContent(
            string text,
            Encoding encoding,
            bool hasBom,
            byte[] bytes)
        {
            Text = text;
            Encoding = encoding;
            HasBom = hasBom;
            Bytes = bytes;
        }

        public string Text { get; }

        public byte[] Bytes { get; }

        public Encoding Encoding { get; }

        public bool HasBom { get; }
    }
}