# Struct TextLines.Enumerator

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.UI](MicroEngine.UI.md)  
Assembly: MicroEngine.UI.dll  
Guide: [UI widgets](../manual/ui.md)  

Walks the lines of a [TextLines](MicroEngine.UI.TextLines.md), as they were when the walk began.

```csharp
public struct TextLines.Enumerator
```

## Properties

### <a id="MicroEngine_UI_TextLines_Enumerator_Current"></a> Current

The line the walk is on.

```csharp
public readonly string Current { get; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

## Methods

### <a id="MicroEngine_UI_TextLines_Enumerator_MoveNext"></a> MoveNext\(\)

Goes on to the next line; false after the last.

```csharp
public bool MoveNext()
```

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

</div>
