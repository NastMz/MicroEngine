# Class DefinitionChecks

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Definitions](MicroEngine.Definitions.md)  
Assembly: MicroEngine.Definitions.dll  
Guide: [Levels as data](../guide/levels-as-data.md)  

What a type's validation rule is given: the definition, a way to ask whether an entity exists, and where to report.

```csharp
public sealed class DefinitionChecks
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[DefinitionChecks](MicroEngine.Definitions.DefinitionChecks.md)

## Properties

### <a id="MicroEngine_Definitions_DefinitionChecks_Component"></a> Component

The name of the component type being checked.

```csharp
public string? Component { get; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)?

### <a id="MicroEngine_Definitions_DefinitionChecks_Definition"></a> Definition

The definition being checked.

```csharp
public SceneDefinition Definition { get; }
```

#### Property Value

 [SceneDefinition](MicroEngine.Definitions.SceneDefinition.md)

### <a id="MicroEngine_Definitions_DefinitionChecks_Entity"></a> Entity

The id of the entity whose component is being checked.

```csharp
public string Entity { get; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

## Methods

### <a id="MicroEngine_Definitions_DefinitionChecks_Error_System_String_"></a> Error\(string\)

Reports a problem with the component being checked.

```csharp
public void Error(string message)
```

#### Parameters

`message` [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Definitions_DefinitionChecks_Exists_MicroEngine_Definitions_EntityReference_"></a> Exists\(EntityReference\)

True when <code class="paramref">reference</code> names an entity of the definition.

```csharp
public bool Exists(EntityReference reference)
```

#### Parameters

`reference` [EntityReference](MicroEngine.Definitions.EntityReference.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

</div>
