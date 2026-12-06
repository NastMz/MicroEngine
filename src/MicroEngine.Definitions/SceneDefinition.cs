using System.Numerics;
using System.Text.Json.Nodes;
using MicroEngine.Scenes;

namespace MicroEngine.Definitions;

/// <summary>
/// A scene's composition as data: its entities, each with a stable id, an optional name and parent, a transform and
/// its configured components. It holds no runtime object and no code, so it can be built in C#, loaded from a file
/// (<see cref="SceneDefinitionFormat"/>), inspected and edited by a tool, validated
/// (<see cref="DefinitionTypes.Validate"/>) and instantiated into a world any number of times
/// (<see cref="DefinitionTypes.Instantiate"/>). Built in code:
/// <code>
/// var level = new SceneDefinition();
/// level.Entity("room");
/// level.Entity("guard").ChildOf("room").At(new Vector2(40, 120)).With(new EnemyData { Health = 3 });
/// </code>
/// One definition has one owner: code that builds it or a file it is loaded from, never both (ADR 0085).
/// </summary>
public sealed class SceneDefinition
{
    /// <summary>The entities, in order: instantiation creates them, and gives children their parents, in this order.</summary>
    public List<EntityDefinition> Entities { get; } = [];

    /// <summary>Adds an entity with <paramref name="id"/> at the end and returns it, to configure it.</summary>
    public EntityDefinition Entity(string id)
    {
        var entity = new EntityDefinition(id);
        Entities.Add(entity);
        return entity;
    }

    /// <summary>The first entity whose id is <paramref name="id"/>, or null.</summary>
    public EntityDefinition? Find(string id)
    {
        foreach (var entity in Entities)
            if (entity.Id == id) return entity;
        return null;
    }
}

/// <summary>
/// One entity of a <see cref="SceneDefinition"/>: a stable id, an optional name and parent, a transform (the world's
/// <see cref="Scenes.Transform"/>, stored in 3D; a 2D game uses the 2D helpers and never sees a Z) and its components.
/// A component is an object of a type registered in <see cref="DefinitionTypes"/> (a record of the game's, the
/// configuration of its behaviour), or an <see cref="UnknownComponent"/> a file named but no registered type matches.
/// The fluent methods return the entity, so one statement configures it.
/// </summary>
public sealed class EntityDefinition
{
    private Transform _transform = Transform.Identity;

    /// <summary>An entity with <paramref name="id"/> at the identity transform, with no parent and no components.</summary>
    public EntityDefinition(string id) => Id = id;

    /// <summary>The stable id: unique in its definition, kept by files, used by parents and <see cref="EntityReference"/>s.</summary>
    public string Id { get; set; }
    /// <summary>A name for people (an editor's outline); null for none. Not an identity.</summary>
    public string? Name { get; set; }
    /// <summary>The parent's id, or null for a root.</summary>
    public string? Parent { get; set; }
    /// <summary>The transform relative to the parent.</summary>
    public Transform Transform { get => _transform; set => _transform = value; }
    /// <summary>The components, in order: instantiation creates them in this order.</summary>
    public List<object> Components { get; } = [];

    /// <summary>Sets <see cref="Name"/>.</summary>
    public EntityDefinition Named(string name) { Name = name; return this; }
    /// <summary>Sets <see cref="Parent"/>.</summary>
    public EntityDefinition ChildOf(string parent) { Parent = parent; return this; }
    /// <summary>Sets X and Y of the position (Z stays).</summary>
    public EntityDefinition At(Vector2 position) { _transform.Position2D = position; return this; }
    /// <summary>Sets the position.</summary>
    public EntityDefinition At(Vector3 position) { _transform.Position = position; return this; }
    /// <summary>Sets the rotation about Z, in radians.</summary>
    public EntityDefinition Rotated(float radians) { _transform.Rotation2D = radians; return this; }
    /// <summary>Sets the rotation.</summary>
    public EntityDefinition Rotated(Quaternion rotation) { _transform.Rotation = rotation; return this; }
    /// <summary>Sets X and Y of the scale (Z stays).</summary>
    public EntityDefinition Scaled(Vector2 scale) { _transform.Scale2D = scale; return this; }
    /// <summary>Sets the scale.</summary>
    public EntityDefinition Scaled(Vector3 scale) { _transform.Scale = scale; return this; }
    /// <summary>Adds <paramref name="component"/>, or replaces the one of the same type in its place.</summary>
    public EntityDefinition With(object component)
    {
        Set(component);
        return this;
    }

    /// <summary>The component of type <typeparamref name="T"/>, or null.</summary>
    public T? Get<T>() where T : class
    {
        foreach (var component in Components)
            if (component is T found) return found;
        return null;
    }

    /// <summary>
    /// Replaces the component of the same runtime type as <paramref name="component"/> in its place (an edited copy of
    /// a record, for instance), or adds it at the end when there is none.
    /// </summary>
    public void Set(object component)
    {
        ArgumentNullException.ThrowIfNull(component);
        for (int i = 0; i < Components.Count; i++)
            if (SameType(Components[i], component))
            {
                Components[i] = component;
                return;
            }
        Components.Add(component);
    }

    internal static bool SameType(object a, object b) =>
        a is UnknownComponent ua ? b is UnknownComponent ub && ua.Type == ub.Type : a.GetType() == b.GetType();
}

/// <summary>
/// A component a file names with a type no registered type matches (a plugin the tool did not load, a type the game
/// renamed). It keeps the data as it was read, is written back unchanged, and is reported by validation, so loading
/// and saving a file never loses what it does not understand.
/// </summary>
/// <param name="Type">The type name the file gave.</param>
/// <param name="Data">The component's data, as read.</param>
public sealed record UnknownComponent(string Type, JsonObject Data);
