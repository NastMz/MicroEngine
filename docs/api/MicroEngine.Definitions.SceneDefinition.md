# Class SceneDefinition

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Definitions](MicroEngine.Definitions.md)  
Assembly: MicroEngine.Definitions.dll  
Guide: [Levels as data](../guide/levels-as-data.md)  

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

```csharp
public sealed class SceneDefinition
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[SceneDefinition](MicroEngine.Definitions.SceneDefinition.md)

## Constructors

### <a id="MicroEngine_Definitions_SceneDefinition__ctor"></a> SceneDefinition\(\)

```csharp
public SceneDefinition()
```

## Properties

### <a id="MicroEngine_Definitions_SceneDefinition_Entities"></a> Entities

The entities, in order: instantiation creates them, and gives children their parents, in this order.

```csharp
public List<EntityDefinition> Entities { get; }
```

#### Property Value

 [List](https://learn.microsoft.com/dotnet/api/system.collections.generic.list\-1)<[EntityDefinition](MicroEngine.Definitions.EntityDefinition.md)\>

## Methods

### <a id="MicroEngine_Definitions_SceneDefinition_Entity_System_String_"></a> Entity\(string\)

Adds an entity with <code class="paramref">id</code> at the end and returns it, to configure it.

```csharp
public EntityDefinition Entity(string id)
```

#### Parameters

`id` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 [EntityDefinition](MicroEngine.Definitions.EntityDefinition.md)

### <a id="MicroEngine_Definitions_SceneDefinition_Find_System_String_"></a> Find\(string\)

The first entity whose id is <code class="paramref">id</code>, or null.

```csharp
public EntityDefinition? Find(string id)
```

#### Parameters

`id` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 [EntityDefinition](MicroEngine.Definitions.EntityDefinition.md)?

</div>
