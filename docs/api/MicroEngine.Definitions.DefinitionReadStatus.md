# Enum DefinitionReadStatus

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Definitions](MicroEngine.Definitions.md)  
Assembly: MicroEngine.Definitions.dll  
Guide: [Levels as data](../guide/levels-as-data.md)  

What [Read](MicroEngine.Definitions.SceneDefinitionFormat.md#MicroEngine_Definitions_SceneDefinitionFormat_Read_System_String_) found.

```csharp
public enum DefinitionReadStatus
```

## Fields

`Corrupt = 5` 

Not a scene definition, or not valid JSON, or a component that does not fit its type.



`Loaded = 0` 

Read at the current version.



`Migrated = 1` 

Read from an earlier version through the registered migration steps.



`MigrationFailed = 4` 

A migration step threw: not read.



`TooNew = 2` 

Written by a later version of the game: not read.



`UnsupportedFormat = 3` 

Written in a later format of the engine: not read.

</div>
