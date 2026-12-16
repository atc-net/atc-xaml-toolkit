namespace Atc.XamlToolkit.XamlStyler.Processing;

/// <summary>
/// Writes a file through a temporary file, so a failed write never leaves half a file, and leaves a file that
/// another program saved meanwhile as that program saved it.
/// </summary>
internal static class AtomicFileWriter
{
    /// <summary>
    /// HRESULTs of the Win32 errors File.Replace reports while another process has the file open.
    /// </summary>
    private const int SharingViolation = unchecked((int)0x80070020);
    private const int UnableToRemoveReplaced = unchecked((int)0x80070497);

    /// <summary>
    /// ReplaceFile errors after which the original is gone and the text is only in the temporary file.
    /// </summary>
    private const int UnableToMoveReplacement = unchecked((int)0x80070498);
    private const int UnableToMoveReplacement2 = unchecked((int)0x80070499);

    /// <summary>
    /// How long to wait before each new attempt to replace a file that another program has open.
    /// </summary>
    internal static readonly int[] DefaultReplaceRetryDelaysInMilliseconds = [50, 100, 200, 400];

    /// <summary>
    /// Writes the text to a temporary file and replaces the file with it, unless the file no
    /// longer holds the bytes that were read, for example because an editor saved it meanwhile.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <param name="text">The text to write.</param>
    /// <param name="encoding">The encoding to write the text in, with or without its byte order mark.</param>
    /// <param name="bytesRead">The bytes the file held when it was read.</param>
    /// <param name="replaceRetryDelaysInMilliseconds">
    /// How long to wait before each new attempt to replace the file while another program has it open.
    /// </param>
    /// <returns><see langword="false"/> when the file was changed by someone else and was left as it is.</returns>
    public static bool WriteIfUnchanged(
        string path,
        string text,
        Encoding encoding,
        byte[] bytesRead,
        IReadOnlyList<int> replaceRetryDelaysInMilliseconds)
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

            return ReplaceWithRetry(tempPath, path, bytesRead, replaceRetryDelaysInMilliseconds);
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
        byte[] bytesRead,
        IReadOnlyList<int> replaceRetryDelaysInMilliseconds)
    {
        foreach (var delay in replaceRetryDelaysInMilliseconds)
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

    /// <summary>
    /// The check runs right before each attempt, so a save made while the formatter waited for the
    /// file is kept. A save in the moment between the check and the replace is not seen.
    /// </summary>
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
}