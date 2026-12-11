namespace Atc.XamlToolkit.SourceGenerators.Tests.Factories;

public sealed class DiagnosticFactoryTests
{
    private const string HelpLink = "https://github.com/atc-net/atc-xaml-toolkit/blob/main/docs/SourceGenerators/Readme.md#diagnostics";

    public static TheoryData<string> DiagnosticIds
        => new(GetDescriptors().Select(x => x.Id).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal));

    [Fact]
    public void EachDiagnosticId_HasOneDescriptor()
    {
        var descriptors = GetDescriptors();

        descriptors.Select(x => x.Id).Should().OnlyHaveUniqueItems();
    }

    [Theory]
    [MemberData(nameof(DiagnosticIds))]
    public void Descriptor_LinksToTheDiagnosticsTable_AndIsAUsageRule(string id)
    {
        var descriptor = GetDescriptors().First(x => x.Id == id);

        descriptor.HelpLinkUri.Should().Be(HelpLink);
        descriptor.Category.Should().Be("Usage");
    }

    [Fact]
    public void NotifyDataErrorInfoWithoutObservableValidator_IsAnError()
    {
        // The generated setter cannot compile without ValidateProperty, so a warning only delays the error.
        var descriptor = GetDescriptors().First(x => x.Id == "AtcXamlToolkit0009");

        descriptor.DefaultSeverity.Should().Be(DiagnosticSeverity.Error);
    }

    [Fact]
    public void ComputedPropertyCycle_IsAnError()
    {
        // Reading a property in the cycle overflows the stack, so the build stops at the cycle.
        var descriptor = GetDescriptors().First(x => x.Id == "AtcXamlToolkit0008");

        descriptor.DefaultSeverity.Should().Be(DiagnosticSeverity.Error);
    }

    private static List<DiagnosticDescriptor> GetDescriptors()
        => typeof(DiagnosticFactory)
            .GetFields(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static)
            .Where(x => x.FieldType == typeof(DiagnosticDescriptor))
            .Select(x => (DiagnosticDescriptor)x.GetValue(obj: null)!)
            .ToList();
}