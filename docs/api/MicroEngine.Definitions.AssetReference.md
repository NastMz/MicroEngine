# Struct AssetReference

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Definitions](MicroEngine.Definitions.md)  
Assembly: MicroEngine.Definitions.dll  
Guide: [Levels as data](../guide/levels-as-data.md)  

An asset named as the content store names it: its loader kind (<code>"texture"</code>, <code>"mesh"</code>, a game's own) and
its path in the game's content. It is data: it survives a save, a tool reads it without the asset, and
[Load``1](MicroEngine.Definitions.DefinitionContext.md#MicroEngine_Definitions_DefinitionContext_Load__1_MicroEngine_Definitions_AssetReference_) turns it into the loaded object, owned by the scope that instantiates the
definition. In a file it is <code>{ "kind": "texture", "path": "sprites/enemy.png" }</code>, whatever the game's naming
policy.

```csharp
[JsonConverter(typeof(AssetReferenceJsonConverter))]
public readonly struct AssetReference : IEquatable<AssetReference>
```

#### Implements

[IEquatable<AssetReference\>](https://learn.microsoft.com/dotnet/api/system.iequatable\-1)

## Constructors

### <a id="MicroEngine_Definitions_AssetReference__ctor_System_String_System_String_"></a> AssetReference\(string, string\)

An asset named as the content store names it: its loader kind (<code>"texture"</code>, <code>"mesh"</code>, a game's own) and
its path in the game's content. It is data: it survives a save, a tool reads it without the asset, and
[Load``1](MicroEngine.Definitions.DefinitionContext.md#MicroEngine_Definitions_DefinitionContext_Load__1_MicroEngine_Definitions_AssetReference_) turns it into the loaded object, owned by the scope that instantiates the
definition. In a file it is <code>{ "kind": "texture", "path": "sprites/enemy.png" }</code>, whatever the game's naming
policy.

```csharp
public AssetReference(string Kind, string Path)
```

#### Parameters

`Kind` [string](https://learn.microsoft.com/dotnet/api/system.string)

The loader kind it is loaded with.

`Path` [string](https://learn.microsoft.com/dotnet/api/system.string)

Its path in the content, with forward slashes.

## Properties

### <a id="MicroEngine_Definitions_AssetReference_IsNone"></a> IsNone

True for <code>default</code>: no asset.

```csharp
public bool IsNone { get; }
```

#### Property Value

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Definitions_AssetReference_Kind"></a> Kind

The loader kind it is loaded with.

```csharp
public string Kind { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Definitions_AssetReference_Path"></a> Path

Its path in the content, with forward slashes.

```csharp
public string Path { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

## Methods

### <a id="MicroEngine_Definitions_AssetReference_Deconstruct_System_String__System_String__"></a> Deconstruct\(out string, out string\)

```csharp
public void Deconstruct(out string Kind, out string Path)
```

#### Parameters

`Kind` [string](https://learn.microsoft.com/dotnet/api/system.string)

`Path` [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Definitions_AssetReference_Equals_System_Object_"></a> Equals\(object\)

```csharp
public override bool Equals(object obj)
```

#### Parameters

`obj` [object](https://learn.microsoft.com/dotnet/api/system.object)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Definitions_AssetReference_Equals_MicroEngine_Definitions_AssetReference_"></a> Equals\(AssetReference\)

```csharp
public bool Equals(AssetReference other)
```

#### Parameters

`other` [AssetReference](MicroEngine.Definitions.AssetReference.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Definitions_AssetReference_GetHashCode"></a> GetHashCode\(\)

```csharp
public override int GetHashCode()
```

#### Returns

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_Definitions_AssetReference_ToString"></a> ToString\(\)

```csharp
public override string ToString()
```

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

## Operators

### <a id="MicroEngine_Definitions_AssetReference_op_Equality_MicroEngine_Definitions_AssetReference_MicroEngine_Definitions_AssetReference_"></a> operator ==\(AssetReference, AssetReference\)

```csharp
public static bool operator ==(AssetReference left, AssetReference right)
```

#### Parameters

`left` [AssetReference](MicroEngine.Definitions.AssetReference.md)

`right` [AssetReference](MicroEngine.Definitions.AssetReference.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Definitions_AssetReference_op_Inequality_MicroEngine_Definitions_AssetReference_MicroEngine_Definitions_AssetReference_"></a> operator \!=\(AssetReference, AssetReference\)

```csharp
public static bool operator !=(AssetReference left, AssetReference right)
```

#### Parameters

`left` [AssetReference](MicroEngine.Definitions.AssetReference.md)

`right` [AssetReference](MicroEngine.Definitions.AssetReference.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

</div>
