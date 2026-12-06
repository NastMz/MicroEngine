# Class AssetReferenceJsonConverter

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Definitions](MicroEngine.Definitions.md)  
Assembly: MicroEngine.Definitions.dll  
Guide: [Levels as data](../guide/levels-as-data.md)  

Reads and writes [AssetReference](MicroEngine.Definitions.AssetReference.md) as <code>{ "kind": ..., "path": ... }</code>, or <code>null</code> for none.

```csharp
public sealed class AssetReferenceJsonConverter : JsonConverter<AssetReference>
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[JsonConverter](https://learn.microsoft.com/dotnet/api/system.text.json.serialization.jsonconverter) ← 
[JsonConverter<AssetReference\>](https://learn.microsoft.com/dotnet/api/system.text.json.serialization.jsonconverter\-1) ← 
[AssetReferenceJsonConverter](MicroEngine.Definitions.AssetReferenceJsonConverter.md)

#### Inherited Members

[JsonConverter<AssetReference\>.CanConvert\(Type\)](https://learn.microsoft.com/dotnet/api/system.text.json.serialization.jsonconverter\-1.canconvert), 
[JsonConverter<AssetReference\>.Read\(ref Utf8JsonReader, Type, JsonSerializerOptions\)](https://learn.microsoft.com/dotnet/api/system.text.json.serialization.jsonconverter\-1.read), 
[JsonConverter<AssetReference\>.Write\(Utf8JsonWriter, AssetReference, JsonSerializerOptions\)](https://learn.microsoft.com/dotnet/api/system.text.json.serialization.jsonconverter\-1.write), 
[JsonConverter<AssetReference\>.ReadAsPropertyName\(ref Utf8JsonReader, Type, JsonSerializerOptions\)](https://learn.microsoft.com/dotnet/api/system.text.json.serialization.jsonconverter\-1.readaspropertyname), 
[JsonConverter<AssetReference\>.WriteAsPropertyName\(Utf8JsonWriter, AssetReference, JsonSerializerOptions\)](https://learn.microsoft.com/dotnet/api/system.text.json.serialization.jsonconverter\-1.writeaspropertyname), 
[JsonConverter<AssetReference\>.HandleNull](https://learn.microsoft.com/dotnet/api/system.text.json.serialization.jsonconverter\-1.handlenull), 
[JsonConverter<AssetReference\>.Type](https://learn.microsoft.com/dotnet/api/system.text.json.serialization.jsonconverter\-1.type), 
[JsonConverter.CanConvert\(Type\)](https://learn.microsoft.com/dotnet/api/system.text.json.serialization.jsonconverter.canconvert), 
[JsonConverter.Type](https://learn.microsoft.com/dotnet/api/system.text.json.serialization.jsonconverter.type), 
[object.GetType\(\)](https://learn.microsoft.com/dotnet/api/system.object.gettype), 
[object.ToString\(\)](https://learn.microsoft.com/dotnet/api/system.object.tostring), 
[object.Equals\(object?\)](https://learn.microsoft.com/dotnet/api/system.object.equals\#system\-object\-equals\(system\-object\)), 
[object.Equals\(object?, object?\)](https://learn.microsoft.com/dotnet/api/system.object.equals\#system\-object\-equals\(system\-object\-system\-object\)), 
[object.ReferenceEquals\(object?, object?\)](https://learn.microsoft.com/dotnet/api/system.object.referenceequals), 
[object.GetHashCode\(\)](https://learn.microsoft.com/dotnet/api/system.object.gethashcode)

## Constructors

### <a id="MicroEngine_Definitions_AssetReferenceJsonConverter__ctor"></a> AssetReferenceJsonConverter\(\)

```csharp
public AssetReferenceJsonConverter()
```

## Methods

### <a id="MicroEngine_Definitions_AssetReferenceJsonConverter_Read_System_Text_Json_Utf8JsonReader__System_Type_System_Text_Json_JsonSerializerOptions_"></a> Read\(ref Utf8JsonReader, Type, JsonSerializerOptions\)

```csharp
public override AssetReference Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
```

#### Parameters

`reader` [Utf8JsonReader](https://learn.microsoft.com/dotnet/api/system.text.json.utf8jsonreader)

`typeToConvert` [Type](https://learn.microsoft.com/dotnet/api/system.type)

`options` [JsonSerializerOptions](https://learn.microsoft.com/dotnet/api/system.text.json.jsonserializeroptions)

#### Returns

 [AssetReference](MicroEngine.Definitions.AssetReference.md)

### <a id="MicroEngine_Definitions_AssetReferenceJsonConverter_Write_System_Text_Json_Utf8JsonWriter_MicroEngine_Definitions_AssetReference_System_Text_Json_JsonSerializerOptions_"></a> Write\(Utf8JsonWriter, AssetReference, JsonSerializerOptions\)

```csharp
public override void Write(Utf8JsonWriter writer, AssetReference value, JsonSerializerOptions options)
```

#### Parameters

`writer` [Utf8JsonWriter](https://learn.microsoft.com/dotnet/api/system.text.json.utf8jsonwriter)

`value` [AssetReference](MicroEngine.Definitions.AssetReference.md)

`options` [JsonSerializerOptions](https://learn.microsoft.com/dotnet/api/system.text.json.jsonserializeroptions)

</div>
