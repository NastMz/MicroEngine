# Struct ChildAttachments<T\>

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Scenes](MicroEngine.Scenes.md)  
Assembly: MicroEngine.Scene.dll  
Guide: [Scenes](../manual/scenes.md)  

The attachments of type <code class="typeparamref">T</code> of an entity's live direct children, in parenting order
([Children``1](MicroEngine.Scenes.IWorld.md#MicroEngine_Scenes_IWorld_Children__1_MicroEngine_Scenes_EntityId_)); empty for a parent that does not exist. Its own [Count](MicroEngine.Scenes.md),
[Any](MicroEngine.Scenes.md), [TryFirst](MicroEngine.Scenes.md) and [FirstOrDefault](MicroEngine.Scenes.md) walk without allocating.

```csharp
public readonly struct ChildAttachments<T> : IEnumerable<T>, IEnumerable where T : class
```

#### Type Parameters

`T` 

#### Implements

[IEnumerable<T\>](https://learn.microsoft.com/dotnet/api/system.collections.generic.ienumerable\-1), 
[IEnumerable](https://learn.microsoft.com/dotnet/api/system.collections.ienumerable)

## Methods

### <a id="MicroEngine_Scenes_ChildAttachments_1_Any"></a> Any\(\)

Whether a child has the attachment.

```csharp
public bool Any()
```

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Scenes_ChildAttachments_1_Count"></a> Count\(\)

How many children have the attachment now. It walks them: keep the number when it is needed more than once.

```csharp
public int Count()
```

#### Returns

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_Scenes_ChildAttachments_1_FirstOrDefault"></a> FirstOrDefault\(\)

The attachment of the first child that has one, or null when none has.

```csharp
public T? FirstOrDefault()
```

#### Returns

 T?

### <a id="MicroEngine_Scenes_ChildAttachments_1_GetEnumerator"></a> GetEnumerator\(\)

Starts a walk over the children the entity has now.

```csharp
public ChildAttachments<T>.Enumerator GetEnumerator()
```

#### Returns

 [ChildAttachments](MicroEngine.Scenes.ChildAttachments\-1.md)<T\>.[Enumerator](MicroEngine.Scenes.ChildAttachments\-1.Enumerator.md)

### <a id="MicroEngine_Scenes_ChildAttachments_1_TryFirst__0__"></a> TryFirst\(out T?\)

The attachment of the first child that has one; false, and null, when none has.

```csharp
public bool TryFirst(out T? first)
```

#### Parameters

`first` T?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

</div>
