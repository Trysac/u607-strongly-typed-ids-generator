using System.Globalization;
using System.Reflection;
using FsCheck.Xunit;

namespace Trysac.StronglyTypedIdsGenerator.Tests;

/// <summary>Property tests of the generated parsing and JSON code against plain .NET formatting.</summary>
public sealed class IdPropertiesTests
{
    private const string Source = Harness.Usings + """
using System.Text.Json;
[StronglyTypedId(Backing.Int64)] public readonly partial struct CountId;
[StronglyTypedId] public readonly partial struct OrderId;
public static class Probe
{
    public static string RoundTrip(long n)
    {
        var id = CountId.Parse(new CountId(n).ToString());
        var json = JsonSerializer.Serialize(id);
        return JsonSerializer.Deserialize<CountId>(json) == id ? json : "mismatch";
    }

    public static string GuidRoundTrip(Guid g)
    {
        var id = OrderId.Parse(new OrderId(g).ToString());
        var json = JsonSerializer.Serialize(id);
        return JsonSerializer.Deserialize<OrderId>(json) == id ? json : "mismatch";
    }
}
""";

    private static readonly Assembly Compiled = Harness.Assemble(Source);

    [Property(MaxTest = 50)]
    public bool Int64RoundTripsThroughTextAndJson(long n) =>
        Harness.Call(Compiled, "RoundTrip", n) == n.ToString(CultureInfo.InvariantCulture);

    [Property(MaxTest = 50)]
    public bool GuidRoundTripsThroughTextAndJson(Guid g) =>
        Harness.Call(Compiled, "GuidRoundTrip", g) == '"' + g.ToString("D", CultureInfo.InvariantCulture) + '"';
}
