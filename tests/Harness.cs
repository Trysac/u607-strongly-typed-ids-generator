using System.Collections.Immutable;
using System.Reflection;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Trysac.StronglyTypedIdsGenerator.Tests;

/// <summary>The outcome of running the generator over one compilation.</summary>
internal sealed record Generated(CSharpCompilation Output, GeneratorDriverRunResult Run);

/// <summary>Helpers that drive the real Roslyn compiler and the generator in memory.</summary>
internal static class Harness
{
    internal const string Usings = "using System;\nusing Trysac.StronglyTypedIdsGenerator;\n";

    internal static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Latest);

    private static readonly List<MetadataReference> AllReferences = LoadReferences(true);
    private static readonly List<MetadataReference> NoEfReferences = LoadReferences(false);

    internal static CSharpCompilation Compile(string source, bool withEf = false, bool strict = true)
    {
        var tree = CSharpSyntaxTree.ParseText(source, ParseOptions, "Test.cs");
        var options = new CSharpCompilationOptions(
            OutputKind.DynamicallyLinkedLibrary,
            nullableContextOptions: NullableContextOptions.Enable,
            generalDiagnosticOption: strict ? ReportDiagnostic.Error : ReportDiagnostic.Default);
        return CSharpCompilation.Create("Probe" + Guid.NewGuid().ToString("N"), [tree], withEf ? AllReferences : NoEfReferences, options);
    }

    internal static GeneratorDriver NewDriver() => CSharpGeneratorDriver.Create(
        generators: ImmutableArray.Create(new StronglyTypedIdGenerator().AsSourceGenerator()),
        additionalTexts: null,
        parseOptions: ParseOptions,
        optionsProvider: null,
        driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));

    internal static Generated Generate(CSharpCompilation compilation)
    {
        var driver = NewDriver().RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);
        return new Generated((CSharpCompilation)output, driver.GetRunResult());
    }

    internal static Generated Build(string source, bool withEf = false, bool strict = true) => Generate(Compile(source, withEf, strict));

    internal static List<string> Problems(Generated built) => built.Run.Diagnostics
        .Concat(built.Output.GetDiagnostics())
        .Where(d => d.Severity >= DiagnosticSeverity.Warning)
        .Select(d => d.ToString())
        .ToList();

    internal static List<string> ErrorIds(Compilation compilation) => compilation.GetDiagnostics()
        .Where(d => d.Severity == DiagnosticSeverity.Error)
        .Select(d => d.Id)
        .ToList();

    internal static Assembly Load(Compilation compilation)
    {
        using var stream = new MemoryStream();
        var result = compilation.Emit(stream);
        Assert.True(result.Success, string.Join(", ", result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString())));
        stream.Position = 0;
        return new AssemblyLoadContext("probe-" + Guid.NewGuid().ToString("N")).LoadFromStream(stream);
    }

    internal static Assembly Assemble(string source, bool withEf = false)
    {
        var built = Build(source, withEf, strict: false);
        Assert.Empty(ErrorIds(built.Output));
        return Load(built.Output);
    }

    internal static string Call(Assembly assembly, string method, params object[] args)
    {
        var type = assembly.GetType("Probe", throwOnError: true)!;
        var info = type.GetMethod(method) ?? throw new InvalidOperationException("Missing probe method " + method);
        return (string)info.Invoke(null, args)!;
    }

    private static List<MetadataReference> LoadReferences(bool withEf)
    {
        var platform = (string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? throw new InvalidOperationException("No trusted platform assemblies.");
        return platform.Split(Path.PathSeparator)
            .Where(path => !Path.GetFileName(path).Equals("Trysac.StronglyTypedIdsGenerator.dll", StringComparison.OrdinalIgnoreCase))
            .Where(path => withEf || !Path.GetFileName(path).StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal))
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToList();
    }
}
