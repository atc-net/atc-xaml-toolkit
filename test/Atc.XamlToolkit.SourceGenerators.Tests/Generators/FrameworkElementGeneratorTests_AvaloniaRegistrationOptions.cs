namespace Atc.XamlToolkit.SourceGenerators.Tests.Generators;

[SuppressMessage("Design", "MA0048:File name must match type name", Justification = "OK.")]
public sealed partial class FrameworkElementGeneratorTests
{
    private const string GaugeMembers =
        """
            private static bool IsNotNegative(int value)
                => value >= 0;

            private static int AtMostOneHundred(AvaloniaObject sender, int value)
                => Math.Min(value, 100);
        }
        """;

    [Theory]
    [InlineData(
        """
        public partial class Gauge : AvaloniaObject
        {
            [StyledProperty(
                DefaultValue = 10,
                Inherits = true,
                DefaultBindingMode = BindingMode.TwoWay,
                ValidateValueCallback = nameof(IsNotNegative),
                CoerceValueCallback = nameof(AtMostOneHundred),
                EnableDataValidation = true)]
            private int level;

        """)]
    [InlineData(
        """
        [StyledProperty<int>(
            "Level",
            DefaultValue = 10,
            Inherits = true,
            DefaultBindingMode = BindingMode.TwoWay,
            ValidateValueCallback = nameof(IsNotNegative),
            CoerceValueCallback = nameof(AtMostOneHundred),
            EnableDataValidation = true)]
        public partial class Gauge : AvaloniaObject
        {
        """)]
    public void StyledProperty_OnAvalonia_RegistrationOptions_ArePassedToRegister(
        string classStart)
    {
        var inputCode = CreateGaugeInput(classStart);

        AssertCompilesWithAllGenerators(inputCode);

        var generatedCode = string.Join(Environment.NewLine, GetSourcesGeneratedForAvaloniaConsumer(inputCode))
            .ReplaceLineEndings("\n");

        Assert.Contains(
            """
                public static readonly global::Avalonia.StyledProperty<int> LevelProperty = global::Avalonia.AvaloniaProperty.Register<Gauge, int>(
                    nameof(Level),
                    defaultValue: 10,
                    inherits: true,
                    defaultBindingMode: global::Avalonia.Data.BindingMode.TwoWay,
                    validate: IsNotNegative,
                    coerce: AtMostOneHundred,
                    enableDataValidation: true);
            """.ReplaceLineEndings("\n"),
            generatedCode,
            StringComparison.Ordinal);
    }

    [Fact]
    public void StyledProperty_OnAvalonia_RegistrationOptions_TakeEffect()
    {
        var inputCode = CreateGaugeInput(
            """
            public partial class Gauge : AvaloniaObject
            {
                [StyledProperty(
                    DefaultValue = 10,
                    Inherits = true,
                    DefaultBindingMode = BindingMode.TwoWay,
                    ValidateValueCallback = nameof(IsNotNegative),
                    CoerceValueCallback = nameof(AtMostOneHundred),
                    EnableDataValidation = true)]
                private int level;

            """);

        var gaugeType = EmitAndLoadForAvaloniaConsumer(inputCode).GetType("TestNamespace.Gauge", throwOnError: true)!;
        var property = (global::Avalonia.StyledProperty<int>)gaugeType.GetField("LevelProperty")!.GetValue(obj: null)!;
        var metadata = property.GetMetadata(gaugeType);
        var gauge = (global::Avalonia.AvaloniaObject)Activator.CreateInstance(gaugeType)!;

        Assert.True(property.Inherits);
        Assert.Equal(global::Avalonia.Data.BindingMode.TwoWay, metadata.DefaultBindingMode);
        Assert.True(metadata.EnableDataValidation == true);
        Assert.Equal(10, gauge.GetValue(property));

        gauge.SetValue(property, 250);
        Assert.Equal(100, gauge.GetValue(property));

        Assert.Throws<ArgumentException>(() => gauge.SetValue(property, -1));
        Assert.Equal(100, gauge.GetValue(property));
    }

    [Fact]
    public void StyledProperty_OnAvalonia_DefaultValueTheValidateCallbackRejects_FailsTheRegistration()
    {
        var inputCode = CreateGaugeInput(
            """
            public partial class Gauge : AvaloniaObject
            {
                [StyledProperty(DefaultValue = -5, ValidateValueCallback = nameof(IsNotNegative))]
                private int level;

            """);

        var gaugeType = EmitAndLoadForAvaloniaConsumer(inputCode).GetType("TestNamespace.Gauge", throwOnError: true)!;

        // Reading the field runs the static initializer, which registers the property.
        var exception = Assert.Throws<TargetInvocationException>(() => gaugeType.GetField("LevelProperty")!.GetValue(obj: null));
        var typeInitializationException = Assert.IsType<TypeInitializationException>(exception.InnerException);
        Assert.IsType<ArgumentException>(typeInitializationException.InnerException);
    }

    [Fact]
    public void AttachedProperty_OnAvalonia_TargetTypeIsTheHostAndTheElementType()
    {
        const string inputCode =
            """
            using Atc.XamlToolkit;
            using Atc.XamlToolkit.Controls.Attributes;
            using Avalonia;
            using Avalonia.Data;

            namespace TestNamespace;

            public class Host : AvaloniaObject
            {
            }

            public class OtherHost : AvaloniaObject
            {
            }

            public partial class Layout : AvaloniaObject
            {
                [AttachedProperty(
                    TargetType = typeof(Host),
                    NullElementHandling = NullElementHandling.ThrowArgumentNullException,
                    ElementParameterName = "host",
                    Inherits = true,
                    DefaultBindingMode = BindingMode.TwoWay)]
                private static int column;
            }
            """;

        AssertCompilesWithAllGenerators(inputCode);

        var assembly = EmitAndLoadForAvaloniaConsumer(inputCode);
        var layoutType = assembly.GetType("TestNamespace.Layout", throwOnError: true)!;
        var hostType = assembly.GetType("TestNamespace.Host", throwOnError: true)!;
        var otherHostType = assembly.GetType("TestNamespace.OtherHost", throwOnError: true)!;
        var property = (global::Avalonia.AvaloniaProperty)layoutType.GetField("ColumnProperty")!.GetValue(obj: null)!;

        // TargetType is THost of RegisterAttached<TOwner, THost, TValue>.
        Assert.True(global::Avalonia.AvaloniaPropertyRegistry.Instance.IsRegistered(hostType, property));
        Assert.False(global::Avalonia.AvaloniaPropertyRegistry.Instance.IsRegistered(otherHostType, property));
        Assert.True(property.Inherits);
        Assert.Equal(global::Avalonia.Data.BindingMode.TwoWay, property.GetMetadata(hostType).DefaultBindingMode);

        // TargetType and ElementParameterName shape the accessors.
        var getter = layoutType.GetMethod("GetColumn")!;
        var setter = layoutType.GetMethod("SetColumn")!;
        Assert.Equal(hostType, getter.GetParameters()[0].ParameterType);
        Assert.Equal("host", getter.GetParameters()[0].Name);

        var host = Activator.CreateInstance(hostType)!;
        setter.Invoke(obj: null, [host, 3]);
        Assert.Equal(3, getter.Invoke(obj: null, [host]));

        // NullElementHandling.ThrowArgumentNullException rejects a null element.
        var exception = Assert.Throws<TargetInvocationException>(() => setter.Invoke(obj: null, [null, 3]));
        var argumentNullException = Assert.IsType<ArgumentNullException>(exception.InnerException);
        Assert.Equal("host", argumentNullException.ParamName);
    }

    private static string CreateGaugeInput(string classStart)
        => $$"""
             using Atc.XamlToolkit.Controls.Attributes;
             using Avalonia;
             using Avalonia.Data;

             namespace TestNamespace;

             {{classStart}}
             {{GaugeMembers}}
             """;
}