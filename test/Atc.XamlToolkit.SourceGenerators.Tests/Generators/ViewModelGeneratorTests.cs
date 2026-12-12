namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

[SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK.")]
public sealed partial class ViewModelGeneratorTests : GeneratorTestBase
{
    [Fact]
    public void ClassAccessor_Invalid()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                private string name;
            }
            """;

        var generatorResult = RunGenerator<ViewModelGenerator>(inputCode);

        AssertGeneratorRunResultIsEmpty(generatorResult);
    }

    [Fact]
    public void MissingPartial_OnObservableProperty_EmitsDiagnostic()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                private string name;
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.Contains(diagnostics, d => d.Id == "AtcXamlToolkit0002");
    }

    [Fact]
    public void MissingPartial_OnRelayCommand_EmitsDiagnostic()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public class TestViewModel : ViewModelBase
            {
                [RelayCommand]
                private void Save()
                {
                }
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.Contains(diagnostics, d => d.Id == "AtcXamlToolkit0002");
    }

    [Fact]
    public void PartialClass_WithObservableProperty_DoesNotEmitMissingPartialDiagnostic()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                private string name;
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.DoesNotContain(diagnostics, d => d.Id == "AtcXamlToolkit0002");
    }

    [Fact]
    public void ObservableProperty_OnPublicField_EmitsDiagnostic()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                public string name;
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.Contains(diagnostics, d => d.Id == "AtcXamlToolkit0003");
    }

    [Fact]
    public void ObservableProperty_OnInternalField_EmitsDiagnostic()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                internal string name;
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.Contains(diagnostics, d => d.Id == "AtcXamlToolkit0003");
    }

    [Fact]
    public void ObservableProperty_OnPascalCaseField_EmitsDiagnostic()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                private string Name;
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.Contains(diagnostics, d => d.Id == "AtcXamlToolkit0004");
    }

    [Fact]
    public void ObservableProperty_OnMultiVariableDeclaration_FlagsOnlyOffendingVariables()
    {
        // Pin the per-variable diagnostic behaviour — the attribute can decorate
        // a multi-variable field declaration; only the variables that actually
        // violate naming should be flagged.
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                private string firstName, LastName;
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        var pascalCaseDiagnostics = diagnostics
            .Where(d => d.Id == "AtcXamlToolkit0004")
            .ToList();

        Assert.Single(pascalCaseDiagnostics);
        Assert.Contains(
            "LastName",
            pascalCaseDiagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture),
            StringComparison.Ordinal);
    }

    [Fact]
    public void NotifyPropertyChangedFor_ReferencingNonExistentProperty_EmitsDiagnostic()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                [NotifyPropertyChangedFor("DoesNotExist")]
                private string firstName;
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.Contains(diagnostics, d => d.Id == "AtcXamlToolkit0005");
    }

    [Fact]
    public void NotifyPropertyChangedFor_ReferencingExistingDeclaredProperty_DoesNotEmitDiagnostic()
    {
        // FullName is declared as a normal property — the diagnostic must
        // recognise it and stay silent.
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                [NotifyPropertyChangedFor(nameof(FullName))]
                private string firstName;

                public string FullName => firstName;
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.DoesNotContain(diagnostics, d => d.Id == "AtcXamlToolkit0005");
    }

    [Fact]
    public void NotifyPropertyChangedFor_ReferencingGeneratedObservableProperty_DoesNotEmitDiagnostic()
    {
        // 'LastName' will be generated by [ObservableProperty] on the
        // 'lastName' field — the diagnostic must look at fields-that-will-
        // become-properties, not just declared ones.
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                [NotifyPropertyChangedFor(nameof(LastName))]
                private string firstName;

                [ObservableProperty]
                private string lastName;
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.DoesNotContain(diagnostics, d => d.Id == "AtcXamlToolkit0005");
    }

    [Fact]
    public void NotifyPropertyChangedFor_MultipleReferences_OnlyMissingOneEmitsDiagnostic()
    {
        // [NotifyPropertyChangedFor("A", "B")] — only the missing one is flagged.
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                [NotifyPropertyChangedFor(nameof(FullName), "DoesNotExist")]
                private string firstName;

                public string FullName => firstName;
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        var matched = diagnostics.Where(d => d.Id == "AtcXamlToolkit0005").ToList();
        Assert.Single(matched);
        Assert.Contains(
            "DoesNotExist",
            matched[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture),
            StringComparison.Ordinal);
    }

    [Fact]
    public void NotifyCanExecuteChangedFor_ReferencingNonExistentCommand_EmitsDiagnostic()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                [NotifyCanExecuteChangedFor("DoesNotExistCommand")]
                private string firstName;
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.Contains(diagnostics, d => d.Id == "AtcXamlToolkit0006");
    }

    [Fact]
    public void NotifyCanExecuteChangedFor_ReferencingGeneratedRelayCommand_DoesNotEmitDiagnostic()
    {
        // The Save method with [RelayCommand] generates a SaveCommand property.
        // The diagnostic must recognise the synthesised name.
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
                private string firstName;

                [RelayCommand]
                private void Save() { }
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.DoesNotContain(diagnostics, d => d.Id == "AtcXamlToolkit0006");
    }

    [Fact]
    public void NotifyCanExecuteChangedFor_ReferencingExplicitlyNamedRelayCommand_DoesNotEmitDiagnostic()
    {
        // [RelayCommand("Persist")] with method `Save` produces PersistCommand.
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                [NotifyCanExecuteChangedFor("PersistCommand")]
                private string firstName;

                [RelayCommand("Persist")]
                private void Save() { }
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.DoesNotContain(diagnostics, d => d.Id == "AtcXamlToolkit0006");
    }

    [Fact]
    public void NotifyCanExecuteChangedFor_ReferencingDeclaredCommandProperty_DoesNotEmitDiagnostic()
    {
        // Hand-written command property — not from [RelayCommand].
        const string inputCode =
            """
            namespace TestNamespace;
            using Atc.XamlToolkit.Command;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
                private string firstName;

                public IRelayCommand SaveCommand { get; } = new RelayCommand(() => { });
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.DoesNotContain(diagnostics, d => d.Id == "AtcXamlToolkit0006");
    }

    [Fact]
    public void ComputedProperty_WithNoDetectedDependencies_EmitsDiagnostic()
    {
        // The getter only references local literals, so no observable
        // property is read. The generator currently filters this property
        // out entirely — the user gets nothing.
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ComputedProperty]
                public string Greeting => "Hello!";
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.Contains(diagnostics, d => d.Id == "AtcXamlToolkit0007");
    }

    [Fact]
    public void ComputedProperty_WithDetectedDependency_DoesNotEmitDiagnostic()
    {
        // Reads firstName which has [ObservableProperty] → known dependency.
        // No diagnostic.
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                private string firstName;

                [ComputedProperty]
                public string Upper => FirstName.ToUpper();
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.DoesNotContain(diagnostics, d => d.Id == "AtcXamlToolkit0007");
    }

    [Fact]
    public void ComputedProperty_DirectCycle_EmitsDiagnostic()
    {
        // A → B → A. Both must be flagged so the user sees the cycle.
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ComputedProperty]
                public int A => B + 1;

                [ComputedProperty]
                public int B => A + 1;
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        var matched = diagnostics.Where(d => d.Id == "AtcXamlToolkit0008").ToList();
        Assert.Equal(2, matched.Count);
    }

    [Fact]
    public void ComputedProperty_TransitiveCycle_EmitsDiagnostic()
    {
        // A → B → C → A. All three must be flagged.
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ComputedProperty]
                public int A => B + 1;

                [ComputedProperty]
                public int B => C + 1;

                [ComputedProperty]
                public int C => A + 1;
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        var matched = diagnostics.Where(d => d.Id == "AtcXamlToolkit0008").ToList();
        Assert.Equal(3, matched.Count);
    }

    [Fact]
    public void ComputedProperty_LinearDependencyChain_DoesNotEmitCycleDiagnostic()
    {
        // A → B → C, no cycle. C just reads an observable. No diagnostic.
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                private int seed;

                [ComputedProperty]
                public int A => B + 1;

                [ComputedProperty]
                public int B => C + 1;

                [ComputedProperty]
                public int C => Seed + 1;
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.DoesNotContain(diagnostics, d => d.Id == "AtcXamlToolkit0008");
    }

    [Fact]
    public void ComputedProperty_OnlyReferencesObservableProperty_DoesNotEmitCycleDiagnostic()
    {
        // The simple happy path — reading [ObservableProperty]-derived names.
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                private int seed;

                [ComputedProperty]
                public int Doubled => Seed * 2;
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.DoesNotContain(diagnostics, d => d.Id == "AtcXamlToolkit0008");
    }

    [Fact]
    public void NotifyDataErrorInfo_OnViewModelBaseDerivedClass_DoesNotEmitDiagnostic()
    {
        // ViewModelBase derives from ObservableValidator, so ValidateProperty
        // is in scope. No diagnostic.
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                [NotifyDataErrorInfo]
                private string firstName = string.Empty;
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.DoesNotContain(diagnostics, d => d.Id == "AtcXamlToolkit0009");
    }

    [Fact]
    public void NotifyDataErrorInfo_OnObservableObjectDerivedClass_EmitsDiagnostic()
    {
        // ObservableObject is INPC-only; ValidateProperty is not in scope,
        // so the generated setter would fail to compile. Surface diagnostic
        // 0009 up-front.
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ObservableObject
            {
                [ObservableProperty]
                [NotifyDataErrorInfo]
                private string firstName = string.Empty;
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.Contains(diagnostics, d => d.Id == "AtcXamlToolkit0009");
    }

    [Fact]
    public void NotifyDataErrorInfo_OnINotifyPropertyChangedAttributedClass_EmitsDiagnostic()
    {
        // The [INotifyPropertyChanged] class-level attribute generates INPC
        // scaffolding but NOT ValidateProperty. The user combining it with
        // [NotifyDataErrorInfo] would otherwise see CS0103 inside the
        // generated file.
        const string inputCode =
            """
            using Atc.XamlToolkit.Mvvm;

            namespace TestNamespace;

            [INotifyPropertyChanged]
            public partial class TestViewModel
            {
                [ObservableProperty]
                [NotifyDataErrorInfo]
                private string firstName = string.Empty;
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.Contains(diagnostics, d => d.Id == "AtcXamlToolkit0009");
    }

    [Fact]
    public void NotifyDataErrorInfo_OnObservableValidatorDerivedClass_DoesNotEmitDiagnostic()
    {
        // ObservableValidator directly — happy path.
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ObservableValidator
            {
                [ObservableProperty]
                [NotifyDataErrorInfo]
                private string firstName = string.Empty;
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.DoesNotContain(diagnostics, d => d.Id == "AtcXamlToolkit0009");
    }

    [Fact]
    public void NotifyDataErrorInfo_GeneratesValidatePropertyCallInSetter()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                [NotifyDataErrorInfo]
                private string firstName = string.Empty;
            }
            """;

        const string expectedCode =
            """
            // <auto-generated>
            #nullable enable

            namespace TestNamespace;

            public partial class TestViewModel
            {
                public string FirstName
                {
                    get => firstName;
                    set
                    {
                        if (firstName == value)
                        {
                            return;
                        }

                        firstName = value;
                        ValidateProperty(value, nameof(FirstName));
                        OnPropertyChanged(FirstNameChangedArgs);
                    }
                }

                private static readonly global::System.ComponentModel.PropertyChangedEventArgs FirstNameChangedArgs = new global::System.ComponentModel.PropertyChangedEventArgs(nameof(FirstName));
            }

            #nullable disable
            """;

        var generatorResult = RunGenerator<ViewModelGenerator>(inputCode);

        AssertGeneratorRunResultAsEqual(expectedCode, generatorResult);
    }

    [Fact]
    public void ObservableProperty_WithoutNotifyDataErrorInfo_DoesNotEmitValidatePropertyCall()
    {
        // Pin the opt-in behaviour — without [NotifyDataErrorInfo] the
        // setter must NOT call ValidateProperty.
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                private string firstName = string.Empty;
            }
            """;

        const string expectedCode =
            """
            // <auto-generated>
            #nullable enable

            namespace TestNamespace;

            public partial class TestViewModel
            {
                public string FirstName
                {
                    get => firstName;
                    set
                    {
                        if (firstName == value)
                        {
                            return;
                        }

                        firstName = value;
                        OnPropertyChanged(FirstNameChangedArgs);
                    }
                }

                private static readonly global::System.ComponentModel.PropertyChangedEventArgs FirstNameChangedArgs = new global::System.ComponentModel.PropertyChangedEventArgs(nameof(FirstName));
            }

            #nullable disable
            """;

        var generatorResult = RunGenerator<ViewModelGenerator>(inputCode);

        AssertGeneratorRunResultAsEqual(expectedCode, generatorResult);
    }

    [Fact]
    public void ObservableProperty_OnValidPrivateCamelCaseField_DoesNotEmitFieldDiagnostics()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                private string name;
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.DoesNotContain(diagnostics, d => d.Id == "AtcXamlToolkit0003");
        Assert.DoesNotContain(diagnostics, d => d.Id == "AtcXamlToolkit0004");
    }

    [Fact]
    public void NonPartial_WithoutGeneratorAttributes_DoesNotEmitMissingPartialDiagnostic()
    {
        const string inputCode =
            """
            namespace TestNamespace;

            public class PlainOldClass
            {
                public string Name { get; set; } = string.Empty;
            }
            """;

        var (_, diagnostics) = RunGenerator<ViewModelGenerator>(inputCode);

        Assert.DoesNotContain(diagnostics, d => d.Id == "AtcXamlToolkit0002");
    }

    [Fact]
    public void MultiFiles4_ObservableProperty_Name_And_RelayCommand_NoParameter()
    {
        const string inputCode_MyViewModelBase =
            """
            namespace TestNamespace;

            public class MyViewModelBase : ViewModelBase
            {
            }
            """;

        const string inputCode_TestViewModel_Base =
            """
            namespace TestNamespace;

            public partial class TestViewModel : MyViewModelBase
            {
            }
            """;

        const string inputCode_TestViewModel_ObservableProperties =
            """
            namespace TestNamespace;

            public partial class TestViewModel
            {
                [ObservableProperty]
                private string name;
            }
            """;

        const string inputCode_TestViewModel_RelayCommands =
            """
            namespace TestNamespace;

            public partial class TestViewModel
            {
                [RelayCommand]
                private void Save()
                {
                }
            }
            """;

        const string expectedCode =
            """
            // <auto-generated>
            #nullable enable
            using Atc.XamlToolkit.Command;

            namespace TestNamespace;

            public partial class TestViewModel
            {
                private global::Atc.XamlToolkit.Command.IRelayCommand? saveCommand;

                public global::Atc.XamlToolkit.Command.IRelayCommand SaveCommand => saveCommand ??= new global::Atc.XamlToolkit.Command.RelayCommand(Save);

                public string Name
                {
                    get => name;
                    set
                    {
                        if (name == value)
                        {
                            return;
                        }

                        name = value;
                        OnPropertyChanged(NameChangedArgs);
                    }
                }

                private static readonly global::System.ComponentModel.PropertyChangedEventArgs NameChangedArgs = new global::System.ComponentModel.PropertyChangedEventArgs(nameof(Name));
            }

            #nullable disable
            """;

        var generatorResult = RunGenerator<ViewModelGenerator>(
            inputCode_MyViewModelBase,
            inputCode_TestViewModel_Base,
            inputCode_TestViewModel_ObservableProperties,
            inputCode_TestViewModel_RelayCommands);

        AssertGeneratorRunResultAsEqual(expectedCode, generatorResult);
    }

    [Fact]
    public void PartialClass_SplitAcrossFiles_AggregatesObservablePropertiesFromAllParts()
    {
        const string inputCode_PartA =
            """
            namespace TestNamespace;

            public partial class TestViewModel : ViewModelBase
            {
                [ObservableProperty]
                private string firstName;
            }
            """;

        const string inputCode_PartB =
            """
            namespace TestNamespace;

            public partial class TestViewModel
            {
                [ObservableProperty]
                private string lastName;
            }
            """;

        const string expectedCode =
            """
            // <auto-generated>
            #nullable enable

            namespace TestNamespace;

            public partial class TestViewModel
            {
                public string FirstName
                {
                    get => firstName;
                    set
                    {
                        if (firstName == value)
                        {
                            return;
                        }

                        firstName = value;
                        OnPropertyChanged(FirstNameChangedArgs);
                    }
                }

                public string LastName
                {
                    get => lastName;
                    set
                    {
                        if (lastName == value)
                        {
                            return;
                        }

                        lastName = value;
                        OnPropertyChanged(LastNameChangedArgs);
                    }
                }

                private static readonly global::System.ComponentModel.PropertyChangedEventArgs FirstNameChangedArgs = new global::System.ComponentModel.PropertyChangedEventArgs(nameof(FirstName));
                private static readonly global::System.ComponentModel.PropertyChangedEventArgs LastNameChangedArgs = new global::System.ComponentModel.PropertyChangedEventArgs(nameof(LastName));
            }

            #nullable disable
            """;

        var generatorResult = RunGenerator<ViewModelGenerator>(
            inputCode_PartA,
            inputCode_PartB);

        AssertGeneratorRunResultAsEqual(expectedCode, generatorResult);
    }
}