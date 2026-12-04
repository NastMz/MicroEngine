# Struct TextLines.Enumerator

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.UI](MicroEngine.UI.md)  
Assembly: MicroEngine.UI.dll  
Guide: [UI widgets](../manual/ui.md)  

Walks the lines of a [TextLines](MicroEngine.UI.TextLines.md). A value: <code>foreach</code> makes nothing. It is also an
`IEnumerator`1` of strings, for code that keeps one in a variable of that type (which boxes it).

```csharp
public struct TextLines.Enumerator : IEnumerator<string>, IEnumerator, IDisposable
```

#### Implements

[IEnumerator<string\>](https://learn.microsoft.com/dotnet/api/system.collections.generic.ienumerator\-1), 
[IEnumerator](https://learn.microsoft.com/dotnet/api/system.collections.ienumerator), 
[IDisposable](https://learn.microsoft.com/dotnet/api/system.idisposable)

## Properties

### <a id="MicroEngine_UI_TextLines_Enumerator_Current"></a> Current

The line the walk is on.

```csharp
public readonly string Current { get; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

## Methods

### <a id="MicroEngine_UI_TextLines_Enumerator_Dispose"></a> Dispose\(\)

Does nothing: a walk holds nothing to release.

```csharp
public readonly void Dispose()
```

### <a id="MicroEngine_UI_TextLines_Enumerator_MoveNext"></a> MoveNext\(\)

Goes on to the next line; false after the last.

```csharp
public bool MoveNext()
```

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_UI_TextLines_Enumerator_Reset"></a> Reset\(\)

Goes back to before the first line.

```csharp
public void Reset()
```

</div>
