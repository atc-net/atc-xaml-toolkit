# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [5.0.0](https://github.com/atc-net/atc-xaml-toolkit/compare/v4.3.0...v5.0.0) (2026-12-18)


### ⚠ BREAKING CHANGES

* a method of the class with a hook's name and two parameters of the property's type that is not partial now clashes with the hook's declaration (CS0111), and the old-value local of a broadcasting setter is __oldValue instead of oldValue.
* IRelayCommandAsync has three new members, and RelayCommandAsyncBase and RelayCommandAsyncBase<T> have an abstract CreateCancelCommand(). The generated cancel command is disabled while no run can be cancelled.
* [NotifyPropertyChangedFor], [NotifyCanExecuteChangedFor] or [NotifyDataErrorInfo] on a field without [ObservableProperty] did nothing, without a warning; it is now reported as AtcXamlToolkit0032 at the attribute, and its arguments are not checked (no 0005, 0006 or 0009 there). The messages of AtcXamlToolkit0005, 0006, 0009 and 0014 name the member without the word "field".
* an attribute that does not resolve (a missing using, another library's attribute of the same name) generates and reports nothing, also next to one that resolves; the compiler's own error says what is wrong. A global using alias declared in another file now works for the diagnostics as well.
* after a slide or scale, RenderTransform is a TransformGroup: the behavior's ScaleTransform is its first child and its TranslateTransform its last.
* BindingErrorTraceListener.StartTrace() no longer shows a message box per binding error. Call StartTrace(SourceLevels.Error, TraceOptions.None, showMessageBoxOnError: true) to keep the dialog while debugging, or subscribe to BindingErrorOccurred.
* on WinUI and Avalonia, a key whose command can execute no longer reaches a child control such as a TextBox. Return false from CanExecute to leave a key to the child.
* the Avalonia FocusBehavior no longer makes an element focusable or a tab stop. Set Focusable="True" on a Border or a panel that should take focus.
* the WinUI DispatcherQueueExtensions.InvokeIfRequired returns bool instead of void. Source that calls it compiles unchanged, but has to be compiled again.
* XamlStylerService.StyleFile is removed; use XamlFileFormatter.FormatFile(path, write: true), and charset = utf-8-bom in .editorconfig instead of forceUtf8Bom. new XamlStylerOptions(path), XamlStylerOptions.FromConfigFile and XamlStylerOptions.FindConfigFile are removed; use XamlStylerOptions.Parse(File.ReadAllText(path)) and XamlStylerSettingsResolver.FindConfigFile(startPath, searchToDriveRoot). LineEnding.Auto is renamed LineEnding.Preserve, and StyleDocument keeps the document's line break. XamlLanguageOptions and the second parameter of the XamlStylerService constructor are removed; NameSelector, AttributeSelector, MarkupExtensionParser and the parser's argument and value types are internal.
* add `using Atc.XamlToolkit;` where WeakAction, WeakFunc, IExecuteWithObject, IExecuteWithObjectAndResult or IErrorHandler is named, and replace a full name such as Atc.XamlToolkit.Command.IErrorHandler. The protected fields of RelayCommandBase, RelayCommandBase<T>, RelayCommandAsyncBase and RelayCommandAsyncBase<T> are private; a derived sync command uses HasCanExecute.

### refactor

* give the XAML styler one way to format files and load settings, and make its port leftovers internal ([40af8ff](https://github.com/atc-net/atc-xaml-toolkit/commit/40af8ff083a4525ca87f573fd645f5cb1bdcfef7))
* move the weak delegates and IErrorHandler to Atc.XamlToolkit, and make the command base fields private ([9d8bc08](https://github.com/atc-net/atc-xaml-toolkit/commit/9d8bc08eb8aa054d7859a41cf4a6da8e04f3948b))


### New features

* add [DirectProperty] for Avalonia direct properties ([dbdd12b](https://github.com/atc-net/atc-xaml-toolkit/commit/dbdd12b3dacca93753210eaafac40e151a1bd2a3))
* add a code-fix assembly with a fix that sets the property and a refactoring to a partial property ([f3205a1](https://github.com/atc-net/atc-xaml-toolkit/commit/f3205a1b3408205cba38eb1f43b238d26a791eea))
* add CanBeCanceled, IsCancellationRequested and a cancel command to the async commands ([13074a7](https://github.com/atc-net/atc-xaml-toolkit/commit/13074a77adc1c4e17a546d5732a6fe448702067f))
* add CommandErrorHandler.Default for the async commands given no error handler ([2241ad5](https://github.com/atc-net/atc-xaml-toolkit/commit/2241ad54c4efd030d6c6b5f0d998202b10f815c9))
* add HandledEventsToo and MarkAsHandled to EventToCommandBehavior ([b059d2e](https://github.com/atc-net/atc-xaml-toolkit/commit/b059d2ece0bff50ce94d386d10dc43cb7929cadf))
* add Interaction&lt;TInput, TOutput&gt; for questions a view model asks its view ([8588a07](https://github.com/atc-net/atc-xaml-toolkit/commit/8588a076c6dbcf4a502a47a32e00e0c479eadf1f))
* add portable relay commands for view-model libraries without a platform package ([41b1461](https://github.com/atc-net/atc-xaml-toolkit/commit/41b1461e63fe92c59be4febe70ea11b9216e0cfb))
* add request messages that return a typed answer over the messenger ([d1a07db](https://github.com/atc-net/atc-xaml-toolkit/commit/d1a07db32e731ffbeefc756e7dc0b465138e4ee1))
* add the registration options to the Avalonia styled and attached property attributes ([e3852bf](https://github.com/atc-net/atc-xaml-toolkit/commit/e3852bf77be4fefd3ef52b521d8397bf01af0a3e))
* add WindowCloser for Avalonia and WinUI, so a dialog view model can close its window ([98356e4](https://github.com/atc-net/atc-xaml-toolkit/commit/98356e44e9c1184c5d02e771ee3810b46624184f))
* add x:Bind functions to the WinUI multi-bool converters, and one XAML namespace for the toolkit ([1ef2003](https://github.com/atc-net/atc-xaml-toolkit/commit/1ef2003f743a412d4ada71b6bae1716deced4078))
* allow [NotifyDataErrorInfo] on a class to validate its members with a validation attribute ([841f210](https://github.com/atc-net/atc-xaml-toolkit/commit/841f210d0ccb0de63543ae968dd3f077b9227023))
* convert fields to partial properties across a solution with dotnet format ([e9a4d9d](https://github.com/atc-net/atc-xaml-toolkit/commit/e9a4d9d70798251a17e57b7c133bd3178e275f10))
* implement [DependencyProperty] and [StyledProperty] partial properties ([85706ec](https://github.com/atc-net/atc-xaml-toolkit/commit/85706ec0e7fbc52bac00f9f53e79be185786a03b))
* implement [ObservableProperty] partial properties ([aa37fa6](https://github.com/atc-net/atc-xaml-toolkit/commit/aa37fa6025b8709b9c4cde27c87841551f2899ba))
* let EventToCommandBehavior take any event on every platform and convert its event args ([c3077bf](https://github.com/atc-net/atc-xaml-toolkit/commit/c3077bf41218e44191cdb9f25176b4e49287c2e6))
* make Command the content property of EventToCommandBehavior on WPF and Avalonia ([e8ccc08](https://github.com/atc-net/atc-xaml-toolkit/commit/e8ccc0801098cb7c981ab9d2116b09389c48b5f2))
* pass the old and the new value to the partial hooks of [ObservableProperty] ([6f8e292](https://github.com/atc-net/atc-xaml-toolkit/commit/6f8e292872dc207ffdd09d37165a30c1bb737dba))
* report [RelayCommand] arguments the generated code cannot use ([b51857d](https://github.com/atc-net/atc-xaml-toolkit/commit/b51857d9e1a1efe49e433740e4a35530526c9d0e))
* report a WPF default value that is not of the property type ([23bf017](https://github.com/atc-net/atc-xaml-toolkit/commit/23bf0170306d3eb2f0905450c472c3b4bc5bdcea))
* report Settings.XamlStyler keys that are no setting, and read settings written with their C# names ([b173c04](https://github.com/atc-net/atc-xaml-toolkit/commit/b173c040e22f92c21f419d395fa3ab221206343f))
* report whether the WinUI InvokeIfRequired ran or queued the action ([b664593](https://github.com/atc-net/atc-xaml-toolkit/commit/b664593fce45153ce057cd2a6b1dc432e8b3b42e))
* suppress the compiler's warnings on the toolkit's marker fields ([7357b3d](https://github.com/atc-net/atc-xaml-toolkit/commit/7357b3d25e202ffddf4f654ae9ad65f183ae9f0e))
* warn when code writes the field of an [ObservableProperty] ([65ff391](https://github.com/atc-net/atc-xaml-toolkit/commit/65ff39127046f01af45cc796ac0cb202d63d619b))


### Bug fixes

* catch three generated-name clashes: cancel commands, aliased attributes of another library, and the Avalonia subscription field ([0143ae6](https://github.com/atc-net/atc-xaml-toolkit/commit/0143ae682b5cdf260fb1e72f87a6c9d129a68965))
* convert a field whose name is a word in a display text of a toolkit attribute ([7ca79df](https://github.com/atc-net/atc-xaml-toolkit/commit/7ca79df22ef828f5385ef69343d885052266444b))
* generate command members that hide a base class member with new, and chain DisposeCommands() ([4986bae](https://github.com/atc-net/atc-xaml-toolkit/commit/4986baea51780fa03eb32e75ae2dcf22535b835d))
* give a derived class's DisposeCommands() override the accessibility of the one the generators make in its base class ([a9dbc36](https://github.com/atc-net/atc-xaml-toolkit/commit/a9dbc36d04c6d770bda4e250ad1e5d4c6656d5ff))
* give every dotnet format run of the partial-property Fix All an action ([8190a57](https://github.com/atc-net/atc-xaml-toolkit/commit/8190a57e0e67b84e3ad322595d1eb9dee91051a7))
* keep an element that follows text in inline content on its line, and treat Figure and Floater as inline ([39946c6](https://github.com/atc-net/atc-xaml-toolkit/commit/39946c638139bd0b566432bf6aeb75427bef7c8a))
* keep the element's own RenderTransform when AnimationBehavior slides or scales it ([83976e7](https://github.com/atc-net/atc-xaml-toolkit/commit/83976e77548846b1dfc58077a46bcadae5b1cdb2))
* keep the one-line text of an inline element on its line in the XAML styler ([dfae29e](https://github.com/atc-net/atc-xaml-toolkit/commit/dfae29ef853e19978866c62a1a2e92442f18d9aa))
* leave the DefaultValueExpression hint out of the AtcXamlToolkit0040 message of a DefaultValueExpression ([40db30f](https://github.com/atc-net/atc-xaml-toolkit/commit/40db30f80d69958e46527ebc6318f62c7171c714))
* let the WinUI and Avalonia KeyboardNavigationBehavior see a key before child controls, as on WPF ([ebee431](https://github.com/atc-net/atc-xaml-toolkit/commit/ebee431c036db20019de64e261deebfabb3c2364))
* let ViewModelBase read Messenger.Default when it first uses its messenger ([27deea6](https://github.com/atc-net/atc-xaml-toolkit/commit/27deea69bd8294ea1e7c7c8657b0cfbbdf970456))
* make AnimationBehavior fade the same way on WPF, WinUI and Avalonia ([f1a2b27](https://github.com/atc-net/atc-xaml-toolkit/commit/f1a2b27ef5428faee7ce76cf2ba1b3b423fabe5e))
* maximize the WPF main window by its actual size, and exit WinUI with ApplicationExitCode ([885b17f](https://github.com/atc-net/atc-xaml-toolkit/commit/885b17f77d074cbea4e0035bf1b407ecc54d938b))
* name each property in ErrorsChanged from ClearAllErrors and ValidateAllProperties, so bindings drop errors that went ([5d83868](https://github.com/atc-net/atc-xaml-toolkit/commit/5d83868ef98a0e186c1bf64be8b058413cf08dcf))
* post the deferred focus of the Avalonia FocusBehavior, so an exception in it is not lost ([77261f6](https://github.com/atc-net/atc-xaml-toolkit/commit/77261f6512e3fb409ab99f261d2cf18c2673d182))
* return the unset value from the converters for null or a value of the wrong type ([098112d](https://github.com/atc-net/atc-xaml-toolkit/commit/098112d62080d1762cc38cb6911fa673ad62f867))
* stop the Avalonia FocusBehavior from changing Focusable and IsTabStop, and give initial focus on Loaded ([2b45ea6](https://github.com/atc-net/atc-xaml-toolkit/commit/2b45ea6c22c41efa9486a2334d3b1797a697e35a))
* turn off the WPF BindingErrorTraceListener message box by default ([b5bada7](https://github.com/atc-net/atc-xaml-toolkit/commit/b5bada7abb6fd38f250f7eda4a3a91e9883a8d61))
* write XamlStylerService.StyleFile through a temporary file, as XamlFileFormatter does ([fcb0383](https://github.com/atc-net/atc-xaml-toolkit/commit/fcb0383f38cb26ac8df39594c9639c74b665fc58))


### Performance improvements

* call the methods of weak delegates through a cached delegate instead of reflection ([9ce3114](https://github.com/atc-net/atc-xaml-toolkit/commit/9ce3114c5cbd5b2200b95cdd74eb8fe89453a335))
* find the generators' classes by the full names of their attributes ([b3f83a0](https://github.com/atc-net/atc-xaml-toolkit/commit/b3f83a039bb75c9707c36af69d680dee00c17f24))
* format a file that is already formatted in one pass, without the content check ([1390eef](https://github.com/atc-net/atc-xaml-toolkit/commit/1390eef8b180c2cfdeba43eb0df15ae8d0dd2c74))
* make a XamlStylerService cheap to create, and let the formatter release its services ([25bf412](https://github.com/atc-net/atc-xaml-toolkit/commit/25bf4129c99e7345c92a4e970037113148be7491))

## [4.3.0](https://github.com/atc-net/atc-xaml-toolkit/compare/v4.2.0...v4.3.0) (2026-12-12)


### New features

* add CultureChange, ICultureChangeListener and [NotifyOnCultureChange] so view models can follow a language or format switch ([b4af0f4](https://github.com/atc-net/atc-xaml-toolkit/commit/b4af0f452d931b54c7e5e0e50ead75bef81c4387))
* add RegisterDerived for IRecipient registrations and remove the Register overload whose receiveDerivedMessagesToo a single bool never reached ([28ba75c](https://github.com/atc-net/atc-xaml-toolkit/commit/28ba75c8df4bdf8ca2665a12889256c8c02228d5))
* convert CommandParameter text to Guid, TimeSpan, Uri, DateTimeOffset and other types with a type converter ([3888453](https://github.com/atc-net/atc-xaml-toolkit/commit/3888453c50b552f7fc822ed790088022934b85f2))
* make every command an IRelayCommand and every async command an IRelayCommandAsync, with XML docs on the command interfaces ([cfb97f1](https://github.com/atc-net/atc-xaml-toolkit/commit/cfb97f118801b70489753e5a02a34882f157672c))
* report a [RelayCommand] Task method whose CancellationToken parameter only ever gets CancellationToken.None (AtcXamlToolkit0027) ([b4af0f4](https://github.com/atc-net/atc-xaml-toolkit/commit/b4af0f452d931b54c7e5e0e50ead75bef81c4387))
* report a property metadata attribute on a field without [ObservableProperty] as AtcXamlToolkit0029 ([fd19a3d](https://github.com/atc-net/atc-xaml-toolkit/commit/fd19a3d3eaf5915cd98576a488a007d37d425dde))
* start ViewModelBase.IsEnabled and IsVisible as true, so a view bound to a new view model is enabled and shown ([28ba75c](https://github.com/atc-net/atc-xaml-toolkit/commit/28ba75c8df4bdf8ca2665a12889256c8c02228d5))
* warn at build time when the C# compiler is older than the source generators need (.NET SDK 10.0.400 or later) ([c9eba37](https://github.com/atc-net/atc-xaml-toolkit/commit/c9eba37f5e837dad29677858cbd913d7b9a3a310))


### Upgrades

* **deps:** update System.Text.Json to 11.0.1 in XamlStyler and Microsoft.Extensions to 11.0.1 in the samples ([ced9f21](https://github.com/atc-net/atc-xaml-toolkit/commit/ced9f21e0472796f7adb758b561abcb4820ef44b))


### Bug fixes

* add NullableIntToStringValueConverter and stop dropping characters before parsing; StringToNullableIntValueConverter is obsolete ([c8a4bf8](https://github.com/atc-net/atc-xaml-toolkit/commit/c8a4bf8b81ac5e8017e7d795dd1b004263513834))
* BindingErrorTraceListener.CloseTrace restores the trace settings StartTrace found, and keeps a logging sink added after its own ([940459b](https://github.com/atc-net/atc-xaml-toolkit/commit/940459bd3b2878bceeadd1758298c1d25e4a0cfe))
* build the Avalonia behaviors on Xaml.Behaviors.Interactivity 12, so a behavior added in XAML loads on Avalonia 12 ([b50eb58](https://github.com/atc-net/atc-xaml-toolkit/commit/b50eb58ed6acbb89c3c6265ee331f8f02fa30c82))
* end an async command's run when a handler throws as it starts, and keep IsExecuting in step with the runs in progress ([3888453](https://github.com/atc-net/atc-xaml-toolkit/commit/3888453c50b552f7fc822ed790088022934b85f2))
* generate [RelayCommand] commands in Avalonia and WinUI windows and controls, and report [RelayCommand] and [ObservableDtoViewModel] in classes that get nothing ([b4af0f4](https://github.com/atc-net/atc-xaml-toolkit/commit/b4af0f452d931b54c7e5e0e50ead75bef81c4387))
* give a record DTO from another project the same view model as one in the project, with its parameters set through 'with' and its compiler-written members left out ([b4af0f4](https://github.com/atc-net/atc-xaml-toolkit/commit/b4af0f452d931b54c7e5e0e50ead75bef81c4387))
* give the generated code the using directives that copied attribute text needs, and report AutoSetIsBusy in a class without an IsBusy it can set ([ab97764](https://github.com/atc-net/atc-xaml-toolkit/commit/ab97764d40fa849d9ce06f084f481998d81b3c3e))
* give WeakAction, WeakFunc and their generic forms one set of rules for a null delegate and for how long the delegate lives ([bc3138c](https://github.com/atc-net/atc-xaml-toolkit/commit/bc3138ce138c3e9100e9ece715fef0b15f2d808f))
* honour IsEnabled in the Avalonia KeyboardNavigationBehavior, as on WPF and WinUI ([0d2edc7](https://github.com/atc-net/atc-xaml-toolkit/commit/0d2edc74d5a97a140b586e310f9c35e1f79d0a6e))
* insert Cancel before the Command suffix only in generated cancel command and method names ([b4af0f4](https://github.com/atc-net/atc-xaml-toolkit/commit/b4af0f452d931b54c7e5e0e50ead75bef81c4387))
* keep a lambda's closure alive in commands and messenger registrations, so a command or handler built from a capturing lambda keeps working after a garbage collection ([4b1b366](https://github.com/atc-net/atc-xaml-toolkit/commit/4b1b3660b804d8f764e7dd8f044c746500317c5c))
* keep all text selected when a click gives a WPF TextBox with SelectAllOnFocus the focus ([83ab4be](https://github.com/atc-net/atc-xaml-toolkit/commit/83ab4be6c81c2197f3c512ae8cc93b47bb0d6e25))
* keep inline content inside Bold, Italic, Underline and Hyperlink on one line, and make the content guard catch a space added between inline elements ([a1d1f28](https://github.com/atc-net/atc-xaml-toolkit/commit/a1d1f2839ccb09834a0f8f26e4aabc2d864b6dcf))
* leave a file another program saved while XamlFileFormatter waited to write it, instead of overwriting that save ([ca98d88](https://github.com/atc-net/atc-xaml-toolkit/commit/ca98d88af7a768d61e02464d2d5a87c3302a0450))
* leave out the coerce hook of an AddOwnerOf property whose metadata is dropped, so a class that is not a DependencyObject builds ([32eaf5d](https://github.com/atc-net/atc-xaml-toolkit/commit/32eaf5dea75f81bd16af07c06107ab504b862ccf))
* let a second StartTrace change the minimum level of the Avalonia BindingErrorTraceListener, as on WPF ([4af7dc0](https://github.com/atc-net/atc-xaml-toolkit/commit/4af7dc07085679053bc140fd7de5b9bb8a928fd4))
* let WeakAction&lt;T&gt;.ExecuteWithObject pass null when T accepts it ([28ba75c](https://github.com/atc-net/atc-xaml-toolkit/commit/28ba75c8df4bdf8ca2665a12889256c8c02228d5))
* link every source generator diagnostic to its docs, report a class that is not partial once, and make AtcXamlToolkit0008 and AtcXamlToolkit0009 errors ([b4af0f4](https://github.com/atc-net/atc-xaml-toolkit/commit/b4af0f452d931b54c7e5e0e50ead75bef81c4387))
* map MaxValue and MinValue on byte, sbyte, short, ushort, nint and nuint properties in generated default values ([8a5a002](https://github.com/atc-net/atc-xaml-toolkit/commit/8a5a002b8770ea8c75f0aee1eeede416396f267f))
* raise CanExecuteChanged on the subscriber's UI thread when RaiseCanExecuteChanged is called from another thread ([3888453](https://github.com/atc-net/atc-xaml-toolkit/commit/3888453c50b552f7fc822ed790088022934b85f2))
* read a numeric BoolToWidthValueConverter parameter with the invariant culture on WinUI and Avalonia ([0d2edc7](https://github.com/atc-net/atc-xaml-toolkit/commit/0d2edc74d5a97a140b586e310f9c35e1f79d0a6e))
* remove d: elements with RemoveDesignTimeReferences, instead of leaving them with a broken namespace ([a1d1f28](https://github.com/atc-net/atc-xaml-toolkit/commit/a1d1f2839ccb09834a0f8f26e4aabc2d864b6dcf))
* report [RelayCommand] in a library without a platform package instead of generating code that does not compile ([b4af0f4](https://github.com/atc-net/atc-xaml-toolkit/commit/b4af0f452d931b54c7e5e0e50ead75bef81c4387))
* report a DefaultValue constant the property type does not have as AtcXamlToolkit0028 ([8a5a002](https://github.com/atc-net/atc-xaml-toolkit/commit/8a5a002b8770ea8c75f0aee1eeede416396f267f))
* report a Settings.XamlStyler value the formatter cannot use as a config error naming the key, instead of failing every file ([a1d1f28](https://github.com/atc-net/atc-xaml-toolkit/commit/a1d1f2839ccb09834a0f8f26e4aabc2d864b6dcf))
* report the XamlStyler error line, column and text of the file, not of the escaped text the parser reads ([a1d1f28](https://github.com/atc-net/atc-xaml-toolkit/commit/a1d1f2839ccb09834a0f8f26e4aabc2d864b6dcf))
* set IsDirty before the generated setter raises PropertyChanged or CanExecuteChanged, so listeners read the new state ([b4af0f4](https://github.com/atc-net/atc-xaml-toolkit/commit/b4af0f452d931b54c7e5e0e50ead75bef81c4387))
* shut the app down from OnClosing only when the main window closes, and make OnLoaded and OnClosing virtual ([4d8e941](https://github.com/atc-net/atc-xaml-toolkit/commit/4d8e941a3e6f58c50dd3f91e065ffa44579636ca))
* use the culture of the binding's ConverterLanguage in the WinUI value converters ([ffa020a](https://github.com/atc-net/atc-xaml-toolkit/commit/ffa020a66915127d443a34ee2c5242fc68501acb))


### Performance improvements

* let ObservableObject raise with cached event args, and check a property name only when someone listens ([ecc904e](https://github.com/atc-net/atc-xaml-toolkit/commit/ecc904ea69b5b2abc868991eb821fcc2193b79b9))
* raise only a command's own CanExecuteChanged handlers on WPF ([2ba7928](https://github.com/atc-net/atc-xaml-toolkit/commit/2ba79288aa8928c4442177d8a0b53a7d593cb6fc))
* raise PropertyChanged from generated code with cached event args ([1ce7036](https://github.com/atc-net/atc-xaml-toolkit/commit/1ce7036e7e6115d58d475a0543f6b6411afca851))
* run the messenger's inline cleanup only after as many changes as the last cleanup kept recipients when it has no SynchronizationContext ([973d50b](https://github.com/atc-net/atc-xaml-toolkit/commit/973d50bac24bd8a0613dcc02dfc1043178cd5623))
* send messages from a shared snapshot of the recipients instead of copying them on every send ([07bba2e](https://github.com/atc-net/atc-xaml-toolkit/commit/07bba2ed6d3d47aa1941f73fc24c99ea438ac4d0))
* stop the generators' semantic transforms when the generator driver cancels the run ([8c04621](https://github.com/atc-net/atc-xaml-toolkit/commit/8c04621612dd2187d5dfd3dfb29a9f8fba8696f2))

## [4.2.0](https://github.com/atc-net/atc-xaml-toolkit/compare/v4.1.1...v4.2.0) (2026-12-09)


### New features

* let a main window view model override OnKeyDown and OnKeyUp ([45c5063](https://github.com/atc-net/atc-xaml-toolkit/commit/45c50635c0a0fa55b87bf7065ef6707de0c4d0b5))


### Bug fixes

* apply every [ObservableProperty] option to the properties of an [ObservableDtoViewModel] class ([edfd36a](https://github.com/atc-net/atc-xaml-toolkit/commit/edfd36a45f0715b9157e84150dda2b10f0778e39))
* call Broadcast for BroadcastOnChange only when the class has one it can call ([2e6bd81](https://github.com/atc-net/atc-xaml-toolkit/commit/2e6bd8191e79f14b53757ff7164778e8f84b687f))
* close the window on a request that comes right after a cancelled close ([09fad78](https://github.com/atc-net/atc-xaml-toolkit/commit/09fad78968770e5101f42b949431e70cda03a3f1))
* compare text inside xml:space="preserve" exactly in the XAML content guard ([ca57da1](https://github.com/atc-net/atc-xaml-toolkit/commit/ca57da1f823958a35f7dce781b1673c911e0a799))
* continue an awaiting caller off the UI thread after the WinUI InvokeAsyncIfRequired and BeginInvokeIfRequired ([ce67dd9](https://github.com/atc-net/atc-xaml-toolkit/commit/ce67dd90acce16e27b8cb2281f138905a51c6b41))
* copy the attributes of fields and DTO properties so that they compile in the generated file ([7e8addc](https://github.com/atc-net/atc-xaml-toolkit/commit/7e8addca270e79a18f90110655e574bf0851d51c))
* declare the INotifyPropertyChanged members with new where they hide a member of a hand-written base ([190992c](https://github.com/atc-net/atc-xaml-toolkit/commit/190992c2b9ab6ff099e04b0bdb949602a40389af))
* find an IUiDispatcher member typed as a type parameter constrained to one ([524ce0b](https://github.com/atc-net/atc-xaml-toolkit/commit/524ce0b6e90abd5704dde1786c2b5884153eb4ae))
* format inline XAML content the same the second time and keep no-break spaces ([9760384](https://github.com/atc-net/atc-xaml-toolkit/commit/976038491ff8e8db00ee44a0405c8c4302c4ee42))
* generate compiling commands for fixed parameter values with a token, float constants and parameterless or field CanExecute, and report command methods that cannot be commands ([7d5a030](https://github.com/atc-net/atc-xaml-toolkit/commit/7d5a03016b51298438eb4dd71453ce358ddf7724))
* generate framework-element code that compiles for every property type, default value and name ([41cded2](https://github.com/atc-net/atc-xaml-toolkit/commit/41cded2a3f8a1582ed514fc58bb882d622c9b76e))
* generate the first of two [RelayCommand] with the same name and report the rest, in controls too ([8d25fd9](https://github.com/atc-net/atc-xaml-toolkit/commit/8d25fd99d8ec89cd56acd89a7c673526ef85422b))
* keep a no-break space at the ends of a markup extension value ([3dd707f](https://github.com/atc-net/atc-xaml-toolkit/commit/3dd707f1457a806021da47b9934eeb63b3e07900))
* keep the source generators working on empty attribute values and class names that differ only in case ([39604fd](https://github.com/atc-net/atc-xaml-toolkit/commit/39604fd27510eb3cf700898f4338448d383d5f27))
* leave an attribute value with spaces around a markup extension as written ([9d5a4c2](https://github.com/atc-net/atc-xaml-toolkit/commit/9d5a4c2d2498495dfbdade674fc824dcd49c8e33))
* let a WindowCloser request wait while a Closing handler shows a message box ([967486d](https://github.com/atc-net/atc-xaml-toolkit/commit/967486d22669db87b6aea90985297149fe58fa9d))
* let the content guard notice a lost no-break space in text and attribute values ([aeb54f3](https://github.com/atc-net/atc-xaml-toolkit/commit/aeb54f363ff7ffa028da78c9a6c27018a40c64ca))
* let WindowCloser handle a request before the window is shown and from any Closing handler ([c18f09f](https://github.com/atc-net/atc-xaml-toolkit/commit/c18f09fc0b5051607c61babb1b966411e2c302f8))
* make [ObservableDtoViewModel] compile for every DTO shape and report the members it cannot wrap ([0237132](https://github.com/atc-net/atc-xaml-toolkit/commit/023713219ac49f2165005a44a3ed2c5c70aa8912))
* make a command asynchronous only for the Task and ValueTask of System.Threading.Tasks ([55c8fb4](https://github.com/atc-net/atc-xaml-toolkit/commit/55c8fb474b79ce0b292d60c620af1ce78cfc7e50))
* make the dispatcher, focus and trace tests prove what they name ([f1354a4](https://github.com/atc-net/atc-xaml-toolkit/commit/f1354a4f4b8c15db052509b819ca7e3a8520e11c))
* notice an Avalonia dispatcher that shut down before AvaloniaUiDispatcher first used it ([764bf17](https://github.com/atc-net/atc-xaml-toolkit/commit/764bf17338ed88845fcd4d4f81bfb1abbf0835d9))
* point the generator warnings at the code so #pragma and [SuppressMessage] apply ([214fbf8](https://github.com/atc-net/atc-xaml-toolkit/commit/214fbf8328f76cfb20bc4bc4c2f1a21e972c42fb))
* release the file from a thread of its own in the XamlStyler retry test ([893b5ec](https://github.com/atc-net/atc-xaml-toolkit/commit/893b5ecded86490b95d7fac0b4d7f1dee1601645))
* report [INotifyPropertyChanged] where it does not apply and BroadcastOnChange without a Broadcast method ([5caf9a7](https://github.com/atc-net/atc-xaml-toolkit/commit/5caf9a7efe1885e8a1d8110a4e8dc6b1d0e13556))
* report a CanExecute that names only base class members the class cannot use ([befb161](https://github.com/atc-net/atc-xaml-toolkit/commit/befb161aabe7f09ac3c7aad2a15201ee8c86e58e))
* report a duplicate [RelayCommand] in an [ObservableDtoViewModel] class ([f3e66c2](https://github.com/atc-net/atc-xaml-toolkit/commit/f3e66c2cc5bdb744140b05ae78f1d74aa8ea1737))
* report AtcXamlToolkit0021 only for a base class property read on the view model itself ([ef9192b](https://github.com/atc-net/atc-xaml-toolkit/commit/ef9192bbe435fd787f6acbcacea2c3805404f6a4))
* report members of different kinds that generate the same name as AtcXamlToolkit0019 ([acccb16](https://github.com/atc-net/atc-xaml-toolkit/commit/acccb16cebcad5b1fa3a6a633946bf39a25b7344))
* report the generator input that was left out without a word ([6b436e3](https://github.com/atc-net/atc-xaml-toolkit/commit/6b436e328fb2dc1ba3e5908ac3eb9debbbb18038))
* test Invoke on the UI thread and an async Post failure without an error handler ([957a52e](https://github.com/atc-net/atc-xaml-toolkit/commit/957a52ea20243c001b587b7eff6d3e553ba0413b))
* test the WinUI behaviors and MainWindowViewModelBase in real windows ([203ac1f](https://github.com/atc-net/atc-xaml-toolkit/commit/203ac1f9728e3ae2c8c34150a6194714a84eec91))
* wait for the Avalonia dispatcher to finish shutting down in two tests ([1b71540](https://github.com/atc-net/atc-xaml-toolkit/commit/1b7154022cc0f0ac0c64f3815c9612d26854e8bf))
* wait until a window has loaded, not until it has a handle, before closing it on request ([4a11201](https://github.com/atc-net/atc-xaml-toolkit/commit/4a11201500ce073854578ebfca3971e6577d1059))
* wrap the members a DTO inherits from base classes in its own assembly ([05edb94](https://github.com/atc-net/atc-xaml-toolkit/commit/05edb949edc95cdb1da4e79cd2559d2430550247))
* write a DTO attribute with global:: names when the view model gives its name another type ([b530bb5](https://github.com/atc-net/atc-xaml-toolkit/commit/b530bb5a1c7d3e410e3dd7d5f819e68491182cbf))
* write every type in generated code with global:: so a type or namespace of the consumer cannot take its place ([c15050f](https://github.com/atc-net/atc-xaml-toolkit/commit/c15050f70c6601c98a05024f033a1172e940a8e6))

## [4.1.1](https://github.com/atc-net/atc-xaml-toolkit/compare/v4.1.0...v4.1.1) (2026-12-08)


### Bug fixes

* map the value-converters XAML schema to the namespace the converters are in ([c0411f7](https://github.com/atc-net/atc-xaml-toolkit/commit/c0411f776e5be01f0ce25de94ca6c03954aeb7d2))

## [4.1.0](https://github.com/atc-net/atc-xaml-toolkit/compare/v4.0.0...v4.1.0) (2026-12-07)


### New features

* add an API for formatting XAML files in Atc.XamlToolkit.XamlStyler ([948bef8](https://github.com/atc-net/atc-xaml-toolkit/commit/948bef8e0e989f0a4ebbf8e54a0632929c85df77))
* add IUiDispatcher with WPF, WinUI and Avalonia implementations ([ba6bbc1](https://github.com/atc-net/atc-xaml-toolkit/commit/ba6bbc142bd4cfa6838ef034af826c53222a709b))
* let a dialog view model close its window ([16c1cd0](https://github.com/atc-net/atc-xaml-toolkit/commit/16c1cd09bdcb66f23ee46d126a12c12bc7980d9c))
* use the view model's IUiDispatcher in generated AutoSetIsBusy code ([7c57cd7](https://github.com/atc-net/atc-xaml-toolkit/commit/7c57cd774a54a58e80e998df1c50675a91241dcc))


### Bug fixes

* also skip a keyword-named primary-constructor dispatcher parameter that a command parameter shadows ([336977a](https://github.com/atc-net/atc-xaml-toolkit/commit/336977a6f9b25aee93972b360c4bae5c90fcf07a))
* ignore a close request queued before WindowCloser.Source changed ([4d7fd52](https://github.com/atc-net/atc-xaml-toolkit/commit/4d7fd52bb932fb74087f670ca3ddb5f5a07baa23))
* keep generated AutoSetIsBusy code compiling when a dispatcher member is named like a lambda parameter ([42e35c1](https://github.com/atc-net/atc-xaml-toolkit/commit/42e35c184650b64fe4c8631ffac280555436b60a))
* make Normal the default UiDispatcherPriority ([ea007e7](https://github.com/atc-net/atc-xaml-toolkit/commit/ea007e7f427cfd86d849c76e389fe252160b67f3))
* set IsBusy inline in generated WPF commands when there is no Application ([0a88745](https://github.com/atc-net/atc-xaml-toolkit/commit/0a887453296a4d66f91f28e9a52fa74308818da9))

## [4.0.0](https://github.com/atc-net/atc-xaml-toolkit/compare/v3.2.1...v4.0.0) (2026-11-17)


### ⚠ BREAKING CHANGES

* ViewModelBase.ViewModelId is an instance property; the Atc dependency is version 4.

### New features

* add version 4 source generator options, fixes and upgrade guide ([4a3129b](https://github.com/atc-net/atc-xaml-toolkit/commit/4a3129bfbe827f320a0638ea53af56693c4172ad))

## [3.2.1](https://github.com/atc-net/atc-xaml-toolkit/compare/v3.2.0...v3.2.1) (2026-10-09)


### Bug fixes

* emit complete FrameworkPropertyMetadata constructor calls for [DependencyProperty] and [AttachedProperty] ([9a87edf](https://github.com/atc-net/atc-xaml-toolkit/commit/9a87edf1e8990932e3c48e4d8844050a52ec4037))

## [3.2.0](https://github.com/atc-net/atc-xaml-toolkit/compare/v3.1.5...v3.2.0) (2026-10-08)


### New features

* copy XML docs from fields/methods to generated DP, attached property, routed event and command members ([eb164f9](https://github.com/atc-net/atc-xaml-toolkit/commit/eb164f910eba45cac0dc6414bf9a43575d610fa6))
* document generated DisposeCommands() when commands are documented ([2c6a179](https://github.com/atc-net/atc-xaml-toolkit/commit/2c6a179e34faf0d584ee341a090a723806cc3fbf))

## [3.1.5](https://github.com/atc-net/atc-xaml-toolkit/compare/v3.1.4...v3.1.5) (2026-10-07)


### ci

* use backslash paths so dotnet nuget push finds the packages on Windows ([bcce5d0](https://github.com/atc-net/atc-xaml-toolkit/commit/bcce5d038c7a8ad8f02d8500c905e8b1f9e8bb53))

## [3.1.4](https://github.com/atc-net/atc-xaml-toolkit/compare/v3.1.3...v3.1.4) (2026-10-07)


### chore

* release 3.1.4 ([2444250](https://github.com/atc-net/atc-xaml-toolkit/commit/24442505d04868eaca5b51fb133b5f5bb5a995f7))

## [3.1] — 2026-04-27

### Added

#### MVVM

- Weak event listener helpers for `INotifyPropertyChanged` and `INotifyCollectionChanged` so consumers can subscribe to event sources without keeping them alive past their normal lifetime.
- `IRecipient<T>` registration pattern on `Messenger`, complementing the existing action-based registration.

#### Source generators — new attributes

- `[INotifyPropertyChanged]` — class-level attribute that adds INPC scaffolding (`PropertyChanged` event, `RaisePropertyChanged`, `OnPropertyChanged`, `Set<T>`) to a partial class without inheriting from `ObservableObject`. Composes with `[ObservableProperty]` on the same class.
- `[NotifyCanExecuteChangedFor]` — like `[NotifyPropertyChangedFor]` but for command `CanExecute` re-evaluation.
- `[NotifyDataErrorInfo]` — opts a generated property setter into inline validation via `ObservableValidator.ValidateProperty`.

#### Source generators — new attribute options

- `[ObservableProperty(GeneratePartialHooks = true)]` — emits `partial void On{Name}Changing/Changed({Type} value)` declarations and unconditional setter calls.
- `[ObservableProperty(IsRequired = true)]` — generates the `required` keyword on the produced property.
- `[ObservableProperty(GenerateDocumentation = true)]` — emits a default `/// <summary>Gets or sets the {Name}.</summary>` on the generated property when no field-level XML doc is present. Also available on `[RelayCommand]`, `[DependencyProperty]`, `[AttachedProperty]`, and Avalonia's `[StyledProperty]`.
- `[assembly: GenerateDocumentationDefault]` — flips the `GenerateDocumentation` default for every supported attribute in the assembly. Per-attribute `GenerateDocumentation = false` still wins as an explicit opt-out.

#### Source-generator diagnostics (new IDs)

| Id | Severity | Triggers |
|---|---|---|
| `AtcXamlToolkit0002` | Warning | A class uses `[ObservableProperty]` / `[RelayCommand]` / `[ComputedProperty]` / `[INotifyPropertyChanged]` but isn't `partial`. |
| `AtcXamlToolkit0003` | Warning | `[ObservableProperty]` field is not `private`. |
| `AtcXamlToolkit0004` | Warning | `[ObservableProperty]` field is PascalCase. |
| `AtcXamlToolkit0005` | Warning | `[NotifyPropertyChangedFor("X")]` references a property that doesn't exist. |
| `AtcXamlToolkit0006` | Warning | `[NotifyCanExecuteChangedFor("X")]` references a command that doesn't exist. |
| `AtcXamlToolkit0007` | Warning | `[ComputedProperty]` getter has no detected dependencies. |
| `AtcXamlToolkit0008` | Warning | `[ComputedProperty]` getters mutually recurse — diagnostic message includes the shortest cycle. |
| `AtcXamlToolkit0009` | Warning | `[NotifyDataErrorInfo]` is on a class that doesn't transitively derive from `ObservableValidator`. |
| `AtcXamlToolkit0010` | Warning | `[RoutedEvent]` is on a WinUI 3 or Avalonia compilation (WPF-only attribute). |

#### Diagnostics

- `BindingErrorTraceListener` ported to **WinUI 3** (via `DebugSettings.BindingFailed`) and **Avalonia** (via `Avalonia.Logging.ILogSink` filtered for `LogArea.Binding`). All three platforms expose a unified `BindingErrorOccurred` event with shared `BindingErrorEventArgs`.
- WPF `BindingErrorTraceListener` gained the same `BindingErrorOccurred` event and an opt-out `ShowMessageBoxOnError` property (still defaults to `true` for backward compatibility).
- `docs/Diagnostics/BindingErrorTraceListener.md` documents the cross-platform surface.

#### Avalonia

- No-priority and `BeginInvoke` overloads on `DispatcherExtensions` for parity with WPF.

#### Tooling

- VS Code snippets in `snippets/vscode/atc-xaml-toolkit.code-snippets` (16 entries) and Visual Studio XML snippets in `snippets/visual-studio/` covering `[ObservableProperty]`, `[ComputedProperty]`, `[RelayCommand]`, `[DependencyProperty]`, `[AttachedProperty]`, `[StyledProperty]`, `[RoutedEvent]`, `[INotifyPropertyChanged]`, and `[ObservableDtoViewModel]`.

#### Samples

- Counter command demo, login form validation demo, and Messenger demo across all three platforms (WPF / WinUI / Avalonia).

### Changed

- **`ObservableValidator` extracted** from `ViewModelBase` so consumers can opt into `INotifyDataErrorInfo` validation without inheriting the full `ViewModelBase` surface. `ViewModelBase` now derives from `ObservableValidator`, so existing consumers see no behavioural change.
- **Messenger `WeakAction`/`WeakFunc`** snapshot their fields before invoke to avoid concurrent NREs from a parallel cleanup pass.
- **Messenger type-check chain** collapsed to a single `IsAssignableFrom` call.
- **Source-generator pipeline models** now use record-with-`EquatableArray<T>` value equality so the incremental cache works as designed — equivalent compilations no longer re-trigger downstream code emission.
- **Generator class layout refactor**: `FrameworkElementGenerator`, `ObservableDtoViewModelGenerator`, and `ViewModelGenerator` now contain only the main flow (`Initialize` / `Execute`). Predicate, transform, and diagnostic-pipeline registration live in dedicated `Generators/Helpers/` files. The `ViewModelDiagnosticHelper.RegisterAll(context)` one-liner registers all six diagnostic pipelines.

### Fixed

- **Messenger** `RequestCleanup` race and the `Default`/`Reset` interleave window.
- **Messenger** double-dispatch under concurrent register-during-send and lock contention reduced.
- **`RelayCommand<T>`** parameter coercion now guards `Convert.ChangeType` so unsupported conversions return without throwing.
- **`EventToCommandBehavior`** stabilised across WPF / WinUI / Avalonia (handler attach/detach lifetime parity).
- **Avalonia 12** removed `GotFocusEventArgs`; switched to `FocusChangedEventArgs`.
- **`ViewModelBase.ValidateAllProperties()`** missing lazy-init of the validation cache (caught by a backing-field test added in this branch).

### Performance

- `PropertyChangedEventArgs` cached per property name — saves an allocation per `RaisePropertyChanged` call.
- `AnimationBehavior` reuses two frozen `CubicEase` instances (WPF). WinUI deferred pending runtime verification.
- Source-generator pipeline models now have value equality (see *Changed*) — second-run compilations skip code emission for unchanged types.

### Documentation

- New: `docs/Command/ErrorHandling.md`, `docs/Command/AsyncCommandCancellation.md`, `docs/Diagnostics/BindingErrorTraceListener.md`, `docs/Mvvm/Readme.md` MainWindowViewModelBase guide, `docs/SourceGenerators/Readme.md` (architecture + diagnostics index).
- Enriched XML docs on `MainWindowViewModelBase`, the WinUI async commands, and `ObservableDtoViewModel`.
- `docs/SourceGenerators/AttachedProperty.md` and `DependencyProperty.md` document the GenerateDocumentation extension.
- `docs/SourceGenerators/RoutedEvents.md` updated to describe the new `AtcXamlToolkit0010` diagnostic.
- `snippets/README.md` per-IDE install guide.

### Tests

- Source-generator coverage: incremental-cache canary harness, generic-typed `[ObservableProperty]` fields (`List<T>`, nested `Dictionary<,List<>>`), primary-constructor classes, partial-class-split-across-files, `private readonly` fields, the `[INotifyPropertyChanged]` compile-integration test.
- Messaging: multi-recipient dispatch, token-based actions, GC'd-recipient handler-not-fired, concurrent register/send, registration-during-dispatch (the latter two uncovered the `WeakAction` / `WeakFunc` TOCTOU NREs fixed in this release).
- MVVM: `ObservableValidatorTests.cs` covers `InitializeValidation`, `ValidateAllProperties`, the `[NotifyDataErrorInfo]` lazy-init path, error/clear loops, and backing-field validation. `WeakEventListenerTests.cs` pins INPC/INCC unsubscribe semantics.
- Diagnostics: 5 Avalonia tests for `BindingErrorTraceListener` (forward, filter, level threshold, sink restore, idempotent close), 4 framework-element tests for `[RoutedEvent]` non-WPF diagnostic, 3+4 tests for `[ObservableProperty]` / `[RelayCommand]` `GenerateDocumentation`.
- Final tally: **1114 / 1114 passing**, Release build (warnings-as-errors) clean.

### Internal

- `EquatableArray<T>` adapted from CommunityToolkit.Mvvm — used as the value-equal collection wrapper for source-generator pipeline models.
- Pipeline lambdas are `static` and carry `WithTrackingName(...)` annotations so the cache verdict is observable in tests.

[3.1]: https://github.com/atc-net/atc-xaml-toolkit/compare/v3.0...v3.1
