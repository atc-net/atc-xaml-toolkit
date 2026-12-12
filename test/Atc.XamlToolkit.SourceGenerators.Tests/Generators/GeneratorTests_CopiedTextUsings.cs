namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// Text the generators copy as written, such as a changed callback or a default value expression, was written
/// under the using directives of its own file. The generated file has other usings, so it imports the ones in
/// scope where the text was written, for the members that copy such text. The consumers here have no global usings.
/// </summary>
public sealed class GeneratorTests_CopiedTextUsings : GeneratorTestBase
{
    private const string SupportCode =
        """
        namespace Consumer.Support
        {
            public static class Journal
            {
                public static void Write(string text)
                {
                }
            }

            public static class Diary
            {
                public static void Write(string text)
                {
                }
            }

            public static class Titles
            {
                public static string Create() => "Title";
            }

            public static class TextExtensions
            {
                public static string Shout(this string text) => text;

                extension(string text)
                {
                    public string Whisper() => text;
                }
            }
        }
        """;

    [Fact]
    public void ObservableProperty_ChangedCallbacks_ResolveThroughTheUsingsOfTheirFile()
    {
        const string inputCode =
            """
            using Atc.XamlToolkit.Mvvm;
            using Consumer.Support;
            using static Consumer.Support.Journal;
            using Log = Consumer.Support.Journal;

            namespace Consumer.ViewModels;

            public partial class PersonViewModel : ViewModelBase
            {
                [ObservableProperty(
                    BeforeChangedCallback = "Write(name);",
                    AfterChangedCallback = "Journal.Write(name); Log.Write(name);")]
                private string name = string.Empty;
            }
            """;

        AssertCompilesWithAllGeneratorsWithoutGlobalUsings(SupportCode, inputCode);

        var generatedSource = Assert.Single(GetSourcesGeneratedForAvaloniaConsumer(SupportCode, inputCode));
        Assert.Contains("using Consumer.Support;", generatedSource, StringComparison.Ordinal);
        Assert.Contains("using static global::Consumer.Support.Journal;", generatedSource, StringComparison.Ordinal);
        Assert.Contains("using Log = global::Consumer.Support.Journal;", generatedSource, StringComparison.Ordinal);
    }

    [Fact]
    public void ObservableProperty_ChangedCallbackInADtoViewModel_ResolvesThroughTheUsingsOfItsFile()
    {
        const string inputCode =
            """
            using Atc.XamlToolkit.Mvvm;
            using Consumer.Support;

            namespace Consumer.ViewModels;

            public class PersonDto
            {
                public string Name { get; set; } = string.Empty;
            }

            [ObservableDtoViewModel(typeof(PersonDto))]
            public partial class PersonViewModel : ViewModelBase
            {
                [ObservableProperty(AfterChangedCallback = "Journal.Write(note);")]
                private string note = string.Empty;
            }
            """;

        AssertCompilesWithAllGeneratorsWithoutGlobalUsings(SupportCode, inputCode);
    }

    [Fact]
    public void ObservableProperty_ChangedCallbackInTheSecondFileOfAPartialClass_ResolvesThroughTheUsingsOfThatFile()
    {
        const string firstFile =
            """
            using Atc.XamlToolkit.Mvvm;

            namespace Consumer.ViewModels;

            public partial class PersonViewModel : ViewModelBase
            {
            }
            """;

        const string secondFile =
            """
            using Atc.XamlToolkit.Mvvm;
            using Consumer.Support;

            namespace Consumer.ViewModels;

            public partial class PersonViewModel
            {
                [ObservableProperty(AfterChangedCallback = "Journal.Write(name);")]
                private string name = string.Empty;
            }
            """;

        AssertCompilesWithAllGeneratorsWithoutGlobalUsings(SupportCode, firstFile, secondFile);
    }

    [Fact]
    public void ObservableProperty_ChangedCallbacksInTwoFilesWithTheSameAliasName_KeepTheFirstAlias()
    {
        // One generated file cannot hold two aliases of the same name: the first one is kept.
        const string firstFile =
            """
            using Atc.XamlToolkit.Mvvm;
            using Log = Consumer.Support.Journal;

            namespace Consumer.ViewModels;

            public partial class PersonViewModel : ViewModelBase
            {
                [ObservableProperty(AfterChangedCallback = "Log.Write(name);")]
                private string name = string.Empty;
            }
            """;

        const string secondFile =
            """
            using Atc.XamlToolkit.Mvvm;
            using Log = Consumer.Support.Diary;

            namespace Consumer.ViewModels;

            public partial class PersonViewModel
            {
                [ObservableProperty(AfterChangedCallback = "Log.Write(note);")]
                private string note = string.Empty;
            }
            """;

        AssertCompilesWithAllGeneratorsWithoutGlobalUsings(SupportCode, firstFile, secondFile);

        var generatedSource = Assert.Single(GetSourcesGeneratedForAvaloniaConsumer(SupportCode, firstFile, secondFile));
        Assert.Contains("using Log = global::Consumer.Support.Journal;", generatedSource, StringComparison.Ordinal);
        Assert.DoesNotContain("Diary", generatedSource, StringComparison.Ordinal);
    }

    [Fact]
    public void ObservableProperty_ChangedCallbackInAFileThatRepeatsAGlobalUsing_GeneratesCodeWithoutWarnings()
    {
        // The consumer has global usings, System among them.
        const string inputCode =
            """
            using System;
            using Consumer.Support;

            namespace Consumer.ViewModels;

            public partial class PersonViewModel : ViewModelBase
            {
                [ObservableProperty(AfterChangedCallback = "Journal.Write(name + Math.Max(1, 2));")]
                private string name = string.Empty;
            }
            """;

        AssertCompilesWithAllGenerators(SupportCode, inputCode);
    }

    [Fact]
    public void ObservableProperty_ChangedCallbackThatCallsAnExtensionMethod_ResolvesThroughTheUsingsOfItsFile()
    {
        const string inputCode =
            """
            using Atc.XamlToolkit.Mvvm;
            using Consumer.Support;

            namespace Consumer.ViewModels;

            public partial class PersonViewModel : ViewModelBase
            {
                [ObservableProperty(AfterChangedCallback = "Title = name.Shout();")]
                private string name = string.Empty;

                public string Title { get; set; } = string.Empty;
            }
            """;

        AssertCompilesWithAllGeneratorsWithoutGlobalUsings(SupportCode, inputCode);
    }

    [Fact]
    public void ObservableProperty_ChangedCallbackThatCallsAMemberOfAnExtensionBlock_ResolvesThroughTheUsingsOfItsFile()
    {
        const string inputCode =
            """
            using Atc.XamlToolkit.Mvvm;
            using Consumer.Support;

            namespace Consumer.ViewModels;

            public partial class PersonViewModel : ViewModelBase
            {
                [ObservableProperty(AfterChangedCallback = "Title = name.Whisper();")]
                private string name = string.Empty;

                public string Title { get; set; } = string.Empty;
            }
            """;

        AssertCompilesWithAllGeneratorsWithoutGlobalUsings(SupportCode, inputCode);
    }

    [Fact]
    public void StyledProperty_DefaultValueExpression_ResolvesThroughTheUsingsOfItsFile()
    {
        const string inputCode =
            """
            using Atc.XamlToolkit.Controls.Attributes;
            using Avalonia.Controls;
            using Consumer.Support;

            namespace Consumer.Controls;

            public partial class TitleControl : UserControl
            {
                [StyledProperty(DefaultValueExpression = "Titles.Create()")]
                private string title;
            }
            """;

        AssertCompilesWithAllGeneratorsWithoutGlobalUsings(SupportCode, inputCode);
    }

    [Fact]
    public void StyledPropertyOnTheClass_DefaultValueExpression_ResolvesThroughTheUsingsOfItsFile()
    {
        const string inputCode =
            """
            using Atc.XamlToolkit.Controls.Attributes;
            using Avalonia.Controls;
            using Consumer.Support;

            namespace Consumer.Controls;

            [StyledProperty<string>("Title", DefaultValueExpression = "Titles.Create()")]
            public partial class TitleControl : UserControl
            {
            }
            """;

        AssertCompilesWithAllGeneratorsWithoutGlobalUsings(SupportCode, inputCode);
    }

    [Fact]
    public void AttachedProperty_DefaultValueExpression_ResolvesThroughTheUsingsOfItsFile()
    {
        const string inputCode =
            """
            using Atc.XamlToolkit.Controls.Attributes;
            using Avalonia;
            using Consumer.Support;

            namespace Consumer.Controls;

            public partial class TitleAttach : AvaloniaObject
            {
                [AttachedProperty(DefaultValueExpression = "Titles.Create()")]
                private static string title;
            }
            """;

        AssertCompilesWithAllGeneratorsWithoutGlobalUsings(SupportCode, inputCode);
    }

    [Fact]
    public void StyledProperty_DefaultValueExpression_ResolvesThroughAUsingInsideItsNamespace()
    {
        // "using Support;" inside "namespace Consumer" names Consumer.Support.
        const string inputCode =
            """
            using Atc.XamlToolkit.Controls.Attributes;

            namespace Consumer
            {
                using Support;

                public partial class TitleControl : Avalonia.Controls.UserControl
                {
                    [StyledProperty(DefaultValueExpression = "Titles.Create()")]
                    private string title;
                }
            }
            """;

        AssertCompilesWithAllGeneratorsWithoutGlobalUsings(SupportCode, inputCode);
    }

    [Fact]
    public void PropertyTemplate_DefaultValueExpression_ResolvesThroughTheUsingsOfTheTemplateFile()
    {
        // The template is in another file and another namespace than the control that uses it.
        const string templateCode =
            """
            using Atc.XamlToolkit.Controls.Attributes;

            namespace Consumer
            {
                using Support;

                [DependencyPropertyTemplate]
                internal abstract class TitleMembers
                {
                    [StyledProperty(DefaultValueExpression = "Titles.Create()")]
                    private string title;
                }
            }
            """;

        const string controlCode =
            """
            using Atc.XamlToolkit.Controls.Attributes;
            using Avalonia.Controls;

            namespace Consumer.Controls;

            [UseDependencyPropertyTemplate(typeof(Consumer.TitleMembers))]
            public partial class TitleControl : UserControl
            {
            }
            """;

        AssertCompilesWithAllGeneratorsWithoutGlobalUsings(SupportCode, templateCode, controlCode);
    }

    [Fact]
    public void PropertyTemplate_DefaultValueExpression_ResolvesThroughTheNamespaceOfTheTemplate()
    {
        // DefaultTitles is in the namespace of the template, so the template names it without a using.
        const string templateCode =
            """
            using Atc.XamlToolkit.Controls.Attributes;

            namespace Consumer.Defaults;

            public static class DefaultTitles
            {
                public static string Create() => "Title";
            }

            [DependencyPropertyTemplate]
            internal abstract class TitleMembers
            {
                [StyledProperty(DefaultValueExpression = "DefaultTitles.Create()")]
                private string title;
            }
            """;

        const string controlCode =
            """
            using Atc.XamlToolkit.Controls.Attributes;
            using Avalonia.Controls;

            namespace Consumer.Controls;

            [UseDependencyPropertyTemplate(typeof(Consumer.Defaults.TitleMembers))]
            public partial class TitleControl : UserControl
            {
            }
            """;

        AssertCompilesWithAllGeneratorsWithoutGlobalUsings(SupportCode, templateCode, controlCode);
    }

    [Fact]
    public void Members_WithoutCopiedText_DoNotImportTheUsingsOfTheirFile()
    {
        const string inputCode =
            """
            using Atc.XamlToolkit.Controls.Attributes;
            using Atc.XamlToolkit.Mvvm;
            using Avalonia.Controls;
            using Consumer.Support;

            namespace Consumer.Controls;

            public partial class PersonViewModel : ViewModelBase
            {
                [ObservableProperty]
                private string name = string.Empty;
            }

            public partial class TitleControl : UserControl
            {
                [StyledProperty(DefaultValue = "Title")]
                private string title;
            }
            """;

        var generatedSources = GetSourcesGeneratedForAvaloniaConsumer(SupportCode, inputCode);

        Assert.NotEmpty(generatedSources);
        Assert.DoesNotContain(generatedSources, x => x.Contains("Consumer.Support", StringComparison.Ordinal));
    }

    [Fact]
    public void ObservableProperty_ChangedCallbackThatNamesGeneratedMembers_DoesNotImportTheUsingsOfItsFile()
    {
        // The members named are generated, so the compilation the generators see has none of them.
        const string inputCode =
            """
            using Consumer.Support;

            namespace Consumer.ViewModels;

            public partial class PersonViewModel : ViewModelBase
            {
                [ObservableProperty]
                private string fullName = string.Empty;

                [ObservableProperty(AfterChangedCallback = "System.Console.WriteLine(FullName); SaveCommand.RaiseCanExecuteChanged(); LoadAsyncCommand.Execute(null); CancelLoadAsync(); RefreshCommand.Execute(null);")]
                private string name = string.Empty;

                [RelayCommand]
                private void Save()
                {
                }

                [RelayCommand(SupportsCancellation = true)]
                private Task LoadAsync(CancellationToken cancellationToken)
                    => Task.CompletedTask;

                [RelayCommand("Refresh")]
                private void Reload()
                {
                }
            }
            """;

        AssertCompilesWithAllGenerators(SupportCode, inputCode);

        var generatedSources = GetSourcesGeneratedForAvaloniaConsumer(SupportCode, inputCode);

        Assert.NotEmpty(generatedSources);
        Assert.DoesNotContain(generatedSources, x => x.Contains("Consumer.Support", StringComparison.Ordinal));
    }

    [Fact]
    public void Members_WhoseCopiedTextNamesOnlyWhatTheGeneratedFileSees_DoNotImportTheUsingsOfTheirFile()
    {
        // Refresh and OnTitleChanged are members of the class; Math is in System, a global using.
        const string inputCode =
            """
            using Atc.XamlToolkit.Controls.Attributes;
            using Atc.XamlToolkit.Mvvm;
            using Avalonia;
            using Avalonia.Controls;
            using Consumer.Support;

            namespace Consumer.Controls;

            public partial class PersonViewModel : ViewModelBase
            {
                [ObservableProperty(BeforeChangedCallback = nameof(Refresh), AfterChangedCallback = "Refresh(); Count = Math.Max(Count, name.Length);")]
                private string name = string.Empty;

                public int Count { get; set; }

                private void Refresh()
                {
                }
            }

            public partial class TitleControl : UserControl
            {
                [StyledProperty(DefaultValue = "Title", PropertyChangedCallback = nameof(OnTitleChanged))]
                private string title;

                private static void OnTitleChanged(TitleControl sender, AvaloniaPropertyChangedEventArgs e)
                {
                }
            }
            """;

        var generatedSources = GetSourcesGeneratedForAvaloniaConsumer(SupportCode, inputCode);

        Assert.NotEmpty(generatedSources);
        Assert.DoesNotContain(generatedSources, x => x.Contains("Consumer.Support", StringComparison.Ordinal));
    }
}