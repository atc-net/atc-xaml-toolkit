# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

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
