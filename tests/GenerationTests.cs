using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Trysac.StronglyTypedIdsGenerator.Tests;

/// <summary>Generation, diagnostics and incrementality, checked with the real compiler.</summary>
public sealed class GenerationTests
{
    private const string GuidId = Harness.Usings + "[StronglyTypedId] public readonly partial struct OrderId;";

    private const string Layouts = Harness.Usings + """
namespace Shop.Orders
{
    public partial class Outer
    {
        public partial struct Inner
        {
            [StronglyTypedId(Backing.Int32)] public readonly partial struct NestedId;
        }
    }

    public partial record Recorded
    {
        [StronglyTypedId(Backing.Int64)] public readonly partial struct InRecordId;
    }

    public partial record struct RecordStruct
    {
        [StronglyTypedId(Backing.String)] public readonly partial struct InRecordStructId;
    }

    public partial interface IHolder
    {
        [StronglyTypedId] public readonly partial struct InInterfaceId;
    }

    public partial class Box<T>
    {
        [StronglyTypedId] public readonly partial struct InBoxId;
    }
}

[StronglyTypedId(Backing.String)] public readonly partial struct GlobalId;
[StronglyTypedId] public readonly partial struct GlobalGuidId;
""";

    [Fact]
    public void GuidIdCompilesWithoutWarnings()
    {
        var built = Harness.Build(GuidId);
        Assert.Empty(Harness.Problems(built));
        Assert.Equal(2, built.Run.GeneratedTrees.Length);
    }

    [Fact]
    public void NestedNamespacedAndGlobalTypesCompileWithoutWarnings()
    {
        var built = Harness.Build(Layouts);
        Assert.Empty(Harness.Problems(built));
        Assert.Equal(8, built.Run.GeneratedTrees.Length);
    }

    [Fact]
    public void LayoutsCompileUnderTreatWarningsAsErrors()
    {
        var built = Harness.Build(Layouts);
        Assert.True(Harness.Problems(built).Count == 0, "TreatWarningsAsErrors: no warnings expected");
    }

    [Fact]
    public void NonPartialTypeGivesSti001OnItsNameAndGeneratesNothing()
    {
        const string source = Harness.Usings + "[StronglyTypedId] public readonly struct OrderId;";
        var built = Harness.Build(source);
        var diagnostic = Assert.Single(built.Run.Diagnostics);
        Assert.Equal("STI001", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        var span = diagnostic.Location.SourceSpan;
        Assert.Equal("OrderId", source.Substring(span.Start, span.Length));
        Assert.Single(built.Run.GeneratedTrees);
    }

    [Fact]
    public void NonPartialContainingTypeGivesSti001()
    {
        const string source = Harness.Usings + "public class Outer { [StronglyTypedId] public partial struct OrderId; }";
        var built = Harness.Build(source, strict: false);
        Assert.Equal("STI001", Assert.Single(built.Run.Diagnostics).Id);
        Assert.Single(built.Run.GeneratedTrees);
    }

    [Fact]
    public void EfCoreWithoutAReferenceGivesSti002AndStillGeneratesTheType()
    {
        const string source = Harness.Usings + "[StronglyTypedId(EfCore = true)] public readonly partial struct OrderId;";
        var built = Harness.Build(source);
        Assert.Equal("STI002", Assert.Single(built.Run.Diagnostics).Id);
        Assert.Empty(Harness.ErrorIds(built.Output));
        Assert.DoesNotContain(built.Run.GeneratedTrees, tree => tree.ToString().Contains("EfValueConverter", StringComparison.Ordinal));
    }

    [Fact]
    public void EfCoreWithAReferenceGeneratesTheConverter()
    {
        const string source = Harness.Usings + "[StronglyTypedId(EfCore = true)] public readonly partial struct OrderId;";
        var built = Harness.Build(source, withEf: true, strict: false);
        Assert.Empty(built.Run.Diagnostics);
        Assert.Empty(Harness.ErrorIds(built.Output));
        Assert.Contains(built.Run.GeneratedTrees, tree => tree.ToString().Contains("EfValueConverter", StringComparison.Ordinal));
    }

    [Fact]
    public void GenericStructsAreIgnored()
    {
        const string source = Harness.Usings + "[StronglyTypedId] public readonly partial struct Wrapped<T>;";
        var built = Harness.Build(source, strict: false);
        Assert.Empty(built.Run.Diagnostics);
        Assert.Single(built.Run.GeneratedTrees);
    }

    [Fact]
    public void AnUndefinedBackingFallsBackToGuid()
    {
        const string source = Harness.Usings + "[StronglyTypedId((Backing)9)] public readonly partial struct OrderId;";
        var built = Harness.Build(source, strict: false);
        Assert.Contains(built.Run.GeneratedTrees, tree => tree.ToString().Contains("New()", StringComparison.Ordinal));
    }

    [Fact]
    public void AnUnrelatedEditLeavesTheOutputCachedOrUnchanged()
    {
        var compilation = Harness.Compile(GuidId);
        var driver = Harness.NewDriver().RunGenerators(compilation);
        var edited = compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText("public sealed class Unrelated { }", Harness.ParseOptions, "Other.cs"));
        driver = driver.RunGenerators(edited);

        var steps = driver.GetRunResult().Results[0].TrackedSteps[StronglyTypedIdGenerator.TrackingName];
        var reasons = steps.SelectMany(step => step.Outputs).Select(output => output.Reason).ToList();
        Assert.NotEmpty(reasons);
        Assert.All(reasons, reason => Assert.True(reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged));
    }

    [Fact]
    public void EditingTheIdItselfRerunsTheStep()
    {
        var compilation = Harness.Compile(GuidId);
        var driver = Harness.NewDriver().RunGenerators(compilation);
        var changed = compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees[0],
            CSharpSyntaxTree.ParseText(Harness.Usings + "[StronglyTypedId(Backing.Int64)] public readonly partial struct OrderId;", Harness.ParseOptions, "Test.cs"));
        driver = driver.RunGenerators(changed);

        var steps = driver.GetRunResult().Results[0].TrackedSteps[StronglyTypedIdGenerator.TrackingName];
        var reasons = steps.SelectMany(step => step.Outputs).Select(output => output.Reason).ToList();
        Assert.Contains(reasons, reason => reason is IncrementalStepRunReason.Modified or IncrementalStepRunReason.New);
    }

    [Fact]
    public void DifferentIdTypesCannotBeCompared()
    {
        const string source = Harness.Usings + """
[StronglyTypedId] public readonly partial struct OrderId;
[StronglyTypedId] public readonly partial struct CustomerId;
public static class Probe
{
    public static bool Same(Guid a) => new OrderId(a) == new CustomerId(a);
}
""";
        var built = Harness.Build(source, strict: false);
        Assert.Contains("CS0019", Harness.ErrorIds(built.Output));
    }

    [Fact]
    public void EmittedBackingEnumMatchesThePublicOne()
    {
        const string source = Harness.Usings + """
using System.Linq;
public static class Probe
{
    public static string Run() => string.Join(",", Enum.GetValues<Backing>().Select(v => v.ToString() + "=" + (int)v));
}
""";
        var assembly = Harness.Assemble(source);
        var expected = string.Join(",", Enum.GetValues<Backing>().Select(v => v.ToString() + "=" + ((int)v).ToString(System.Globalization.CultureInfo.InvariantCulture)));
        Assert.Equal(expected, Harness.Call(assembly, "Run"));
    }

    [Fact]
    public void DescriptorsUseStableIds()
    {
        Assert.Equal("STI001", StronglyTypedIdGenerator.NotPartial.Id);
        Assert.Equal("STI002", StronglyTypedIdGenerator.EfCoreMissing.Id);
        Assert.Equal(StronglyTypedIdGenerator.NotPartialId, StronglyTypedIdGenerator.NotPartial.Id);
        Assert.Equal(StronglyTypedIdGenerator.EfCoreMissingId, StronglyTypedIdGenerator.EfCoreMissing.Id);
    }
}
