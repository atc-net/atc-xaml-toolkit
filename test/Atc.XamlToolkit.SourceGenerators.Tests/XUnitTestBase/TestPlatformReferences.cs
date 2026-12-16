namespace Atc.XamlToolkit.SourceGenerators.Tests.XUnitTestBase;

/// <summary>
/// The references and global usings of a generator test compilation, so that the toolkit's attributes
/// resolve as they do in a consumer's build: the core package, and the attributes of the platform package.
/// </summary>
/// <remarks>
/// The platform is the one the input selects with a stub of the platform's types (a <c>Microsoft.UI.Xaml</c>
/// or an <c>Avalonia</c> namespace); without one it is WPF, as for the generator. The WPF and WinUI packages
/// need Windows, so their attribute sources are compiled in memory; the Avalonia package is referenced as it is.
/// </remarks>
internal static class TestPlatformReferences
{
    /// <summary>
    /// The path of the syntax tree that holds the global usings. It is the last tree of the compilation.
    /// </summary>
    public const string GlobalUsingsPath = "GlobalUsings.cs";

    /// <summary>
    /// The SDK's implicit usings without System.Net.Http, which no test needs, and without System.IO, which
    /// GlobalUsings adds for WinUI and Avalonia only: the WPF SDK removes it, as its Path would clash with WPF's.
    /// </summary>
    private const string ConsumerGlobalUsings =
        """
        global using System;
        global using System.Collections.Generic;
        global using System.Linq;
        global using System.Threading;
        global using System.Threading.Tasks;
        global using Atc.XamlToolkit;
        global using Atc.XamlToolkit.Command;
        global using Atc.XamlToolkit.Controls.Attributes;
        global using Atc.XamlToolkit.Mvvm;
        """;

    /// <summary>
    /// The platform types the WPF attributes use, with the values WPF gives them.
    /// </summary>
    private const string WpfStubs =
        """
        namespace System.Windows
        {
            [System.Flags]
            public enum FrameworkPropertyMetadataOptions
            {
                None = 0,
                AffectsMeasure = 1,
                AffectsArrange = 2,
                AffectsParentMeasure = 4,
                AffectsParentArrange = 8,
                AffectsRender = 16,
                Inherits = 32,
                OverridesInheritanceBehavior = 64,
                NotDataBindable = 128,
                BindsTwoWayByDefault = 256,
                Journal = 1024,
                SubPropertiesDoNotAffectRender = 2048,
            }

            public enum RoutingStrategy
            {
                Tunnel = 0,
                Bubble = 1,
                Direct = 2,
            }

            public class RoutedEventArgs : System.EventArgs { }

            public delegate void RoutedEventHandler(object sender, RoutedEventArgs e);

            public class RoutedPropertyChangedEventArgs<T> : RoutedEventArgs { }

            public delegate void RoutedPropertyChangedEventHandler<T>(object sender, RoutedPropertyChangedEventArgs<T> e);
        }

        namespace System.Windows.Data
        {
            public enum UpdateSourceTrigger
            {
                Default = 0,
                PropertyChanged = 1,
                LostFocus = 2,
                Explicit = 3,
            }
        }
        """;

    /// <summary>
    /// The command types a platform package declares; without them the generator reports AtcXamlToolkit0026.
    /// </summary>
    private const string CommandStubs =
        """
        namespace Atc.XamlToolkit.Command
        {
            public class RelayCommand { }

            public class RelayCommand<T> { }

            public class RelayCommandAsync { }

            public class RelayCommandAsync<T> { }
        }
        """;

    private const string PlatformAttributesGlobalUsings =
        """
        global using System;
        global using System.Collections.Generic;
        global using System.ComponentModel;
        global using System.Diagnostics;
        global using System.Diagnostics.CodeAnalysis;
        """;

    private static readonly Lazy<MetadataReference[]> FrameworkReferences = new(CreateFrameworkReferences);

    private static readonly Lazy<MetadataReference> CoreReference = new(
        () => MetadataReference.CreateFromFile(Path.Combine(AppContext.BaseDirectory, "Atc.XamlToolkit.dll")));

    /// <summary>
    /// The core package depends on the Atc package, so a consumer has it too.
    /// </summary>
    private static readonly Lazy<MetadataReference> AtcReference = new(
        () => MetadataReference.CreateFromFile(Path.Combine(AppContext.BaseDirectory, "Atc.dll")));

    private static readonly Lazy<MetadataReference> WpfReference = new(
        () => CreatePlatformAttributesReference(
            "Atc.XamlToolkit.Wpf",
            "PlatformAttributes.Wpf.",
            WpfStubs,
            "global using System.Windows;\r\nglobal using System.Windows.Data;"));

    private static readonly Lazy<MetadataReference> WinUIReference = new(
        () => CreatePlatformAttributesReference(
            "Atc.XamlToolkit.WinUI",
            "PlatformAttributes.WinUI.",
            stubs: string.Empty,
            globalUsings: string.Empty));

    private static readonly Lazy<MetadataReference> AvaloniaReference = new(
        () => MetadataReference.CreateFromFile(Path.Combine(AppContext.BaseDirectory, "Atc.XamlToolkit.Avalonia.dll")));

    /// <summary>
    /// Gets the platform the input selects: WinUI or Avalonia when it declares a stub of that platform's
    /// types, else WPF.
    /// </summary>
    /// <param name="sources">The source files of the compilation.</param>
    /// <returns>The platform.</returns>
    public static TestPlatform Detect(IReadOnlyCollection<string> sources)
    {
        if (sources.Any(x => x.Contains("namespace Microsoft.UI.Xaml", StringComparison.Ordinal)))
        {
            return TestPlatform.WinUI;
        }

        return sources.Any(x => x.Contains("namespace Avalonia", StringComparison.Ordinal))
            ? TestPlatform.Avalonia
            : TestPlatform.Wpf;
    }

    /// <summary>
    /// Gets the references of a compilation for the platform: the framework, the core package with its
    /// dependency, and the platform package's attributes.
    /// </summary>
    /// <param name="platform">The platform.</param>
    /// <returns>The references.</returns>
    public static IEnumerable<MetadataReference> For(TestPlatform platform)
        => FrameworkReferences.Value
            .Append(CoreReference.Value)
            .Append(AtcReference.Value)
            .Append(platform switch
            {
                TestPlatform.WinUI => WinUIReference.Value,
                TestPlatform.Avalonia => AvaloniaReference.Value,
                _ => WpfReference.Value,
            });

    /// <summary>
    /// Gets the global usings of a consumer project of the platform: the SDK's implicit usings for the
    /// platform, and the toolkit's namespaces, as the samples have them.
    /// </summary>
    /// <param name="platform">The platform.</param>
    /// <returns>The text of the global usings file.</returns>
    public static string GlobalUsings(TestPlatform platform)
        => ConsumerGlobalUsings + (platform == TestPlatform.Wpf
            ? "\r\nglobal using System.Windows;"
            : "\r\nglobal using System.IO;");

    private static MetadataReference[] CreateFrameworkReferences()
        => ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path =>
            {
                var fileName = Path.GetFileName(path);
                return fileName.StartsWith("System.", StringComparison.Ordinal)
                       || fileName is "mscorlib.dll" or "netstandard.dll";
            })
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToArray();

    private static MetadataReference CreatePlatformAttributesReference(
        string assemblyName,
        string resourcePrefix,
        string stubs,
        string globalUsings)
    {
        var assembly = typeof(TestPlatformReferences).Assembly;
        var sources = assembly
            .GetManifestResourceNames()
            .Where(x => x.StartsWith(resourcePrefix, StringComparison.Ordinal))
            .Select(x =>
            {
                using var stream = assembly.GetManifestResourceStream(x)!;
                using var reader = new StreamReader(stream);
                return CSharpSyntaxTree.ParseText(reader.ReadToEnd(), path: x);
            })
            .ToList();

        if (sources.Count == 0)
        {
            Assert.Fail($"No embedded attribute sources start with '{resourcePrefix}'.");
        }

        sources.Add(CSharpSyntaxTree.ParseText(PlatformAttributesGlobalUsings + "\r\n" + globalUsings, path: "GlobalUsings.cs"));
        sources.Add(CSharpSyntaxTree.ParseText(CommandStubs, path: "CommandStubs.cs"));

        if (stubs.Length > 0)
        {
            sources.Add(CSharpSyntaxTree.ParseText(stubs, path: "PlatformStubs.cs"));
        }

        var compilation = CSharpCompilation.Create(
            assemblyName,
            sources,
            FrameworkReferences.Value.Append(CoreReference.Value),
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));

        using var output = new MemoryStream();
        var emitResult = compilation.Emit(output);
        if (!emitResult.Success)
        {
            Assert.Fail(
                $"The {assemblyName} attributes do not compile:{Environment.NewLine}" +
                string.Join(Environment.NewLine, emitResult.Diagnostics.Where(x => x.Severity == DiagnosticSeverity.Error)));
        }

        return MetadataReference.CreateFromImage(output.ToArray());
    }
}