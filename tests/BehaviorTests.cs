using Xunit;

namespace Trysac.StronglyTypedIdsGenerator.Tests;

/// <summary>Runs the generated types: the sources are compiled in memory and loaded.</summary>
public sealed class BehaviorTests
{
    [Fact]
    public void GuidIdHasValueNewEmptyEqualityAndToString()
    {
        const string source = Harness.Usings + """
[StronglyTypedId] public readonly partial struct OrderId;
public static class Probe
{
    public static string Run()
    {
        var a = OrderId.New();
        var b = new OrderId(a.Value);
        var checks = new[]
        {
            a.Equals(b), a == b, !(a != b), a != OrderId.Empty, OrderId.Empty.Value == Guid.Empty,
            a.ToString() == a.Value.ToString("D"), a.GetHashCode() == b.GetHashCode(), a.CompareTo(b) == 0,
            a.Equals((object)b), !a.Equals((object)"x"), default(OrderId) == OrderId.Empty, OrderId.New() != a,
        };
        return string.Join(",", checks);
    }
}
""";
        var result = Harness.Call(Harness.Assemble(source), "Run");
        Assert.Equal(string.Join(',', Enumerable.Repeat("True", 12)), result);
    }

    [Fact]
    public void Int64IdHasNoNewMethod()
    {
        const string source = Harness.Usings + """
[StronglyTypedId(Backing.Int64)] public readonly partial struct CountId;
public static class Probe
{
    public static string Run()
    {
        var id = new CountId(42);
        return string.Join("|", id.Value, id.ToString(), typeof(CountId).GetMethod("New") is null, CountId.Empty.Value,
            CountId.Parse("42") == id, CountId.TryParse("abc", out _), CountId.TryParse("7", out var seven) && seven.Value == 7,
            id.CompareTo(new CountId(50)) < 0);
    }
}
""";
        Assert.Equal("42|42|True|0|True|False|True|True", Harness.Call(Harness.Assemble(source), "Run"));
    }

    [Fact]
    public void Int32IdParsesAndRejectsOverflow()
    {
        const string source = Harness.Usings + """
[StronglyTypedId(Backing.Int32)] public readonly partial struct SmallId;
public static class Probe
{
    public static string Run() => string.Join("|", SmallId.Parse("123456").Value, typeof(SmallId).GetMethod("New") is null,
        SmallId.TryParse("3000000000", out _), new SmallId(5).ToString());
}
""";
        Assert.Equal("123456|True|False|5", Harness.Call(Harness.Assemble(source), "Run"));
    }

    [Fact]
    public void StringIdIsOrdinalAndNeverNull()
    {
        const string source = Harness.Usings + """
[StronglyTypedId(Backing.String)] public readonly partial struct NameId;
public static class Probe
{
    private static bool Threw()
    {
        try { _ = new NameId(null!); return false; }
        catch (ArgumentNullException) { return true; }
    }

    public static string Run()
    {
        var a = new NameId("abc");
        return string.Join("|", a.Value, a, a == new NameId("abc"), a == new NameId("ABC"), default(NameId).Value.Length,
            NameId.Empty == default, NameId.Parse("zz").Value, NameId.TryParse(null, out _), Threw(),
            a.CompareTo(new NameId("abd")) < 0, a.GetHashCode() == new NameId("abc").GetHashCode(), typeof(NameId).GetMethod("New") is null);
    }
}
""";
        Assert.Equal("abc|abc|True|False|0|True|zz|False|True|True|True|True", Harness.Call(Harness.Assemble(source), "Run"));
    }

    [Fact]
    public void ParseThrowsFormatExceptionAndTryParseReturnsFalse()
    {
        const string source = Harness.Usings + """
[StronglyTypedId] public readonly partial struct OrderId;
public static class Probe
{
    public static string Run()
    {
        var id = OrderId.New();
        string thrown;
        try { OrderId.Parse("x"); thrown = "none"; } catch (FormatException) { thrown = "FormatException"; }
        string nullThrown;
        try { OrderId.Parse(null!); nullThrown = "none"; } catch (ArgumentNullException) { nullThrown = "ArgumentNullException"; }
        return string.Join("|", thrown, nullThrown, OrderId.TryParse("x", out _), OrderId.TryParse(null, out _),
            OrderId.Parse(id.ToString()) == id, OrderId.TryParse(id.ToString(), null, out var again) && again == id,
            typeof(IParsable<OrderId>).IsAssignableFrom(typeof(OrderId)), OrderId.Parse(id.ToString(), null) == id);
    }
}
""";
        Assert.Equal("FormatException|ArgumentNullException|False|False|True|True|True|True", Harness.Call(Harness.Assemble(source), "Run"));
    }

    [Fact]
    public void Int64JsonWritesThePlainValue()
    {
        const string source = Harness.Usings + """
using System.Collections.Generic;
using System.Text.Json;
[StronglyTypedId(Backing.Int64)] public readonly partial struct ThingId;
public sealed class Holder { public ThingId Id { get; set; } }
public static class Probe
{
    public static string Run()
    {
        var json = JsonSerializer.Serialize(new Holder { Id = new ThingId(7) });
        var back = JsonSerializer.Deserialize<Holder>(json)!;
        var map = new Dictionary<ThingId, string> { [new ThingId(7)] = "seven" };
        var mapJson = JsonSerializer.Serialize(map);
        var mapBack = JsonSerializer.Deserialize<Dictionary<ThingId, string>>(mapJson)!;
        return string.Join("|", json, back.Id.Value, mapJson, mapBack[new ThingId(7)]);
    }
}
""";
        Assert.Equal("""{"Id":7}|7|{"7":"seven"}|seven""", Harness.Call(Harness.Assemble(source), "Run"));
    }

    private const string JsonSource = Harness.Usings + """"
using System.Collections.Generic;
using System.Text.Json;
[StronglyTypedId] public readonly partial struct GuidKey;
[StronglyTypedId(Backing.Int64)] public readonly partial struct LongKey;
[StronglyTypedId(Backing.Int32)] public readonly partial struct IntKey;
[StronglyTypedId(Backing.String)] public readonly partial struct TextKey;
public sealed class Holder
{
    public GuidKey G { get; set; }
    public LongKey L { get; set; }
    public IntKey I { get; set; }
    public TextKey T { get; set; }
}
public static class Probe
{
    public static string Run()
    {
        var holder = new Holder { G = new GuidKey(Guid.Parse("00000000-0000-0000-0000-00000000000a")), L = new LongKey(7), I = new IntKey(3), T = new TextKey("abc") };
        var json = JsonSerializer.Serialize(holder);
        var back = JsonSerializer.Deserialize<Holder>(json)!;
        var keys = JsonSerializer.Serialize(new Dictionary<TextKey, int> { [new TextKey("k")] = 1 });
        var keysBack = JsonSerializer.Deserialize<Dictionary<TextKey, int>>(keys)!;
        var guidKeys = JsonSerializer.Serialize(new Dictionary<GuidKey, int> { [holder.G] = 1 });
        var guidBack = JsonSerializer.Deserialize<Dictionary<GuidKey, int>>(guidKeys)!;
        return string.Join("|", json, back.G == holder.G && back.L == holder.L && back.I == holder.I && back.T == holder.T,
            keys, keysBack[new TextKey("k")], guidKeys, guidBack[holder.G]);
    }

    private static string Try(string json)
    {
        try { JsonSerializer.Deserialize<Holder>(json); return "none"; }
        catch (JsonException) { return "J"; }
    }

    private static string TryKey(string json)
    {
        try { JsonSerializer.Deserialize<Dictionary<GuidKey, int>>(json); return "none"; }
        catch (JsonException) { return "J"; }
    }

    public static string Bad() => string.Join("|", Try("""{"G":5}"""), Try("""{"L":"x"}"""), Try("""{"I":3000000000}"""), Try("""{"T":5}"""), TryKey("""{"x":1}"""));
}
"""";

    [Fact]
    public void JsonRoundTripsEveryBackingAndWorksAsDictionaryKey()
    {
        var assembly = Harness.Assemble(JsonSource);
        var expected = """{"G":"00000000-0000-0000-0000-00000000000a","L":7,"I":3,"T":"abc"}|True|{"k":1}|1|{"00000000-0000-0000-0000-00000000000a":1}|1""";
        Assert.Equal(expected, Harness.Call(assembly, "Run"));
    }

    [Fact]
    public void JsonRejectsTokensOfTheWrongKind()
    {
        Assert.Equal("J|J|J|J|J", Harness.Call(Harness.Assemble(JsonSource), "Bad"));
    }

    [Fact]
    public void EfCoreSavesAndReadsAnEntityByItsIdInSqlite()
    {
        const string source = Harness.Usings + """
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
[StronglyTypedId(EfCore = true)] public readonly partial struct OrderId;
public sealed class Order
{
    public OrderId Id { get; set; }
    public string Name { get; set; } = "";
}
public sealed class ShopContext : DbContext
{
    private readonly SqliteConnection _connection;
    public ShopContext(SqliteConnection connection) { _connection = connection; }
    public DbSet<Order> Orders => Set<Order>();
    protected override void OnConfiguring(DbContextOptionsBuilder options) => options.UseSqlite(_connection);
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(o => o.Id);
            entity.Property(o => o.Id).HasConversion(OrderId.EfValueConverter).ValueGeneratedNever();
        });
    }
}
public static class Probe
{
    public static string Run()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var id = OrderId.New();
        using (var db = new ShopContext(connection))
        {
            db.Database.EnsureCreated();
            db.Orders.Add(new Order { Id = id, Name = "first" });
            db.SaveChanges();
        }

        using (var db = new ShopContext(connection))
        {
            var loaded = db.Orders.Find(id);
            return loaded is null ? "missing" : loaded.Name + ":" + (loaded.Id == id);
        }
    }
}
""";
        Assert.Equal("first:True", Harness.Call(Harness.Assemble(source, withEf: true), "Run"));
    }

    [Fact]
    public void ReadmeExampleRuns()
    {
        const string source = Harness.Usings + """
public static class Probe
{
    public static string Run()
    {
        var order = OrderId.New();
        return (order == OrderId.Parse(order.ToString())).ToString();
    }
}
[StronglyTypedId] public readonly partial struct OrderId;
""";
        Assert.Equal("True", Harness.Call(Harness.Assemble(source), "Run"));
    }
}
