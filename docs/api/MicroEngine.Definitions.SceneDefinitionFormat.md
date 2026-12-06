# Class SceneDefinitionFormat

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Definitions](MicroEngine.Definitions.md)  
Assembly: MicroEngine.Definitions.dll  
Guide: [Levels as data](../guide/levels-as-data.md)  

The scene definition file (<code>*.scene.json</code>): reads and writes [SceneDefinition](MicroEngine.Definitions.SceneDefinition.md)s with the component
types of a [DefinitionTypes](MicroEngine.Definitions.DefinitionTypes.md), without reflection. A file looks like this:

```csharp
{
  "format": 1,
  "@version": 2,
  "entities": [
    { "id": "room", "name": "Guard room" },
    { "id": "guard", "parent": "room", "position": [40, 120], "rotation": 0.5,
      "components": { "demo.enemy": { "health": 3, "sprite": { "kind": "texture", "path": "enemy.png" } } } },
    { "id": "crate", "position": [1, 0, -4], "rotation": [0, 0.38268343, 0, 0.9238795], "scale": [2, 2, 2] }
  ]
}
```

<p>
<code>"format"</code> is the engine's ([CurrentFormat](MicroEngine.Definitions.SceneDefinitionFormat.md#MicroEngine_Definitions_SceneDefinitionFormat_CurrentFormat)); <code>"@version"</code> is the game's, as in saves: a file
written at an earlier version goes through the steps registered with [Migrate](MicroEngine.Definitions.SceneDefinitionFormat.md#MicroEngine_Definitions_SceneDefinitionFormat_Migrate_System_Int32_System_Action_System_Text_Json_Nodes_JsonObject__), one per version, over
the file's JSON before it is read. A planar transform is written in 2D (<code>[x, y]</code>, an angle about Z in radians,
<code>[sx, sy]</code>), any other in 3D (<code>[x, y, z]</code>, a quaternion <code>[x, y, z, w]</code>, <code>[sx, sy, sz]</code>), and
the identity parts are left out; floats are written in their shortest exact form, so a written definition reads
back bit for bit. Components are an object keyed by type name, in order; one whose name no registered type has is
kept as an [UnknownComponent](MicroEngine.Definitions.UnknownComponent.md) and written back as it was. Comments and trailing commas are accepted.
</p>

```csharp
public sealed class SceneDefinitionFormat
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[SceneDefinitionFormat](MicroEngine.Definitions.SceneDefinitionFormat.md)

## Constructors

### <a id="MicroEngine_Definitions_SceneDefinitionFormat__ctor_MicroEngine_Definitions_DefinitionTypes_System_Int32_"></a> SceneDefinitionFormat\(DefinitionTypes, int\)

A format for definitions of <code class="paramref">types</code>, at the game's <code class="paramref">version</code>.

```csharp
public SceneDefinitionFormat(DefinitionTypes types, int version = 1)
```

#### Parameters

`types` [DefinitionTypes](MicroEngine.Definitions.DefinitionTypes.md)

`version` [int](https://learn.microsoft.com/dotnet/api/system.int32)

#### Exceptions

 [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)

<code class="paramref">version</code> is less than 1.

## Fields

### <a id="MicroEngine_Definitions_SceneDefinitionFormat_CurrentFormat"></a> CurrentFormat

The engine's format number this version writes and reads.

```csharp
public const int CurrentFormat = 1
```

#### Field Value

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_Definitions_SceneDefinitionFormat_FileExtension"></a> FileExtension

The usual file name ending.

```csharp
public const string FileExtension = ".scene.json"
```

#### Field Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

## Properties

### <a id="MicroEngine_Definitions_SceneDefinitionFormat_Version"></a> Version

The game's version this format writes, and reads without migrating.

```csharp
public int Version { get; }
```

#### Property Value

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

## Methods

### <a id="MicroEngine_Definitions_SceneDefinitionFormat_Migrate_System_Int32_System_Action_System_Text_Json_Nodes_JsonObject__"></a> Migrate\(int, Action<JsonObject\>\)

Registers the step that turns a file written at <code class="paramref">from</code> into one of <code class="paramref">from</code> + 1,
working on the file's JSON (rename a component type, move a field, add a default). Every version below
[Version](MicroEngine.Definitions.SceneDefinitionFormat.md#MicroEngine_Definitions_SceneDefinitionFormat_Version) needs one.

```csharp
public SceneDefinitionFormat Migrate(int from, Action<JsonObject> step)
```

#### Parameters

`from` [int](https://learn.microsoft.com/dotnet/api/system.int32)

`step` [Action](https://learn.microsoft.com/dotnet/api/system.action\-1)<[JsonObject](https://learn.microsoft.com/dotnet/api/system.text.json.nodes.jsonobject)\>

#### Returns

 [SceneDefinitionFormat](MicroEngine.Definitions.SceneDefinitionFormat.md)

#### Exceptions

 [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)

<code class="paramref">from</code> is not below [Version](MicroEngine.Definitions.SceneDefinitionFormat.md#MicroEngine_Definitions_SceneDefinitionFormat_Version).

 [ArgumentException](https://learn.microsoft.com/dotnet/api/system.argumentexception)

A step for <code class="paramref">from</code> is already registered.

### <a id="MicroEngine_Definitions_SceneDefinitionFormat_Parse_System_String_"></a> Parse\(string\)

Reads a definition from <code class="paramref">text</code>.

```csharp
public SceneDefinition Parse(string text)
```

#### Parameters

`text` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 [SceneDefinition](MicroEngine.Definitions.SceneDefinition.md)

#### Exceptions

 [InvalidDataException](https://learn.microsoft.com/dotnet/api/system.io.invaliddataexception)

It could not be read; the message says why.

### <a id="MicroEngine_Definitions_SceneDefinitionFormat_Read_System_String_"></a> Read\(string\)

Reads a definition from <code class="paramref">text</code>; never throws for bad input, the result says what was found.

```csharp
public DefinitionReadResult Read(string text)
```

#### Parameters

`text` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 [DefinitionReadResult](MicroEngine.Definitions.DefinitionReadResult.md)

#### Exceptions

 [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)

The text needs a migration step that was not registered.

### <a id="MicroEngine_Definitions_SceneDefinitionFormat_Write_MicroEngine_Definitions_SceneDefinition_"></a> Write\(SceneDefinition\)

Writes <code class="paramref">definition</code> as indented JSON at [Version](MicroEngine.Definitions.SceneDefinitionFormat.md#MicroEngine_Definitions_SceneDefinitionFormat_Version). It is written as it is, valid or
not (an editor saves work in progress); [Validate](MicroEngine.Definitions.DefinitionTypes.md#MicroEngine_Definitions_DefinitionTypes_Validate_MicroEngine_Definitions_SceneDefinition_System_Func_MicroEngine_Definitions_AssetReference_System_Boolean__) says whether it can be instantiated.

```csharp
public string Write(SceneDefinition definition)
```

#### Parameters

`definition` [SceneDefinition](MicroEngine.Definitions.SceneDefinition.md)

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Exceptions

 [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)

A component's type is not registered.

</div>
