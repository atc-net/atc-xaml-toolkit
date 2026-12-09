# 🖌️ XAML Styling Engine

`Atc.XamlToolkit.XamlStyler` formats XAML files with the rules of the [XAML Styler](https://github.com/Xavalon/XamlStyler) extension for Visual Studio, and reads the same `Settings.XamlStyler` files. It targets `netstandard2.0` and `net10.0` and does not depend on the other packages in this repository.

It has two levels:

| Use | Type | Namespace |
|-----|------|-----------|
| Format text or a file with options you choose | `XamlStylerService` | `Atc.XamlToolkit.XamlStyler` |
| Format files with the settings that apply to each of them, for command-line tools, editors and agents | `XamlFileFormatter` | `Atc.XamlToolkit.XamlStyler.Processing` |

The [atc-auto-formatter](https://github.com/atc-net/atc-auto-formatter) CLI is built on `XamlFileFormatter`.

## XamlStylerService

```csharp
using Atc.XamlToolkit.XamlStyler;

var service = new XamlStylerService(new XamlStylerOptions());

string formatted = service.StyleDocument(xaml);
bool changed = service.StyleFile("Views/MainWindow.xaml");
```

- `StyleDocument` returns the formatted text. It throws `XmlException` for invalid XAML.
- `StyleFile` formats a file in place and returns whether it changed. It keeps the file's encoding, or writes UTF-8 with a byte order mark when `forceUtf8Bom` is `true`. It throws for a file that is not UTF-8 and has no byte order mark.
- The options are used as given: no `Settings.XamlStyler` or `.editorconfig` is looked up. To load a `Settings.XamlStyler`:
  - `new XamlStylerOptions(path)` or `XamlStylerOptions.FromConfigFile(path)` fall back to the defaults when the file is not valid.
  - `XamlStylerOptions.Parse(json)` throws `JsonException` for an invalid file, so a tool can report it.
  - `XamlStylerOptions.FindConfigFile(startPath)` returns the nearest `Settings.XamlStyler` upwards, up to the drive root.

## XamlFileFormatter

```csharp
using Atc.XamlToolkit.XamlStyler.Processing;

var formatter = new XamlFileFormatter();

foreach (var path in Directory.EnumerateFiles("src", "*.xaml", SearchOption.AllDirectories))
{
    var result = formatter.FormatFile(path, write: true);

    switch (result.Status)
    {
        case XamlFormatStatus.Changed:
            Console.WriteLine($"Formatted {result.FilePath}");
            break;
        case XamlFormatStatus.Error:
            Console.WriteLine($"{result.FilePath}({result.ErrorLine},{result.ErrorColumn}): {result.ErrorMessage}");
            break;
    }
}
```

On top of `XamlStylerService` it:

- finds the settings for each file (see [Settings](#settings));
- formats until the output stops changing, at most three passes, so a file it wrote is reported as unchanged the next time;
- keeps the file's line endings, final newline and byte order mark unless `.editorconfig` sets `end_of_line`, `insert_final_newline` or `charset`;
- leaves a file completely untouched when its settings set `SuppressProcessing`, line endings, final newline and byte order mark included;
- refuses a result that lost an element, attribute, text or comment (`XamlContentGuard`);
- writes through a temporary file next to the original, so a failed write never leaves half a file, and retries for up to about a second while another program (an editor, a file watcher, a virus scanner) has the file open;
- reports every problem as a result for that file instead of throwing.

### Check, format or format text

| Call | Use |
|------|-----|
| `FormatFile(path, write: false)` | Check: reports whether the file would change; `FormattedText` holds the result |
| `FormatFile(path, write: true)` | Format: writes the file when it changed; `Written` tells whether it did |
| `FormatText(text, settings)` | Format text, for example from standard input or an editor; never writes |

For `FormatText`, get the settings from the resolver. The file does not have to exist, so text from standard input can be formatted as if it were that file:

```csharp
var settings = formatter.Resolver.Resolve("Views/MainWindow.xaml");
var result = formatter.FormatText(Console.In.ReadToEnd(), settings);

Console.Write(result.FormattedText ?? result.OriginalText);
```

### Results

| `XamlFormatResult` | Meaning |
|--------------------|---------|
| `Status` | `Unchanged`, `Changed` (needs formatting, or was formatted when writing) or `Error` (nothing was written) |
| `FilePath` | The full path, or `null` for `FormatText` |
| `OriginalText`, `FormattedText` | The text before and after; `FormattedText` is `null` for an error |
| `Written` | Whether the file was written |
| `ErrorMessage`, `ErrorLine`, `ErrorColumn` | Why it failed; line and column for invalid XAML |
| `Warnings` | For example that the output still changed after three passes |
| `Settings` | The settings that were used |

A file gets an `Error` result when:

- it is not valid XAML (with line and column);
- it cannot be read, or it is not UTF-8 and has no byte order mark;
- a `Settings.XamlStyler` or `.editorconfig` that applies to it cannot be read or used;
- the result would lose content;
- it cannot be written.

Only invalid arguments throw: `null` text or settings, or an empty path.

## Settings

`XamlStylerSettingsResolver` finds the settings for a file, in this order (later wins):

1. The XAML Styler defaults.
2. `.editorconfig`, for the indentation `Settings.XamlStyler` leaves out:
   - `indent_size` (or `tab_width` when it is `tab`), when the file has no `IndentSize` or one of 0 or less;
   - `indent_style`, when the file has no `IndentWithTabs`.
3. The nearest `Settings.XamlStyler`, or the file in `XamlStylerResolverOptions.ConfigFilePath`.
4. `XamlStylerResolverOptions.ConfigureOptions`, a callback for command-line overrides.

`Settings.XamlStyler` has no setting for line endings, the final newline or the byte order mark, so they come only from `.editorconfig`:

| `.editorconfig` | Effect | When not set |
|-----------------|--------|--------------|
| `end_of_line = lf` or `crlf` | The line endings | The file keeps its line endings |
| `insert_final_newline = true` or `false` | End with one line break, or with none | The file keeps what it has |
| `charset = utf-8` or `utf-8-bom` | Write a UTF-8 file without or with a byte order mark | The file keeps what it has |

`settings.Sources` tells where each value came from: `default`, `Settings.XamlStyler (path)`, `.editorconfig (paths)` or `override`.

### Where Settings.XamlStyler is found

The search starts in the file's folder and goes up. It stops at the first folder that holds a solution (`*.sln`, `*.slnx`), a `.vs` folder, or a `.git` folder or file; that folder is still searched. This matches the default of the Visual Studio extension. Set `XamlStylerResolverOptions.SearchToDriveRoot` to search further.

`XamlStylerSettingsResolver.FindSearchBoundary(path)` returns the folder where the search stops. A `Settings.XamlStyler` for a whole repository belongs there.

### .editorconfig

- Files are read from the file's folder upwards, up to the first `root = true`; nearer files win.
- Sections match as in the EditorConfig core. A pattern without a slash, such as `[*.xaml]`, matches files in any folder. A pattern with a slash, such as `[src/**/*.xaml]`, is relative to the folder of the `.editorconfig`, and `**/` also matches no folder, so `[**/*.xaml]` applies to an `App.xaml` next to the `.editorconfig`.
- Set `XamlStylerResolverOptions.UseEditorConfig` to `false` to ignore `.editorconfig`.

### When settings cannot be used

When a `Settings.XamlStyler` is not valid, or a `Settings.XamlStyler` or `.editorconfig` cannot be read (another program holds it, no access, a section pattern that is not valid), `settings.ConfigFileError` says why. Every file it applies to gets an `Error` result instead of being formatted with the wrong settings. An `.editorconfig` that could not be read is read again for the next file.

### Create a Settings.XamlStyler

`XamlStylerConfigFile.CreateJson(options)` returns the JSON of a `Settings.XamlStyler` with every setting, under the key names the Visual Studio extension reads. An unset `IndentWithTabs` is written as `false`.

```csharp
var folder = XamlStylerSettingsResolver.FindSearchBoundary(Environment.CurrentDirectory)
    ?? Environment.CurrentDirectory;

File.WriteAllText(
    Path.Combine(folder, XamlStylerSettingsResolver.ConfigFileName),
    XamlStylerConfigFile.CreateJson(new XamlStylerOptions()));
```

The file then sets `IndentSize` and `IndentWithTabs`, so `.editorconfig` no longer decides the indentation. Remove both keys to take it from `.editorconfig`.

## Working alongside the Visual Studio extension

- Both use the nearest `Settings.XamlStyler` up to the solution folder, and take the indentation it leaves out from `.editorconfig` (the extension through the editor settings).
- Commit a `Settings.XamlStyler` in the repository, so the extension and command-line tools format alike.
- Saving a sample file of this repository in Visual Studio with the extension gave the same output as `XamlFileFormatter`, and the extension added no byte order mark.

## Limitations

- `XamlFileFormatter` and `XamlStylerSettingsResolver` are not thread-safe. Use one instance per thread.
- Files are read as UTF-8, or in the encoding their byte order mark names. Other files are reported, not changed.
- The content guard compares elements, attributes, text and comments, with spaces, tabs, line breaks, commas and quotes in their values ignored. A no-break space counts as content, except in a comment, which is written trimmed and does not render. It does not compare namespace declarations or text that is only whitespace, except inside `xml:space="preserve"`, where text is compared exactly, white space included.
- A comment is written on a line of its own, also between two inline elements (`<Run Text="a" /><!-- c --><Run Text="b" />`), where the line break is shown as a space. In `xml:space="preserve"` content that would add text, a line break and an indent, on every run, so `XamlFileFormatter` reports such a file as an `Error` and leaves it unchanged; `XamlStylerService` still formats it.
- On Linux and macOS, writing through a temporary file replaces a symbolic link with a regular file, and the file gets default permissions.
