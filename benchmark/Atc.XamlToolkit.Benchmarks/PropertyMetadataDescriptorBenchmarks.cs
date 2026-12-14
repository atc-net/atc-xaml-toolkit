namespace Atc.XamlToolkit.Benchmarks;

/// <summary>
/// Reading the property metadata of a type with <see cref="PropertyMetadataDescriptor"/>, as a property
/// grid does each time it shows an object, against a cache per type that returns copies (the descriptors
/// are mutable, so a cache cannot hand out the instances it keeps).
/// </summary>
[MemoryDiagnoser]
public class PropertyMetadataDescriptorBenchmarks
{
    private static readonly ConcurrentDictionary<Type, PropertyMetadataInfo[]> Cache = new();

    [Benchmark(Baseline = true)]
    public IReadOnlyList<PropertyMetadataInfo> GetDescriptors()
        => PropertyMetadataDescriptor.GetDescriptors(typeof(MetadataItem));

    [Benchmark]
    public IReadOnlyList<(string GroupName, IReadOnlyList<PropertyMetadataInfo> Properties)> GetGroupedDescriptors()
        => PropertyMetadataDescriptor.GetGroupedDescriptors(typeof(MetadataItem));

    [Benchmark]
    public IReadOnlyList<PropertyMetadataInfo> GetDescriptorsFromACacheOfCopies()
    {
        var cached = Cache.GetOrAdd(
            typeof(MetadataItem),
            static type => [.. PropertyMetadataDescriptor.GetDescriptors(type)]);

        var copies = new PropertyMetadataInfo[cached.Length];

        for (var i = 0; i < cached.Length; i++)
        {
            var info = cached[i];
            copies[i] = new PropertyMetadataInfo(info.PropertyName, info.DisplayName, info.PropertyType)
            {
                GroupName = info.GroupName,
                Description = info.Description,
                Order = info.Order,
                IsReadOnly = info.IsReadOnly,
                RangeMinimum = info.RangeMinimum,
                RangeMaximum = info.RangeMaximum,
                RangeStep = info.RangeStep,
                EditorHint = info.EditorHint,
            };
        }

        return copies;
    }
}