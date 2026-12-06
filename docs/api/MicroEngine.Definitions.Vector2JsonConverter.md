# Class Vector2JsonConverter

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Definitions](MicroEngine.Definitions.md)  
Assembly: MicroEngine.Definitions.dll  
Guide: [Levels as data](../guide/levels-as-data.md)  

Converters that write `Vector2`, `Vector3` and `Quaternion` as arrays
(<code>[x, y]</code>, <code>[x, y, z]</code>, <code>[x, y, z, w]</code>), the form scene files use. System.Text.Json ignores the
fields of these types by default, so a component record with a vector names them in its
<code>JsonSerializerContext</code>:

```csharp
[JsonSourceGenerationOptions(Converters = [typeof(Vector2JsonConverter), typeof(Vector3JsonConverter)])]
[JsonSerializable(typeof(EnemyData))]
partial class LevelTypes : JsonSerializerContext;
```

Floats are written in their shortest exact form, so a value reads back bit for bit. This one reads and writes
`Vector2` as <code>[x, y]</code>.

```csharp
public sealed class Vector2JsonConverter : JsonConverter<Vector2>
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[JsonConverter](https://learn.microsoft.com/dotnet/api/system.text.json.serialization.jsonconverter) ← 
[JsonConverter<Vector2\>](https://learn.microsoft.com/dotnet/api/system.text.json.serialization.jsonconverter\-1) ← 
[Vector2JsonConverter](MicroEngine.Definitions.Vector2JsonConverter.md)

#### Inherited Members

[JsonConverter<Vector2\>.CanConvert\(Type\)](https://learn.microsoft.com/dotnet/api/system.text.json.serialization.jsonconverter\-1.canconvert), 
[JsonConverter<Vector2\>.Read\(ref Utf8JsonReader, Type, JsonSerializerOptions\)](https://learn.microsoft.com/dotnet/api/system.text.json.serialization.jsonconverter\-1.read), 
[JsonConverter<Vector2\>.Write\(Utf8JsonWriter, Vector2, JsonSerializerOptions\)](https://learn.microsoft.com/dotnet/api/system.text.json.serialization.jsonconverter\-1.write), 
[JsonConverter<Vector2\>.ReadAsPropertyName\(ref Utf8JsonReader, Type, JsonSerializerOptions\)](https://learn.microsoft.com/dotnet/api/system.text.json.serialization.jsonconverter\-1.readaspropertyname), 
[JsonConverter<Vector2\>.WriteAsPropertyName\(Utf8JsonWriter, Vector2, JsonSerializerOptions\)](https://learn.microsoft.com/dotnet/api/system.text.json.serialization.jsonconverter\-1.writeaspropertyname), 
[JsonConverter<Vector2\>.HandleNull](https://learn.microsoft.com/dotnet/api/system.text.json.serialization.jsonconverter\-1.handlenull), 
[JsonConverter<Vector2\>.Type](https://learn.microsoft.com/dotnet/api/system.text.json.serialization.jsonconverter\-1.type), 
[JsonConverter.CanConvert\(Type\)](https://learn.microsoft.com/dotnet/api/system.text.json.serialization.jsonconverter.canconvert), 
[JsonConverter.Type](https://learn.microsoft.com/dotnet/api/system.text.json.serialization.jsonconverter.type), 
[object.GetType\(\)](https://learn.microsoft.com/dotnet/api/system.object.gettype), 
[object.ToString\(\)](https://learn.microsoft.com/dotnet/api/system.object.tostring), 
[object.Equals\(object?\)](https://learn.microsoft.com/dotnet/api/system.object.equals\#system\-object\-equals\(system\-object\)), 
[object.Equals\(object?, object?\)](https://learn.microsoft.com/dotnet/api/system.object.equals\#system\-object\-equals\(system\-object\-system\-object\)), 
[object.ReferenceEquals\(object?, object?\)](https://learn.microsoft.com/dotnet/api/system.object.referenceequals), 
[object.GetHashCode\(\)](https://learn.microsoft.com/dotnet/api/system.object.gethashcode)

## Constructors

### <a id="MicroEngine_Definitions_Vector2JsonConverter__ctor"></a> Vector2JsonConverter\(\)

```csharp
public Vector2JsonConverter()
```

## Methods

### <a id="MicroEngine_Definitions_Vector2JsonConverter_Read_System_Text_Json_Utf8JsonReader__System_Type_System_Text_Json_JsonSerializerOptions_"></a> Read\(ref Utf8JsonReader, Type, JsonSerializerOptions\)

```csharp
public override Vector2 Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
```

#### Parameters

`reader` [Utf8JsonReader](https://learn.microsoft.com/dotnet/api/system.text.json.utf8jsonreader)

`typeToConvert` [Type](https://learn.microsoft.com/dotnet/api/system.type)

`options` [JsonSerializerOptions](https://learn.microsoft.com/dotnet/api/system.text.json.jsonserializeroptions)

#### Returns

 [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

### <a id="MicroEngine_Definitions_Vector2JsonConverter_Write_System_Text_Json_Utf8JsonWriter_System_Numerics_Vector2_System_Text_Json_JsonSerializerOptions_"></a> Write\(Utf8JsonWriter, Vector2, JsonSerializerOptions\)

```csharp
public override void Write(Utf8JsonWriter writer, Vector2 value, JsonSerializerOptions options)
```

#### Parameters

`writer` [Utf8JsonWriter](https://learn.microsoft.com/dotnet/api/system.text.json.utf8jsonwriter)

`value` [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

`options` [JsonSerializerOptions](https://learn.microsoft.com/dotnet/api/system.text.json.jsonserializeroptions)

</div>
