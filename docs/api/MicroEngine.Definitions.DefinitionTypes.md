# Class DefinitionTypes

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Definitions](MicroEngine.Definitions.md)  
Assembly: MicroEngine.Definitions.dll  
Guide: [Levels as data](../guide/levels-as-data.md)  

The component types a game's definitions may hold, each under a stable name with the game's source-generated
metadata (`JsonTypeInfo`1`), the function that builds its runtime object from the data and its own
validation rules. The registry is what lets a tool read, inspect, edit, check and rebuild definitions without
reflection, so it works trimmed and under NativeAOT:

```csharp
var types = new DefinitionTypes()
    .Add("demo.enemy", LevelTypes.Default.EnemyData,
         create: (context, data) => context.Attach(new Enemy(data)),
         validate: (data, check) => { if (data.Health <= 0) check.Error("health must be positive"); });
```

The name is the stable reference to the behaviour type: files keep it when the C# class is renamed or moved. A
module adds its own types the same way (a 3D module its mesh renderer, a plugin its components); the registry knows
no type in advance.

```csharp
public sealed class DefinitionTypes
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[DefinitionTypes](MicroEngine.Definitions.DefinitionTypes.md)

## Constructors

### <a id="MicroEngine_Definitions_DefinitionTypes__ctor"></a> DefinitionTypes\(\)

```csharp
public DefinitionTypes()
```

## Properties

### <a id="MicroEngine_Definitions_DefinitionTypes_All"></a> All

The registered types, in registration order.

```csharp
public IReadOnlyList<DefinitionType> All { get; }
```

#### Property Value

 [IReadOnlyList](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist\-1)<[DefinitionType](MicroEngine.Definitions.DefinitionType.md)\>

### <a id="MicroEngine_Definitions_DefinitionTypes_Item_System_String_"></a> this\[string\]

The type registered as <code class="paramref">name</code>.

```csharp
public DefinitionType this[string name] { get; }
```

#### Property Value

 [DefinitionType](MicroEngine.Definitions.DefinitionType.md)

#### Exceptions

 [KeyNotFoundException](https://learn.microsoft.com/dotnet/api/system.collections.generic.keynotfoundexception)

None is.

## Methods

### <a id="MicroEngine_Definitions_DefinitionTypes_Add__1_System_String_System_Text_Json_Serialization_Metadata_JsonTypeInfo___0__System_Action_MicroEngine_Definitions_DefinitionContext___0__System_Action___0_MicroEngine_Definitions_DefinitionChecks__"></a> Add<T\>\(string, JsonTypeInfo<T\>, Action<DefinitionContext, T\>?, Action<T, DefinitionChecks\>?\)

Registers <code class="typeparamref">T</code> under <code class="paramref">name</code>. Without <code class="paramref">create</code> the data
object itself is attached to the entity (under <code class="typeparamref">T</code>); with it, the function decides what the
entity gets (usually the behaviour class built from the data, attached with [Attach``1](MicroEngine.Definitions.DefinitionContext.md#MicroEngine_Definitions_DefinitionContext_Attach__1___0_)).

```csharp
public DefinitionTypes Add<T>(string name, JsonTypeInfo<T> typeInfo, Action<DefinitionContext, T>? create = null, Action<T, DefinitionChecks>? validate = null) where T : class
```

#### Parameters

`name` [string](https://learn.microsoft.com/dotnet/api/system.string)

The stable name files use; unique, not empty.

`typeInfo` [JsonTypeInfo](https://learn.microsoft.com/dotnet/api/system.text.json.serialization.metadata.jsontypeinfo\-1)<T\>

The game's source-generated metadata for <code class="typeparamref">T</code> (its <code>JsonSerializerContext</code>).

`create` [Action](https://learn.microsoft.com/dotnet/api/system.action\-2)<[DefinitionContext](MicroEngine.Definitions.DefinitionContext.md), T\>?

Builds the entity's runtime objects from the data; null attaches the data.

`validate` [Action](https://learn.microsoft.com/dotnet/api/system.action\-2)<T, [DefinitionChecks](MicroEngine.Definitions.DefinitionChecks.md)\>?

The type's own rules, reported by [Validate](MicroEngine.Definitions.DefinitionTypes.md#MicroEngine_Definitions_DefinitionTypes_Validate_MicroEngine_Definitions_SceneDefinition_System_Func_MicroEngine_Definitions_AssetReference_System_Boolean__); null for none.

#### Returns

 [DefinitionTypes](MicroEngine.Definitions.DefinitionTypes.md)

#### Type Parameters

`T` 

#### Exceptions

 [ArgumentException](https://learn.microsoft.com/dotnet/api/system.argumentexception)

The name is empty or taken, or <code class="typeparamref">T</code> is already registered.

### <a id="MicroEngine_Definitions_DefinitionTypes_Instantiate_MicroEngine_Definitions_SceneDefinition_MicroEngine_Scenes_IWorld_MicroEngine_Content_AssetScope_"></a> Instantiate\(SceneDefinition, IWorld, AssetScope?\)

Creates <code class="paramref">definition</code>'s entities in <code class="paramref">world</code>: in order, with their transforms
(drawn where they are, not interpolated from the origin), their parents, then each entity's components in order
through their types' create functions. Asset references load through <code class="paramref">assets</code>, which then holds
them, so disposing that scope (a scene's) releases what the definition loaded. The definition is not kept: it can
be edited and instantiated again.

```csharp
public SceneInstance Instantiate(SceneDefinition definition, IWorld world, AssetScope? assets = null)
```

#### Parameters

`definition` [SceneDefinition](MicroEngine.Definitions.SceneDefinition.md)

`world` [IWorld](MicroEngine.Scenes.IWorld.md)

`assets` [AssetScope](MicroEngine.Content.AssetScope.md)?

#### Returns

 [SceneInstance](MicroEngine.Definitions.SceneInstance.md)

The map from stable ids to the created entities.

#### Exceptions

 [DefinitionException](MicroEngine.Definitions.DefinitionException.md)

The definition is not valid ([Validate](MicroEngine.Definitions.DefinitionTypes.md#MicroEngine_Definitions_DefinitionTypes_Validate_MicroEngine_Definitions_SceneDefinition_System_Func_MicroEngine_Definitions_AssetReference_System_Boolean__)).

### <a id="MicroEngine_Definitions_DefinitionTypes_TryGet_System_String_MicroEngine_Definitions_DefinitionType__"></a> TryGet\(string, out DefinitionType?\)

The type registered as <code class="paramref">name</code>.

```csharp
public bool TryGet(string name, out DefinitionType? type)
```

#### Parameters

`name` [string](https://learn.microsoft.com/dotnet/api/system.string)

`type` [DefinitionType](MicroEngine.Definitions.DefinitionType.md)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Definitions_DefinitionTypes_TryGet_System_Type_MicroEngine_Definitions_DefinitionType__"></a> TryGet\(Type, out DefinitionType?\)

The type registered for data of <code class="paramref">dataType</code>.

```csharp
public bool TryGet(Type dataType, out DefinitionType? type)
```

#### Parameters

`dataType` [Type](https://learn.microsoft.com/dotnet/api/system.type)

`type` [DefinitionType](MicroEngine.Definitions.DefinitionType.md)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Definitions_DefinitionTypes_Validate_MicroEngine_Definitions_SceneDefinition_System_Func_MicroEngine_Definitions_AssetReference_System_Boolean__"></a> Validate\(SceneDefinition, Func<AssetReference, bool\>?\)

Checks <code class="paramref">definition</code> as data, without instantiating it: ids present and unique, parents that
exist and make no cycle, components of registered types and at most one of each type per entity, every
[EntityReference](MicroEngine.Definitions.EntityReference.md) field naming an entity, every [AssetReference](MicroEngine.Definitions.AssetReference.md) field accepted by
<code class="paramref">assetExists</code> (when given: a content check in CI, an editor's asset browser), then each type's
own rules. An empty list means valid.

```csharp
public IReadOnlyList<DefinitionIssue> Validate(SceneDefinition definition, Func<AssetReference, bool>? assetExists = null)
```

#### Parameters

`definition` [SceneDefinition](MicroEngine.Definitions.SceneDefinition.md)

`assetExists` [Func](https://learn.microsoft.com/dotnet/api/system.func\-2)<[AssetReference](MicroEngine.Definitions.AssetReference.md), [bool](https://learn.microsoft.com/dotnet/api/system.boolean)\>?

#### Returns

 [IReadOnlyList](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist\-1)<[DefinitionIssue](MicroEngine.Definitions.DefinitionIssue.md)\>

</div>
