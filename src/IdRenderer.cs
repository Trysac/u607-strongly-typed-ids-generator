using System.Text;

namespace Trysac.StronglyTypedIdsGenerator;

/// <summary>Renders the C# source of one strongly typed id from its model.</summary>
internal static class IdRenderer
{
    private const string JsonAttribute = "[global::System.Text.Json.Serialization.JsonConverter(typeof(__ID__.__ID__JsonConverter))]";

    private const string Template = """
__JSONATTR__
partial struct __ID__ : global::System.IEquatable<__ID__>, global::System.IComparable<__ID__>, global::System.IParsable<__ID__>
{
    private readonly __FIELD__ _value;

    /// <summary>Creates the id from its underlying value.</summary>
    /// <param name="value">The underlying value.</param>
    public __ID__(__T__ value)
    {
__CHECK__
        _value = value;
    }

    /// <summary>Gets the underlying value.</summary>
    public __T__ Value => __VALUE__;

    /// <summary>Gets the id over the default underlying value.</summary>
    public static readonly __ID__ Empty = default;
__NEW__
__EF__
    /// <summary>Compares two ids by their underlying values.</summary>
    public bool Equals(__ID__ other) => __EQUALS__;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is __ID__ other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => __HASH__;

    /// <summary>Orders two ids by their underlying values.</summary>
    public int CompareTo(__ID__ other) => __COMPARE__;

    /// <summary>Tests two ids for equality.</summary>
    public static bool operator ==(__ID__ left, __ID__ right) => left.Equals(right);

    /// <summary>Tests two ids for inequality.</summary>
    public static bool operator !=(__ID__ left, __ID__ right) => !left.Equals(right);

    /// <inheritdoc/>
    public override string ToString() => __TEXT__;

    /// <summary>Parses an id; throws FormatException when the text is not valid.</summary>
    /// <param name="s">The text to parse.</param>
    /// <returns>The parsed id.</returns>
    public static __ID__ Parse(string s) => Parse(s, null);

    /// <summary>Parses an id; throws FormatException when the text is not valid.</summary>
    /// <param name="s">The text to parse.</param>
    /// <param name="provider">Ignored: parsing is culture independent.</param>
    /// <returns>The parsed id.</returns>
    public static __ID__ Parse(string s, global::System.IFormatProvider? provider)
    {
        global::System.ArgumentNullException.ThrowIfNull(s);
        if (TryParse(s, provider, out var result))
        {
            return result;
        }

        throw new global::System.FormatException("The value is not a valid __ID__.");
    }

    /// <summary>Tries to parse an id.</summary>
    /// <param name="s">The text to parse.</param>
    /// <param name="result">The parsed id, or the default id.</param>
    /// <returns>True when the text is valid.</returns>
    public static bool TryParse([global::System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? s, out __ID__ result) => TryParse(s, null, out result);

    /// <summary>Tries to parse an id.</summary>
    /// <param name="s">The text to parse.</param>
    /// <param name="provider">Ignored: parsing is culture independent.</param>
    /// <param name="result">The parsed id, or the default id.</param>
    /// <returns>True when the text is valid.</returns>
    public static bool TryParse([global::System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? s, global::System.IFormatProvider? provider, out __ID__ result)
    {
__TRYPARSE__
    }

    /// <summary>Reads and writes the id as its plain underlying value.</summary>
    public sealed class __ID__JsonConverter : global::System.Text.Json.Serialization.JsonConverter<__ID__>
    {
        /// <inheritdoc/>
        public override __ID__ Read(ref global::System.Text.Json.Utf8JsonReader reader, global::System.Type typeToConvert, global::System.Text.Json.JsonSerializerOptions options)
        {
__READ__
        }

        /// <inheritdoc/>
        public override void Write(global::System.Text.Json.Utf8JsonWriter writer, __ID__ value, global::System.Text.Json.JsonSerializerOptions options)
        {
__WRITE__
        }

        /// <inheritdoc/>
        public override __ID__ ReadAsPropertyName(ref global::System.Text.Json.Utf8JsonReader reader, global::System.Type typeToConvert, global::System.Text.Json.JsonSerializerOptions options)
        {
            if (reader.TokenType == global::System.Text.Json.JsonTokenType.PropertyName && __ID__.TryParse(reader.GetString(), out var key))
            {
                return key;
            }

            throw new global::System.Text.Json.JsonException("The property name is not a valid __ID__.");
        }

        /// <inheritdoc/>
        public override void WriteAsPropertyName(global::System.Text.Json.Utf8JsonWriter writer, __ID__ value, global::System.Text.Json.JsonSerializerOptions options)
        {
            writer.WritePropertyName(value.ToString());
        }
    }
}
""";

    private const string NewMethod = """

    /// <summary>Creates an id over a new random Guid.</summary>
    public static __ID__ New() => new __ID__(global::System.Guid.NewGuid());
""";

    private const string EfMember = """

    /// <summary>Gets the EF Core value converter between the id and its underlying value.</summary>
    public static readonly global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<__ID__, __T__> EfValueConverter =
        new global::Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<__ID__, __T__>(id => id.Value, value => new __ID__(value));

""";

    private const string GuidTryParse = """
        if (global::System.Guid.TryParseExact(s, "D", out var parsed))
        {
            result = new __ID__(parsed);
            return true;
        }

        result = default;
        return false;
""";

    private const string NumberTryParse = """
        if (s is not null && !s.StartsWith('+') && __T__.TryParse(s, global::System.Globalization.NumberStyles.AllowLeadingSign, global::System.Globalization.CultureInfo.InvariantCulture, out var parsed))
        {
            result = new __ID__(parsed);
            return true;
        }

        result = default;
        return false;
""";

    private const string StringTryParse = """
        if (s is not null)
        {
            result = new __ID__(s);
            return true;
        }

        result = default;
        return false;
""";

    private const string GuidRead = """
            if (reader.TokenType == global::System.Text.Json.JsonTokenType.String && reader.TryGetGuid(out var value))
            {
                return new __ID__(value);
            }

            throw new global::System.Text.Json.JsonException("Expected a Guid string for __ID__.");
""";

    private const string NumberRead = """
            if (reader.TokenType == global::System.Text.Json.JsonTokenType.Number && reader.__TRYGET__(out var value))
            {
                return new __ID__(value);
            }

            throw new global::System.Text.Json.JsonException("Expected a number for __ID__.");
""";

    private const string StringRead = """
            if (reader.TokenType == global::System.Text.Json.JsonTokenType.String && reader.GetString() is { } value)
            {
                return new __ID__(value);
            }

            throw new global::System.Text.Json.JsonException("Expected a string for __ID__.");
""";

    internal static string Render(IdModel model)
    {
        var builder = new StringBuilder();
        builder.Append("// <auto-generated/>\n#nullable enable\n\n");
        if (model.Namespace is not null)
        {
            builder.Append("namespace ").Append(model.Namespace).Append("\n{\n");
        }

        var containers = model.Containers.Length == 0 ? Array.Empty<string>() : model.Containers.Split('\n');
        foreach (var header in containers)
        {
            builder.Append(header).Append("\n{\n");
        }

        builder.Append(Body(model));
        for (var i = 0; i < containers.Length; i++)
        {
            builder.Append("}\n");
        }

        if (model.Namespace is not null)
        {
            builder.Append("}\n");
        }

        return builder.ToString();
    }

    private static string Body(IdModel model)
    {
        var backing = model.Backing;
        var isString = backing == Backing.String;
        return Template
            .Replace("__JSONATTR__", model.EmitJsonAttribute ? JsonAttribute : string.Empty, StringComparison.Ordinal)
            .Replace("__FIELD__", isString ? "string?" : "__T__", StringComparison.Ordinal)
            .Replace("__CHECK__", isString ? "        global::System.ArgumentNullException.ThrowIfNull(value);" : string.Empty, StringComparison.Ordinal)
            .Replace("__VALUE__", isString ? "_value ?? string.Empty" : "_value", StringComparison.Ordinal)
            .Replace("__NEW__", backing == Backing.Guid ? NewMethod : string.Empty, StringComparison.Ordinal)
            .Replace("__EF__", model.EfConverter ? EfMember : string.Empty, StringComparison.Ordinal)
            .Replace("__EQUALS__", isString ? "string.Equals(Value, other.Value, global::System.StringComparison.Ordinal)" : "Value.Equals(other.Value)", StringComparison.Ordinal)
            .Replace("__HASH__", isString ? "global::System.StringComparer.Ordinal.GetHashCode(Value)" : "Value.GetHashCode()", StringComparison.Ordinal)
            .Replace("__COMPARE__", isString ? "string.CompareOrdinal(Value, other.Value)" : "Value.CompareTo(other.Value)", StringComparison.Ordinal)
            .Replace("__TEXT__", TextExpression(backing), StringComparison.Ordinal)
            .Replace("__TRYPARSE__", TryParseBody(backing), StringComparison.Ordinal)
            .Replace("__READ__", ReadBody(backing), StringComparison.Ordinal)
            .Replace("__WRITE__", WriteBody(backing), StringComparison.Ordinal)
            .Replace("__ID__", model.Name, StringComparison.Ordinal)
            .Replace("__T__", UnderlyingType(backing), StringComparison.Ordinal);
    }

    private static string UnderlyingType(Backing backing) => backing switch
    {
        Backing.Int64 => "long",
        Backing.Int32 => "int",
        Backing.String => "string",
        _ => "global::System.Guid",
    };

    private static string TextExpression(Backing backing) => backing switch
    {
        Backing.Int64 or Backing.Int32 => "Value.ToString(global::System.Globalization.CultureInfo.InvariantCulture)",
        Backing.String => "Value",
        _ => "Value.ToString(\"D\", global::System.Globalization.CultureInfo.InvariantCulture)",
    };

    private static string TryParseBody(Backing backing) => backing switch
    {
        Backing.Int64 or Backing.Int32 => NumberTryParse,
        Backing.String => StringTryParse,
        _ => GuidTryParse,
    };

    private static string ReadBody(Backing backing) => backing switch
    {
        Backing.Int64 => NumberRead.Replace("__TRYGET__", "TryGetInt64", StringComparison.Ordinal),
        Backing.Int32 => NumberRead.Replace("__TRYGET__", "TryGetInt32", StringComparison.Ordinal),
        Backing.String => StringRead,
        _ => GuidRead,
    };

    private static string WriteBody(Backing backing) => backing switch
    {
        Backing.Int64 or Backing.Int32 => "            writer.WriteNumberValue(value.Value);",
        _ => "            writer.WriteStringValue(value.Value);",
    };
}
