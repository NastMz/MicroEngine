# Class EntityDefinition

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Definitions](MicroEngine.Definitions.md)  
Assembly: MicroEngine.Definitions.dll  
Guide: [Levels as data](../guide/levels-as-data.md)  

One entity of a [SceneDefinition](MicroEngine.Definitions.SceneDefinition.md): a stable id, an optional name and parent, a transform (the world's
[Transform](MicroEngine.Scenes.Transform.md), stored in 3D; a 2D game uses the 2D helpers and never sees a Z) and its components.
A component is an object of a type registered in [DefinitionTypes](MicroEngine.Definitions.DefinitionTypes.md) (a record of the game's, the
configuration of its behaviour), or an [UnknownComponent](MicroEngine.Definitions.UnknownComponent.md) a file named but no registered type matches.
The fluent methods return the entity, so one statement configures it.

```csharp
public sealed class EntityDefinition
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[EntityDefinition](MicroEngine.Definitions.EntityDefinition.md)

## Constructors

### <a id="MicroEngine_Definitions_EntityDefinition__ctor_System_String_"></a> EntityDefinition\(string\)

An entity with <code class="paramref">id</code> at the identity transform, with no parent and no components.

```csharp
public EntityDefinition(string id)
```

#### Parameters

`id` [string](https://learn.microsoft.com/dotnet/api/system.string)

## Properties

### <a id="MicroEngine_Definitions_EntityDefinition_Components"></a> Components

The components, in order: instantiation creates them in this order.

```csharp
public List<object> Components { get; }
```

#### Property Value

 [List](https://learn.microsoft.com/dotnet/api/system.collections.generic.list\-1)<[object](https://learn.microsoft.com/dotnet/api/system.object)\>

### <a id="MicroEngine_Definitions_EntityDefinition_Id"></a> Id

The stable id: unique in its definition, kept by files, used by parents and [EntityReference](MicroEngine.Definitions.EntityReference.md)s.

```csharp
public string Id { get; set; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Definitions_EntityDefinition_Name"></a> Name

A name for people (an editor's outline); null for none. Not an identity.

```csharp
public string? Name { get; set; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)?

### <a id="MicroEngine_Definitions_EntityDefinition_Parent"></a> Parent

The parent's id, or null for a root.

```csharp
public string? Parent { get; set; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)?

### <a id="MicroEngine_Definitions_EntityDefinition_Transform"></a> Transform

The transform relative to the parent.

```csharp
public Transform Transform { get; set; }
```

#### Property Value

 [Transform](MicroEngine.Scenes.Transform.md)

## Methods

### <a id="MicroEngine_Definitions_EntityDefinition_At_System_Numerics_Vector2_"></a> At\(Vector2\)

Sets X and Y of the position (Z stays).

```csharp
public EntityDefinition At(Vector2 position)
```

#### Parameters

`position` [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

#### Returns

 [EntityDefinition](MicroEngine.Definitions.EntityDefinition.md)

### <a id="MicroEngine_Definitions_EntityDefinition_At_System_Numerics_Vector3_"></a> At\(Vector3\)

Sets the position.

```csharp
public EntityDefinition At(Vector3 position)
```

#### Parameters

`position` [Vector3](https://learn.microsoft.com/dotnet/api/system.numerics.vector3)

#### Returns

 [EntityDefinition](MicroEngine.Definitions.EntityDefinition.md)

### <a id="MicroEngine_Definitions_EntityDefinition_ChildOf_System_String_"></a> ChildOf\(string\)

Sets [Parent](MicroEngine.Definitions.EntityDefinition.md#MicroEngine_Definitions_EntityDefinition_Parent).

```csharp
public EntityDefinition ChildOf(string parent)
```

#### Parameters

`parent` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 [EntityDefinition](MicroEngine.Definitions.EntityDefinition.md)

### <a id="MicroEngine_Definitions_EntityDefinition_Get__1"></a> Get<T\>\(\)

The component of type <code class="typeparamref">T</code>, or null.

```csharp
public T? Get<T>() where T : class
```

#### Returns

 T?

#### Type Parameters

`T` 

### <a id="MicroEngine_Definitions_EntityDefinition_Named_System_String_"></a> Named\(string\)

Sets [Name](MicroEngine.Definitions.EntityDefinition.md#MicroEngine_Definitions_EntityDefinition_Name).

```csharp
public EntityDefinition Named(string name)
```

#### Parameters

`name` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 [EntityDefinition](MicroEngine.Definitions.EntityDefinition.md)

### <a id="MicroEngine_Definitions_EntityDefinition_Rotated_System_Single_"></a> Rotated\(float\)

Sets the rotation about Z, in radians.

```csharp
public EntityDefinition Rotated(float radians)
```

#### Parameters

`radians` [float](https://learn.microsoft.com/dotnet/api/system.single)

#### Returns

 [EntityDefinition](MicroEngine.Definitions.EntityDefinition.md)

### <a id="MicroEngine_Definitions_EntityDefinition_Rotated_System_Numerics_Quaternion_"></a> Rotated\(Quaternion\)

Sets the rotation.

```csharp
public EntityDefinition Rotated(Quaternion rotation)
```

#### Parameters

`rotation` [Quaternion](https://learn.microsoft.com/dotnet/api/system.numerics.quaternion)

#### Returns

 [EntityDefinition](MicroEngine.Definitions.EntityDefinition.md)

### <a id="MicroEngine_Definitions_EntityDefinition_Scaled_System_Numerics_Vector2_"></a> Scaled\(Vector2\)

Sets X and Y of the scale (Z stays).

```csharp
public EntityDefinition Scaled(Vector2 scale)
```

#### Parameters

`scale` [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

#### Returns

 [EntityDefinition](MicroEngine.Definitions.EntityDefinition.md)

### <a id="MicroEngine_Definitions_EntityDefinition_Scaled_System_Numerics_Vector3_"></a> Scaled\(Vector3\)

Sets the scale.

```csharp
public EntityDefinition Scaled(Vector3 scale)
```

#### Parameters

`scale` [Vector3](https://learn.microsoft.com/dotnet/api/system.numerics.vector3)

#### Returns

 [EntityDefinition](MicroEngine.Definitions.EntityDefinition.md)

### <a id="MicroEngine_Definitions_EntityDefinition_Set_System_Object_"></a> Set\(object\)

Replaces the component of the same runtime type as <code class="paramref">component</code> in its place (an edited copy of
a record, for instance), or adds it at the end when there is none.

```csharp
public void Set(object component)
```

#### Parameters

`component` [object](https://learn.microsoft.com/dotnet/api/system.object)

### <a id="MicroEngine_Definitions_EntityDefinition_With_System_Object_"></a> With\(object\)

Adds <code class="paramref">component</code>, or replaces the one of the same type in its place.

```csharp
public EntityDefinition With(object component)
```

#### Parameters

`component` [object](https://learn.microsoft.com/dotnet/api/system.object)

#### Returns

 [EntityDefinition](MicroEngine.Definitions.EntityDefinition.md)

</div>
