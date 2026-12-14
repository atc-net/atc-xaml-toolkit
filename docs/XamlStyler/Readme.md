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
using Atc.XamlToolkit.XamlStyler.Options;

var service = new XamlStylerService(new XamlStylerOptions());

string formatted = service.StyleDocument(xaml);
bool changed = service.StyleFile("Views/MainWindow.xaml");
```

- `StyleDocument` returns the formatted text. It throws `XmlException` for invalid XAML.
- `StyleFile` formats a file in place and returns whether it changed. It writes through a temporary file, so a failed write never leaves half a file, and leaves a file that another program saved meanwhile as that program saved it (and returns `false`). It keeps the file's encoding, or writes UTF-8 with a byte order mark when `forceUtf8Bom` is `true`. It throws for a file that is not UTF-8 and has no byte order mark.
- The options are used as given: no `Settings.XamlStyler` or `.editorconfig` is looked up. To load a `Settings.XamlStyler`:
  - `new XamlStylerOptions(path)` or `XamlStylerOptions.FromConfigFile(path)` fall back to the defaults when the file is not valid.
  - `XamlStylerOptions.Parse(json)` throws `JsonException` for an invalid file, so a tool can report it. A file is invalid when it is not JSON, when a value has the wrong type, or when a value cannot be used: `null` for a text or a list (such as `"AttributeOrderingRuleGroups": null`), or a number that is not one of an option's values (such as `"ReorderSetters": 9`). The message names the key.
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
- refuses a result that lost or changed an element, attribute, text or comment, or a space that is shown between inline elements (`XamlContentGuard`), and a file whose result it cannot check because the file is not well-formed XML (for example an undeclared entity such as `&nbsp;`, which the styler itself reads as text);
- writes through a temporary file next to the original, so a failed write never leaves half a file, and retries for up to about a second while another program (an editor, a file watcher, a virus scanner) has the file open. Before each attempt it checks that the file still holds what was read, so a save made meanwhile is not overwritten;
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
| `ErrorMessage`, `ErrorLine`, `ErrorColumn` | Why it failed; line and column in the file for invalid XAML |
| `Warnings` | For example that the output still changed after three passes |
| `Settings` | The settings that were used |

A file gets an `Error` result when:

- it is not valid XAML (with line and column);
- it cannot be read, or it is not UTF-8 and has no byte order mark;
- a `Settings.XamlStyler` or `.editorconfig` that applies to it cannot be read or used;
- the result would lose content;
- it cannot be written;
- another program, such as an editor, saved it while it was formatted. The file keeps that save; format it again.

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

Notes on a `Settings.XamlStyler` that do not stop the formatting are in `settings.ConfigFileWarnings`: a key that is not a setting, and a setting written with its C# property name (see [Options](#options)). They are about the settings file, not about one XAML file, so a tool that formats many files reports them once for each `settings.ConfigFilePath`.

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

## Options

`XamlStylerOptions`, in the `Atc.XamlToolkit.XamlStyler.Options` namespace, holds the settings. In a `Settings.XamlStyler`:

- Keys are matched without regard to case. A key that is not a setting is ignored, and `settings.ConfigFileWarnings` names it. `FormatOnSave`, `SaveAndCloseOnFormat` and `SearchToDriveRoot`, which the Visual Studio extension reads, are ignored without a warning.
- Four keys differ from the property names: `NewlineExemptionElements`, `SeparateByGroups`, `ThicknessSeparator` and `CommentPadding`. The property name, such as `"ThicknessStyle"`, is read too, with a warning in `settings.ConfigFileWarnings`, because the Visual Studio extension knows only the key. When a file has both, the key wins.
- Enum values must be numbers, for example `"ReorderVSM": 1`. A name, such as `"First"`, makes the file invalid: `settings.ConfigFileError` says why, and `XamlStylerOptions.Parse` throws `JsonException`.
- Comments and trailing commas are allowed.
- A key that is left out keeps its default. An empty file (`{}`) gives the same options as `new XamlStylerOptions()`.

| Property | `Settings.XamlStyler` key | Default | Values | What it does |
|----------|---------------------------|---------|--------|--------------|
| `IndentSize` | `IndentSize` | `4` | A number | Spaces per indentation level. 0 or less: taken from `.editorconfig`, else 4 |
| `IndentWithTabs` | `IndentWithTabs` | not set | `true`, `false` | Indent with tabs. Not set: taken from `.editorconfig` `indent_style`, else spaces |
| `AttributesTolerance` | `AttributesTolerance` | `2` | A number | An element with this many attributes or fewer keeps them on one line |
| `KeepFirstAttributeOnSameLine` | `KeepFirstAttributeOnSameLine` | `false` | `true`, `false` | Keep the first attribute on the line of the element |
| `FirstLineAttributes` | `FirstLineAttributes` | `""` | Attribute names, separated by commas | Attributes that stay on the line of the element |
| `MaxAttributeCharactersPerLine` | `MaxAttributeCharactersPerLine` | `0` | A number; 0 is no limit | Start a new line when a line of attributes gets longer |
| `MaxAttributesPerLine` | `MaxAttributesPerLine` | `1` | A number; 0 is no limit | Attributes per line, once the attributes are on more than one line |
| `NoNewLineElements` | `NewlineExemptionElements` | See below | Element names, separated by commas | Elements that keep all their attributes on one line |
| `PutAttributeOrderRuleGroupsOnSeparateLines` | `SeparateByGroups` | `false` | `true`, `false` | Start a new line for each group of `AttributeOrderingRuleGroups` |
| `AttributeIndentation` | `AttributeIndentation` | `0` | A number | Spaces to indent attributes on their own lines. 0: under the first attribute with `KeepFirstAttributeOnSameLine`, else one level deeper than the element |
| `AttributeIndentationStyle` | `AttributeIndentationStyle` | `1` | `0` Mixed, `1` Spaces | With tabs: `Mixed` writes the attribute indentation as tabs and spaces, `Spaces` writes tabs for the element's level and spaces for the rest |
| `RemoveDesignTimeReferences` | `RemoveDesignTimeReferences` | `false` | `true`, `false` | Remove the `xmlns:d` and `xmlns:mc` declarations, every `d:` and `mc:` attribute, and every `d:` element with its content. `mc:` elements, such as `mc:AlternateContent`, stay, and so does `xmlns:mc` while they use it |
| `IgnoreDesignTimeReferencePrefix` | `IgnoreDesignTimeReferencePrefix` | `false` | `true`, `false` | Order design-time attributes, such as `d:Width`, as if they had no prefix |
| `EnableAttributeReordering` | `EnableAttributeReordering` | `true` | `true`, `false` | Order the attributes by `AttributeOrderingRuleGroups` |
| `AttributeOrderingRuleGroups` | `AttributeOrderingRuleGroups` | See below | An array of strings; each holds names, separated by commas, with `*` as a wildcard | The order of the attribute groups |
| `OrderAttributesByName` | `OrderAttributesByName` | `true` | `true`, `false` | Order the attributes in a group by name |
| `PutEndingBracketOnNewLine` | `PutEndingBracketOnNewLine` | `false` | `true`, `false` | Put the `>` or `/>` on a line of its own |
| `RemoveEndingTagOfEmptyElement` | `RemoveEndingTagOfEmptyElement` | `true` | `true`, `false` | Write `<Element></Element>` as `<Element />` |
| `SpaceBeforeClosingSlash` | `SpaceBeforeClosingSlash` | `true` | `true`, `false` | Write `<Element />` instead of `<Element/>` |
| `RootElementLineBreakRule` | `RootElementLineBreakRule` | `0` | `0` Default, `1` Always, `2` Never | The attributes of the root element: as for other elements, always on their own lines, or never |
| `ReorderVSM` | `ReorderVSM` | `2` | `0` None, `1` First, `2` Last | Move `VisualStateManager.VisualStateGroups` to the first or last child, or leave it |
| `ReorderGridChildren` | `ReorderGridChildren` | `false` | `true`, `false` | Order the children of a `Grid` by `Grid.Row`, then `Grid.Column` |
| `ReorderCanvasChildren` | `ReorderCanvasChildren` | `false` | `true`, `false` | Order the children of a `Canvas` by `Canvas.Left`, `Canvas.Top`, `Canvas.Right`, `Canvas.Bottom` |
| `ReorderSetters` | `ReorderSetters` | `0` | `0` None, `1` Property, `2` TargetName, `3` TargetNameThenProperty | Order the `Setter` elements |
| `FormatMarkupExtension` | `FormatMarkupExtension` | `true` | `true`, `false` | Format markup extensions, such as `{Binding ...}` |
| `NoNewLineMarkupExtensions` | `NoNewLineMarkupExtensions` | `"x:Bind, Binding"` | Markup extension names, separated by commas | Markup extensions that stay on one line |
| `ThicknessStyle` | `ThicknessSeparator` | `2` | `0` None, `1` Space, `2` Comma | The separator in the values of `ThicknessAttributes`; `None` leaves the values as written |
| `ThicknessAttributes` | `ThicknessAttributes` | `"Margin, Padding, BorderThickness, ThumbnailClipMargin"` | Attribute names, separated by commas | The attributes `ThicknessSeparator` applies to |
| `CommentSpaces` | `CommentPadding` | `2` | A number | Spaces between `<!--` or `-->` and the comment text |
| `SuppressProcessing` | `SuppressProcessing` | `false` | `true`, `false` | Leave the files unchanged |
| `LineEnding` | none | `0` Auto | `0` Auto, `1` LF, `2` CRLF | Not read from `Settings.XamlStyler`. `XamlFileFormatter` takes it from `.editorconfig` `end_of_line`; with `Auto` it keeps the file's line endings. Set it in code for `XamlStylerService` |

The default of `NewlineExemptionElements`:

```text
RadialGradientBrush, GradientStop, LinearGradientBrush, ScaleTransform, SkewTransform, RotateTransform, TranslateTransform, Trigger, Condition, Setter
```

The default of `AttributeOrderingRuleGroups`:

```json
[
  "x:Class",
  "xmlns, xmlns:x",
  "xmlns:*",
  "x:Key, Key, x:Name, Name, x:Uid, Uid, Title",
  "Grid.Row, Grid.RowSpan, Grid.Column, Grid.ColumnSpan, Canvas.Left, Canvas.Top, Canvas.Right, Canvas.Bottom",
  "Width, Height, MinWidth, MinHeight, MaxWidth, MaxHeight",
  "Margin, Padding, HorizontalAlignment, VerticalAlignment, HorizontalContentAlignment, VerticalContentAlignment, Panel.ZIndex",
  "*:*, *",
  "PageSource, PageIndex, Offset, Color, TargetName, Property, Value, StartPoint, EndPoint",
  "mc:Ignorable, d:IsDataSource, d:LayoutOverrides, d:IsStaticText",
  "Storyboard.*, From, To, Duration"
]
```

`XamlStylerConfigFile.CreateJson(new XamlStylerOptions())` writes every key with its default (see [Create a Settings.XamlStyler](#create-a-settingsxamlstyler)). A `Settings.XamlStyler` that sets only a few keys:

```json
{
  // Enum values are numbers: 1 = First
  "ReorderVSM": 1,
  "ThicknessSeparator": 1,
  "CommentPadding": 1,
  "SeparateByGroups": true,
}
```

## Working alongside the Visual Studio extension

- Both use the nearest `Settings.XamlStyler` up to the solution folder, and take the indentation it leaves out from `.editorconfig` (the extension through the editor settings).
- Commit a `Settings.XamlStyler` in the repository, so the extension and command-line tools format alike.
- Saving a sample file of this repository in Visual Studio with the extension gave the same output as `XamlFileFormatter`, and the extension added no byte order mark.

## Limitations

- `XamlFileFormatter` and `XamlStylerSettingsResolver` are not thread-safe. Use one instance per thread.
- Files are read as UTF-8, or in the encoding their byte order mark names. Other files are reported, not changed.
- The content guard compares elements and attributes by name and namespace (`x:Name` and `Name` differ), with spaces, tabs, line breaks, commas and quotes in attribute values ignored, and text and comments. In text, each run of spaces, tabs and line breaks counts as one space, and those at its start and end are ignored. In an element with a `Run`, `Span`, `Bold`, `Italic`, `Underline`, `Hyperlink`, `LineBreak` or `InlineUIContainer` among its children, the white space between the children is shown, so a space added or removed there is a difference; in other elements it is not compared. A no-break space counts as content, except in a comment, which is written trimmed and does not render. It does not compare namespace declarations. Inside `xml:space="preserve"` text is compared exactly, white space included.
- A comment is written on a line of its own, also where no white space separates it from inline content (`<Run Text="a" /><!-- c --><Run Text="b" />`); there the line break is shown as a space. An element that is not inline (a `Button` in a `TextBlock`) stays next to the text or element before it when no white space separates them (`a<Button />`), as an inline element does. In `xml:space="preserve"` content a comment adds text, a line break and an indent, on every run. `XamlFileFormatter` reports such a file as an `Error` and leaves it unchanged when the content guard sees it: always in `xml:space="preserve"` content, and elsewhere when the element holds one of the inline elements above. `XamlStylerService` still formats it.
- On Linux and macOS, writing through a temporary file replaces a symbolic link with a regular file, and the file gets default permissions.
