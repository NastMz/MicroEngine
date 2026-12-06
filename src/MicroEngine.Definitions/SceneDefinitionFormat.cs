using System.Buffers;
using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using MicroEngine.Scenes;

namespace MicroEngine.Definitions;

/// <summary>What <see cref="SceneDefinitionFormat.Read"/> found.</summary>
public enum DefinitionReadStatus
{
    /// <summary>Read at the current version.</summary>
    Loaded,
    /// <summary>Read from an earlier version through the registered migration steps.</summary>
    Migrated,
    /// <summary>Written by a later version of the game: not read.</summary>
    TooNew,
    /// <summary>Written in a later format of the engine: not read.</summary>
    UnsupportedFormat,
    /// <summary>A migration step threw: not read.</summary>
    MigrationFailed,
    /// <summary>Not a scene definition, or not valid JSON, or a component that does not fit its type.</summary>
    Corrupt,
}

/// <summary>The outcome of <see cref="SceneDefinitionFormat.Read"/>: the definition when it could be read, and why not otherwise.</summary>
/// <param name="Status">What was found.</param>
/// <param name="Definition">The definition, for <see cref="DefinitionReadStatus.Loaded"/> and <see cref="DefinitionReadStatus.Migrated"/>.</param>
/// <param name="Version">The game version the text was written at (1 when it names none), or 0 when it could not be read.</param>
/// <param name="Error">What went wrong, for the other statuses.</param>
public sealed record DefinitionReadResult(DefinitionReadStatus Status, SceneDefinition? Definition, int Version, string? Error)
{
    /// <summary>True when <see cref="Definition"/> holds the definition.</summary>
    public bool Succeeded => Status is DefinitionReadStatus.Loaded or DefinitionReadStatus.Migrated;
}

/// <summary>
/// The scene definition file (<c>*.scene.json</c>): reads and writes <see cref="SceneDefinition"/>s with the component
/// types of a <see cref="DefinitionTypes"/>, without reflection. A file looks like this:
/// <code>
/// {
///   "format": 1,
///   "@version": 2,
///   "entities": [
///     { "id": "room", "name": "Guard room" },
///     { "id": "guard", "parent": "room", "position": [40, 120], "rotation": 0.5,
///       "components": { "demo.enemy": { "health": 3, "sprite": { "kind": "texture", "path": "enemy.png" } } } },
///     { "id": "crate", "position": [1, 0, -4], "rotation": [0, 0.38268343, 0, 0.9238795], "scale": [2, 2, 2] }
///   ]
/// }
/// </code>
/// <para>
/// <c>"format"</c> is the engine's (<see cref="CurrentFormat"/>); <c>"@version"</c> is the game's, as in saves: a file
/// written at an earlier version goes through the steps registered with <see cref="Migrate"/>, one per version, over
/// the file's JSON before it is read. A planar transform is written in 2D (<c>[x, y]</c>, an angle about Z in radians,
/// <c>[sx, sy]</c>), any other in 3D (<c>[x, y, z]</c>, a quaternion <c>[x, y, z, w]</c>, <c>[sx, sy, sz]</c>), and
/// the identity parts are left out; floats are written in their shortest exact form, so a written definition reads
/// back bit for bit. Components are an object keyed by type name, in order; one whose name no registered type has is
/// kept as an <see cref="UnknownComponent"/> and written back as it was. Comments and trailing commas are accepted.
/// </para>
/// </summary>
public sealed class SceneDefinitionFormat
{
    /// <summary>The engine's format number this version writes and reads.</summary>
    public const int CurrentFormat = 1;
    /// <summary>The usual file name ending.</summary>
    public const string FileExtension = ".scene.json";

    private static readonly JsonDocumentOptions ReadOptions = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
    private readonly DefinitionTypes _types;
    private readonly Dictionary<int, Action<JsonObject>> _steps = [];

    /// <summary>A format for definitions of <paramref name="types"/>, at the game's <paramref name="version"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="version"/> is less than 1.</exception>
    public SceneDefinitionFormat(DefinitionTypes types, int version = 1)
    {
        ArgumentNullException.ThrowIfNull(types);
        ArgumentOutOfRangeException.ThrowIfLessThan(version, 1);
        _types = types;
        Version = version;
    }

    /// <summary>The game's version this format writes, and reads without migrating.</summary>
    public int Version { get; }

    /// <summary>
    /// Registers the step that turns a file written at <paramref name="from"/> into one of <paramref name="from"/> + 1,
    /// working on the file's JSON (rename a component type, move a field, add a default). Every version below
    /// <see cref="Version"/> needs one.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="from"/> is not below <see cref="Version"/>.</exception>
    /// <exception cref="ArgumentException">A step for <paramref name="from"/> is already registered.</exception>
    public SceneDefinitionFormat Migrate(int from, Action<JsonObject> step)
    {
        ArgumentNullException.ThrowIfNull(step);
        if (from < 1 || from >= Version) throw new ArgumentOutOfRangeException(nameof(from), from, $"A step migrates a version from 1 to {Version - 1}.");
        if (!_steps.TryAdd(from, step)) throw new ArgumentException($"A step from version {from} is already registered.", nameof(from));
        return this;
    }

    /// <summary>Reads a definition from <paramref name="text"/>; never throws for bad input, the result says what was found.</summary>
    /// <exception cref="InvalidOperationException">The text needs a migration step that was not registered.</exception>
    public DefinitionReadResult Read(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        JsonObject root;
        try
        {
            root = JsonNode.Parse(text, documentOptions: ReadOptions) as JsonObject
                ?? throw new JsonException("The text is not a JSON object.");
        }
        catch (Exception e) when (e is JsonException or ArgumentException or InvalidOperationException)
        {
            return new(DefinitionReadStatus.Corrupt, null, 0, e.Message);
        }
        if (root["format"] is not JsonValue formatValue || !formatValue.TryGetValue(out int format))
            return new(DefinitionReadStatus.Corrupt, null, 0, "The text has no \"format\": it is not a scene definition.");
        if (format > CurrentFormat || format < 1)
            return new(DefinitionReadStatus.UnsupportedFormat, null, 0, $"Format {format} is not one this engine reads (it reads {CurrentFormat}).");
        int version = 1;
        if (root["@version"] is { } versionNode && !(versionNode is JsonValue versionValue && versionValue.TryGetValue(out version) && version >= 1))
            return new(DefinitionReadStatus.Corrupt, null, 0, "\"@version\" is not a version number.");
        if (version > Version)
            return new(DefinitionReadStatus.TooNew, null, version, $"Written at version {version}; this game reads up to {Version}.");
        for (int v = version; v < Version; v++)
            if (!_steps.ContainsKey(v)) throw new InvalidOperationException($"No migration step from version {v} is registered (Migrate).");
        for (int v = version; v < Version; v++)
        {
            try { _steps[v](root); }
            catch (Exception e) { return new(DefinitionReadStatus.MigrationFailed, null, version, $"The step from version {v} failed: {e.Message}"); }
        }
        try
        {
            var definition = ReadDefinition(root);
            return new(version < Version ? DefinitionReadStatus.Migrated : DefinitionReadStatus.Loaded, definition, version, null);
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException or NotSupportedException)
        {
            return new(DefinitionReadStatus.Corrupt, null, version, e.Message);
        }
    }

    /// <summary>Reads a definition from <paramref name="text"/>.</summary>
    /// <exception cref="InvalidDataException">It could not be read; the message says why.</exception>
    public SceneDefinition Parse(string text)
    {
        var result = Read(text);
        return result.Definition ?? throw new InvalidDataException($"{result.Status}: {result.Error}");
    }

    private SceneDefinition ReadDefinition(JsonObject root)
    {
        var definition = new SceneDefinition();
        if (root["entities"] is null) return definition;
        if (root["entities"] is not JsonArray entities) throw new JsonException("\"entities\" is not an array.");
        foreach (var node in entities)
        {
            if (node is not JsonObject e) throw new JsonException("An entity is not a JSON object.");
            string id = String(e, "id") ?? throw new JsonException("An entity has no \"id\".");
            var entity = definition.Entity(id);
            entity.Name = String(e, "name");
            entity.Parent = String(e, "parent");
            var transform = Transform.Identity;
            if (e["position"] is { } position) transform.Position = Vector(position, 0, "position");
            if (e["rotation"] is { } rotation) transform.Rotation = Rotation(rotation);
            if (e["scale"] is { } scale) transform.Scale = Vector(scale, 1, "scale");
            entity.Transform = transform;
            if (e["components"] is null) continue;
            if (e["components"] is not JsonObject components) throw new JsonException($"{id}: \"components\" is not an object.");
            foreach (var (name, data) in components)
            {
                if (data is not JsonObject fields) throw new JsonException($"{id}: the component '{name}' is not a JSON object.");
                if (!_types.TryGet(name, out var type)) { entity.Components.Add(new UnknownComponent(name, (JsonObject)fields.DeepClone())); continue; }
                try { entity.Components.Add(type.FromJson(fields)); }
                catch (JsonException error) { throw new JsonException($"{id}: the component '{name}' does not fit its type: {error.Message}", error); }
            }
        }
        return definition;
    }

    private static string? String(JsonObject o, string name) => o[name] switch
    {
        null => null,
        JsonValue value when value.TryGetValue(out string? s) => s,
        _ => throw new JsonException($"\"{name}\" is not a string."),
    };

    private static float Number(JsonNode? node, string what) =>
        node is JsonValue value && value.TryGetValue(out float f) ? f : throw new JsonException($"{what} holds something that is not a number.");

    private static Vector3 Vector(JsonNode node, float z, string what)
    {
        if (node is not JsonArray a || a.Count is < 2 or > 3) throw new JsonException($"\"{what}\" is [x, y] or [x, y, z].");
        return new Vector3(Number(a[0], what), Number(a[1], what), a.Count == 3 ? Number(a[2], what) : z);
    }

    private static Quaternion Rotation(JsonNode node)
    {
        if (node is JsonValue) return Quaternion.CreateFromAxisAngle(Vector3.UnitZ, Number(node, "rotation"));
        if (node is not JsonArray a || a.Count != 4) throw new JsonException("\"rotation\" is an angle about Z or [x, y, z, w].");
        return new Quaternion(Number(a[0], "rotation"), Number(a[1], "rotation"), Number(a[2], "rotation"), Number(a[3], "rotation"));
    }

    /// <summary>
    /// Writes <paramref name="definition"/> as indented JSON at <see cref="Version"/>. It is written as it is, valid or
    /// not (an editor saves work in progress); <see cref="DefinitionTypes.Validate"/> says whether it can be instantiated.
    /// </summary>
    /// <exception cref="InvalidOperationException">A component's type is not registered.</exception>
    public string Write(SceneDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = true }))
        {
            writer.WriteStartObject();
            writer.WriteNumber("format", CurrentFormat);
            writer.WriteNumber("@version", Version);
            writer.WriteStartArray("entities");
            foreach (var entity in definition.Entities) WriteEntity(writer, entity);
            writer.WriteEndArray();
            writer.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.WrittenSpan) + "\n";
    }

    private void WriteEntity(Utf8JsonWriter writer, EntityDefinition entity)
    {
        writer.WriteStartObject();
        writer.WriteString("id", entity.Id);
        if (entity.Name is not null) writer.WriteString("name", entity.Name);
        if (entity.Parent is not null) writer.WriteString("parent", entity.Parent);
        var t = entity.Transform;
        if (!Same(t.Position, Vector3.Zero)) WriteVector(writer, "position", t.Position, 0);
        if (!Same(t.Rotation, Quaternion.Identity))
        {
            float angle = t.Rotation2D;
            if (Same(Quaternion.CreateFromAxisAngle(Vector3.UnitZ, angle), t.Rotation)) writer.WriteNumber("rotation", angle);
            else
            {
                writer.WriteStartArray("rotation");
                writer.WriteNumberValue(t.Rotation.X); writer.WriteNumberValue(t.Rotation.Y);
                writer.WriteNumberValue(t.Rotation.Z); writer.WriteNumberValue(t.Rotation.W);
                writer.WriteEndArray();
            }
        }
        if (!Same(t.Scale, Vector3.One)) WriteVector(writer, "scale", t.Scale, 1);
        if (entity.Components.Count > 0)
        {
            writer.WriteStartObject("components");
            foreach (var component in entity.Components)
            {
                if (component is UnknownComponent unknown)
                {
                    writer.WritePropertyName(unknown.Type);
                    unknown.Data.WriteTo(writer);
                    continue;
                }
                if (!_types.TryGet(component.GetType(), out var type))
                    throw new InvalidOperationException($"{entity.Id}: {component.GetType().Name} is not a registered definition type.");
                writer.WritePropertyName(type.Name);
                JsonSerializer.Serialize(writer, component, type.TypeInfo);
            }
            writer.WriteEndObject();
        }
        writer.WriteEndObject();
    }

    private static void WriteVector(Utf8JsonWriter writer, string name, Vector3 v, float planarZ)
    {
        writer.WriteStartArray(name);
        writer.WriteNumberValue(v.X);
        writer.WriteNumberValue(v.Y);
        if (!Same(v.Z, planarZ)) writer.WriteNumberValue(v.Z);
        writer.WriteEndArray();
    }

    // Bit equality: a part is left out only when reading it back gives the same bits (-0 is written).
    private static bool Same(float a, float b) => BitConverter.SingleToInt32Bits(a) == BitConverter.SingleToInt32Bits(b);
    private static bool Same(Vector3 a, Vector3 b) => Same(a.X, b.X) && Same(a.Y, b.Y) && Same(a.Z, b.Z);
    private static bool Same(Quaternion a, Quaternion b) => Same(a.X, b.X) && Same(a.Y, b.Y) && Same(a.Z, b.Z) && Same(a.W, b.W);
}
