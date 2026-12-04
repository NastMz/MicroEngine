# Class TextLines

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.UI](MicroEngine.UI.md)  
Assembly: MicroEngine.UI.dll  
Guide: [UI widgets](../manual/ui.md)  

The lines of a text, as a [Label](MicroEngine.UI.Label.md) or a [TextReveal](MicroEngine.UI.TextReveal.md) gives them: a list of strings that
<code>foreach</code> walks without making anything (its enumerator is a value), so a box that draws its lines every frame
writes the obvious loop. Read through `IReadOnlyList`1` it is a list like any other.

```csharp
public sealed class TextLines : IReadOnlyList<string>, IReadOnlyCollection<string>, IEnumerable<string>, IEnumerable
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[TextLines](MicroEngine.UI.TextLines.md)

#### Implements

[IReadOnlyList<string\>](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist\-1), 
[IReadOnlyCollection<string\>](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlycollection\-1), 
[IEnumerable<string\>](https://learn.microsoft.com/dotnet/api/system.collections.generic.ienumerable\-1), 
[IEnumerable](https://learn.microsoft.com/dotnet/api/system.collections.ienumerable)

## Properties

### <a id="MicroEngine_UI_TextLines_Count"></a> Count

How many lines there are.

```csharp
public int Count { get; }
```

#### Property Value

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_UI_TextLines_Item_System_Int32_"></a> this\[int\]

Line <code class="paramref">index</code>, from zero.

```csharp
public string this[int index] { get; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Exceptions

 [IndexOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.indexoutofrangeexception)

There is no such line.

## Methods

### <a id="MicroEngine_UI_TextLines_GetEnumerator"></a> GetEnumerator\(\)

Walks the lines in order; what <code>foreach</code> uses, without making anything.

```csharp
public TextLines.Enumerator GetEnumerator()
```

#### Returns

 [TextLines](MicroEngine.UI.TextLines.md).[Enumerator](MicroEngine.UI.TextLines.Enumerator.md)

</div>
