namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// Generated view models raise <c>PropertyChanged</c> with a <c>PropertyChangedEventArgs</c> field per property name,
/// unless the class has a <c>RaisePropertyChanged(string)</c> of its own, which must keep running.
/// </summary>
public sealed class GeneratorTests_PropertyChangedArgs : GeneratorTestBase
{
    [Fact]
    public void ObservableProperty_OnObservableObject_RaisesWithCachedArgs()
    {
        const string inputCode =
            """
            namespace Contoso.App;

            public partial class Item : ObservableObject
            {
                [ObservableProperty]
                private int count;
            }
            """;

        var source = GetViewModelSource(inputCode);

        source.Should().Contain("OnPropertyChanged(CountChangedArgs);");
        source.Should().Contain("private static readonly global::System.ComponentModel.PropertyChangedEventArgs CountChangedArgs = new global::System.ComponentModel.PropertyChangedEventArgs(nameof(Count));");
        source.Should().NotContain("RaisePropertyChanged(nameof(Count))");
        AssertCompilesWithAllGenerators(inputCode);
    }

    [Fact]
    public void NotifyPropertyChangedFor_AndComputedDependents_ShareOneFieldPerName()
    {
        const string inputCode =
            """
            namespace Contoso.App;

            public partial class Item : ObservableObject
            {
                [ObservableProperty]
                [NotifyPropertyChangedFor(nameof(Total))]
                private int first;

                [ObservableProperty]
                [NotifyPropertyChangedFor(nameof(Total))]
                private int second;

                public int Total => first + second;
            }
            """;

        var source = GetViewModelSource(inputCode);

        source.Should().Contain("OnPropertyChanged(TotalChangedArgs);");
        System.Text.RegularExpressions.Regex.Matches(source, "TotalChangedArgs =", System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromSeconds(1)).Count.Should().Be(1);
        AssertCompilesWithAllGenerators(inputCode);
    }

    [Fact]
    public void NotifyPropertyChangedForATypo_StillFailsToCompile()
    {
        const string inputCode =
            """
            namespace Contoso.App;

            public partial class Item : ObservableObject
            {
                [ObservableProperty]
                [NotifyPropertyChangedFor("Typo")]
                private int count;
            }
            """;

        CompileWithAllGenerators(inputCode)
            .Should()
            .Contain(x => x.Contains("CS0103", StringComparison.Ordinal));
    }

    [Fact]
    public void ClassWithItsOwnRaisePropertyChangedString_KeepsTheByNameCall()
    {
        const string inputCode =
            """
            namespace Contoso.App;

            public partial class Item : ObservableObject
            {
                [ObservableProperty]
                private int count;

                public new void RaisePropertyChanged(string? propertyName)
                {
                }
            }
            """;

        var source = GetViewModelSource(inputCode);

        source.Should().Contain("RaisePropertyChanged(nameof(Count));");
        source.Should().NotContain("ChangedArgs");
        AssertCompilesWithAllGenerators(inputCode);
    }

    [Fact]
    public void BaseClassWithItsOwnRaisePropertyChangedString_KeepsTheByNameCall()
    {
        const string inputCode =
            """
            namespace Contoso.App;

            public class Base : ObservableObject
            {
                public new void RaisePropertyChanged(string? propertyName)
                {
                }
            }

            public partial class Item : Base
            {
                [ObservableProperty]
                private int count;
            }
            """;

        var source = GetViewModelSource(inputCode);

        source.Should().Contain("RaisePropertyChanged(nameof(Count));");
        source.Should().NotContain("ChangedArgs");
        AssertCompilesWithAllGenerators(inputCode);
    }

    [Fact]
    public void GenericAndNestedViewModels_Compile()
    {
        const string inputCode =
            """
            namespace Contoso.App;

            public partial class Outer
            {
                public partial class Item<T> : ObservableObject
                {
                    [ObservableProperty]
                    private T? value;
                }
            }
            """;

        GetViewModelSource(inputCode).Should().Contain("OnPropertyChanged(ValueChangedArgs);");
        AssertCompilesWithAllGenerators(inputCode);
    }

    [Fact]
    public void EscapedIdentifierProperty_UsesAFieldWithoutTheAt()
    {
        const string inputCode =
            """
            namespace Contoso.App;

            public partial class Item : ObservableObject
            {
                [ObservableProperty]
                private int @event;
            }
            """;

        GetViewModelSource(inputCode).Should().Contain("OnPropertyChanged(EventChangedArgs);");
        AssertCompilesWithAllGenerators(inputCode);
    }

    [Fact]
    public void ClassWithAnInpcAttribute_RaisesWithCachedArgs()
    {
        const string inputCode =
            """
            namespace Contoso.App;

            [INotifyPropertyChanged]
            public partial class Item
            {
                [ObservableProperty]
                private int count;
            }
            """;

        GetViewModelSource(inputCode).Should().Contain("OnPropertyChanged(CountChangedArgs);");
        AssertCompilesWithAllGenerators(inputCode);
    }

    [Fact]
    public void ObsoleteProperty_RaisesByNameFromItsOwnSetter()
    {
        const string inputCode =
            """
            namespace Contoso.App;

            public partial class Item : ObservableObject
            {
                [System.Obsolete("Gone.", true)]
                [ObservableProperty]
                private int old;
            }
            """;

        var source = GetViewModelSource(inputCode);

        source.Should().Contain("RaisePropertyChanged(nameof(Old));");
        source.Should().NotContain("OldChangedArgs");
        AssertCompilesWithAllGenerators(inputCode);
    }

    [Theory]
    [InlineData("System.ComponentModel.PropertyChangedEventArgs")]
    [InlineData("System.EventArgs")]
    [InlineData("object")]
    public void ClassWithItsOwnOnPropertyChangedThatTakesEventArgs_KeepsTheByNameCall(
        string parameterType)
    {
        var inputCode =
            $$"""
            namespace Contoso.App;

            public partial class Item : ViewModelBase
            {
                [ObservableProperty]
                private string? name;

                private void OnPropertyChanged({{parameterType}} e)
                {
                }
            }
            """;

        var source = GetViewModelSource(inputCode);

        source.Should().Contain("RaisePropertyChanged(nameof(Name));");
        source.Should().NotContain("ChangedArgs");
    }

    [Fact]
    public void InpcBaseWithAPrivateOnPropertyChangedThatTakesEventArgs_DerivedClassCompiles()
    {
        const string inputCode =
            """
            namespace Contoso.App;

            [INotifyPropertyChanged]
            public partial class InpcBase
            {
                private void OnPropertyChanged(System.ComponentModel.PropertyChangedEventArgs e)
                    => PropertyChanged?.Invoke(this, e);
            }

            public partial class InpcDerived : InpcBase
            {
                [ObservableProperty]
                private string? name;
            }
            """;

        AssertCompilesWithAllGenerators(inputCode);
    }

    [Fact]
    public void ExperimentalProperty_RaisesByNameFromItsOwnSetter()
    {
        const string inputCode =
            """
            namespace Contoso.App;

            public partial class Item : ObservableObject
            {
                [System.Diagnostics.CodeAnalysis.Experimental("REV001")]
                [ObservableProperty]
                private string? exp;
            }
            """;

        GetViewModelSource(inputCode).Should().NotContain("ExpChangedArgs");
        AssertCompilesWithAllGenerators(inputCode);
    }

    [Fact]
    public void ObsoletePropertyThatNotifiesAnObsoleteProperty_RaisesBothByName()
    {
        const string inputCode =
            """
            namespace Contoso.App;

            public partial class Item : ObservableObject
            {
                [ObservableProperty]
                [NotifyPropertyChangedFor(nameof(OldFull))]
                [System.Obsolete("old")]
                private string? oldName;

                [System.Obsolete("old")]
                public string OldFull => "x";
            }
            """;

        GetViewModelSource(inputCode).Should().NotContain("OldFullChangedArgs");
        AssertCompilesWithAllGenerators(inputCode);
    }

    [Fact]
    public void ClassThatHidesOnPropertyChangedWithArgs_Compiles()
    {
        const string inputCode =
            """
            namespace Contoso.App;

            public partial class Item : ObservableObject
            {
                [ObservableProperty]
                private int count;

                protected new void OnPropertyChanged(System.ComponentModel.PropertyChangedEventArgs e)
                    => base.OnPropertyChanged(e);
            }
            """;

        AssertCompilesWithAllGenerators(inputCode);
    }

    [Fact]
    public void CultureChangeProperties_RaiseWithCachedArgs()
    {
        const string inputCode =
            """
            namespace Contoso.App;

            public partial class Item : ObservableObject
            {
                [NotifyOnCultureChange]
                public string Text => "x";
            }
            """;

        var source = GetViewModelSource(inputCode);

        source.Should().Contain("OnPropertyChanged(TextChangedArgs);");
        AssertCompilesWithAllGenerators(inputCode);
    }

    [Fact]
    public void AsyncCommandOnWinUi_ReraisesIsExecutingWithCachedArgs()
    {
        const string inputCode =
            """
            namespace Microsoft.UI.Xaml
            {
                public class DependencyObject
                {
                }
            }

            namespace Contoso.App
            {
                public partial class Item : ObservableObject
                {
                    [RelayCommand]
                    private System.Threading.Tasks.Task LoadAsync(System.Threading.CancellationToken cancellationToken)
                        => System.Threading.Tasks.Task.CompletedTask;
                }
            }
            """;

        var source = GetViewModelSource(inputCode);

        source.Should().Contain("OnPropertyChanged(LoadAsyncCommandChangedArgs);");
    }

    [Fact]
    public void Dto_WrapperAndComputedProperties_RaiseWithCachedArgs()
    {
        const string inputCode =
            """
            namespace Contoso.App;

            public class Person
            {
                public string FirstName { get; set; } = string.Empty;

                public string LastName { get; set; } = string.Empty;
            }

            [ObservableDtoViewModel(typeof(Person))]
            public partial class PersonViewModel : ViewModelBase
            {
                [ComputedProperty]
                public string FullName => FirstName + " " + LastName;
            }
            """;

        var source = GetDtoViewModelSource(inputCode);

        source.Should().Contain("OnPropertyChanged(FirstNameChangedArgs);");
        source.Should().Contain("OnPropertyChanged(FullNameChangedArgs);");
        source.Should().NotContain("RaisePropertyChanged(nameof(");
        AssertCompilesWithAllGenerators(inputCode);
    }

    [Fact]
    public void Dto_WithAClassThatDeclaresRaisePropertyChangedString_KeepsTheByNameCall()
    {
        const string inputCode =
            """
            namespace Contoso.App;

            public class Person
            {
                public string FirstName { get; set; } = string.Empty;
            }

            [ObservableDtoViewModel(typeof(Person))]
            public partial class PersonViewModel : ViewModelBase
            {
                public new void RaisePropertyChanged(string? propertyName)
                {
                }
            }
            """;

        var source = GetDtoViewModelSource(inputCode);

        source.Should().Contain("RaisePropertyChanged(nameof(FirstName));");
        source.Should().NotContain("ChangedArgs");
        AssertCompilesWithAllGenerators(inputCode);
    }

    [Fact]
    public void Dto_PropertyAlsoRaisedByAnObservablePropertyField_HasOneField()
    {
        const string inputCode =
            """
            namespace Contoso.App;

            public class Person
            {
                public string FirstName { get; set; } = string.Empty;
            }

            [ObservableDtoViewModel(typeof(Person))]
            public partial class PersonViewModel : ViewModelBase
            {
                [ObservableProperty]
                [NotifyPropertyChangedFor(nameof(FirstName))]
                private int age;
            }
            """;

        var sources = RunGenerator<ObservableDtoViewModelGenerator>(inputCode)
            .GeneratorResult
            .GeneratedSources
            .Select(x => x.SourceText.ToString());

        string.Concat(sources)
            .Split("FirstNameChangedArgs =", StringSplitOptions.None)
            .Length
            .Should()
            .Be(2);
        AssertCompilesWithAllGenerators(inputCode);
    }

    private static string GetDtoViewModelSource(string inputCode)
        => RunGenerator<ObservableDtoViewModelGenerator>(inputCode)
            .GeneratorResult
            .GeneratedSources
            .Single()
            .SourceText
            .ToString();

    private static string GetViewModelSource(string inputCode)
        => RunGenerator<ViewModelGenerator>(inputCode)
            .GeneratorResult
            .GeneratedSources
            .Single(x => !x.HintName.Contains("INotifyPropertyChanged", StringComparison.Ordinal))
            .SourceText
            .ToString();
}