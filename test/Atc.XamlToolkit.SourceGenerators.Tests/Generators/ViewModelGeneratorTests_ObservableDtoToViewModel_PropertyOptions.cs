namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// An [ObservableProperty] field in an [ObservableDtoViewModel] class gets the same property as
/// in a view model: every option of the field is applied, not only some.
/// </summary>
public sealed class ViewModelGeneratorTests_ObservableDtoToViewModel_PropertyOptions : GeneratorTestBase
{
    private const string Dto =
        """
        namespace Contoso.App;

        public class Note
        {
            public string Text { get; set; } = string.Empty;
        }
        """;

    /// <summary>
    /// UseIsDirty = false, so the DTO view model sets IsDirty only where a view model would.
    /// </summary>
    private static string DtoViewModel(string members)
        => $$"""
             using System.ComponentModel.DataAnnotations;

             namespace Contoso.App;

             [ObservableDtoViewModel(typeof(Note), UseIsDirty = false)]
             public partial class NoteDtoViewModel : ViewModelBase
             {
                 {{members}}

                 [ObservableProperty]
                 private string title = string.Empty;

                 private void Refresh()
                 {
                 }
             }
             """;

    private static string ViewModel(string members)
        => $$"""
             using System.ComponentModel.DataAnnotations;

             namespace Contoso.App;

             public partial class NoteViewModel : ViewModelBase
             {
                 {{members}}

                 [ObservableProperty]
                 private string title = string.Empty;

                 private void Refresh()
                 {
                 }
             }
             """;

    /// <summary>
    /// The members a generated file declares: the text between the braces of the class.
    /// </summary>
    private static string GeneratedMembers(string generatedSource)
    {
        var classStart = generatedSource.IndexOf("public partial class NoteViewModel", StringComparison.Ordinal);
        var bodyStart = generatedSource.IndexOf('{', classStart) + 1;
        var bodyEnd = generatedSource.LastIndexOf('}');

        // The event args fields come last; a DTO view model has its own.
        var argsFields = generatedSource.IndexOf("private static readonly global::System.ComponentModel.PropertyChangedEventArgs", bodyStart, StringComparison.Ordinal);
        if (argsFields >= 0)
        {
            bodyEnd = argsFields;
        }

        return generatedSource
            .Substring(bodyStart, bodyEnd - bodyStart)
            .Trim('\r', '\n');
    }

    public static TheoryData<string, string> PropertyOptions()
        => new()
        {
            {
                "GeneratePartialHooks",
                """
                [ObservableProperty(GeneratePartialHooks = true)]
                    private string note = string.Empty;

                    partial void OnNoteChanged(string value) => Refresh();
                """
            },
            {
                "NotifyDataErrorInfo with a validation attribute",
                """
                [ObservableProperty]
                    [NotifyDataErrorInfo]
                    [Required]
                    [MinLength(2)]
                    private string note = string.Empty;
                """
            },
            {
                "IsRequired",
                """
                [ObservableProperty(IsRequired = true)]
                    private string note = string.Empty;
                """
            },
            {
                "XML doc comments on the field",
                """
                /// <summary>
                    /// The text the user wrote.
                    /// </summary>
                    [ObservableProperty]
                    private string note = string.Empty;
                """
            },
            {
                "GenerateDocumentation",
                """
                [ObservableProperty(GenerateDocumentation = true)]
                    private string note = string.Empty;
                """
            },
            {
                "Multi-line AfterChangedCallback",
                """"
                [ObservableProperty(AfterChangedCallback = """
                                                               Title = note.Length > 3
                                                                   ? note
                                                                   : "short";
                                                               Refresh();
                                                               """)]
                    private string note = string.Empty;
                """"
            },
            {
                "Callbacks, broadcast and notifications",
                """
                [ObservableProperty(BeforeChangedCallback = nameof(Refresh), AfterChangedCallback = nameof(Refresh), BroadcastOnChange = true, UseIsDirty = true)]
                    [NotifyPropertyChangedFor(nameof(Title))]
                    private string note = string.Empty;
                """
            },
        };

    [Theory]
    [MemberData(nameof(PropertyOptions))]
    public void ObservableProperty_InADtoViewModel_Compiles(
        string option,
        string members)
    {
        Assert.NotNull(option);

        AssertCompilesWithAllGenerators(Dto, DtoViewModel(members));
    }

    [Theory]
    [MemberData(nameof(PropertyOptions))]
    public void ObservableProperty_InADtoViewModel_IsTheSamePropertyAsInAViewModel(
        string option,
        string members)
    {
        Assert.NotNull(option);

        var viewModelMembers = GeneratedMembers(
            GetSourcesGeneratedForAvaloniaConsumer(ViewModel(members))
                .Single(x => x.Contains("public partial class NoteViewModel", StringComparison.Ordinal)));

        var dtoViewModelSource = GetSourcesGeneratedForAvaloniaConsumer(Dto, DtoViewModel(members))
            .Single(x => x.Contains("public partial class NoteDtoViewModel", StringComparison.Ordinal));

        dtoViewModelSource
            .Should()
            .Contain(viewModelMembers, $"the {option} property is generated as in a view model");
    }

    /// <summary>
    /// The DTO view model sets IsDirty for its own properties too, as it does for the DTO's.
    /// </summary>
    [Fact]
    public void ObservableProperty_InADtoViewModelWithIsDirty_SetsIsDirty()
    {
        var dtoViewModelSource = GetSourcesGeneratedForAvaloniaConsumer(
                Dto,
                """
                namespace Contoso.App;

                [ObservableDtoViewModel(typeof(Note))]
                public partial class NoteDtoViewModel : ViewModelBase
                {
                    [ObservableProperty(GeneratePartialHooks = true)]
                    private string note = string.Empty;
                }
                """)
            .Single(x => x.Contains("public partial class NoteDtoViewModel", StringComparison.Ordinal));

        dtoViewModelSource
            .Should()
            .Contain(
                """
                            note = value;
                            IsDirty = true;
                            OnNoteChanged(value);
                            OnNoteChanged(__oldValue, value);
                            OnPropertyChanged(NoteChangedArgs);
                """.ReplaceLineEndings());
    }
}