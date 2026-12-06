# Class DefinitionType

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Definitions](MicroEngine.Definitions.md)  
Assembly: MicroEngine.Definitions.dll  
Guide: [Levels as data](../guide/levels-as-data.md)  

One registered component type: its stable [Name](MicroEngine.Definitions.DefinitionType.md#MicroEngine_Definitions_DefinitionType_Name), its data type and the game's metadata for it, from
which come its [Fields](MicroEngine.Definitions.DefinitionType.md#MicroEngine_Definitions_DefinitionType_Fields). Through it a tool reads and edits a component's values by name, makes a new
one with the type's defaults, and turns one into JSON and back, all without reflection.

```csharp
public sealed class DefinitionType
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[DefinitionType](MicroEngine.Definitions.DefinitionType.md)

## Properties

### <a id="MicroEngine_Definitions_DefinitionType_DataType"></a> DataType

The C# type of the component's data.

```csharp
public Type DataType { get; }
```

#### Property Value

 [Type](https://learn.microsoft.com/dotnet/api/system.type)

### <a id="MicroEngine_Definitions_DefinitionType_Fields"></a> Fields

The data's fields, in the order the metadata lists them, named as they are in files (the game's naming policy
applies). Each one reads its value from a component; [With](MicroEngine.Definitions.DefinitionType.md#MicroEngine_Definitions_DefinitionType_With_System_Object_System_String_System_Object_) writes one.

```csharp
public IReadOnlyList<DefinitionField> Fields { get; }
```

#### Property Value

 [IReadOnlyList](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist\-1)<[DefinitionField](MicroEngine.Definitions.DefinitionField.md)\>

### <a id="MicroEngine_Definitions_DefinitionType_Name"></a> Name

The stable name files use.

```csharp
public string Name { get; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Definitions_DefinitionType_TypeInfo"></a> TypeInfo

The game's source-generated metadata for [DataType](MicroEngine.Definitions.DefinitionType.md#MicroEngine_Definitions_DefinitionType_DataType) (its options decide names and converters).

```csharp
public JsonTypeInfo TypeInfo { get; }
```

#### Property Value

 [JsonTypeInfo](https://learn.microsoft.com/dotnet/api/system.text.json.serialization.metadata.jsontypeinfo)

## Methods

### <a id="MicroEngine_Definitions_DefinitionType_Field_System_String_"></a> Field\(string\)

The field named <code class="paramref">name</code> (as in files), or null.

```csharp
public DefinitionField? Field(string name)
```

#### Parameters

`name` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 [DefinitionField](MicroEngine.Definitions.DefinitionField.md)?

### <a id="MicroEngine_Definitions_DefinitionType_FromJson_System_Text_Json_Nodes_JsonObject_"></a> FromJson\(JsonObject\)

A component read from its JSON object.

```csharp
public object FromJson(JsonObject json)
```

#### Parameters

`json` [JsonObject](https://learn.microsoft.com/dotnet/api/system.text.json.nodes.jsonobject)

#### Returns

 [object](https://learn.microsoft.com/dotnet/api/system.object)

#### Exceptions

 [JsonException](https://learn.microsoft.com/dotnet/api/system.text.json.jsonexception)

The JSON does not fit the type.

### <a id="MicroEngine_Definitions_DefinitionType_New"></a> New\(\)

A component with the type's defaults: what an editor adds when a person picks the type.

```csharp
public object New()
```

#### Returns

 [object](https://learn.microsoft.com/dotnet/api/system.object)

### <a id="MicroEngine_Definitions_DefinitionType_ToJson_System_Object_"></a> ToJson\(object\)

The component <code class="paramref">data</code> as a JSON object, as a file holds it.

```csharp
public JsonObject ToJson(object data)
```

#### Parameters

`data` [object](https://learn.microsoft.com/dotnet/api/system.object)

#### Returns

 [JsonObject](https://learn.microsoft.com/dotnet/api/system.text.json.nodes.jsonobject)

### <a id="MicroEngine_Definitions_DefinitionType_ToString"></a> ToString\(\)

```csharp
public override string ToString()
```

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Definitions_DefinitionType_With_System_Object_System_String_System_Object_"></a> With\(object, string, object?\)

A copy of <code class="paramref">data</code> with the field <code class="paramref">field</code> set to <code class="paramref">value</code>: how a
tool edits a component whose type it does not know at compile time. The copy goes through the type's JSON form,
so records with <code>init</code> properties and constructors are edited as they would be read from a file.

```csharp
public object With(object data, string field, object? value)
```

#### Parameters

`data` [object](https://learn.microsoft.com/dotnet/api/system.object)

`field` [string](https://learn.microsoft.com/dotnet/api/system.string)

`value` [object](https://learn.microsoft.com/dotnet/api/system.object)?

#### Returns

 [object](https://learn.microsoft.com/dotnet/api/system.object)

#### Exceptions

 [ArgumentException](https://learn.microsoft.com/dotnet/api/system.argumentexception)

The type has no such field.

 [JsonException](https://learn.microsoft.com/dotnet/api/system.text.json.jsonexception)

The value does not fit the field.

</div>
