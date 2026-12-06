using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;
using MicroEngine;

namespace MicroEngine.Definitions;

internal static class NumericsJson
{
    internal static void ReadFloats(ref Utf8JsonReader reader, scoped Span<float> into, int minimum, string type)
    {
        if (reader.TokenType != JsonTokenType.StartArray) throw new JsonException($"A {type} is an array of numbers.");
        int count = 0;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            if (count == into.Length) throw new JsonException($"A {type} has at most {into.Length} numbers.");
            into[count++] = reader.GetSingle();
        }
        if (count < minimum) throw new JsonException($"A {type} has at least {minimum} numbers.");
    }

    internal static void WriteFloats(Utf8JsonWriter writer, ReadOnlySpan<float> values)
    {
        writer.WriteStartArray();
        foreach (float value in values) writer.WriteNumberValue(value);
        writer.WriteEndArray();
    }
}

/// <summary>
/// Converters that write <see cref="Vector2"/>, <see cref="Vector3"/> and <see cref="Quaternion"/> as arrays
/// (<c>[x, y]</c>, <c>[x, y, z]</c>, <c>[x, y, z, w]</c>), the form scene files use. System.Text.Json ignores the
/// fields of these types by default, so a component record with a vector names them in its
/// <c>JsonSerializerContext</c>:
/// <code>
/// [JsonSourceGenerationOptions(Converters = [typeof(Vector2JsonConverter), typeof(Vector3JsonConverter)])]
/// [JsonSerializable(typeof(EnemyData))]
/// partial class LevelTypes : JsonSerializerContext;
/// </code>
/// Floats are written in their shortest exact form, so a value reads back bit for bit. This one reads and writes
/// <see cref="Vector2"/> as <c>[x, y]</c>.
/// </summary>
public sealed class Vector2JsonConverter : JsonConverter<Vector2>
{
    /// <inheritdoc/>
    public override Vector2 Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        Span<float> v = stackalloc float[2];
        NumericsJson.ReadFloats(ref reader, v, 2, "Vector2");
        return new Vector2(v[0], v[1]);
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, Vector2 value, JsonSerializerOptions options) =>
        NumericsJson.WriteFloats(writer, [value.X, value.Y]);
}

/// <summary>Reads and writes <see cref="Vector3"/> as <c>[x, y, z]</c>; reading also accepts <c>[x, y]</c> (Z is 0).</summary>
public sealed class Vector3JsonConverter : JsonConverter<Vector3>
{
    /// <inheritdoc/>
    public override Vector3 Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        Span<float> v = stackalloc float[3];
        NumericsJson.ReadFloats(ref reader, v, 2, "Vector3");
        return new Vector3(v[0], v[1], v[2]);
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, Vector3 value, JsonSerializerOptions options) =>
        NumericsJson.WriteFloats(writer, [value.X, value.Y, value.Z]);
}

/// <summary>Reads and writes <see cref="Quaternion"/> as <c>[x, y, z, w]</c>.</summary>
public sealed class QuaternionJsonConverter : JsonConverter<Quaternion>
{
    /// <inheritdoc/>
    public override Quaternion Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        Span<float> v = stackalloc float[4];
        NumericsJson.ReadFloats(ref reader, v, 4, "Quaternion");
        return new Quaternion(v[0], v[1], v[2], v[3]);
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, Quaternion value, JsonSerializerOptions options) =>
        NumericsJson.WriteFloats(writer, [value.X, value.Y, value.Z, value.W]);
}

/// <summary>
/// Reads and writes <see cref="Color"/> as <c>"#rrggbb"</c> (opaque) or <c>"#rrggbbaa"</c>, the form an editor's color
/// picker and a person write; reading accepts what <see cref="Color.Hex"/> accepts.
/// </summary>
public sealed class ColorJsonConverter : JsonConverter<Color>
{
    /// <inheritdoc/>
    public override Color Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String) throw new JsonException("A color is a string such as \"#ff8800\".");
        try { return Color.Hex(reader.GetString()!); }
        catch (Exception e) when (e is FormatException or ArgumentException) { throw new JsonException(e.Message, e); }
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, Color value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.A == 255 ? $"#{value.R:x2}{value.G:x2}{value.B:x2}" : $"#{value.R:x2}{value.G:x2}{value.B:x2}{value.A:x2}");
}
