# Class SceneInstance

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Definitions](MicroEngine.Definitions.md)  
Assembly: MicroEngine.Definitions.dll  
Guide: [Levels as data](../guide/levels-as-data.md)  

An instantiated definition: the map from its stable ids to the entities it created, and back.

```csharp
public sealed class SceneInstance
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[SceneInstance](MicroEngine.Definitions.SceneInstance.md)

## Constructors

### <a id="MicroEngine_Definitions_SceneInstance__ctor"></a> SceneInstance\(\)

```csharp
public SceneInstance()
```

## Properties

### <a id="MicroEngine_Definitions_SceneInstance_Entities"></a> Entities

The created entities by stable id.

```csharp
public IReadOnlyDictionary<string, EntityId> Entities { get; }
```

#### Property Value

 [IReadOnlyDictionary](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlydictionary\-2)<[string](https://learn.microsoft.com/dotnet/api/system.string), [EntityId](MicroEngine.Scenes.EntityId.md)\>

### <a id="MicroEngine_Definitions_SceneInstance_Item_System_String_"></a> this\[string\]

The entity created for <code class="paramref">id</code>.

```csharp
public EntityId this[string id] { get; }
```

#### Property Value

 [EntityId](MicroEngine.Scenes.EntityId.md)

#### Exceptions

 [KeyNotFoundException](https://learn.microsoft.com/dotnet/api/system.collections.generic.keynotfoundexception)

The definition has no such entity.

## Methods

### <a id="MicroEngine_Definitions_SceneInstance_IdOf_MicroEngine_Scenes_EntityId_"></a> IdOf\(EntityId\)

The stable id <code class="paramref">entity</code> was created for, or null for an entity this instance did not create.

```csharp
public string? IdOf(EntityId entity)
```

#### Parameters

`entity` [EntityId](MicroEngine.Scenes.EntityId.md)

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)?

### <a id="MicroEngine_Definitions_SceneInstance_TryGet_System_String_MicroEngine_Scenes_EntityId__"></a> TryGet\(string, out EntityId\)

The entity created for <code class="paramref">id</code>.

```csharp
public bool TryGet(string id, out EntityId entity)
```

#### Parameters

`id` [string](https://learn.microsoft.com/dotnet/api/system.string)

`entity` [EntityId](MicroEngine.Scenes.EntityId.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Definitions_SceneInstance_TryGetId_MicroEngine_Scenes_EntityId_System_String__"></a> TryGetId\(EntityId, out string?\)

The stable id <code class="paramref">entity</code> was created for.

```csharp
public bool TryGetId(EntityId entity, out string? id)
```

#### Parameters

`entity` [EntityId](MicroEngine.Scenes.EntityId.md)

`id` [string](https://learn.microsoft.com/dotnet/api/system.string)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

</div>
