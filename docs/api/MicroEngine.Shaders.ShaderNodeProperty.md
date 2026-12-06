# Class ShaderNodeProperty

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

A setting of a node type: a value that is not a connection (a blend mode, a swizzle's mask).

```csharp
public sealed record ShaderNodeProperty : IEquatable<ShaderNodeProperty>
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[ShaderNodeProperty](MicroEngine.Shaders.ShaderNodeProperty.md)

#### Implements

[IEquatable<ShaderNodeProperty\>](https://learn.microsoft.com/dotnet/api/system.iequatable\-1)

## Constructors

### <a id="MicroEngine_Shaders_ShaderNodeProperty__ctor_System_String_System_String_System_Collections_Generic_IReadOnlyList_System_String__System_String_"></a> ShaderNodeProperty\(string, string, IReadOnlyList<string\>, string\)

A setting of a node type: a value that is not a connection (a blend mode, a swizzle's mask).

```csharp
public ShaderNodeProperty(string Name, string Default, IReadOnlyList<string> Choices, string Description)
```

#### Parameters

`Name` [string](https://learn.microsoft.com/dotnet/api/system.string)

The property's name in [Properties](MicroEngine.Shaders.ShaderGraphNode.md#MicroEngine_Shaders_ShaderGraphNode_Properties).

`Default` [string](https://learn.microsoft.com/dotnet/api/system.string)

Its value when a node does not set it.

`Choices` [IReadOnlyList](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist\-1)<[string](https://learn.microsoft.com/dotnet/api/system.string)\>

The values it accepts, or empty for free text the node type checks.

`Description` [string](https://learn.microsoft.com/dotnet/api/system.string)

What it does.

## Properties

### <a id="MicroEngine_Shaders_ShaderNodeProperty_Choices"></a> Choices

The values it accepts, or empty for free text the node type checks.

```csharp
public IReadOnlyList<string> Choices { get; init; }
```

#### Property Value

 [IReadOnlyList](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist\-1)<[string](https://learn.microsoft.com/dotnet/api/system.string)\>

### <a id="MicroEngine_Shaders_ShaderNodeProperty_Default"></a> Default

Its value when a node does not set it.

```csharp
public string Default { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderNodeProperty_Description"></a> Description

What it does.

```csharp
public string Description { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderNodeProperty_Name"></a> Name

The property's name in [Properties](MicroEngine.Shaders.ShaderGraphNode.md#MicroEngine_Shaders_ShaderGraphNode_Properties).

```csharp
public string Name { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

## Methods

### <a id="MicroEngine_Shaders_ShaderNodeProperty__Clone__"></a> <Clone\>$\(\)

```csharp
public ShaderNodeProperty <Clone>$()
```

#### Returns

 [ShaderNodeProperty](MicroEngine.Shaders.ShaderNodeProperty.md)

### <a id="MicroEngine_Shaders_ShaderNodeProperty_Deconstruct_System_String__System_String__System_Collections_Generic_IReadOnlyList_System_String___System_String__"></a> Deconstruct\(out string, out string, out IReadOnlyList<string\>, out string\)

```csharp
public void Deconstruct(out string Name, out string Default, out IReadOnlyList<string> Choices, out string Description)
```

#### Parameters

`Name` [string](https://learn.microsoft.com/dotnet/api/system.string)

`Default` [string](https://learn.microsoft.com/dotnet/api/system.string)

`Choices` [IReadOnlyList](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist\-1)<[string](https://learn.microsoft.com/dotnet/api/system.string)\>

`Description` [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderNodeProperty_Equals_System_Object_"></a> Equals\(object?\)

```csharp
public override bool Equals(object? obj)
```

#### Parameters

`obj` [object](https://learn.microsoft.com/dotnet/api/system.object)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderNodeProperty_Equals_MicroEngine_Shaders_ShaderNodeProperty_"></a> Equals\(ShaderNodeProperty?\)

```csharp
public bool Equals(ShaderNodeProperty? other)
```

#### Parameters

`other` [ShaderNodeProperty](MicroEngine.Shaders.ShaderNodeProperty.md)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderNodeProperty_GetHashCode"></a> GetHashCode\(\)

```csharp
public override int GetHashCode()
```

#### Returns

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_Shaders_ShaderNodeProperty_ToString"></a> ToString\(\)

```csharp
public override string ToString()
```

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

## Operators

### <a id="MicroEngine_Shaders_ShaderNodeProperty_op_Equality_MicroEngine_Shaders_ShaderNodeProperty_MicroEngine_Shaders_ShaderNodeProperty_"></a> operator ==\(ShaderNodeProperty?, ShaderNodeProperty?\)

```csharp
public static bool operator ==(ShaderNodeProperty? left, ShaderNodeProperty? right)
```

#### Parameters

`left` [ShaderNodeProperty](MicroEngine.Shaders.ShaderNodeProperty.md)?

`right` [ShaderNodeProperty](MicroEngine.Shaders.ShaderNodeProperty.md)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderNodeProperty_op_Inequality_MicroEngine_Shaders_ShaderNodeProperty_MicroEngine_Shaders_ShaderNodeProperty_"></a> operator \!=\(ShaderNodeProperty?, ShaderNodeProperty?\)

```csharp
public static bool operator !=(ShaderNodeProperty? left, ShaderNodeProperty? right)
```

#### Parameters

`left` [ShaderNodeProperty](MicroEngine.Shaders.ShaderNodeProperty.md)?

`right` [ShaderNodeProperty](MicroEngine.Shaders.ShaderNodeProperty.md)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

</div>
