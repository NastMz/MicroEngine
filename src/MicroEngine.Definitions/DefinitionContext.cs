using System.Diagnostics.CodeAnalysis;
using MicroEngine.Content;
using MicroEngine.Scenes;

namespace MicroEngine.Definitions;

/// <summary>
/// What a component type's create function is given while a definition is instantiated: the world, the entity being
/// built and its definition, the other entities by stable id, and the asset scope that owns what the definition loads.
/// Every entity of the definition exists before the first create function runs, so references resolve in any order.
/// </summary>
public sealed class DefinitionContext
{
    private readonly SceneInstance _instance;
    private readonly AssetScope? _assets;

    internal DefinitionContext(IWorld world, SceneInstance instance, AssetScope? assets, EntityId entity, EntityDefinition definition)
    {
        World = world;
        _instance = instance;
        _assets = assets;
        Entity = entity;
        Definition = definition;
    }

    /// <summary>The world the definition is instantiated into.</summary>
    public IWorld World { get; }
    /// <summary>The entity being built.</summary>
    public EntityId Entity { get; }
    /// <summary>The entity's definition (its id, name and other components).</summary>
    public EntityDefinition Definition { get; }

    /// <summary>The scope assets load through.</summary>
    /// <exception cref="InvalidOperationException">The definition was instantiated without one.</exception>
    public AssetScope Assets => _assets ?? throw new InvalidOperationException(
        "The definition was instantiated without an asset scope: pass one to Instantiate to load asset references.");

    /// <summary>Attaches <paramref name="attachment"/> to <see cref="Entity"/> under <typeparamref name="T"/> and returns it.</summary>
    public T Attach<T>(T attachment) where T : class => World.Attach(Entity, attachment);

    /// <summary>The entity <paramref name="reference"/> names.</summary>
    /// <exception cref="KeyNotFoundException">It names no entity of the definition (validation reports this first).</exception>
    public EntityId Resolve(EntityReference reference) => _instance[reference.Id];

    /// <summary>The entity <paramref name="reference"/> names, or false for none.</summary>
    public bool TryResolve(EntityReference reference, out EntityId entity)
    {
        entity = EntityId.None;
        return !reference.IsNone && _instance.TryGet(reference.Id, out entity);
    }

    /// <summary>
    /// Loads <paramref name="reference"/> through <see cref="Assets"/> with its kind's loader and returns the object; the
    /// scope holds it until it is disposed, so one load per reference is shared by every entity that names it.
    /// </summary>
    /// <exception cref="ArgumentException">The reference is none.</exception>
    public T Load<T>(AssetReference reference) where T : class
    {
        if (reference.IsNone) throw new ArgumentException("The asset reference is none.", nameof(reference));
        var scope = Assets;
        return scope.Get(scope.Load<T>(reference.Kind, reference.Path));
    }

    /// <summary>Loads <paramref name="reference"/> as <see cref="Load{T}"/> does, or gives null for none.</summary>
    public T? LoadOrNull<T>(AssetReference reference) where T : class => reference.IsNone ? null : Load<T>(reference);
}

/// <summary>An instantiated definition: the map from its stable ids to the entities it created, and back.</summary>
public sealed class SceneInstance
{
    private readonly Dictionary<string, EntityId> _entities = new(StringComparer.Ordinal);
    private readonly Dictionary<EntityId, string> _ids = [];

    internal void Add(string id, EntityId entity)
    {
        _entities.Add(id, entity);
        _ids.Add(entity, id);
    }

    /// <summary>The created entities by stable id.</summary>
    public IReadOnlyDictionary<string, EntityId> Entities => _entities;

    /// <summary>The entity created for <paramref name="id"/>.</summary>
    /// <exception cref="KeyNotFoundException">The definition has no such entity.</exception>
    public EntityId this[string id] =>
        _entities.TryGetValue(id, out var entity) ? entity : throw new KeyNotFoundException($"The definition has no entity '{id}'.");

    /// <summary>The entity created for <paramref name="id"/>.</summary>
    public bool TryGet(string id, out EntityId entity) => _entities.TryGetValue(id, out entity);

    /// <summary>The stable id <paramref name="entity"/> was created for, or null for an entity this instance did not create.</summary>
    public string? IdOf(EntityId entity) => _ids.GetValueOrDefault(entity);

    /// <summary>The stable id <paramref name="entity"/> was created for.</summary>
    public bool TryGetId(EntityId entity, [NotNullWhen(true)] out string? id) => _ids.TryGetValue(entity, out id);
}
