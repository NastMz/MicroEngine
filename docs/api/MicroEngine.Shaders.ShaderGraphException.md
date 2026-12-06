# Class ShaderGraphException

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

A graph that cannot generate a shader: its errors, in [Diagnostics](MicroEngine.Shaders.ShaderGraphException.md#MicroEngine_Shaders_ShaderGraphException_Diagnostics).

```csharp
public sealed class ShaderGraphException : Exception, ISerializable
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[Exception](https://learn.microsoft.com/dotnet/api/system.exception) ← 
[ShaderGraphException](MicroEngine.Shaders.ShaderGraphException.md)

#### Implements

[ISerializable](https://learn.microsoft.com/dotnet/api/system.runtime.serialization.iserializable)

#### Inherited Members

[Exception.GetBaseException\(\)](https://learn.microsoft.com/dotnet/api/system.exception.getbaseexception), 
[Exception.ToString\(\)](https://learn.microsoft.com/dotnet/api/system.exception.tostring), 
[Exception.GetType\(\)](https://learn.microsoft.com/dotnet/api/system.exception.gettype), 
[Exception.TargetSite](https://learn.microsoft.com/dotnet/api/system.exception.targetsite), 
[Exception.Message](https://learn.microsoft.com/dotnet/api/system.exception.message), 
[Exception.Data](https://learn.microsoft.com/dotnet/api/system.exception.data), 
[Exception.InnerException](https://learn.microsoft.com/dotnet/api/system.exception.innerexception), 
[Exception.HelpLink](https://learn.microsoft.com/dotnet/api/system.exception.helplink), 
[Exception.Source](https://learn.microsoft.com/dotnet/api/system.exception.source), 
[Exception.HResult](https://learn.microsoft.com/dotnet/api/system.exception.hresult), 
[Exception.StackTrace](https://learn.microsoft.com/dotnet/api/system.exception.stacktrace), 
[object.GetType\(\)](https://learn.microsoft.com/dotnet/api/system.object.gettype), 
[object.ToString\(\)](https://learn.microsoft.com/dotnet/api/system.object.tostring), 
[object.Equals\(object?\)](https://learn.microsoft.com/dotnet/api/system.object.equals\#system\-object\-equals\(system\-object\)), 
[object.Equals\(object?, object?\)](https://learn.microsoft.com/dotnet/api/system.object.equals\#system\-object\-equals\(system\-object\-system\-object\)), 
[object.ReferenceEquals\(object?, object?\)](https://learn.microsoft.com/dotnet/api/system.object.referenceequals), 
[object.GetHashCode\(\)](https://learn.microsoft.com/dotnet/api/system.object.gethashcode)

## Constructors

### <a id="MicroEngine_Shaders_ShaderGraphException__ctor_System_String_System_Collections_Generic_IReadOnlyList_MicroEngine_Shaders_ShaderGraphDiagnostic__"></a> ShaderGraphException\(string, IReadOnlyList<ShaderGraphDiagnostic\>\)

The exception for <code class="paramref">graph</code>'s <code class="paramref">diagnostics</code>.

```csharp
public ShaderGraphException(string graph, IReadOnlyList<ShaderGraphDiagnostic> diagnostics)
```

#### Parameters

`graph` [string](https://learn.microsoft.com/dotnet/api/system.string)

`diagnostics` [IReadOnlyList](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist\-1)<[ShaderGraphDiagnostic](MicroEngine.Shaders.ShaderGraphDiagnostic.md)\>

## Properties

### <a id="MicroEngine_Shaders_ShaderGraphException_Diagnostics"></a> Diagnostics

Every problem found, errors and warnings.

```csharp
public IReadOnlyList<ShaderGraphDiagnostic> Diagnostics { get; }
```

#### Property Value

 [IReadOnlyList](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist\-1)<[ShaderGraphDiagnostic](MicroEngine.Shaders.ShaderGraphDiagnostic.md)\>

</div>
