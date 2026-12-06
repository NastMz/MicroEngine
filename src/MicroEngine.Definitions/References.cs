using System.Text.Json;
using System.Text.Json.Serialization;

namespace MicroEngine.Definitions;

/// <summary>
/// An asset named as the content store names it: its loader kind (<c>"texture"</c>, <c>"mesh"</c>, a game's own) and
/// its path in the game's content. It is data: it survives a save, a tool reads it without the asset, and
/// <see cref="DefinitionContext.Load{T}"/> turns it into the loaded object, owned by the scope that instantiates the
/// definition. In a file it is <c>{ "kind": "texture", "path": "sprites/enemy.png" }</c>, whatever the game's naming
/// policy.
/// </summary>
/// <param name="Kind">The loader kind it is loaded with.</param>
/// <param name="Path">Its path in the content, with forward slashes.</param>
[JsonConverter(typeof(AssetReferenceJsonConverter))]
public readonly record struct AssetReference(string Kind, string Path)
{
    /// <summary>True for <c>default</c>: no asset.</summary>
    public bool IsNone => string.IsNullOrEmpty(Kind) && string.IsNullOrEmpty(Path);

    /// <inheritdoc/>
    public override string ToString() => IsNone ? "asset:none" : $"{Kind}:{Path}";
}

/// <summary>
/// Another entity of the same definition, by its stable id (<see cref="EntityDefinition.Id"/>): a door's target, a
/// patrol's next waypoint, a camera's subject. <see cref="DefinitionContext.Resolve"/> turns it into the instantiated
/// entity's <c>EntityId</c>, and validation reports one that names no entity. In a file it is the id as a string.
/// </summary>
/// <param name="Id">The referenced entity's stable id.</param>
[JsonConverter(typeof(EntityReferenceJsonConverter))]
public readonly record struct EntityReference(string Id)
{
    /// <summary>True for <c>default</c> or an empty id: no entity.</summary>
    public bool IsNone => string.IsNullOrEmpty(Id);

    /// <inheritdoc/>
    public override string ToString() => IsNone ? "entity:none" : Id;
}

/// <summary>Reads and writes <see cref="AssetReference"/> as <c>{ "kind": ..., "path": ... }</c>, or <c>null</c> for none.</summary>
public sealed class AssetReferenceJsonConverter : JsonConverter<AssetReference>
{
    /// <inheritdoc/>
    public override AssetReference Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null) return default;
        if (reader.TokenType != JsonTokenType.StartObject) throw new JsonException("An asset reference is an object with \"kind\" and \"path\".");
        string? kind = null, path = null;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            if (reader.TokenType != JsonTokenType.PropertyName) throw new JsonException("Malformed asset reference.");
            string name = reader.GetString()!;
            reader.Read();
            switch (name)
            {
                case "kind": kind = reader.GetString(); break;
                case "path": path = reader.GetString(); break;
                default: reader.Skip(); break;
            }
        }
        if (string.IsNullOrEmpty(kind) || string.IsNullOrEmpty(path)) throw new JsonException("An asset reference needs both \"kind\" and \"path\".");
        return new AssetReference(kind, path);
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, AssetReference value, JsonSerializerOptions options)
    {
        if (value.IsNone)
        {
            writer.WriteNullValue();
            return;
        }
        writer.WriteStartObject();
        writer.WriteString("kind", value.Kind);
        writer.WriteString("path", value.Path);
        writer.WriteEndObject();
    }
}

/// <summary>Reads and writes <see cref="EntityReference"/> as the id string, or <c>null</c> for none.</summary>
public sealed class EntityReferenceJsonConverter : JsonConverter<EntityReference>
{
    /// <inheritdoc/>
    public override EntityReference Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType switch
        {
            JsonTokenType.Null => default,
            JsonTokenType.String => new EntityReference(reader.GetString()!),
            _ => throw new JsonException("An entity reference is the entity's id, a string."),
        };

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, EntityReference value, JsonSerializerOptions options)
    {
        if (value.IsNone) writer.WriteNullValue();
        else writer.WriteStringValue(value.Id);
    }
}
