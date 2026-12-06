using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using MicroEngine.Content;
using MicroEngine.Scenes;

namespace MicroEngine.Definitions;

/// <summary>
/// The component types a game's definitions may hold, each under a stable name with the game's source-generated
/// metadata (<see cref="JsonTypeInfo{T}"/>), the function that builds its runtime object from the data and its own
/// validation rules. The registry is what lets a tool read, inspect, edit, check and rebuild definitions without
/// reflection, so it works trimmed and under NativeAOT:
/// <code>
/// var types = new DefinitionTypes()
///     .Add("demo.enemy", LevelTypes.Default.EnemyData,
///          create: (context, data) =&gt; context.Attach(new Enemy(data)),
///          validate: (data, check) =&gt; { if (data.Health &lt;= 0) check.Error("health must be positive"); });
/// </code>
/// The name is the stable reference to the behaviour type: files keep it when the C# class is renamed or moved. A
/// module adds its own types the same way (a 3D module its mesh renderer, a plugin its components); the registry knows
/// no type in advance.
/// </summary>
public sealed class DefinitionTypes
{
    private readonly List<DefinitionType> _all = [];
    private readonly Dictionary<string, DefinitionType> _byName = new(StringComparer.Ordinal);
    private readonly Dictionary<Type, DefinitionType> _byType = [];

    /// <summary>The registered types, in registration order.</summary>
    public IReadOnlyList<DefinitionType> All => _all;

    /// <summary>
    /// Registers <typeparamref name="T"/> under <paramref name="name"/>. Without <paramref name="create"/> the data
    /// object itself is attached to the entity (under <typeparamref name="T"/>); with it, the function decides what the
    /// entity gets (usually the behaviour class built from the data, attached with <see cref="DefinitionContext.Attach{T}"/>).
    /// </summary>
    /// <param name="name">The stable name files use; unique, not empty.</param>
    /// <param name="typeInfo">The game's source-generated metadata for <typeparamref name="T"/> (its <c>JsonSerializerContext</c>).</param>
    /// <param name="create">Builds the entity's runtime objects from the data; null attaches the data.</param>
    /// <param name="validate">The type's own rules, reported by <see cref="Validate"/>; null for none.</param>
    /// <exception cref="ArgumentException">The name is empty or taken, or <typeparamref name="T"/> is already registered.</exception>
    public DefinitionTypes Add<T>(string name, JsonTypeInfo<T> typeInfo, Action<DefinitionContext, T>? create = null,
        Action<T, DefinitionChecks>? validate = null) where T : class
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(typeInfo);
        if (_byName.ContainsKey(name)) throw new ArgumentException($"A definition type is already registered as '{name}'.", nameof(name));
        if (_byType.TryGetValue(typeof(T), out var existing))
            throw new ArgumentException($"{typeof(T).Name} is already registered as '{existing.Name}'.", nameof(typeInfo));
        var type = new DefinitionType(name, typeof(T), typeInfo,
            create is null ? static (context, data) => context.Attach((T)data) : (context, data) => create(context, (T)data),
            validate is null ? null : (data, check) => validate((T)data, check));
        _all.Add(type);
        _byName.Add(name, type);
        _byType.Add(typeof(T), type);
        return this;
    }

    /// <summary>The type registered as <paramref name="name"/>.</summary>
    public bool TryGet(string name, [NotNullWhen(true)] out DefinitionType? type) => _byName.TryGetValue(name, out type);

    /// <summary>The type registered for data of <paramref name="dataType"/>.</summary>
    public bool TryGet(Type dataType, [NotNullWhen(true)] out DefinitionType? type) => _byType.TryGetValue(dataType, out type);

    /// <summary>The type registered as <paramref name="name"/>.</summary>
    /// <exception cref="KeyNotFoundException">None is.</exception>
    public DefinitionType this[string name] =>
        _byName.TryGetValue(name, out var type) ? type : throw new KeyNotFoundException($"No definition type is registered as '{name}'.");

    /// <summary>
    /// Checks <paramref name="definition"/> as data, without instantiating it: ids present and unique, parents that
    /// exist and make no cycle, components of registered types and at most one of each type per entity, every
    /// <see cref="EntityReference"/> field naming an entity, every <see cref="AssetReference"/> field accepted by
    /// <paramref name="assetExists"/> (when given: a content check in CI, an editor's asset browser), then each type's
    /// own rules. An empty list means valid.
    /// </summary>
    public IReadOnlyList<DefinitionIssue> Validate(SceneDefinition definition, Func<AssetReference, bool>? assetExists = null)
    {
        ArgumentNullException.ThrowIfNull(definition);
        var issues = new List<DefinitionIssue>();
        var ids = new Dictionary<string, EntityDefinition>(StringComparer.Ordinal);
        foreach (var entity in definition.Entities)
        {
            if (string.IsNullOrEmpty(entity.Id)) issues.Add(new(null, null, "An entity has no id."));
            else if (!ids.TryAdd(entity.Id, entity)) issues.Add(new(entity.Id, null, "The id is used by an earlier entity."));
        }
        foreach (var entity in definition.Entities)
        {
            if (entity.Parent is { } parent)
            {
                if (!ids.ContainsKey(parent)) issues.Add(new(entity.Id, null, $"The parent '{parent}' is not an entity of the definition."));
                else if (InCycle(entity, ids)) issues.Add(new(entity.Id, null, "The entity's parents form a cycle."));
            }
            var check = new DefinitionChecks(definition, ids, issues, entity.Id);
            for (int i = 0; i < entity.Components.Count; i++)
            {
                var component = entity.Components[i];
                for (int j = 0; j < i; j++)
                    if (EntityDefinition.SameType(entity.Components[j], component))
                        issues.Add(new(entity.Id, NameOf(component), "The entity has two components of this type."));
                if (component is UnknownComponent unknown)
                {
                    issues.Add(new(entity.Id, unknown.Type, $"No definition type is registered as '{unknown.Type}'."));
                    continue;
                }
                if (!_byType.TryGetValue(component.GetType(), out var type))
                {
                    issues.Add(new(entity.Id, component.GetType().Name, $"{component.GetType().Name} is not a registered definition type."));
                    continue;
                }
                check.Component = type.Name;
                foreach (var field in type.Fields)
                {
                    var value = field.Get(component);
                    if (value is EntityReference { IsNone: false } target && !ids.ContainsKey(target.Id))
                        check.Error($"'{field.Name}' names the entity '{target.Id}', which is not in the definition.");
                    else if (value is AssetReference { IsNone: false } asset && assetExists is not null && !assetExists(asset))
                        check.Error($"'{field.Name}' names the asset {asset}, which does not exist.");
                }
                type.Validate(component, check);
            }
        }
        return issues;
    }

    private static bool InCycle(EntityDefinition entity, Dictionary<string, EntityDefinition> ids)
    {
        int steps = 0;
        for (var p = entity.Parent; p is not null && ids.TryGetValue(p, out var parent); p = parent.Parent)
            if (p == entity.Id || ++steps > ids.Count) return true;
        return false;
    }

    internal string NameOf(object component) => component switch
    {
        UnknownComponent unknown => unknown.Type,
        _ when _byType.TryGetValue(component.GetType(), out var type) => type.Name,
        _ => component.GetType().Name,
    };

    /// <summary>
    /// Creates <paramref name="definition"/>'s entities in <paramref name="world"/>: in order, with their transforms
    /// (drawn where they are, not interpolated from the origin), their parents, then each entity's components in order
    /// through their types' create functions. Asset references load through <paramref name="assets"/>, which then holds
    /// them, so disposing that scope (a scene's) releases what the definition loaded. The definition is not kept: it can
    /// be edited and instantiated again.
    /// </summary>
    /// <returns>The map from stable ids to the created entities.</returns>
    /// <exception cref="DefinitionException">The definition is not valid (<see cref="Validate"/>).</exception>
    public SceneInstance Instantiate(SceneDefinition definition, IWorld world, AssetScope? assets = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        var issues = Validate(definition);
        if (issues.Count > 0) throw new DefinitionException(issues);
        var instance = new SceneInstance();
        foreach (var entity in definition.Entities) instance.Add(entity.Id, world.Create());
        foreach (var entity in definition.Entities)
            if (entity.Parent is { } parent) world.SetParent(instance[entity.Id], instance[parent]);
        foreach (var entity in definition.Entities)
        {
            var id = instance[entity.Id];
            world.Local(id) = entity.Transform;
            world.Teleport(id);
        }
        foreach (var entity in definition.Entities)
        {
            var context = new DefinitionContext(world, instance, assets, instance[entity.Id], entity);
            foreach (var component in entity.Components) _byType[component.GetType()].Create(context, component);
        }
        return instance;
    }
}

/// <summary>
/// One registered component type: its stable <see cref="Name"/>, its data type and the game's metadata for it, from
/// which come its <see cref="Fields"/>. Through it a tool reads and edits a component's values by name, makes a new
/// one with the type's defaults, and turns one into JSON and back, all without reflection.
/// </summary>
public sealed class DefinitionType
{
    private readonly Action<DefinitionContext, object> _create;
    private readonly Action<object, DefinitionChecks>? _validate;
    private DefinitionField[]? _fields;

    internal DefinitionType(string name, Type dataType, JsonTypeInfo typeInfo, Action<DefinitionContext, object> create,
        Action<object, DefinitionChecks>? validate)
    {
        Name = name;
        DataType = dataType;
        TypeInfo = typeInfo;
        _create = create;
        _validate = validate;
    }

    /// <summary>The stable name files use.</summary>
    public string Name { get; }
    /// <summary>The C# type of the component's data.</summary>
    public Type DataType { get; }
    /// <summary>The game's source-generated metadata for <see cref="DataType"/> (its options decide names and converters).</summary>
    public JsonTypeInfo TypeInfo { get; }

    /// <summary>
    /// The data's fields, in the order the metadata lists them, named as they are in files (the game's naming policy
    /// applies). Each one reads its value from a component; <see cref="With"/> writes one.
    /// </summary>
    public IReadOnlyList<DefinitionField> Fields =>
        _fields ??= [.. TypeInfo.Properties.Select(p => new DefinitionField(this, p))];

    /// <summary>The field named <paramref name="name"/> (as in files), or null.</summary>
    public DefinitionField? Field(string name)
    {
        foreach (var field in Fields)
            if (field.Name == name) return field;
        return null;
    }

    /// <summary>A component with the type's defaults: what an editor adds when a person picks the type.</summary>
    public object New() => FromJson([]);

    /// <summary>The component <paramref name="data"/> as a JSON object, as a file holds it.</summary>
    public JsonObject ToJson(object data)
    {
        Check(data);
        return JsonSerializer.SerializeToNode(data, TypeInfo) as JsonObject
            ?? throw new InvalidOperationException($"'{Name}' does not serialize as a JSON object.");
    }

    /// <summary>A component read from its JSON object.</summary>
    /// <exception cref="JsonException">The JSON does not fit the type.</exception>
    public object FromJson(JsonObject json) =>
        JsonSerializer.Deserialize(json, TypeInfo) ?? throw new JsonException($"'{Name}' read as null.");

    /// <summary>
    /// A copy of <paramref name="data"/> with the field <paramref name="field"/> set to <paramref name="value"/>: how a
    /// tool edits a component whose type it does not know at compile time. The copy goes through the type's JSON form,
    /// so records with <c>init</c> properties and constructors are edited as they would be read from a file.
    /// </summary>
    /// <exception cref="ArgumentException">The type has no such field.</exception>
    /// <exception cref="JsonException">The value does not fit the field.</exception>
    public object With(object data, string field, object? value)
    {
        var target = Field(field) ?? throw new ArgumentException($"'{Name}' has no field '{field}'.", nameof(field));
        var json = ToJson(data);
        json[target.Name] = value is null ? null : JsonSerializer.SerializeToNode(value, target.TypeInfo);
        return FromJson(json);
    }

    internal void Create(DefinitionContext context, object data) => _create(context, data);

    internal void Validate(object data, DefinitionChecks check) => _validate?.Invoke(data, check);

    private void Check(object data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.GetType() != DataType) throw new ArgumentException($"'{Name}' holds {DataType.Name}, not {data.GetType().Name}.", nameof(data));
    }

    /// <inheritdoc/>
    public override string ToString() => $"{Name} ({DataType.Name})";
}

/// <summary>One field of a <see cref="DefinitionType"/>: its name in files, its type and its value in a component.</summary>
public sealed class DefinitionField
{
    private readonly DefinitionType _owner;
    private readonly JsonPropertyInfo _property;

    internal DefinitionField(DefinitionType owner, JsonPropertyInfo property)
    {
        _owner = owner;
        _property = property;
    }

    /// <summary>The name in files.</summary>
    public string Name => _property.Name;
    /// <summary>The field's C# type: what an inspector shows an editor for (a number, a vector, an <see cref="AssetReference"/>...).</summary>
    public Type Type => _property.PropertyType;
    /// <summary>The metadata of the field's type, from the same context as its owner.</summary>
    public JsonTypeInfo TypeInfo => _owner.TypeInfo.Options.GetTypeInfo(_property.PropertyType);

    /// <summary>The field's value in <paramref name="data"/>.</summary>
    public object? Get(object data)
    {
        if (_property.Get is { } get) return get(data);
        var node = _owner.ToJson(data)[Name];
        return node is null ? null : JsonSerializer.Deserialize(node, TypeInfo);
    }

    /// <inheritdoc/>
    public override string ToString() => $"{Name}: {Type.Name}";
}

/// <summary>A problem <see cref="DefinitionTypes.Validate"/> found: the entity and component it is about, and what it is.</summary>
/// <param name="Entity">The entity's id, or null when the problem is not about one entity.</param>
/// <param name="Component">The component's type name, or null when the problem is about the entity.</param>
/// <param name="Message">What is wrong.</param>
public sealed record DefinitionIssue(string? Entity, string? Component, string Message)
{
    /// <inheritdoc/>
    public override string ToString() => (Entity, Component) switch
    {
        (null, _) => Message,
        (_, null) => $"{Entity}: {Message}",
        _ => $"{Entity} [{Component}]: {Message}",
    };
}

/// <summary>What a type's validation rule is given: the definition, a way to ask whether an entity exists, and where to report.</summary>
public sealed class DefinitionChecks
{
    private readonly Dictionary<string, EntityDefinition> _ids;
    private readonly List<DefinitionIssue> _issues;

    internal DefinitionChecks(SceneDefinition definition, Dictionary<string, EntityDefinition> ids, List<DefinitionIssue> issues, string entity)
    {
        Definition = definition;
        _ids = ids;
        _issues = issues;
        Entity = entity;
    }

    /// <summary>The definition being checked.</summary>
    public SceneDefinition Definition { get; }
    /// <summary>The id of the entity whose component is being checked.</summary>
    public string Entity { get; }
    /// <summary>The name of the component type being checked.</summary>
    public string? Component { get; internal set; }

    /// <summary>True when <paramref name="reference"/> names an entity of the definition.</summary>
    public bool Exists(EntityReference reference) => !reference.IsNone && _ids.ContainsKey(reference.Id);

    /// <summary>Reports a problem with the component being checked.</summary>
    public void Error(string message) => _issues.Add(new DefinitionIssue(Entity, Component, message));
}

/// <summary>Thrown by <see cref="DefinitionTypes.Instantiate"/> for a definition that is not valid; lists every problem.</summary>
public sealed class DefinitionException : Exception
{
    /// <summary>An exception listing <paramref name="issues"/>.</summary>
    public DefinitionException(IReadOnlyList<DefinitionIssue> issues)
        : base("The definition is not valid:" + string.Concat(issues.Select(i => Environment.NewLine + "  " + i))) => Issues = issues;

    /// <summary>The problems found.</summary>
    public IReadOnlyList<DefinitionIssue> Issues { get; }
}
