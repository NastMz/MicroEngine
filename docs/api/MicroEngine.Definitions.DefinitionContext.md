# Class DefinitionContext

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Definitions](MicroEngine.Definitions.md)  
Assembly: MicroEngine.Definitions.dll  
Guide: [Levels as data](../guide/levels-as-data.md)  

What a component type's create function is given while a definition is instantiated: the world, the entity being
built and its definition, the other entities by stable id, and the asset scope that owns what the definition loads.
Every entity of the definition exists before the first create function runs, so references resolve in any order.

```csharp
public sealed class DefinitionContext
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[DefinitionContext](MicroEngine.Definitions.DefinitionContext.md)

## Properties

### <a id="MicroEngine_Definitions_DefinitionContext_Assets"></a> Assets

The scope assets load through.

```csharp
public AssetScope Assets { get; }
```

#### Property Value

 [AssetScope](MicroEngine.Content.AssetScope.md)

#### Exceptions

 [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)

The definition was instantiated without one.

### <a id="MicroEngine_Definitions_DefinitionContext_Definition"></a> Definition

The entity's definition (its id, name and other components).

```csharp
public EntityDefinition Definition { get; }
```

#### Property Value

 [EntityDefinition](MicroEngine.Definitions.EntityDefinition.md)

### <a id="MicroEngine_Definitions_DefinitionContext_Entity"></a> Entity

The entity being built.

```csharp
public EntityId Entity { get; }
```

#### Property Value

 [EntityId](MicroEngine.Scenes.EntityId.md)

### <a id="MicroEngine_Definitions_DefinitionContext_World"></a> World

The world the definition is instantiated into.

```csharp
public IWorld World { get; }
```

#### Property Value

 [IWorld](MicroEngine.Scenes.IWorld.md)

## Methods

### <a id="MicroEngine_Definitions_DefinitionContext_Attach__1___0_"></a> Attach<T\>\(T\)

Attaches <code class="paramref">attachment</code> to [Entity](MicroEngine.Definitions.DefinitionContext.md#MicroEngine_Definitions_DefinitionContext_Entity) under <code class="typeparamref">T</code> and returns it.

```csharp
public T Attach<T>(T attachment) where T : class
```

#### Parameters

`attachment` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Definitions_DefinitionContext_Load__1_MicroEngine_Definitions_AssetReference_"></a> Load<T\>\(AssetReference\)

Loads <code class="paramref">reference</code> through [Assets](MicroEngine.Definitions.DefinitionContext.md#MicroEngine_Definitions_DefinitionContext_Assets) with its kind's loader and returns the object; the
scope holds it until it is disposed, so one load per reference is shared by every entity that names it.

```csharp
public T Load<T>(AssetReference reference) where T : class
```

#### Parameters

`reference` [AssetReference](MicroEngine.Definitions.AssetReference.md)

#### Returns

 T

#### Type Parameters

`T` 

#### Exceptions

 [ArgumentException](https://learn.microsoft.com/dotnet/api/system.argumentexception)

The reference is none.

### <a id="MicroEngine_Definitions_DefinitionContext_LoadOrNull__1_MicroEngine_Definitions_AssetReference_"></a> LoadOrNull<T\>\(AssetReference\)

Loads <code class="paramref">reference</code> as [Load``1](MicroEngine.Definitions.DefinitionContext.md#MicroEngine_Definitions_DefinitionContext_Load__1_MicroEngine_Definitions_AssetReference_) does, or gives null for none.

```csharp
public T? LoadOrNull<T>(AssetReference reference) where T : class
```

#### Parameters

`reference` [AssetReference](MicroEngine.Definitions.AssetReference.md)

#### Returns

 T?

#### Type Parameters

`T` 

### <a id="MicroEngine_Definitions_DefinitionContext_Resolve_MicroEngine_Definitions_EntityReference_"></a> Resolve\(EntityReference\)

The entity <code class="paramref">reference</code> names.

```csharp
public EntityId Resolve(EntityReference reference)
```

#### Parameters

`reference` [EntityReference](MicroEngine.Definitions.EntityReference.md)

#### Returns

 [EntityId](MicroEngine.Scenes.EntityId.md)

#### Exceptions

 [KeyNotFoundException](https://learn.microsoft.com/dotnet/api/system.collections.generic.keynotfoundexception)

It names no entity of the definition (validation reports this first).

### <a id="MicroEngine_Definitions_DefinitionContext_TryResolve_MicroEngine_Definitions_EntityReference_MicroEngine_Scenes_EntityId__"></a> TryResolve\(EntityReference, out EntityId\)

The entity <code class="paramref">reference</code> names, or false for none.

```csharp
public bool TryResolve(EntityReference reference, out EntityId entity)
```

#### Parameters

`reference` [EntityReference](MicroEngine.Definitions.EntityReference.md)

`entity` [EntityId](MicroEngine.Scenes.EntityId.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

</div>
