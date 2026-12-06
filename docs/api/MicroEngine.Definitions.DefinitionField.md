# Class DefinitionField

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Definitions](MicroEngine.Definitions.md)  
Assembly: MicroEngine.Definitions.dll  
Guide: [Levels as data](../guide/levels-as-data.md)  

One field of a [DefinitionType](MicroEngine.Definitions.DefinitionType.md): its name in files, its type and its value in a component.

```csharp
public sealed class DefinitionField
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[DefinitionField](MicroEngine.Definitions.DefinitionField.md)

## Properties

### <a id="MicroEngine_Definitions_DefinitionField_Name"></a> Name

The name in files.

```csharp
public string Name { get; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Definitions_DefinitionField_Type"></a> Type

The field's C# type: what an inspector shows an editor for (a number, a vector, an [AssetReference](MicroEngine.Definitions.AssetReference.md)...).

```csharp
public Type Type { get; }
```

#### Property Value

 [Type](https://learn.microsoft.com/dotnet/api/system.type)

### <a id="MicroEngine_Definitions_DefinitionField_TypeInfo"></a> TypeInfo

The metadata of the field's type, from the same context as its owner.

```csharp
public JsonTypeInfo TypeInfo { get; }
```

#### Property Value

 [JsonTypeInfo](https://learn.microsoft.com/dotnet/api/system.text.json.serialization.metadata.jsontypeinfo)

## Methods

### <a id="MicroEngine_Definitions_DefinitionField_Get_System_Object_"></a> Get\(object\)

The field's value in <code class="paramref">data</code>.

```csharp
public object? Get(object data)
```

#### Parameters

`data` [object](https://learn.microsoft.com/dotnet/api/system.object)

#### Returns

 [object](https://learn.microsoft.com/dotnet/api/system.object)?

### <a id="MicroEngine_Definitions_DefinitionField_ToString"></a> ToString\(\)

```csharp
public override string ToString()
```

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

</div>
