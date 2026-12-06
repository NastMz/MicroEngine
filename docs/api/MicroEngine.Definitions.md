# Namespace MicroEngine.Definitions

<div data-pagefind-weight="0.3">

Levels as data: scene compositions with stable ids, transforms and component records registered with source-generated metadata, asset and entity references, a versioned file format with migration steps, validation, inspection of fields and instantiation into a world.

Guide: [Levels as data](../guide/levels-as-data.md)  

### Classes

 [AssetReferenceJsonConverter](MicroEngine.Definitions.AssetReferenceJsonConverter.md)

Reads and writes [AssetReference](MicroEngine.Definitions.AssetReference.md) as <code>{ "kind": ..., "path": ... }</code>, or <code>null</code> for none.

 [ColorJsonConverter](MicroEngine.Definitions.ColorJsonConverter.md)

Reads and writes [Color](MicroEngine.Color.md) as <code>"#rrggbb"</code> (opaque) or <code>"#rrggbbaa"</code>, the form an editor's color
picker and a person write; reading accepts what [Hex](MicroEngine.Color.md#MicroEngine_Color_Hex_System_String_) accepts.

 [DefinitionChecks](MicroEngine.Definitions.DefinitionChecks.md)

What a type's validation rule is given: the definition, a way to ask whether an entity exists, and where to report.

 [DefinitionContext](MicroEngine.Definitions.DefinitionContext.md)

What a component type's create function is given while a definition is instantiated: the world, the entity being
built and its definition, the other entities by stable id, and the asset scope that owns what the definition loads.
Every entity of the definition exists before the first create function runs, so references resolve in any order.

 [DefinitionException](MicroEngine.Definitions.DefinitionException.md)

Thrown by [Instantiate](MicroEngine.Definitions.DefinitionTypes.md#MicroEngine_Definitions_DefinitionTypes_Instantiate_MicroEngine_Definitions_SceneDefinition_MicroEngine_Scenes_IWorld_MicroEngine_Content_AssetScope_) for a definition that is not valid; lists every problem.

 [DefinitionField](MicroEngine.Definitions.DefinitionField.md)

One field of a [DefinitionType](MicroEngine.Definitions.DefinitionType.md): its name in files, its type and its value in a component.

 [DefinitionIssue](MicroEngine.Definitions.DefinitionIssue.md)

A problem [Validate](MicroEngine.Definitions.DefinitionTypes.md#MicroEngine_Definitions_DefinitionTypes_Validate_MicroEngine_Definitions_SceneDefinition_System_Func_MicroEngine_Definitions_AssetReference_System_Boolean__) found: the entity and component it is about, and what it is.

 [DefinitionReadResult](MicroEngine.Definitions.DefinitionReadResult.md)

The outcome of [Read](MicroEngine.Definitions.SceneDefinitionFormat.md#MicroEngine_Definitions_SceneDefinitionFormat_Read_System_String_): the definition when it could be read, and why not otherwise.

 [DefinitionType](MicroEngine.Definitions.DefinitionType.md)

One registered component type: its stable [Name](MicroEngine.Definitions.DefinitionType.md#MicroEngine_Definitions_DefinitionType_Name), its data type and the game's metadata for it, from
which come its [Fields](MicroEngine.Definitions.DefinitionType.md#MicroEngine_Definitions_DefinitionType_Fields). Through it a tool reads and edits a component's values by name, makes a new
one with the type's defaults, and turns one into JSON and back, all without reflection.

 [DefinitionTypes](MicroEngine.Definitions.DefinitionTypes.md)

The component types a game's definitions may hold, each under a stable name with the game's source-generated
metadata (`JsonTypeInfo`1`), the function that builds its runtime object from the data and its own
validation rules. The registry is what lets a tool read, inspect, edit, check and rebuild definitions without
reflection, so it works trimmed and under NativeAOT:

```csharp
var types = new DefinitionTypes()
    .Add("demo.enemy", LevelTypes.Default.EnemyData,
         create: (context, data) => context.Attach(new Enemy(data)),
         validate: (data, check) => { if (data.Health <= 0) check.Error("health must be positive"); });
```

The name is the stable reference to the behaviour type: files keep it when the C# class is renamed or moved. A
module adds its own types the same way (a 3D module its mesh renderer, a plugin its components); the registry knows
no type in advance.

 [EntityDefinition](MicroEngine.Definitions.EntityDefinition.md)

One entity of a [SceneDefinition](MicroEngine.Definitions.SceneDefinition.md): a stable id, an optional name and parent, a transform (the world's
[Transform](MicroEngine.Scenes.Transform.md), stored in 3D; a 2D game uses the 2D helpers and never sees a Z) and its components.
A component is an object of a type registered in [DefinitionTypes](MicroEngine.Definitions.DefinitionTypes.md) (a record of the game's, the
configuration of its behaviour), or an [UnknownComponent](MicroEngine.Definitions.UnknownComponent.md) a file named but no registered type matches.
The fluent methods return the entity, so one statement configures it.

 [EntityReferenceJsonConverter](MicroEngine.Definitions.EntityReferenceJsonConverter.md)

Reads and writes [EntityReference](MicroEngine.Definitions.EntityReference.md) as the id string, or <code>null</code> for none.

 [QuaternionJsonConverter](MicroEngine.Definitions.QuaternionJsonConverter.md)

Reads and writes `Quaternion` as <code>[x, y, z, w]</code>.

 [SceneDefinitionFormat](MicroEngine.Definitions.SceneDefinitionFormat.md)

The scene definition file (<code>*.scene.json</code>): reads and writes [SceneDefinition](MicroEngine.Definitions.SceneDefinition.md)s with the component
types of a [DefinitionTypes](MicroEngine.Definitions.DefinitionTypes.md), without reflection. A file looks like this:

```csharp
{
  "format": 1,
  "@version": 2,
  "entities": [
    { "id": "room", "name": "Guard room" },
    { "id": "guard", "parent": "room", "position": [40, 120], "rotation": 0.5,
      "components": { "demo.enemy": { "health": 3, "sprite": { "kind": "texture", "path": "enemy.png" } } } },
    { "id": "crate", "position": [1, 0, -4], "rotation": [0, 0.38268343, 0, 0.9238795], "scale": [2, 2, 2] }
  ]
}
```

<p>
<code>"format"</code> is the engine's ([CurrentFormat](MicroEngine.Definitions.SceneDefinitionFormat.md#MicroEngine_Definitions_SceneDefinitionFormat_CurrentFormat)); <code>"@version"</code> is the game's, as in saves: a file
written at an earlier version goes through the steps registered with [Migrate](MicroEngine.Definitions.SceneDefinitionFormat.md#MicroEngine_Definitions_SceneDefinitionFormat_Migrate_System_Int32_System_Action_System_Text_Json_Nodes_JsonObject__), one per version, over
the file's JSON before it is read. A planar transform is written in 2D (<code>[x, y]</code>, an angle about Z in radians,
<code>[sx, sy]</code>), any other in 3D (<code>[x, y, z]</code>, a quaternion <code>[x, y, z, w]</code>, <code>[sx, sy, sz]</code>), and
the identity parts are left out; floats are written in their shortest exact form, so a written definition reads
back bit for bit. Components are an object keyed by type name, in order; one whose name no registered type has is
kept as an [UnknownComponent](MicroEngine.Definitions.UnknownComponent.md) and written back as it was. Comments and trailing commas are accepted.
</p>

 [SceneDefinition](MicroEngine.Definitions.SceneDefinition.md)

A scene's composition as data: its entities, each with a stable id, an optional name and parent, a transform and
its configured components. It holds no runtime object and no code, so it can be built in C#, loaded from a file
([SceneDefinitionFormat](MicroEngine.Definitions.SceneDefinitionFormat.md)), inspected and edited by a tool, validated
([Validate](MicroEngine.Definitions.DefinitionTypes.md#MicroEngine_Definitions_DefinitionTypes_Validate_MicroEngine_Definitions_SceneDefinition_System_Func_MicroEngine_Definitions_AssetReference_System_Boolean__)) and instantiated into a world any number of times
([Instantiate](MicroEngine.Definitions.DefinitionTypes.md#MicroEngine_Definitions_DefinitionTypes_Instantiate_MicroEngine_Definitions_SceneDefinition_MicroEngine_Scenes_IWorld_MicroEngine_Content_AssetScope_)). Built in code:

```csharp
var level = new SceneDefinition();
level.Entity("room");
level.Entity("guard").ChildOf("room").At(new Vector2(40, 120)).With(new EnemyData { Health = 3 });
```

One definition has one owner: code that builds it or a file it is loaded from, never both (ADR 0085).

 [SceneInstance](MicroEngine.Definitions.SceneInstance.md)

An instantiated definition: the map from its stable ids to the entities it created, and back.

 [UnknownComponent](MicroEngine.Definitions.UnknownComponent.md)

A component a file names with a type no registered type matches (a plugin the tool did not load, a type the game
renamed). It keeps the data as it was read, is written back unchanged, and is reported by validation, so loading
and saving a file never loses what it does not understand.

 [Vector2JsonConverter](MicroEngine.Definitions.Vector2JsonConverter.md)

Converters that write `Vector2`, `Vector3` and `Quaternion` as arrays
(<code>[x, y]</code>, <code>[x, y, z]</code>, <code>[x, y, z, w]</code>), the form scene files use. System.Text.Json ignores the
fields of these types by default, so a component record with a vector names them in its
<code>JsonSerializerContext</code>:

```csharp
[JsonSourceGenerationOptions(Converters = [typeof(Vector2JsonConverter), typeof(Vector3JsonConverter)])]
[JsonSerializable(typeof(EnemyData))]
partial class LevelTypes : JsonSerializerContext;
```

Floats are written in their shortest exact form, so a value reads back bit for bit. This one reads and writes
`Vector2` as <code>[x, y]</code>.

 [Vector3JsonConverter](MicroEngine.Definitions.Vector3JsonConverter.md)

Reads and writes `Vector3` as <code>[x, y, z]</code>; reading also accepts <code>[x, y]</code> (Z is 0).

### Structs

 [AssetReference](MicroEngine.Definitions.AssetReference.md)

An asset named as the content store names it: its loader kind (<code>"texture"</code>, <code>"mesh"</code>, a game's own) and
its path in the game's content. It is data: it survives a save, a tool reads it without the asset, and
[Load``1](MicroEngine.Definitions.DefinitionContext.md#MicroEngine_Definitions_DefinitionContext_Load__1_MicroEngine_Definitions_AssetReference_) turns it into the loaded object, owned by the scope that instantiates the
definition. In a file it is <code>{ "kind": "texture", "path": "sprites/enemy.png" }</code>, whatever the game's naming
policy.

 [EntityReference](MicroEngine.Definitions.EntityReference.md)

Another entity of the same definition, by its stable id ([Id](MicroEngine.Definitions.EntityDefinition.md#MicroEngine_Definitions_EntityDefinition_Id)): a door's target, a
patrol's next waypoint, a camera's subject. [Resolve](MicroEngine.Definitions.DefinitionContext.md#MicroEngine_Definitions_DefinitionContext_Resolve_MicroEngine_Definitions_EntityReference_) turns it into the instantiated
entity's <code>EntityId</code>, and validation reports one that names no entity. In a file it is the id as a string.

### Enums

 [DefinitionReadStatus](MicroEngine.Definitions.DefinitionReadStatus.md)

What [Read](MicroEngine.Definitions.SceneDefinitionFormat.md#MicroEngine_Definitions_SceneDefinitionFormat_Read_System_String_) found.

</div>
