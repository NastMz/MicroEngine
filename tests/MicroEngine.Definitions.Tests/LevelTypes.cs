using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;
using MicroEngine.Definitions;

namespace MicroEngine.Definitions.Tests;

/// <summary>
/// A game's component records: configuration only, no behaviour. Properties with defaults use <c>set</c>: the
/// source generator builds a record with <c>init</c> properties through an object initializer that writes every
/// property, so a default would be lost for a field the file leaves out.
/// </summary>
public sealed record GuardData
{
    public int Health { get; set; } = 3;
    public float Speed { get; set; } = 40;
    public AssetReference Sprite { get; set; }
    public EntityReference Patrol { get; set; }
    public Vector2 Home { get; set; }
}

/// <summary>A record with a constructor and a list, as games write them.</summary>
public sealed record Waypoint(string Label, IReadOnlyList<Vector2> Points);

/// <summary>A component that is attached as it is (no create function).</summary>
public sealed record Tagged
{
    public string Tag { get; set; } = "";
}

/// <summary>The game's source-generated metadata for its records: no reflection at run time.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    Converters = [typeof(Vector2JsonConverter), typeof(Vector3JsonConverter), typeof(QuaternionJsonConverter)])]
[JsonSerializable(typeof(GuardData))]
[JsonSerializable(typeof(Waypoint))]
[JsonSerializable(typeof(Tagged))]
public sealed partial class LevelTypes : JsonSerializerContext;

/// <summary>The behaviour class a guard's data configures: ordinary C#, never in a file.</summary>
public sealed class Guard(GuardData data, object? sprite)
{
    public GuardData Data { get; } = data;
    public object? Sprite { get; } = sprite;
    public float Walked { get; private set; }
    public void Update(float dt) => Walked += Data.Speed * dt;
}

internal static class Types
{
    /// <summary>The registry a game would build once.</summary>
    public static DefinitionTypes Level() => new DefinitionTypes()
        .Add("test.guard", LevelTypes.Default.GuardData,
            create: (context, data) => context.Attach(new Guard(data, context.LoadOrNull<object>(data.Sprite))),
            validate: (data, check) =>
            {
                if (data.Health <= 0) check.Error("health must be positive");
            })
        .Add("test.waypoint", LevelTypes.Default.Waypoint)
        .Add("test.tagged", LevelTypes.Default.Tagged);

    public static JsonSerializerOptions Options => LevelTypes.Default.Options;
}
