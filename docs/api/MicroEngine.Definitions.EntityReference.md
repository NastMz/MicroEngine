# Struct EntityReference

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Definitions](MicroEngine.Definitions.md)  
Assembly: MicroEngine.Definitions.dll  
Guide: [Levels as data](../guide/levels-as-data.md)  

Another entity of the same definition, by its stable id ([Id](MicroEngine.Definitions.EntityDefinition.md#MicroEngine_Definitions_EntityDefinition_Id)): a door's target, a
patrol's next waypoint, a camera's subject. [Resolve](MicroEngine.Definitions.DefinitionContext.md#MicroEngine_Definitions_DefinitionContext_Resolve_MicroEngine_Definitions_EntityReference_) turns it into the instantiated
entity's <code>EntityId</code>, and validation reports one that names no entity. In a file it is the id as a string.

```csharp
[JsonConverter(typeof(EntityReferenceJsonConverter))]
public readonly struct EntityReference : IEquatable<EntityReference>
```

#### Implements

[IEquatable<EntityReference\>](https://learn.microsoft.com/dotnet/api/system.iequatable\-1)

## Constructors

### <a id="MicroEngine_Definitions_EntityReference__ctor_System_String_"></a> EntityReference\(string\)

Another entity of the same definition, by its stable id ([Id](MicroEngine.Definitions.EntityDefinition.md#MicroEngine_Definitions_EntityDefinition_Id)): a door's target, a
patrol's next waypoint, a camera's subject. [Resolve](MicroEngine.Definitions.DefinitionContext.md#MicroEngine_Definitions_DefinitionContext_Resolve_MicroEngine_Definitions_EntityReference_) turns it into the instantiated
entity's <code>EntityId</code>, and validation reports one that names no entity. In a file it is the id as a string.

```csharp
public EntityReference(string Id)
```

#### Parameters

`Id` [string](https://learn.microsoft.com/dotnet/api/system.string)

The referenced entity's stable id.

## Properties

### <a id="MicroEngine_Definitions_EntityReference_Id"></a> Id

The referenced entity's stable id.

```csharp
public string Id { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Definitions_EntityReference_IsNone"></a> IsNone

True for <code>default</code> or an empty id: no entity.

```csharp
public bool IsNone { get; }
```

#### Property Value

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

## Methods

### <a id="MicroEngine_Definitions_EntityReference_Deconstruct_System_String__"></a> Deconstruct\(out string\)

```csharp
public void Deconstruct(out string Id)
```

#### Parameters

`Id` [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Definitions_EntityReference_Equals_System_Object_"></a> Equals\(object\)

```csharp
public override bool Equals(object obj)
```

#### Parameters

`obj` [object](https://learn.microsoft.com/dotnet/api/system.object)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Definitions_EntityReference_Equals_MicroEngine_Definitions_EntityReference_"></a> Equals\(EntityReference\)

```csharp
public bool Equals(EntityReference other)
```

#### Parameters

`other` [EntityReference](MicroEngine.Definitions.EntityReference.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Definitions_EntityReference_GetHashCode"></a> GetHashCode\(\)

```csharp
public override int GetHashCode()
```

#### Returns

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_Definitions_EntityReference_ToString"></a> ToString\(\)

```csharp
public override string ToString()
```

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

## Operators

### <a id="MicroEngine_Definitions_EntityReference_op_Equality_MicroEngine_Definitions_EntityReference_MicroEngine_Definitions_EntityReference_"></a> operator ==\(EntityReference, EntityReference\)

```csharp
public static bool operator ==(EntityReference left, EntityReference right)
```

#### Parameters

`left` [EntityReference](MicroEngine.Definitions.EntityReference.md)

`right` [EntityReference](MicroEngine.Definitions.EntityReference.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Definitions_EntityReference_op_Inequality_MicroEngine_Definitions_EntityReference_MicroEngine_Definitions_EntityReference_"></a> operator \!=\(EntityReference, EntityReference\)

```csharp
public static bool operator !=(EntityReference left, EntityReference right)
```

#### Parameters

`left` [EntityReference](MicroEngine.Definitions.EntityReference.md)

`right` [EntityReference](MicroEngine.Definitions.EntityReference.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

</div>
