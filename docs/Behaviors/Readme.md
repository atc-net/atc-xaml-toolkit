# Behaviors

Behaviors provide a way to add interactivity to UI elements without code-behind. The Atc.XamlToolkit provides powerful behaviors that work across WPF, WinUI, and Avalonia platforms.

## Available Behaviors

### EventToCommandBehavior

Execute commands in response to any UI event, eliminating the need for code-behind event handlers.

[Learn more about EventToCommandBehavior](EventToCommandBehavior.md)

### AnimationBehavior

Provides simple, declarative animations (fade, slide, scale) for UI elements without writing code-behind.

[Learn more about AnimationBehavior](AnimationBehavior.md)

### FocusBehavior

Manages focus for UI elements declaratively with two-way binding, automatic text selection, and trigger-based focus control.

[Learn more about FocusBehavior](FocusBehavior.md)

### KeyboardNavigationBehavior

Enables custom keyboard navigation with arrow keys, Enter, Escape, and Tab through declarative command bindings.

[Learn more about KeyboardNavigationBehavior](KeyboardNavigationBehavior.md)

## Platform Support

| Behavior | WPF | WinUI | Avalonia |
|----------|-----|-------|----------|
| EventToCommandBehavior | ✅ | ✅ | ✅ |
| AnimationBehavior | ✅ | ✅ | ✅ |
| FocusBehavior | ✅ | ✅ | ✅ |
| KeyboardNavigationBehavior | ✅ | ✅ | ✅ |

## Getting Started

### Installation

Behaviors are included in the platform-specific packages:

**For WPF:**
```powershell
dotnet add package Atc.XamlToolkit.Wpf
dotnet add package Microsoft.Xaml.Behaviors.Wpf
```

**For WinUI:**
```powershell
dotnet add package Atc.XamlToolkit.WinUI
# Microsoft.Xaml.Behaviors.WinUI.Managed is automatically included
```

**For Avalonia:**
```powershell
dotnet add package Atc.XamlToolkit.Avalonia
# Xaml.Behaviors.Interactivity is automatically included
```

### Basic Usage

#### WPF

```xml
<Window xmlns:i="http://schemas.microsoft.com/xaml/behaviors"
        xmlns:behaviors="clr-namespace:Atc.XamlToolkit.Behaviors;assembly=Atc.XamlToolkit.Wpf">
    
    <Button Content="Click Me">
        <i:Interaction.Behaviors>
            <behaviors:EventToCommandBehavior 
                EventName="Click"
                Command="{Binding MyCommand}" />
        </i:Interaction.Behaviors>
    </Button>
</Window>
```

#### WinUI

```xml
<Page xmlns:interactivity="using:Microsoft.Xaml.Interactivity"
      xmlns:behaviors="using:Atc.XamlToolkit.Behaviors">
    
    <Button Content="Click Me">
        <interactivity:Interaction.Behaviors>
            <behaviors:EventToCommandBehavior 
                EventName="Click"
                Command="{x:Bind ViewModel.MyCommand}" />
        </interactivity:Interaction.Behaviors>
    </Button>
</Page>
```

#### Avalonia

```xml
<Window xmlns:ia="using:Avalonia.Xaml.Interactivity"
        xmlns:behaviors="using:Atc.XamlToolkit.Behaviors">
    
    <Button Content="Click Me">
        <ia:Interaction.Behaviors>
            <behaviors:EventToCommandBehavior 
                EventName="Click"
                Command="{Binding MyCommand}" />
        </ia:Interaction.Behaviors>
    </Button>
</Window>
```

In WPF and Avalonia, `xmlns:atcToolkit="https://github.com/atc-net/atc-xaml-toolkit/tree/main/schemas/xaml-toolkit"` maps the behaviors, `WindowCloser` and the value converters in one XAML namespace, without naming the assembly. WinUI maps a code namespace with `using:` only.

## Benefits

- **No Code-Behind** - Keep your Views clean and testable
- **MVVM Friendly** - Commands stay in your ViewModels
- **Cross-Platform** - Same API across WPF, WinUI, and Avalonia
- **Reusable** - Apply behaviors to any control supporting the event
- **Type-Safe** - Compile-time checking of event names

## See Also

- [MVVM Framework](../Mvvm/Readme.md)
- [Commands](../Command/Readme.md)
- [Getting Started Guide](../GettingStarted.md)
