namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// Tests that members declared on a base class are known to the
/// [NotifyPropertyChangedFor] / [NotifyCanExecuteChangedFor] diagnostics.
/// </summary>
public sealed class ViewModelGeneratorTests_InheritedMemberDiagnostics : GeneratorTestBase
{
    [Fact]
    public void NotifyAttributes_ReferringToInheritedMembers_ReportNoDiagnostics()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public abstract partial class BaseViewModel : ViewModelBase
            {
                [ObservableProperty]
                private string subtitle = string.Empty;

                public string Title => "Title";

                [RelayCommand]
                private void Refresh()
                {
                }

                public IRelayCommand ResetCommand { get; } = null!;
            }

            public partial class TestViewModel : BaseViewModel
            {
                [ObservableProperty]
                [NotifyPropertyChangedFor(nameof(Title))]
                [NotifyPropertyChangedFor(nameof(Subtitle))]
                [NotifyCanExecuteChangedFor(nameof(RefreshCommand))]
                [NotifyCanExecuteChangedFor(nameof(ResetCommand))]
                private string name = string.Empty;
            }
            """;

        var generatorResult = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.DoesNotContain(generatorResult.Diagnostics, x => x.Id is "AtcXamlToolkit0005" or "AtcXamlToolkit0006");
    }

    [Fact]
    public void NotifyAttributes_ReferringToUnknownMembers_StillReportDiagnostics()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public abstract partial class BaseViewModel : ViewModelBase
            {
                public string Title => "Title";
            }

            public partial class TestViewModel : BaseViewModel
            {
                [ObservableProperty]
                [NotifyPropertyChangedFor("Missing")]
                [NotifyCanExecuteChangedFor("MissingCommand")]
                private string name = string.Empty;
            }
            """;

        var generatorResult = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.Contains(generatorResult.Diagnostics, x => x.Id == "AtcXamlToolkit0005");
        Assert.Contains(generatorResult.Diagnostics, x => x.Id == "AtcXamlToolkit0006");
    }

    [Fact]
    public void SameNamedAttributesOfAnotherMvvmLibrary_ReportNoDiagnostics()
    {
        // Another MVVM library uses the same attribute names. Its usage is none of this
        // generator's business, so none of the toolkit's diagnostics may fire for it.
        const string inputCode =
            """
            namespace CommunityToolkit.Mvvm.ComponentModel
            {
                public abstract class ObservableObject
                {
                }

                [System.AttributeUsage(System.AttributeTargets.Field)]
                public sealed class ObservablePropertyAttribute : System.Attribute
                {
                }

                [System.AttributeUsage(System.AttributeTargets.Field, AllowMultiple = true)]
                public sealed class NotifyPropertyChangedForAttribute : System.Attribute
                {
                    public NotifyPropertyChangedForAttribute(string propertyName)
                    {
                    }
                }

                [System.AttributeUsage(System.AttributeTargets.Field, AllowMultiple = true)]
                public sealed class NotifyCanExecuteChangedForAttribute : System.Attribute
                {
                    public NotifyCanExecuteChangedForAttribute(string commandName)
                    {
                    }
                }

                [System.AttributeUsage(System.AttributeTargets.Field)]
                public sealed class NotifyDataErrorInfoAttribute : System.Attribute
                {
                }
            }

            namespace TestNamespace
            {
                using CommunityToolkit.Mvvm.ComponentModel;

                // Not partial, a field name the toolkit would reject, and names it cannot resolve.
                public class OtherLibraryViewModel : ObservableObject
                {
                    [ObservableProperty]
                    [NotifyPropertyChangedFor("Missing")]
                    [NotifyCanExecuteChangedFor("MissingCommand")]
                    [NotifyDataErrorInfo]
                    private string Name = string.Empty;
                }
            }
            """;

        var generatorResult = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.DoesNotContain(generatorResult.Diagnostics, x => x.Id.StartsWith("AtcXamlToolkit", StringComparison.Ordinal));
    }

    [Fact]
    public void AttributesOfAnotherMvvmLibraryUnderUsingAliases_ReportNoDiagnostics()
    {
        // The syntax predicates resolve a using alias of the same file, so the check for another
        // library's attributes has to as well.
        const string inputCode =
            """
            namespace CommunityToolkit.Mvvm.ComponentModel
            {
                public abstract class ObservableObject
                {
                }

                [System.AttributeUsage(System.AttributeTargets.Field)]
                public sealed class ObservablePropertyAttribute : System.Attribute
                {
                }

                [System.AttributeUsage(System.AttributeTargets.Field, AllowMultiple = true)]
                public sealed class NotifyPropertyChangedForAttribute : System.Attribute
                {
                    public NotifyPropertyChangedForAttribute(string propertyName)
                    {
                    }
                }
            }

            namespace TestNamespace
            {
                using Observable = CommunityToolkit.Mvvm.ComponentModel.ObservablePropertyAttribute;
                using AlsoNotify = CommunityToolkit.Mvvm.ComponentModel.NotifyPropertyChangedForAttribute;

                // Not partial, a field name the toolkit would reject, and a name it cannot resolve.
                public class OtherLibraryViewModel : CommunityToolkit.Mvvm.ComponentModel.ObservableObject
                {
                    [Observable]
                    [AlsoNotify("Missing")]
                    private string Name = string.Empty;
                }
            }
            """;

        var generatorResult = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.DoesNotContain(generatorResult.Diagnostics, x => x.Id.StartsWith("AtcXamlToolkit", StringComparison.Ordinal));
    }
}