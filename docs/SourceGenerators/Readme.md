# 🛠 Source Generators

`Atc.XamlToolkit` ships three Roslyn source generators that eliminate boilerplate around MVVM and XAML framework-element plumbing. They run at compile time, work in the IDE for live IntelliSense, and target `netstandard2.0` so they load in any .NET workload.

## Decision tree

| You want to… | Use | Lives in | Page |
|---|---|---|---|
| Add `INotifyPropertyChanged` to a class that can't inherit `ObservableObject` | `[INotifyPropertyChanged]` | Plain class | [../Mvvm/Readme.md#-inpc-on-plain-classes-with-inotifypropertychanged](../Mvvm/Readme.md#-inpc-on-plain-classes-with-inotifypropertychanged) |
| Generate `INotifyPropertyChanged` properties from fields | `[ObservableProperty]` | View model | [ViewModel.md](ViewModel.md) |
| Generate `ICommand` properties from methods | `[RelayCommand]` | View model | [ViewModel.md](ViewModel.md) |
| Track a property that depends on others | `[ComputedProperty]` | View model | [ViewModel.md](ViewModel.md) |
| Validate a property inline on every set | `[NotifyDataErrorInfo]` | View model field | [ViewModel.md](ViewModel.md#-inline-validation-with-notifydataerrorinfo) |
| Raise a text again when the language or the formats change | `[NotifyOnCultureChange]` | View model field, property or class | [ViewModel.md](ViewModel.md#-texts-that-follow-the-culture-with-notifyonculturechange) |
| Wrap a DTO with `INotifyPropertyChanged` + `IsDirty` | `[ObservableDtoViewModel]` | View model | [ViewModel.md](ViewModel.md#-wrapping-dtos-with-observabledtoviewmodel) |
| Generate a WPF / WinUI `DependencyProperty` | `[DependencyProperty]` | Custom control / behavior | [DependencyProperty.md](DependencyProperty.md) |
| Generate an Avalonia `StyledProperty` | `[StyledProperty]` | Custom control / behavior | (see [DependencyProperty.md](DependencyProperty.md) — same generator, Avalonia branch) |
| Generate an attached property | `[AttachedProperty]` | Static helper / behavior | [AttachedProperty.md](AttachedProperty.md) |
| Generate a WPF routed event | `[RoutedEvent]` | Custom control | [RoutedEvents.md](RoutedEvents.md) |
| Set a control's default style key | `[DefaultStyleKey]` | Custom control (class) | [DefaultStyleKey.md](DefaultStyleKey.md) |
| Declare and look up the named parts of a control template | `[TemplatePartField]` | Custom control (field) | [TemplatePartField.md](TemplatePartField.md) |
| Declare a set of properties and events once and apply it to several controls | `[DependencyPropertyTemplate]`, `[UseDependencyPropertyTemplate]` | Template class, control (class) | [PropertyTemplate.md](PropertyTemplate.md) |

## Platform support matrix

| Attribute | WPF | WinUI 3 | Avalonia | Notes |
|---|---|---|---|---|
| `[INotifyPropertyChanged]` | ✅ | ✅ | ✅ | Class-level attribute. Adds `PropertyChanged` event + `RaisePropertyChanged` / `OnPropertyChanged` / `Set<T>` helpers without requiring `ObservableObject` inheritance. Composes with `[ObservableProperty]`. |
| `[ObservableProperty]` | ✅ | ✅ | ✅ | Same generator across platforms. |
| `[RelayCommand]` | ✅ | ✅ | ✅ | Async-cancellation features supported on all three. |
| `[ComputedProperty]` | ✅ | ✅ | ✅ | Auto-detects dependencies in the getter expression. |
| `[NotifyDataErrorInfo]` | ✅ | ✅ | ✅ | Field-level companion to `[ObservableProperty]`. Emits an inline `ValidateProperty(value, nameof(...))` call in the setter so listeners see the up-to-date `HasErrors` state. Class must derive from `ObservableValidator` (or `ViewModelBase`). |
| `[NotifyOnCultureChange]` | ✅ | ✅ | ✅ | Raised by `CultureChange.NotifyChanged()`, which the app calls after a language or format switch. On WinUI, `{x:Bind}` needs `Mode=OneWay`. |
| `[ObservableDtoViewModel]` | ✅ | ✅ | ✅ | Re-uses `ViewModelBase`'s `IsDirty` / validation infra. |
| `[DependencyProperty]` | ✅ | ✅ | ❌ | Generates `DependencyProperty.Register(...)` with `PropertyMetadata`; on WPF `FrameworkPropertyMetadata` when `Flags`, `DefaultUpdateSourceTrigger` or `IsAnimationProhibited` is set. The attribute does not exist in the Avalonia package. |
| `[StyledProperty]` | ❌ | ❌ | ✅ | Generates `AvaloniaProperty.Register<T,…>(...)`. Use this on Avalonia where you'd use `[DependencyProperty]` on WPF/WinUI. |
| `[AttachedProperty]` | ✅ | ✅ | ✅ | On Avalonia the owner class **must not** be `static` and must inherit from `AvaloniaObject`. |
| `[RoutedEvent]` | ✅ | ❌ | ❌ | The attribute only exists in the WPF package. On WinUI/Avalonia it does not compile, and the generator reports `AtcXamlToolkit0010` and emits no event — use plain .NET events there. |
| `[DefaultStyleKey]` | ✅ | ❌ | ✅ | Class-level attribute. WPF: static constructor with `DefaultStyleKeyProperty.OverrideMetadata`. Avalonia: `StyleKeyOverride`. Not available on WinUI, where the key is set in the instance constructor. |
| `[TemplatePartField]` | ✅ | ✅ | ✅ | Field-level attribute. Emits the platform's `[TemplatePart]` attribute on the class and a `ResolveTemplateParts` method to call from `OnApplyTemplate`. On Avalonia the method takes the `TemplateAppliedEventArgs`. |
| `[DependencyPropertyTemplate]` | ✅ | ✅ | ✅ | Class-level attribute. Marks a class whose attributed fields are a property template. The class gets no generated code of its own. Same name on all three platforms (on Avalonia the fields carry `[StyledProperty]`). |
| `[UseDependencyPropertyTemplate]` | ✅ | ✅ | ✅ | Class-level attribute, repeatable. Generates the members of a template in the annotated class. Template members: `[DependencyProperty]` / `[StyledProperty]` and `[AttachedProperty]` everywhere, `[RoutedEvent]` on WPF only. |

## Which classes the framework-element generator picks up

The framework-element generator handles a `partial` class when any of these is true:

1. The class, or one of its members, carries one of the toolkit's framework-element attributes: `[DependencyProperty]`, `[StyledProperty]`, `[AttachedProperty]`, `[RoutedEvent]`, `[DefaultStyleKey]`, `[TemplatePartField]` or `[UseDependencyPropertyTemplate]`. The class can have any name and any base class, **or**
2. The class inherits from `UserControl`, `DependencyObject` or `FrameworkElement`, **or**
3. The class inherits from `AvaloniaObject` (an Avalonia `Window`, `TemplatedControl` or other control) or from a `Window` (a WinUI 3 window is not a `DependencyObject`), and is not a view model, **or**
4. The class name ends in `Attach`, `Behavior` or `Helper`.

Rules 2 to 4 only matter for `[RelayCommand]`: a command in a control, window, behavior or helper class is generated by this generator, while a command in a view model is generated by the view model generator. `[RelayCommand]` on its own therefore does not make a class a framework element. A `[RelayCommand]` in a partial class that neither generator handles, such as a view model that implements `INotifyPropertyChanged` by hand, is reported as `AtcXamlToolkit0024`.

In a library that references `Atc.XamlToolkit` but no platform package (a view-model library shared by a WPF and an Avalonia app), `[RelayCommand]` generates nothing, because the command types (`RelayCommand`, `RelayCommandAsync`, ...) are declared by each platform package; `AtcXamlToolkit0026` says so. The rest of the view model (`[ObservableProperty]`, `[ComputedProperty]`, ...) is generated as usual.

## Where the generated code lives

After a build, you can read the generated files at:

- WPF: `obj/{Configuration}/net10.0-windows/generated/Atc.XamlToolkit.SourceGenerators/`
- WinUI: `obj/{Configuration}/net10.0-windows10.0.19041.0/generated/Atc.XamlToolkit.SourceGenerators/`
- Avalonia: `obj/{Configuration}/net10.0/generated/Atc.XamlToolkit.SourceGenerators/`

If a change to a generator doesn't show up, run `dotnet build-server shutdown` to force the analyzer host to reload.

The generated files write every type they use with `global::` and its namespace (`global::System.Windows.DependencyProperty`, `global::System.Threading.Tasks.Task`, the type of each property), so a type or namespace of your own with the same name cannot take its place. The examples in these pages mostly write the short names, to keep them readable.

## Common pitfalls

- **Nothing is generated, and the build reports CS9057** — the compiler is older than the generators need: they need the .NET SDK 10.0.400 or later, or Visual Studio 2026 18.9 or later. The warning is followed by errors for each generated member (CS0103 "The name 'SaveCommand' does not exist", missing properties), which are easy to take for the real problem. See [Requirements](../GettingStarted.md#requirements).
- **Class isn't `partial`** — every generator emits a partial class, so a class that is not `partial` gets no generated code. The generators report it as `AtcXamlToolkit0002`, for view model attributes and for the framework-element attributes (`[DependencyProperty]`, `[AttachedProperty]`, `[RoutedEvent]`, `[DefaultStyleKey]`, `[TemplatePartField]`).
- **Field rules for `[DependencyProperty]`, `[StyledProperty]`, `[AttachedProperty]` and `[RoutedEvent]`** — the field must be `private` and start with a lower-case letter or an underscore. Other fields are skipped and reported as `AtcXamlToolkit0003` / `0004`, also in a property template. A `[RoutedEvent]` field must also be a `RoutedEvent`, and its name must not end with `Event`, which the generated field adds; such a field is reported as `AtcXamlToolkit0013`.
- **Field naming for `[ObservableProperty]`** — fields must be camelCase (`firstName`); the generator produces PascalCase properties (`FirstName`). Validation attributes can sit on either the field or the generated property.
- **`[ComputedProperty]` recompute** — dependencies are inferred from the getter expression at compile time. If you reach into another object (`Customer.Address.City`), the generator only sees `Customer`; raise `RaisePropertyChanged(nameof(YourComputedProp))` manually for transitive changes.
- **`[RoutedEvent]` on non-WPF** — the attribute class only exists in the WPF package, so on WinUI/Avalonia the attribute does not compile, and the generator reports `AtcXamlToolkit0010` and generates no event. A source file with `[RoutedEvent]` cannot be shared unchanged with a WinUI or Avalonia project. If you need event semantics on WinUI/Avalonia, declare a normal CLR event.

### Known limitations

- An attribute used through a `using` alias (`using SP = Atc.XamlToolkit.Controls.Attributes.StyledPropertyAttribute;`) is found when the alias is declared in the same file, at the top or in the namespace around the class. A `global using` alias declared in another file is not: the generators look for their attributes by name in the file of the class before anything is resolved, so a class whose only generator attributes go through such an alias gets no generated code, and no warning.
- Text the generator copies from an attribute (`DefaultValue`, `DefaultValueExpression`, `Flags`, `DefaultUpdateSourceTrigger`, callback names) is written as it stands, and so are the few default values that name another type of the platform (`Colors.Transparent`, `Brushes.DeepPink`, `FontWeights.Normal`, ...). They are resolved through the `using` directives of the generated file, so a type of the same name in the class's own namespace wins over them. On WinUI, where `Colors` and `FontWeights` are not in the namespace of `Color` and `FontWeight`, they are written as `global::Microsoft.UI.Colors` and `global::Microsoft.UI.Text.FontWeights`. The types the generated code itself uses are not affected: they are written with `global::` and their namespace. Neither are the attributes copied from a field or a DTO property: one whose arguments are not all literals is written from its values with `global::` names (see [How Attributes Are Copied](ViewModel.md#how-attributes-are-copied)).

## Diagnostics

The generator surfaces these diagnostics at compile time so common misuses are caught up front instead of silently producing nothing.

All are warnings except two errors and one info message. `AtcXamlToolkit0008` is an error because reading a property in the cycle overflows the stack, and `AtcXamlToolkit0009` because the generated code cannot compile then. `AtcXamlToolkit0027` is an info message. Each diagnostic links to this table, and points at the code it is about: the field, the attribute, the method or the class. Suppress one there with `#pragma warning disable AtcXamlToolkit####` or `[SuppressMessage]`, or for the whole project with `dotnet_diagnostic.AtcXamlToolkit####.severity` in `.editorconfig`.

| Id | Severity | When it fires | What to fix |
|---|---|---|---|
| `AtcXamlToolkit0001` | Warning | Two `[RelayCommand]` attributes in the same view model, control, behavior or helper resolve to the same generated command name. The first is generated; each `[RelayCommand]` after it is left out and reported. | Pass an explicit `commandName` to the attribute, or rename the method. |
| `AtcXamlToolkit0002` | Warning | A class contains `[ObservableProperty]`, `[RelayCommand]`, `[ComputedProperty]`, `[NotifyOnCultureChange]`, `[ObservableDtoViewModel]`, or `[INotifyPropertyChanged]`, or a framework-element attribute such as `[DependencyProperty]`, `[AttachedProperty]`, `[RoutedEvent]`, `[DefaultStyleKey]` or `[TemplatePartField]`, but is not declared `partial`. Nothing is generated for it. | Add the `partial` keyword to the class declaration. |
| `AtcXamlToolkit0003` | Warning | `[ObservableProperty]`, `[DependencyProperty]`, `[StyledProperty]`, `[AttachedProperty]` or `[RoutedEvent]` is on a field that is not `private` (e.g., `public`, `internal`, `protected`). The generator skips non-private fields. A field of a property template is reported once, in the template. | Mark the field `private`. |
| `AtcXamlToolkit0004` | Warning | `[ObservableProperty]`, `[DependencyProperty]`, `[StyledProperty]`, `[AttachedProperty]` or `[RoutedEvent]` is on a PascalCase field (e.g., `private string Name;`). The generator skips PascalCase fields because the generated name would collide. A field of a property template is reported once, in the template. | Rename the field to camelCase (`name`). |
| `AtcXamlToolkit0005` | Warning | `[NotifyPropertyChangedFor("X")]` references a property `X` that is neither declared on the class nor generated by another `[ObservableProperty]` field. Today the user gets a confusing `nameof(X)` compile error inside the generated file; this diagnostic points back at the attribute argument. | Remove the reference, fix the typo, or declare the property. |
| `AtcXamlToolkit0006` | Warning | `[NotifyCanExecuteChangedFor("X")]` references a command `X` that is neither declared on the class nor generated by a `[RelayCommand]` method. Same shape as `0005`, but for commands. The diagnostic understands the `[RelayCommand]` naming rules (handler-suffix stripping, automatic `Command` suffix, custom name override). | Remove the reference, fix the typo, or declare the command. |
| `AtcXamlToolkit0007` | Warning | `[ComputedProperty]` is on a property whose getter doesn't reference any other property on the class — the generator silently filters such cases out, so the attribute does nothing. | Reference at least one `[ObservableProperty]` field or another property in the getter, or remove `[ComputedProperty]`. |
| `AtcXamlToolkit0008` | Error | Two or more `[ComputedProperty]` getters mutually reference each other (`A => B + 1` and `B => A + 1`, or any longer cycle). The generator's incremental invalidation graph doesn't trigger an update loop, but evaluating any of them at runtime infinitely recurses until the stack overflows. The diagnostic message includes the shortest cycle path. | Break the cycle by extracting shared computation into a non-computed helper, or by making one of the properties an `[ObservableProperty]`-backed value. |
| `AtcXamlToolkit0009` | Error | `[NotifyDataErrorInfo]` is on a field whose containing class doesn't transitively derive from `ObservableValidator` (the only base type that exposes the protected `ValidateProperty` method the generator calls in the setter). Combinations like `[INotifyPropertyChanged]` (plain class) + `[NotifyDataErrorInfo]` would otherwise produce an opaque `CS0103: name 'ValidateProperty' does not exist` inside the generated file. | Change the base class to `ObservableValidator` or `ViewModelBase`, or remove `[NotifyDataErrorInfo]`. |
| `AtcXamlToolkit0010` | Warning | `[RoutedEvent]` is on a field in a project that targets WinUI 3 or Avalonia. WPF's `RoutedEvent` / `EventManager` infrastructure does not exist on those platforms, so the generator skips routed-event emission — the field would otherwise look like it should produce an event but produce nothing. | Replace the field with a standard CLR event (e.g. `public event RoutedEventHandler ItemSelected;`) or remove the attribute. |
| `AtcXamlToolkit0011` | Warning | A class with `[DefaultStyleKey]` has a static constructor of its own that does not call the generated `OverrideDefaultStyleKey()` method. A class can only have one static constructor, so the generator emits that method for the hand-written constructor to call; if it is not called, the control is shown without its default style. Reported at the static constructor. | Call `OverrideDefaultStyleKey()` from the static constructor, or remove the constructor so that one is generated. |
| `AtcXamlToolkit0012` | Warning | The type given to `[UseDependencyPropertyTemplate]` cannot be used as a property template: it is not marked `[DependencyPropertyTemplate]`, it has no attributed fields, or it is declared in another assembly, where the generator cannot see its fields. Nothing is generated for it. Reported at the `[UseDependencyPropertyTemplate]` that names it. | Mark the class with `[DependencyPropertyTemplate]` and declare it in the same project as the classes that use it (link the source file to share it between projects). |
| `AtcXamlToolkit0013` | Warning | An option on `[DependencyProperty]`, `[StyledProperty]`, `[AttachedProperty]`, `[RoutedEvent]`, `[RelayCommand]` or `[ObservableProperty]` is set in a combination where it cannot be applied, and is ignored: `SupportsCancellation` on a `[RelayCommand]` method that returns no `Task` or `ValueTask`, a `CanExecute` that names only members of base classes the class cannot use (private, or internal to another assembly), `BroadcastOnChange` in a class without a `Broadcast` method it can call with the property's name, old value and new value (one that does not derive from `ViewModelBase`), `EnableValidationOnPropertyChanged` or `EnableValidationOnInit` on an `[ObservableDtoViewModel]` class that does not derive from `ObservableValidator`, `MetadataType` with an option that class cannot carry, `ValidateValueCallback` or `IsReadOnly` together with `AddOwnerOf`, `GenerateRaiseMethod` in a static class or with a handler type whose event args cannot be created, a `SetterAccessModifier` that is not more restrictive than `AccessModifier`, `PropertyKeyAccessModifier` without a read-only property, `RaiseMethodAccessModifier` without `GenerateRaiseMethod`, `GenerateHandlerMethods = false` in a class that is not static, an `ElementParameterName` or `PropertyName` that is not a usable identifier, `BrowsableForTargetType` without `TargetType`, `AddOwnerOf` with metadata in a class that is not a `DependencyObject`, a `[DependencyProperty]` with metadata in a static class, an unbound generic `HandlerType` that cannot be closed by a property template (`RoutedEventHandler` is then used), a name in the `Exclude` of `[UseDependencyPropertyTemplate]` that is not a member of the template, `[RoutedEvent]` on a field that is not a `RoutedEvent` or whose name ends with `Event`, or `UseIsDirty = true` on `[ObservableProperty]` or `[ObservableDtoViewModel]` in a class that does not derive from `ViewModelBase` (an `IsDirty` property the class declares itself is not set). The message names the option, the member and the reason. | Remove the option or change the combination, so the attribute says what is generated. |
| `AtcXamlToolkit0014` | Warning | `[ObservableProperty]` is on a field of a partial class that neither derives from `ObservableObject` / `ViewModelBase` nor has `[INotifyPropertyChanged]` on itself or a base class, for example a class that implements `INotifyPropertyChanged` by hand. The generated property calls `RaisePropertyChanged`, which such a class does not have, so nothing is generated. | Derive from `ObservableObject`, or add `[INotifyPropertyChanged]` to the class (and remove the hand-written implementation). |
| `AtcXamlToolkit0015` | Warning | A view model with an `AutoSetIsBusy` command has more than one `IUiDispatcher` member at the level the generator reads from: fields first, then properties, then primary-constructor parameters. It cannot tell which one to use, so the generated code sets `IsBusy` through the platform's dispatcher, as it does without one. | Keep one `IUiDispatcher` field, property or primary-constructor parameter. See [UI dispatcher](../Threading/Readme.md#-generated-autosetisbusy-code). |
| `AtcXamlToolkit0016` | Warning | A `[RelayCommand]` method cannot be called by a command: it is generic, it has a `ref`, `out` or `in` parameter, or it has a `CancellationToken` parameter that is not the last parameter, or more than one. No command is generated for it. | Remove the type parameters or the `ref`, `out` or `in` modifier, and take one `CancellationToken`, as the last parameter. |
| `AtcXamlToolkit0017` | Warning | `[INotifyPropertyChanged]` does not apply to the class as written. On a static class or a record nothing is generated. When the base class already implements `INotifyPropertyChanged` through `ObservableObject`, `ViewModelBase` or `[INotifyPropertyChanged]`, nothing is generated and the class uses the base's members. When the base class implements it by hand, the members are still generated, but the generated `PropertyChanged` event hides the base's; the generated members that hide one of the base are declared with `new`. | Remove the attribute. For a base class that implements `INotifyPropertyChanged` by hand, first let it derive from `ObservableObject` or carry `[INotifyPropertyChanged]`. See [INPC on plain classes](../Mvvm/Readme.md#-inpc-on-plain-classes-with-inotifypropertychanged). |
| `AtcXamlToolkit0018` | Warning | A member of the DTO of an `[ObservableDtoViewModel]` class cannot be wrapped, and is left out: its name is taken by the generated `InnerModel` property or `dto` field, by the class name or by a member of a base class, such as `IsDirty` of `ViewModelBase`, or it is a property without a get accessor the view model can call. A member the view model declares itself, and a member the DTO inherits from a base class, is left out without this warning. | Rename the DTO member, or list it in `IgnorePropertyNames` or `IgnoreMethodNames`. See [DTO members that are not wrapped](ViewModel.md#-dto-members-that-are-not-wrapped). |
| `AtcXamlToolkit0019` | Warning | Two members of a class would generate a property or a routed event of the same name: two fields with the same `PropertyName`, or a `PropertyName` that is the name of another field, two attributes on the class for the same property, or a field of a property template with the name of a field of the class or of another template. Only the first is generated: the class's own fields come before the templates' fields, in the order they are declared and the templates are listed. A field with the name of a property an attribute on the class declares is left out too. Members of different kinds that would generate the same member, such as an attached and a styled property `Count` (both generate `CountProperty`) or a dependency property and a routed event of one name, are checked too: attached properties come before dependency and styled properties, which come before routed events. | Rename one of the fields or set another `PropertyName`. For a template's member, leave it out with `Exclude`. See [Leaving members out](PropertyTemplate.md#leaving-members-out). |
| `AtcXamlToolkit0020` | Warning | A property template carries a generator attribute that is not carried over to the classes that use it: `[DependencyProperty<T>]`, `[StyledProperty<T>]` or `[AttachedProperty<T>]` on the template class, `[UseDependencyPropertyTemplate]` (a template does not take the members of another template), `[DefaultStyleKey]`, `[RelayCommand]` on a method, or `[TemplatePartField]` on a field. It generates nothing. Reported once, at the attribute in the template. | Declare the property as an attributed field of the template, or put the attribute, the method or the field on the classes that use the template. See [Property Templates](PropertyTemplate.md). |
| `AtcXamlToolkit0021` | Warning | A `[ComputedProperty]` getter reads a property generated from an `[ObservableProperty]` field of a base class. The setter is generated in the base class and does not raise `PropertyChanged` for the computed property, so the computed property is not updated when that property changes. Properties of the class itself are still wired up. Reported instead of `AtcXamlToolkit0007` when the getter reads nothing else. A property of that name read on another object (`Selected?.Name`), in `nameof` or as a lambda parameter or local is not counted. | Declare the field in the class of the computed property. Otherwise raise `PropertyChanged` for it yourself, for example from a `PropertyChanged` handler, and remove `[ComputedProperty]`, or keep it for the properties of the class itself and suppress the warning on the property. |
| `AtcXamlToolkit0022` | Warning | `[NotifyOnCultureChange]` is on a member that has no property to raise: a field without `[ObservableProperty]`, a static member, a property without a getter, or an indexer. It is not raised when the culture changes. | Put the attribute on the `[ObservableProperty]` field or on an instance property with a getter. |
| `AtcXamlToolkit0023` | Warning | A class uses `[NotifyOnCultureChange]` but cannot follow the culture: it neither derives from `ObservableObject` nor has `[INotifyPropertyChanged]`, it is generated by `[ObservableDtoViewModel]`, its `PropertyChanged` event comes from an `[INotifyPropertyChanged]` base class that does not follow the culture (so it is never registered), or a base class implements `ICultureChangeListener` by hand. No culture code is generated for it. | Derive from `ObservableObject` or `ViewModelBase`, or add `[NotifyOnCultureChange]` to the `[INotifyPropertyChanged]` base class; remove the attribute from a DTO view model. Under a base class that implements `ICultureChangeListener` by hand, raise the properties from that implementation instead. |
| `AtcXamlToolkit0024` | Warning | A `[RelayCommand]` method is in a partial class that no generator makes commands for: it neither derives from `ObservableObject` nor has `[INotifyPropertyChanged]`, is not an `[ObservableDtoViewModel]` class, and is not a control, window, behavior or helper (for example a view model that implements `INotifyPropertyChanged` by hand, or a static class). No command is generated. | Derive from `ObservableObject` or `ViewModelBase`, add `[INotifyPropertyChanged]`, or end the class name with `Behavior` or `Helper`. |
| `AtcXamlToolkit0025` | Warning | An `[ObservableDtoViewModel]` class derives from neither `ObservableObject` nor `ViewModelBase`. Nothing is generated for it: no wrapper properties, no constructor, no commands. | Derive from `ViewModelBase` (or `ObservableObject`). |
| `AtcXamlToolkit0026` | Warning | A `[RelayCommand]` method is in a project that references `Atc.XamlToolkit` but no platform package, so the command types the generated code uses do not exist. No command is generated, instead of code that does not compile. | Reference `Atc.XamlToolkit.Wpf`, `Atc.XamlToolkit.WinUI` or `Atc.XamlToolkit.Avalonia`, or declare the command property by hand in the shared library. |
| `AtcXamlToolkit0027` | Info | A `[RelayCommand]` method that returns a `Task` or `ValueTask` has a `CancellationToken` parameter, but the attribute does not set `SupportsCancellation = true`, so the command passes `CancellationToken.None`, which is never cancelled. | Set `SupportsCancellation = true` to pass the command's token and get a cancel command, or remove the parameter. To raise it to a warning: `dotnet_diagnostic.AtcXamlToolkit0027.severity = warning` in `.editorconfig`. |

## Architecture & decisions

A small set of decisions about the diagnostics infrastructure — surfaced here so they don't have to be re-derived from git history.

### Where the diagnostics live

Toolkit-specific diagnostics — every `AtcXamlToolkit####` ID — ship from `Atc.XamlToolkit.SourceGenerators`. They're not in the external [`Atc.Analyzer`](https://www.nuget.org/packages/Atc.Analyzer) package, and they won't be:

- These diagnostics *only* make sense in the presence of toolkit attributes (`[ObservableProperty]`, `[RelayCommand]`, `[ComputedProperty]`, `[NotifyDataErrorInfo]`, `[INotifyPropertyChanged]`, …). Outside this package they describe nothing.
- `Atc.Analyzer` ships general C#/style rules (ATC1xx / ATC2xx) that apply across all .NET projects. Mixing toolkit-domain rules into it would force consumers to either accept domain-specific noise on unrelated projects, or maintain rule-suppression baselines per project type.
- Versioning is cleaner: a diagnostic can ship in the same release as the feature it guards. No cross-package coordination.

### Diagnostic ID convention

`AtcXamlToolkit####`, where `####` is a zero-padded sequential 4-digit suffix. Reserve a fresh ID at the time you add the diagnostic descriptor in `DiagnosticFactory.cs`; never recycle an ID, even if the diagnostic is later removed (consumers have suppressions in `.editorconfig` keyed to the ID).

The ID range is exclusive to this toolkit. There is no shared registry to consult — local uniqueness inside `DiagnosticFactory` is enough.

### How to add a new diagnostic

The existing pipelines in `ViewModelGenerator.cs` are the template. The pattern is:

1. Add a `DiagnosticDescriptor` to `DiagnosticFactory.cs` with the new ID and a `Create<NewName>` factory method.
2. Add a `SyntaxProvider` pipeline in `ViewModelGenerator.Initialize` consisting of a `predicate` (cheap syntax-shape filter — keep this purely syntactic, no semantic-model use) and a `transform` (semantic check that returns the diagnostic, or a list of them, or null).
3. Register the pipeline output via `context.RegisterSourceOutput(...)` and call `spc.ReportDiagnostic(...)` per emitted diagnostic.
4. Document it in the table above with severity, when-it-fires, and how-to-fix.
5. Add positive + negative tests in `ViewModelGeneratorTests.cs` that assert by `d.Id == "AtcXamlToolkit####"`.

### Code-fix providers (deferred)

Code-fix providers (the IDE light-bulb that *applies* a fix when a diagnostic fires) are deferred until there's user demand. The blocker isn't engineering — it's testing infrastructure: the standard `Microsoft.CodeAnalysis.CSharp.CodeFix.Testing.CSharpCodeFixVerifier<TAnalyzer, TCodeFix>` expects a `DiagnosticAnalyzer` as the first type parameter, not a source generator. Source-generator-emitted diagnostics flow through a different pipeline.

Two paths around this once we want the feature:

1. Ship a parallel `DiagnosticAnalyzer` that re-detects all 21 conditions, just to plug into the standard verifier. Real cost: every detection pipeline lives in two places.
2. Build a custom test harness on top of the existing `RunGenerator` infrastructure that feeds diagnostics into the code-fix engine manually.

Either is workable. Neither is justified by the build-time-warning UX we already ship — every existing diagnostic message names the fix in plain language.

## Cross-references

- [`ViewModelBase` and validation](../Mvvm/Readme.md)
- [Commands overview](../Command/Readme.md)
- [Behaviors](../Behaviors/Readme.md)