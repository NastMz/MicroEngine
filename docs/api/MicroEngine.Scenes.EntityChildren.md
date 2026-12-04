# Struct EntityChildren

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Scenes](MicroEngine.Scenes.md)  
Assembly: MicroEngine.Scene.dll  
Guide: [Scenes](../manual/scenes.md)  

The live direct children of an entity, in parenting order ([Children](MicroEngine.Scenes.IWorld.md#MicroEngine_Scenes_IWorld_Children_MicroEngine_Scenes_EntityId_)); empty for a parent that
does not exist. Its own [Count](MicroEngine.Scenes.EntityChildren.md#MicroEngine_Scenes_EntityChildren_Count), [Any](MicroEngine.Scenes.EntityChildren.md#MicroEngine_Scenes_EntityChildren_Any), [TryFirst](MicroEngine.Scenes.EntityChildren.md#MicroEngine_Scenes_EntityChildren_TryFirst_MicroEngine_Scenes_EntityId__) and
[FirstOrDefault](MicroEngine.Scenes.EntityChildren.md#MicroEngine_Scenes_EntityChildren_FirstOrDefault) walk without allocating.

```csharp
public readonly struct EntityChildren : IEnumerable<EntityId>, IEnumerable
```

#### Implements

[IEnumerable<EntityId\>](https://learn.microsoft.com/dotnet/api/system.collections.generic.ienumerable\-1), 
[IEnumerable](https://learn.microsoft.com/dotnet/api/system.collections.ienumerable)

## Methods

### <a id="MicroEngine_Scenes_EntityChildren_Any"></a> Any\(\)

Whether the entity has a live child.

```csharp
public bool Any()
```

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Scenes_EntityChildren_Count"></a> Count\(\)

How many live children the entity has now. It walks them: keep the number when it is needed more than once.

```csharp
public int Count()
```

#### Returns

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_Scenes_EntityChildren_FirstOrDefault"></a> FirstOrDefault\(\)

The first live child, or [None](MicroEngine.Scenes.EntityId.md#MicroEngine_Scenes_EntityId_None) when there is none.

```csharp
public EntityId FirstOrDefault()
```

#### Returns

 [EntityId](MicroEngine.Scenes.EntityId.md)

### <a id="MicroEngine_Scenes_EntityChildren_GetEnumerator"></a> GetEnumerator\(\)

Starts a walk over the children the entity has now.

```csharp
public EntityChildren.Enumerator GetEnumerator()
```

#### Returns

 [EntityChildren](MicroEngine.Scenes.EntityChildren.md).[Enumerator](MicroEngine.Scenes.EntityChildren.Enumerator.md)

### <a id="MicroEngine_Scenes_EntityChildren_TryFirst_MicroEngine_Scenes_EntityId__"></a> TryFirst\(out EntityId\)

The first live child; false, and [None](MicroEngine.Scenes.EntityId.md#MicroEngine_Scenes_EntityId_None), when there is none.

```csharp
public bool TryFirst(out EntityId first)
```

#### Parameters

`first` [EntityId](MicroEngine.Scenes.EntityId.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

</div>
