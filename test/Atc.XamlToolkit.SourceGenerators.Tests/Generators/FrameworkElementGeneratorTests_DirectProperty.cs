namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

/// <summary>
/// <c>[DirectProperty]</c> (Avalonia): a property that keeps its value in a field, registered with
/// <c>AvaloniaProperty.RegisterDirect</c>, whose setter calls <c>SetAndRaise</c>.
/// </summary>
[SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK.")]
public sealed class FrameworkElementGeneratorTests_DirectProperty : GeneratorTestBase
{
    [Fact]
    public void OnAField_TheFieldIsTheValue_AndTheSetterCallsSetAndRaise()
    {
        var inputCode = CreateInput(
            """
            public partial class Picker : Control
            {
                [DirectProperty(UnsetValue = -1)]
                private int selectedIndex = -1;
            }
            """);

        Assert.Empty(GetEveryWarningWithAllGenerators(withPlatformPackage: true, inputCode));

        var generatedCode = GetGeneratedCode(inputCode);

        Assert.Contains(
            """
                public static readonly global::Avalonia.DirectProperty<Picker, int> SelectedIndexProperty = global::Avalonia.AvaloniaProperty.RegisterDirect<Picker, int>(
                    nameof(SelectedIndex),
                    static o => o.SelectedIndex,
                    static (o, v) => o.SelectedIndex = v,
                    unsetValue: -1);

                public int SelectedIndex
                {
                    get => this.selectedIndex;
                    set => SetAndRaise(SelectedIndexProperty, ref this.selectedIndex, value);
                }
            """.ReplaceLineEndings("\n"),
            generatedCode,
            StringComparison.Ordinal);
    }

    [Fact]
    public void OnAField_AtRunTime_RaisesTheChange_AndClearValueSetsTheUnsetValue()
    {
        // ClearValue(AvaloniaProperty) leaves a direct property as it is; the overload of the typed identifier sets
        // the unset value.
        var inputCode = CreateInput(
            """
            public partial class Picker : Control
            {
                [DirectProperty(UnsetValue = -1)]
                private int selectedIndex = -1;

                public void Reset()
                    => ClearValue(SelectedIndexProperty);
            }
            """);

        var pickerType = EmitAndLoadForAvaloniaConsumer(inputCode).GetType("TestNamespace.Picker", throwOnError: true)!;
        var identifier = (global::Avalonia.AvaloniaProperty)pickerType.GetField("SelectedIndexProperty")!.GetValue(obj: null)!;
        var picker = (global::Avalonia.AvaloniaObject)Activator.CreateInstance(pickerType)!;
        var changes = new List<(object? OldValue, object? NewValue)>();
        picker.PropertyChanged += (_, e) =>
        {
            if (e.Property == identifier)
            {
                changes.Add((e.OldValue, e.NewValue));
            }
        };

        Assert.True(identifier.IsDirect);
        Assert.False(identifier.IsReadOnly);
        Assert.Equal(-1, picker.GetValue(identifier));

        picker.SetValue(identifier, 2);
        pickerType.GetProperty("SelectedIndex")!.SetValue(picker, 2);
        Assert.Equal(2, pickerType.GetProperty("SelectedIndex")!.GetValue(picker));

        pickerType.GetMethod("Reset")!.Invoke(picker, parameters: null);

        Assert.Equal(-1, picker.GetValue(identifier));
        Assert.Equal([((object?)-1, (object?)2), (2, -1)], changes);
    }

    [Fact]
    public void ReadOnly_IsRegisteredWithoutASetter_AndOnlyTheClassSetsIt()
    {
        var inputCode = CreateInput(
            """
            public partial class Button2 : Control
            {
                [DirectProperty(IsReadOnly = true)]
                private bool isPressed;

                public void Press()
                    => IsPressed = true;
            }
            """);

        Assert.Empty(GetEveryWarningWithAllGenerators(withPlatformPackage: true, inputCode));
        Assert.Contains(
            """
                public static readonly global::Avalonia.DirectProperty<Button2, bool> IsPressedProperty = global::Avalonia.AvaloniaProperty.RegisterDirect<Button2, bool>(
                    nameof(IsPressed),
                    static o => o.IsPressed);

                public bool IsPressed
                {
                    get => this.isPressed;
                    private set => SetAndRaise(IsPressedProperty, ref this.isPressed, value);
                }
            """.ReplaceLineEndings("\n"),
            GetGeneratedCode(inputCode),
            StringComparison.Ordinal);

        var buttonType = EmitAndLoadForAvaloniaConsumer(inputCode).GetType("TestNamespace.Button2", throwOnError: true)!;
        var identifier = (global::Avalonia.AvaloniaProperty)buttonType.GetField("IsPressedProperty")!.GetValue(obj: null)!;
        var button = (global::Avalonia.AvaloniaObject)Activator.CreateInstance(buttonType)!;

        Assert.True(identifier.IsReadOnly);
        Assert.Throws<ArgumentException>(() => button.SetValue(identifier, true));

        buttonType.GetMethod("Press")!.Invoke(button, parameters: null);

        Assert.True((bool)button.GetValue(identifier)!);
    }

    [Fact]
    public void OnAPartialProperty_KeepsTheValueInItsBackingField_WithItsInitializer()
    {
        var inputCode = CreateInput(
            """
            public partial class Picker : Control
            {
                [DirectProperty(IsReadOnly = true)]
                public partial string Status { get; private set; } = "Idle";

                public void Start()
                    => Status = "Running";
            }
            """);

        Assert.Empty(GetEveryWarningWithAllGenerators(withPlatformPackage: true, inputCode));
        Assert.Contains(
            """
                public static readonly global::Avalonia.DirectProperty<Picker, string> StatusProperty = global::Avalonia.AvaloniaProperty.RegisterDirect<Picker, string>(
                    nameof(Status),
                    static o => o.Status);

                public partial string Status
                {
                    get => field;
                    private set => SetAndRaise(StatusProperty, ref field, value);
                }
            """.ReplaceLineEndings("\n"),
            GetGeneratedCode(inputCode),
            StringComparison.Ordinal);

        var pickerType = EmitAndLoadForAvaloniaConsumer(inputCode).GetType("TestNamespace.Picker", throwOnError: true)!;
        var identifier = (global::Avalonia.AvaloniaProperty)pickerType.GetField("StatusProperty")!.GetValue(obj: null)!;
        var picker = (global::Avalonia.AvaloniaObject)Activator.CreateInstance(pickerType)!;

        Assert.Equal("Idle", picker.GetValue(identifier));

        pickerType.GetMethod("Start")!.Invoke(picker, parameters: null);

        Assert.Equal("Running", picker.GetValue(identifier));
    }

    [Fact]
    public void Callbacks_OfStyledAndDirectProperties_AreSubscribedInOneStaticConstructor()
    {
        var inputCode = CreateInput(
            """
            public partial class Picker : Control
            {
                [StyledProperty(PropertyChangedCallback = nameof(OnAnyChanged))]
                public partial string? Title { get; set; }

                [DirectProperty(PropertyChangedCallback = nameof(OnAnyChanged), GeneratePartialHooks = true)]
                private int selectedIndex;

                public List<string> Log { get; } = [];

                private static void OnAnyChanged(Picker sender, AvaloniaPropertyChangedEventArgs e)
                    => sender.Log.Add($"{e.Property.Name}: {e.OldValue} -> {e.NewValue}");

                partial void OnSelectedIndexChanged(int oldValue, int newValue)
                    => Log.Add($"hook: {oldValue} -> {newValue}");
            }
            """);

        Assert.Empty(GetEveryWarningWithAllGenerators(withPlatformPackage: true, inputCode));

        var pickerType = EmitAndLoadForAvaloniaConsumer(inputCode).GetType("TestNamespace.Picker", throwOnError: true)!;
        var picker = Activator.CreateInstance(pickerType)!;
        pickerType.GetProperty("Title")!.SetValue(picker, "A");
        pickerType.GetProperty("SelectedIndex")!.SetValue(picker, 3);
        pickerType.GetProperty("SelectedIndex")!.SetValue(picker, 3);

        Assert.Equal(
            ["Title:  -> A", "SelectedIndex: 0 -> 3", "hook: 0 -> 3"],
            (List<string>)pickerType.GetProperty("Log")!.GetValue(picker)!);
    }

    public static TheoryData<string> Declarations
        => new()
        {
            // Types.
            "public partial string Label { get; set; } = string.Empty;",
            "public partial string? Label { get; set; }",
            "public partial int Count { get; set; }",
            "public partial int? Count { get; set; }",
            "public partial bool IsOpen { get; set; }",
            "public partial (int Count, string Name) Pair { get; set; }",
            "public partial List<string?> Items { get; set; } = [];",
            "public partial T? Value { get; set; }",
            "public partial Func<int, string>? Format { get; set; }",
            "public partial StringComparison Comparison { get; set; }",

            // Modifiers.
            "public required partial string Label { get; set; }",
            "public virtual partial int Count { get; set; }",
            "public override partial string Title { get; set; } = string.Empty;",
            "public new partial string Caption { get; set; } = string.Empty;",
            "protected internal partial int Count { get; set; }",
            "private protected partial int Count { get; set; }",
            "internal partial int Count { get; set; }",
            "private partial int Count { get; set; }",
            "partial int Count { get; set; }",

            // Accessors.
            "public partial int Count { get; private set; }",
            "public partial int Count { get; protected set; }",
            "public partial int Count { private get; set; }",

            // Nullable annotations disabled where the property is declared.
            """
            #nullable disable
                public partial string Legacy { get; set; }
            #nullable restore
            """,
        };

    public static TheoryData<string> Fields
        => new()
        {
            "private string? label;",
            "private string label = string.Empty;",
            "private int _count = 3;",
            "private List<int> items = [];",
            "private T? value;",
            "private int field;",
            "private string? @class;",
            "private string title = string.Empty;",
            "private string caption = string.Empty;",
            "private int first, second = 2;",
        };

    [Theory]
    [MemberData(nameof(Declarations))]
    public void Declaration_IsImplementedWithoutAWarning(string declaration)
        => AssertNoWarning(GetEveryWarningWithAllGenerators(withPlatformPackage: true, CreateGenericInput("[DirectProperty]", declaration)));

    /// <summary>
    /// The implementation keeps the value in the backing field of the 'field' keyword, as an [ObservableProperty] partial
    /// property does, so a non-nullable reference type needs an initializer, 'required' or a nullable type.
    /// </summary>
    [Fact]
    public void PartialPropertyOfANonNullableReferenceType_WithoutAnInitializer_GetsTheCompilersWarning()
        => Assert.Contains(
            GetEveryWarningWithAllGenerators(withPlatformPackage: true, CreateGenericInput("[DirectProperty]", "public partial string Label { get; set; }")),
            x => x.Contains("CS9264", StringComparison.Ordinal));

    [Theory]
    [MemberData(nameof(Fields))]
    public void Field_IsImplementedWithoutAWarning(string field)
        => AssertNoWarning(GetEveryWarningWithAllGenerators(withPlatformPackage: true, CreateGenericInput("[DirectProperty]", field)));

    [Theory]
    [InlineData("[DirectProperty(UnsetValue = -1, DefaultBindingMode = BindingMode.TwoWay, EnableDataValidation = true)]")]
    [InlineData("[DirectProperty(IsReadOnly = true, UnsetValue = -1, DefaultBindingMode = BindingMode.OneWayToSource)]")]
    [InlineData("[DirectProperty(PropertyChangedCallback = nameof(OnCountChanged), GeneratePartialHooks = true)]")]
    [InlineData("[DirectProperty(GenerateDocumentation = true, Category = \"Layout\", Description = \"The \\\"count\\\".\")]")]
    [InlineData("[DirectProperty(AccessModifier = PropertyAccessModifier.Internal, SetterAccessModifier = PropertyAccessModifier.Private)]")]
    [InlineData("[DirectProperty(SetterAccessModifier = PropertyAccessModifier.Protected)]")]
    [InlineData("[DirectProperty(IsReadOnly = true, SetterAccessModifier = PropertyAccessModifier.Protected)]")]
    [InlineData("[DirectProperty(PropertyName = \"Total\")]")]
    public void Options_OnAField_AreImplementedWithoutAWarning(string attribute)
        => AssertNoWarning(
            GetEveryWarningWithAllGenerators(
                withPlatformPackage: true,
                CreateGenericInput(
                    attribute,
                    """
                    private int count;

                        private static void OnCountChanged(TestControl<T> sender, AvaloniaPropertyChangedEventArgs e)
                        {
                        }
                    """)));

    [Fact]
    public void RegistrationOptions_TakeEffect()
    {
        var inputCode = CreateInput(
            """
            public partial class Gauge : Control
            {
                [DirectProperty(UnsetValue = 10, DefaultBindingMode = BindingMode.TwoWay, EnableDataValidation = true)]
                private int level = 10;
            }
            """);

        Assert.Contains(
            """
                public static readonly global::Avalonia.DirectProperty<Gauge, int> LevelProperty = global::Avalonia.AvaloniaProperty.RegisterDirect<Gauge, int>(
                    nameof(Level),
                    static o => o.Level,
                    static (o, v) => o.Level = v,
                    unsetValue: 10,
                    defaultBindingMode: global::Avalonia.Data.BindingMode.TwoWay,
                    enableDataValidation: true);
            """.ReplaceLineEndings("\n"),
            GetGeneratedCode(inputCode),
            StringComparison.Ordinal);

        var gaugeType = EmitAndLoadForAvaloniaConsumer(inputCode).GetType("TestNamespace.Gauge", throwOnError: true)!;
        var identifier = (global::Avalonia.AvaloniaProperty)gaugeType.GetField("LevelProperty")!.GetValue(obj: null)!;
        var metadata = identifier.GetMetadata(gaugeType);

        Assert.Equal(global::Avalonia.Data.BindingMode.TwoWay, metadata.DefaultBindingMode);
        Assert.True(metadata.EnableDataValidation == true);
        Assert.Equal(10, ((global::Avalonia.DirectPropertyBase<int>)identifier).GetUnsetValue(gaugeType));
    }

    [Fact]
    public void FieldAndOptions_ShapeTheGeneratedMembers()
    {
        var inputCode = CreateInput(
            """
            public partial class Picker : Control
            {
                /// <summary>The number of rows.</summary>
                [DirectProperty(PropertyName = "Rows", AccessModifier = PropertyAccessModifier.Internal, SetterAccessModifier = PropertyAccessModifier.Private, Category = "Layout", Description = "The rows.")]
                private int field;

                [DirectProperty(UnsetValue = "Orientation.Vertical")]
                private Orientation value = Orientation.Vertical;

                [DirectProperty(UnsetValue = "")]
                private string text = "";
            }
            """);

        Assert.Empty(GetEveryWarningWithAllGenerators(withPlatformPackage: true, inputCode));

        var generatedCode = GetGeneratedCode(inputCode);

        Assert.Contains(
            """
                /// <summary>
                /// Identifies the <see cref="Rows"/> direct property.
                /// </summary>
                internal static readonly global::Avalonia.DirectProperty<Picker, int> RowsProperty = global::Avalonia.AvaloniaProperty.RegisterDirect<Picker, int>(
                    nameof(Rows),
                    static o => o.Rows,
                    static (o, v) => o.Rows = v);

                /// <summary>The number of rows.</summary>
                [global::System.ComponentModel.Category("Layout")]
                [global::System.ComponentModel.Description("The rows.")]
                internal int Rows
                {
                    get => this.field;
                    private set => SetAndRaise(RowsProperty, ref this.field, value);
                }
            """.ReplaceLineEndings("\n"),
            generatedCode,
            StringComparison.Ordinal);
        Assert.Contains("unsetValue: Orientation.Vertical);", generatedCode, StringComparison.Ordinal);
        Assert.Contains("set => SetAndRaise(ValueProperty, ref this.value, value);", generatedCode, StringComparison.Ordinal);
        Assert.Contains("unsetValue: string.Empty);", generatedCode, StringComparison.Ordinal);
    }

    [Fact]
    public void InAClassWithAStaticConstructorOfItsOwn_TheCallbackIsSubscribedByAFieldInitializer()
    {
        var inputCode = CreateInput(
            """
            public partial class Picker : Control
            {
                static Picker()
                {
                    Created = true;
                }

                [DirectProperty(GeneratePartialHooks = true)]
                private int selectedIndex;

                public static bool Created { get; private set; }

                public int Changes { get; private set; }

                partial void OnSelectedIndexChanged(int oldValue, int newValue)
                    => Changes++;
            }
            """);

        Assert.Empty(GetEveryWarningWithAllGenerators(withPlatformPackage: true, inputCode));

        var pickerType = EmitAndLoadForAvaloniaConsumer(inputCode).GetType("TestNamespace.Picker", throwOnError: true)!;
        var picker = Activator.CreateInstance(pickerType)!;
        pickerType.GetProperty("SelectedIndex")!.SetValue(picker, 1);
        pickerType.GetProperty("SelectedIndex")!.SetValue(picker, 2);

        Assert.Equal(2, pickerType.GetProperty("Changes")!.GetValue(picker));
    }

    [Theory]
    [InlineData("DirectProperty", "public int SelectedIndex { get; set; }", "public new int SelectedIndex", "public static readonly global::Avalonia.DirectProperty<Picker, int> SelectedIndexProperty")]
    [InlineData("DirectProperty", "public static readonly object SelectedIndexProperty = new();", "public int SelectedIndex", "public static new readonly global::Avalonia.DirectProperty<Picker, int> SelectedIndexProperty")]
    [InlineData("StyledProperty", "public int SelectedIndex { get; set; }", "public new int SelectedIndex", "public static readonly global::Avalonia.StyledProperty<int> SelectedIndexProperty")]
    [InlineData("StyledProperty", "public static readonly object SelectedIndexProperty = new();", "public int SelectedIndex", "public static new readonly global::Avalonia.StyledProperty<int> SelectedIndexProperty")]
    public void ABaseClassMemberOfTheName_IsHiddenWithNew_WhereItIsHidden(
        string attribute,
        string baseMember,
        string expectedProperty,
        string expectedIdentifier)
    {
        var inputCode = CreateInput(
            $$"""
              public class PickerBase : Control
              {
                  {{baseMember}}
              }

              public partial class Picker : PickerBase
              {
                  [{{attribute}}]
                  private int selectedIndex;
              }
              """);

        var generatedCode = GetGeneratedCode(inputCode);

        // The marker field of a styled property is never read; the compiler's warning about it is suppressed in a build.
        Assert.DoesNotContain(
            GetEveryWarningWithAllGenerators(withPlatformPackage: true, inputCode),
            x => (x.StartsWith("Warning", StringComparison.Ordinal) || x.StartsWith("Error", StringComparison.Ordinal)) &&
                 !x.Contains("CS0169", StringComparison.Ordinal));
        Assert.Contains(expectedProperty + "\n", generatedCode, StringComparison.Ordinal);
        Assert.Contains(expectedIdentifier + " = ", generatedCode, StringComparison.Ordinal);
    }

    private static void AssertNoWarning(IReadOnlyList<string> problems)
    {
        if (problems.Count > 0)
        {
            Assert.Fail(string.Join(Environment.NewLine, problems));
        }
    }

    private static string CreateGenericInput(
        string attribute,
        string member)
        => $$"""
             #nullable enable
             using Atc.XamlToolkit;
             using Atc.XamlToolkit.Controls.Attributes;
             using Avalonia;
             using Avalonia.Data;

             namespace TestNamespace;

             public class BaseControl : global::Avalonia.Controls.UserControl
             {
                 public virtual string Title { get; set; } = string.Empty;

                 public string Caption { get; set; } = string.Empty;
             }

             public partial class TestControl<T> : BaseControl
             {
                 {{attribute}}
                 {{member}}
             }
             """;

    private static string GetGeneratedCode(string inputCode)
        => string.Join(Environment.NewLine, GetSourcesGeneratedForAvaloniaConsumer(inputCode)).ReplaceLineEndings("\n");

    private static string CreateInput(string classCode)
        => $$"""
             using Atc.XamlToolkit;
             using Atc.XamlToolkit.Controls.Attributes;
             using Avalonia;
             using Avalonia.Controls;
             using Avalonia.Data;
             using Avalonia.Layout;

             namespace TestNamespace;

             {{classCode}}
             """;
}