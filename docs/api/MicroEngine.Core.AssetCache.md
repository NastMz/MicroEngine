# Class AssetCache

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Core](MicroEngine.Core.md)  
Assembly: MicroEngine.dll  
Guide: [Game lifecycle and time](../manual/lifecycle.md)  

Loads, shares and releases a game's content files (<code>Game.Assets</code>): images as textures, packing tools' atlases,
folders of images packed into one atlas, and TTF/OTF fonts. The same request returns the same object, so a texture
used by ten scenes is decoded and uploaded once, whichever scopes ask for it; an asset is disposed when the last scope
holding it releases it.

```csharp
public sealed class AssetCache : IDisposable
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[AssetCache](MicroEngine.Core.AssetCache.md)

#### Implements

[IDisposable](https://learn.microsoft.com/dotnet/api/system.idisposable)

## Examples

```csharp
var hero = Assets.Atlas("atlases/hero.json");            // TexturePacker or Aseprite JSON, Starling XML
var sky = Assets.Texture("backgrounds/sky.jpg");
var ui = Assets.Font("fonts/Inter-Regular.ttf");

using var level = Assets.CreateScope();                   // released when the level ends
var tiles = level.Atlas("levels/forest/tiles.xml");
```

## Remarks

<p>
Paths are relative to the content source, with '/' separators, and must match the file names' letter case exactly
on every system, because Linux, Android and browsers would not find "Hero.png" for "hero.png" even where Windows does.
The content is a folder by default; the composition may name another source, such as a zip archive
([Content](MicroEngine.Hosting.HostBuilder.md#MicroEngine_Hosting_HostBuilder_Content), [ZipContentSource](MicroEngine.Content.ZipContentSource.md)).
</p>
<p>
<code>Game.Assets</code> lives as long as the game and is disposed after <code>Unload</code>. For assets of one level or scene,
create a child with [CreateScope](MicroEngine.Core.AssetCache.md#MicroEngine_Core_AssetCache_CreateScope_System_String_) and dispose it when the level ends. Scopes share: a scope that asks for
an asset another scope (a parent, a sibling) already loaded gets the same object instead of loading it again, and holds
it too; disposing a scope or calling [Unload](MicroEngine.Core.AssetCache.md#MicroEngine_Core_AssetCache_Unload_System_String_) releases its hold, and an asset is disposed when no scope
holds it any more. Loading belongs in <code>Load</code>, a scene's
<code>Enter</code> or a loading screen; a load during play is reported, because decoding a large image takes longer than a
frame. [Preload](MicroEngine.Core.AssetCache.md#MicroEngine_Core_AssetCache_Preload_System_String___) decodes on worker threads where the platform has them and uploads within a time budget
per frame, for loading screens.
</p>
<p>
The cache is built on the engine's asset store ([Store](MicroEngine.Core.AssetCache.md#MicroEngine_Core_AssetCache_Store)): every scope is an [AssetScope](MicroEngine.Content.AssetScope.md)
([Scope](MicroEngine.Core.AssetCache.md#MicroEngine_Core_AssetCache_Scope)), so typed handles ([Asset`1](MicroEngine.Content.md)) and loaders of other kinds registered in
[Loaders](MicroEngine.Core.AssetCache.md#MicroEngine_Core_AssetCache_Loaders) share the same lifetimes.
</p>

## Constructors

### <a id="MicroEngine_Core_AssetCache__ctor_MicroEngine_Graphics_IGraphicsDevice_System_String_"></a> AssetCache\(IGraphicsDevice, string?\)

Creates the root scope of a game's assets.

```csharp
public AssetCache(IGraphicsDevice device, string? root = null)
```

#### Parameters

`device` [IGraphicsDevice](MicroEngine.Graphics.IGraphicsDevice.md)

Creates the textures.

`root` [string](https://learn.microsoft.com/dotnet/api/system.string)?

The content folder; null for the composition's ([Content](MicroEngine.Hosting.HostBuilder.md#MicroEngine_Hosting_HostBuilder_Content)) or the <code>Content</code> folder next to the executable. It is opened on the first load, so games without content files never need one.

## Properties

### <a id="MicroEngine_Core_AssetCache_BackgroundDecoding"></a> BackgroundDecoding

Whether [Preload](MicroEngine.Core.AssetCache.md#MicroEngine_Core_AssetCache_Preload_System_String___) decodes on worker threads (true by default, except in browsers, where .NET runs on
one thread and decoding happens within [FrameBudgetMilliseconds](MicroEngine.Core.AssetCache.md#MicroEngine_Core_AssetCache_FrameBudgetMilliseconds) instead).

```csharp
public bool BackgroundDecoding { get; set; }
```

#### Property Value

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Core_AssetCache_Content"></a> Content

The content folder files are read from (opened on first use).

```csharp
public ContentFolder Content { get; }
```

#### Property Value

 [ContentFolder](MicroEngine.Core.ContentFolder.md)

#### Exceptions

 [AssetLoadException](MicroEngine.Core.AssetLoadException.md)

The folder does not exist.

 [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)

The content is not a folder (a zip archive, for example); use [Source](MicroEngine.Core.AssetCache.md#MicroEngine_Core_AssetCache_Source).

### <a id="MicroEngine_Core_AssetCache_Count"></a> Count

How many assets this scope and its children hold: those they loaded and those they asked for that another scope
(a parent included) had loaded, an asset several of them share counting once. On the root scope, every asset of
the game. Allocates nothing, so it can be checked every frame.

```csharp
public int Count { get; }
```

#### Property Value

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_Core_AssetCache_FrameBudgetMilliseconds"></a> FrameBudgetMilliseconds

Time per frame [Update](MicroEngine.Core.AssetCache.md#MicroEngine_Core_AssetCache_Update) spends finishing preloaded assets (decoding where needed, uploading), in milliseconds; at least one asset finishes per frame.

```csharp
public double FrameBudgetMilliseconds { get; set; }
```

#### Property Value

 [double](https://learn.microsoft.com/dotnet/api/system.double)

### <a id="MicroEngine_Core_AssetCache_Loaded"></a> Loaded

The assets of this scope and its children, each once, in the order each scope asked for them.

```csharp
public IReadOnlyList<AssetInfo> Loaded { get; }
```

#### Property Value

 [IReadOnlyList](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist\-1)<[AssetInfo](MicroEngine.Core.AssetInfo.md)\>

### <a id="MicroEngine_Core_AssetCache_Loaders"></a> Loaders

The loaders of the store, one per kind: "texture", "atlas", "folder atlas", "font", "shader", "material", "render target", "sound", "music" and any a game registers.

```csharp
public AssetLoaderRegistry Loaders { get; }
```

#### Property Value

 [AssetLoaderRegistry](MicroEngine.Content.AssetLoaderRegistry.md)

### <a id="MicroEngine_Core_AssetCache_Name"></a> Name

The scope's name for diagnostics (null for the root and unnamed scopes).

```csharp
public string? Name { get; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)?

### <a id="MicroEngine_Core_AssetCache_Playing"></a> Playing

Whether the game is past its first update; loads from then on count as loads during play ([DuringPlay](MicroEngine.Core.AssetInfo.md#MicroEngine_Core_AssetInfo_DuringPlay)).
The engine sets it.

```csharp
public bool Playing { get; set; }
```

#### Property Value

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Core_AssetCache_Scope"></a> Scope

The asset scope behind this cache scope: typed handles ([Load``1](MicroEngine.Content.AssetScope.md#MicroEngine_Content_AssetScope_Load__1_System_String_System_String_System_Object_System_Int64_)) with the same holds and lifetimes.

```csharp
public AssetScope Scope { get; }
```

#### Property Value

 [AssetScope](MicroEngine.Content.AssetScope.md)

### <a id="MicroEngine_Core_AssetCache_SlowLoadMilliseconds"></a> SlowLoadMilliseconds

A load during play that takes at least this many milliseconds is reported once on the error output, naming the
file (4 by default: a quarter of a 60 Hz frame). Zero or less turns the reports off.

```csharp
public double SlowLoadMilliseconds { get; set; }
```

#### Property Value

 [double](https://learn.microsoft.com/dotnet/api/system.double)

### <a id="MicroEngine_Core_AssetCache_Source"></a> Source

Where content files are read from (opened on first use): a folder, a zip archive or another source of the composition.

```csharp
public IContentSource Source { get; }
```

#### Property Value

 [IContentSource](MicroEngine.Platform.IContentSource.md)

#### Exceptions

 [AssetLoadException](MicroEngine.Core.AssetLoadException.md)

The content folder does not exist.

### <a id="MicroEngine_Core_AssetCache_Statistics"></a> Statistics

Counts, memory and load time of this scope and its children.

```csharp
public AssetStatistics Statistics { get; }
```

#### Property Value

 [AssetStatistics](MicroEngine.Core.AssetStatistics.md)

### <a id="MicroEngine_Core_AssetCache_Store"></a> Store

The game's asset store: its content source, loaders and root scope.

```csharp
public AssetStore Store { get; }
```

#### Property Value

 [AssetStore](MicroEngine.Content.AssetStore.md)

## Methods

### <a id="MicroEngine_Core_AssetCache_Atlas_System_String_MicroEngine_Graphics_AtlasOptions_System_Nullable_MicroEngine_Graphics_TextureFilter__"></a> Atlas\(string, AtlasOptions?, TextureFilter?\)

The atlas a packing tool described at <code class="paramref">path</code> (TexturePacker or Aseprite JSON, Starling XML) with the
image it names next to it; or the sprite sheets a <code>.sheet</code> file describes ([SpriteSheet](MicroEngine.Graphics.SpriteSheet.md)), sliced
and packed into one atlas with their clips.

```csharp
public SpriteAtlas Atlas(string path, AtlasOptions? options = null, TextureFilter? filter = null)
```

#### Parameters

`path` [string](https://learn.microsoft.com/dotnet/api/system.string)

The atlas or sheet file.

`options` [AtlasOptions](MicroEngine.Graphics.AtlasOptions.md)?

Default pivot and naming; null for [Default](MicroEngine.Graphics.AtlasOptions.md#MicroEngine_Graphics_AtlasOptions_Default).

`filter` [TextureFilter](MicroEngine.Graphics.TextureFilter.md)?

The texture's filter; null for the game's default.

#### Returns

 [SpriteAtlas](MicroEngine.Graphics.SpriteAtlas.md)

#### Exceptions

 [AssetLoadException](MicroEngine.Core.AssetLoadException.md)

The file or its image is missing or invalid.

### <a id="MicroEngine_Core_AssetCache_AtlasFromFolder_System_String_System_Numerics_Vector2_System_Nullable_MicroEngine_Graphics_TextureFilter__"></a> AtlasFromFolder\(string, Vector2, TextureFilter?\)

Every image directly inside <code class="paramref">folder</code> packed into one atlas at load, named by file name without its
extension ("items/gem.png" is "gem"): a folder of loose sprites, no packing tool needed.

```csharp
public SpriteAtlas AtlasFromFolder(string folder, Vector2 pivot = default, TextureFilter? filter = null)
```

#### Parameters

`folder` [string](https://learn.microsoft.com/dotnet/api/system.string)

A folder of the content.

`pivot` [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

The anchor of every sprite as a fraction of its size; (0, 0), the top-left, by default.

`filter` [TextureFilter](MicroEngine.Graphics.TextureFilter.md)?

The texture's filter; null for the game's default.

#### Returns

 [SpriteAtlas](MicroEngine.Graphics.SpriteAtlas.md)

#### Exceptions

 [AssetLoadException](MicroEngine.Core.AssetLoadException.md)

The folder is missing or holds no image, or an image cannot be read.

### <a id="MicroEngine_Core_AssetCache_Bytes_System_String_"></a> Bytes\(string\)

The bytes of any content file (not cached).

```csharp
public byte[] Bytes(string path)
```

#### Parameters

`path` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 [byte](https://learn.microsoft.com/dotnet/api/system.byte)\[\]

#### Exceptions

 [AssetLoadException](MicroEngine.Core.AssetLoadException.md)

The file is missing or wrongly cased.

### <a id="MicroEngine_Core_AssetCache_CreateScope_System_String_"></a> CreateScope\(string?\)

A child scope: an asset it asks for that another scope already loaded is the same object, and disposing the scope
releases what it holds, disposing only what no other scope holds. Use one per level or scene whose assets should be
freed when it ends.

```csharp
public AssetCache CreateScope(string? name = null)
```

#### Parameters

`name` [string](https://learn.microsoft.com/dotnet/api/system.string)?

#### Returns

 [AssetCache](MicroEngine.Core.AssetCache.md)

### <a id="MicroEngine_Core_AssetCache_Dispose"></a> Dispose\(\)

Releases every asset this scope and its child scopes hold, disposing those no other scope holds. The root scope is
disposed by the engine after <code>Game.Unload</code>.

```csharp
public void Dispose()
```

### <a id="MicroEngine_Core_AssetCache_Font_System_String_MicroEngine_Graphics_FontOptions_"></a> Font\(string, FontOptions?\)

The TTF or OTF font at <code class="paramref">path</code>, drawn at any size ([ScalableFont](MicroEngine.Graphics.ScalableFont.md)).

```csharp
public ScalableFont Font(string path, FontOptions? options = null)
```

#### Parameters

`path` [string](https://learn.microsoft.com/dotnet/api/system.string)

`options` [FontOptions](MicroEngine.Graphics.FontOptions.md)?

#### Returns

 [ScalableFont](MicroEngine.Graphics.ScalableFont.md)

#### Exceptions

 [AssetLoadException](MicroEngine.Core.AssetLoadException.md)

The file is missing, wrongly cased or not a font the engine reads.

### <a id="MicroEngine_Core_AssetCache_Image_System_String_"></a> Image\(string\)

The image at <code class="paramref">path</code> decoded into a new [PixelImage](MicroEngine.Graphics.PixelImage.md) each call (not cached: the game may
change it, for example to recolour it before packing).

```csharp
public PixelImage Image(string path)
```

#### Parameters

`path` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 [PixelImage](MicroEngine.Graphics.PixelImage.md)

#### Exceptions

 [AssetLoadException](MicroEngine.Core.AssetLoadException.md)

The file is missing, wrongly cased or not an image the engine reads.

### <a id="MicroEngine_Core_AssetCache_IsLoaded_System_String_"></a> IsLoaded\(string\)

Whether this scope or one of its parents has <code class="paramref">path</code> loaded (in any form).

```csharp
public bool IsLoaded(string path)
```

#### Parameters

`path` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Core_AssetCache_Material_System_String_MicroEngine_Graphics_MaterialFallback_"></a> Material\(string, MaterialFallback\)

A material from the compiled fragment shader at <code class="paramref">path</code> ([Material2D](MicroEngine.Graphics.Material2D.md)): draw with it
through [PushState](MicroEngine.Graphics.IRenderer.md#MicroEngine_Graphics_IRenderer_PushState_MicroEngine_Graphics_DrawState__). It is shared like any asset (the same path and fallback give the same
material, whose parameters each draw takes as they are when it is made) and released with its scope. Where the
graphics device cannot run shaders it draws with <code class="paramref">fallback</code>.

```csharp
public Material2D Material(string path, MaterialFallback fallback = default)
```

#### Parameters

`path` [string](https://learn.microsoft.com/dotnet/api/system.string)

A <code>.frag.shader</code> file of the content.

`fallback` [MaterialFallback](MicroEngine.Graphics.MaterialFallback.md)

What the material's draws become where shaders cannot run; plain draws by default.

#### Returns

 [Material2D](MicroEngine.Graphics.Material2D.md)

#### Exceptions

 [AssetLoadException](MicroEngine.Core.AssetLoadException.md)

The file is missing, wrongly cased, not a compiled shader, or not a fragment shader.

### <a id="MicroEngine_Core_AssetCache_Material_MicroEngine_Shaders_ShaderGraph_MicroEngine_Graphics_MaterialFallback_"></a> Material\(ShaderGraph, MaterialFallback\)

The material of a shader graph: the compiled file <code>shaders/Name.frag.shader</code> that <code>microengine shaders</code>
wrote for <code class="paramref">graph</code> (a game with <code>MicroEngineShaderGraphs</code> gets it at each build), checked
against the graph's parameters, with each parameter's default set when the material is created. Otherwise it is
[Material](MicroEngine.Core.AssetCache.md#MicroEngine_Core_AssetCache_Material_System_String_MicroEngine_Graphics_MaterialFallback_): shared, released with its scope, set by the names the graph gives.

```csharp
public Material2D Material(ShaderGraph graph, MaterialFallback fallback = default)
```

#### Parameters

`graph` [ShaderGraph](MicroEngine.Shaders.ShaderGraph.md)

The graph, as the game declares it.

`fallback` [MaterialFallback](MicroEngine.Graphics.MaterialFallback.md)

What the material's draws become where shaders cannot run; plain draws by default.

#### Returns

 [Material2D](MicroEngine.Graphics.Material2D.md)

#### Exceptions

 [AssetLoadException](MicroEngine.Core.AssetLoadException.md)

The compiled file is missing or is not a fragment shader.

 [InvalidOperationException](https://learn.microsoft.com/dotnet/api/system.invalidoperationexception)

The compiled file lacks a parameter the graph declares: it was compiled from an older graph; build again.

### <a id="MicroEngine_Core_AssetCache_Music_System_String_"></a> Music\(string\)

The music file at <code class="paramref">path</code> (OGG, MP3, WAV or a format registered in <code>AudioDecoders</code>), read whole and decoded while it plays; play
it with <code>Audio.AddMusic(name, music)</code>.

```csharp
public EncodedAudio Music(string path)
```

#### Parameters

`path` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 [EncodedAudio](MicroEngine.Audio.EncodedAudio.md)

#### Exceptions

 [AssetLoadException](MicroEngine.Core.AssetLoadException.md)

The file is missing or wrongly cased.

### <a id="MicroEngine_Core_AssetCache_Preload_System_String___"></a> Preload\(params string\[\]\)

Starts loading <code class="paramref">paths</code> without blocking, each as the kind its extension chooses: images become
textures, atlas and sheet files atlases, fonts fonts, ".wav" files sounds, ".ogg" and ".mp3" files music, compiled
fragment shaders materials, and files of a loader the game registered that loader's kind, all with default options
([Preload](MicroEngine.Core.AssetCache.md#MicroEngine_Core_AssetCache_Preload_System_String___) takes options). Files are read and decoded on worker threads (see
[BackgroundDecoding](MicroEngine.Core.AssetCache.md#MicroEngine_Core_AssetCache_BackgroundDecoding)); the engine finishes them each frame within [FrameBudgetMilliseconds](MicroEngine.Core.AssetCache.md#MicroEngine_Core_AssetCache_FrameBudgetMilliseconds).
Afterwards the usual calls ([Texture](MicroEngine.Core.AssetCache.md#MicroEngine_Core_AssetCache_Texture_System_String_System_Nullable_MicroEngine_Graphics_TextureFilter__), [Atlas](MicroEngine.Core.AssetCache.md#MicroEngine_Core_AssetCache_Atlas_System_String_MicroEngine_Graphics_AtlasOptions_System_Nullable_MicroEngine_Graphics_TextureFilter__), [Sound](MicroEngine.Core.AssetCache.md#MicroEngine_Core_AssetCache_Sound_System_String_)...) return them at once.

```csharp
public AssetBatch Preload(params string[] paths)
```

#### Parameters

`paths` [string](https://learn.microsoft.com/dotnet/api/system.string)\[\]

#### Returns

 [AssetBatch](MicroEngine.Core.AssetBatch.md)

The batch, to show progress on a loading screen or wait for.

#### Exceptions

 [ArgumentException](https://learn.microsoft.com/dotnet/api/system.argumentexception)

No loader reads a file's extension; the message names the file.

### <a id="MicroEngine_Core_AssetCache_Preload_System_Action_MicroEngine_Core_AssetPreloadList__"></a> Preload\(Action<AssetPreloadList\>\)

Starts loading what <code class="paramref">list</code> names, without blocking: the same calls as on this cache
(<code>load.Atlas(path, options)</code>, <code>load.Sound(path)</code>, <code>load.Asset(kind, path)</code>...) with the same
options, so the later direct call with those options finds the asset loaded.

```csharp
public AssetBatch Preload(Action<AssetPreloadList> list)
```

#### Parameters

`list` [Action](https://learn.microsoft.com/dotnet/api/system.action\-1)<[AssetPreloadList](MicroEngine.Core.AssetPreloadList.md)\>

#### Returns

 [AssetBatch](MicroEngine.Core.AssetBatch.md)

The batch, to show progress on a loading screen or wait for.

#### Examples

```csharp
_batch = Assets.Preload(load =>
{
    load.Atlas("characters/hero.sheet", new AtlasOptions(Pivot: new Vector2(0.5f, 1)));
    load.Files("backgrounds/castle.png", "sfx/door.wav", "music/boss.ogg");
    load.Asset("level", "levels/castle.lvl");
});
```

### <a id="MicroEngine_Core_AssetCache_Preload_System_Collections_Generic_IEnumerable_MicroEngine_Content_AssetKey__"></a> Preload\(IEnumerable<AssetKey\>\)

Starts loading the assets of <code class="paramref">keys</code> without blocking (see [Preload](MicroEngine.Core.AssetCache.md#MicroEngine_Core_AssetCache_Preload_System_String___)).

```csharp
public AssetBatch Preload(IEnumerable<AssetKey> keys)
```

#### Parameters

`keys` [IEnumerable](https://learn.microsoft.com/dotnet/api/system.collections.generic.ienumerable\-1)<[AssetKey](MicroEngine.Content.AssetKey.md)\>

#### Returns

 [AssetBatch](MicroEngine.Core.AssetBatch.md)

The batch, to show progress on a loading screen or wait for.

### <a id="MicroEngine_Core_AssetCache_RenderTarget_System_String_System_Int32_System_Int32_System_Nullable_MicroEngine_Graphics_TextureFilter__"></a> RenderTarget\(string, int, int, TextureFilter?\)

A render target of <code class="paramref">width</code> x <code class="paramref">height</code> pixels that this scope owns: a picture to
draw into ([PushTarget](MicroEngine.Graphics.IRenderer.md#MicroEngine_Graphics_IRenderer_PushTarget_MicroEngine_Graphics_RenderTarget2D_)) and then draw like a texture. No file describes it, so it is known
by <code class="paramref">name</code>: the same name, size and filter give the same target, and it is released with the
scope like any asset.

```csharp
public RenderTarget2D RenderTarget(string name, int width, int height, TextureFilter? filter = null)
```

#### Parameters

`name` [string](https://learn.microsoft.com/dotnet/api/system.string)

A name of the game's choosing ("water/reflection"); it is what diagnostics list.

`width` [int](https://learn.microsoft.com/dotnet/api/system.int32)

Width in pixels.

`height` [int](https://learn.microsoft.com/dotnet/api/system.int32)

Height in pixels.

`filter` [TextureFilter](MicroEngine.Graphics.TextureFilter.md)?

How its texture is sampled; null for the game's default.

#### Returns

 [RenderTarget2D](MicroEngine.Graphics.RenderTarget2D.md)

#### Exceptions

 [AssetLoadException](MicroEngine.Core.AssetLoadException.md)

A size that is not positive.

### <a id="MicroEngine_Core_AssetCache_Shader_System_String_"></a> Shader\(string\)

The compiled shader file at <code class="paramref">path</code> (written by <code>microengine shaders</code>), parsed once and
shared. A material needs only [Material](MicroEngine.Core.AssetCache.md#MicroEngine_Core_AssetCache_Material_System_String_MicroEngine_Graphics_MaterialFallback_); this is the file itself, for a game that creates shaders
on the graphics device.

```csharp
public CompiledShader Shader(string path)
```

#### Parameters

`path` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 [CompiledShader](MicroEngine.Graphics.Devices.CompiledShader.md)

#### Exceptions

 [AssetLoadException](MicroEngine.Core.AssetLoadException.md)

The file is missing, wrongly cased or not a compiled shader this engine reads.

### <a id="MicroEngine_Core_AssetCache_Sheet_System_String_MicroEngine_Graphics_AtlasOptions_"></a> Sheet\(string, AtlasOptions?\)

The frames and clips of the sheet at <code class="paramref">path</code> as pixels, new each call (not cached: the game may
change them): a <code>.sheet</code> description, or an artist's file a registered loader reads as a sprite sheet. Pack
them with others through [AddSheet](MicroEngine.Graphics.SpriteAtlasBuilder.md#MicroEngine_Graphics_SpriteAtlasBuilder_AddSheet_MicroEngine_Graphics_SpriteSheet_); [Atlas](MicroEngine.Core.AssetCache.md#MicroEngine_Core_AssetCache_Atlas_System_String_MicroEngine_Graphics_AtlasOptions_System_Nullable_MicroEngine_Graphics_TextureFilter__) loads the same file
straight into an atlas.

```csharp
public SpriteSheet Sheet(string path, AtlasOptions? options = null)
```

#### Parameters

`path` [string](https://learn.microsoft.com/dotnet/api/system.string)

The sheet file.

`options` [AtlasOptions](MicroEngine.Graphics.AtlasOptions.md)?

The pivot of frames the file gives none; null for [Default](MicroEngine.Graphics.AtlasOptions.md#MicroEngine_Graphics_AtlasOptions_Default).

#### Returns

 [SpriteSheet](MicroEngine.Graphics.SpriteSheet.md)

#### Exceptions

 [AssetLoadException](MicroEngine.Core.AssetLoadException.md)

The file or an image it names is missing or invalid, or no loader reads that kind of file as a sheet.

### <a id="MicroEngine_Core_AssetCache_Sound_System_String_"></a> Sound\(string\)

The sound file at <code class="paramref">path</code> (WAV, OGG, MP3 or a format registered in <code>AudioDecoders</code>) decoded
whole into a clip, shared and released like any asset. Play it with <code>Audio.Play(clip)</code>, which keeps nothing
once it has played, or register it with <code>Audio.AddSound(name, clip)</code>.

```csharp
public AudioClip Sound(string path)
```

#### Parameters

`path` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 [AudioClip](MicroEngine.Audio.AudioClip.md)

#### Exceptions

 [AssetLoadException](MicroEngine.Core.AssetLoadException.md)

The file is missing, wrongly cased or cannot be decoded as its format.

### <a id="MicroEngine_Core_AssetCache_Text_System_String_"></a> Text\(string\)

The text of any content file, as UTF-8 (not cached).

```csharp
public string Text(string path)
```

#### Parameters

`path` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Exceptions

 [AssetLoadException](MicroEngine.Core.AssetLoadException.md)

The file is missing or wrongly cased.

### <a id="MicroEngine_Core_AssetCache_Texture_System_String_System_Nullable_MicroEngine_Graphics_TextureFilter__"></a> Texture\(string, TextureFilter?\)

The image at <code class="paramref">path</code> as a texture, sampled with <code class="paramref">filter</code> (the game's default when null).

```csharp
public Texture Texture(string path, TextureFilter? filter = null)
```

#### Parameters

`path` [string](https://learn.microsoft.com/dotnet/api/system.string)

`filter` [TextureFilter](MicroEngine.Graphics.TextureFilter.md)?

#### Returns

 [Texture](MicroEngine.Graphics.Texture.md)

#### Exceptions

 [AssetLoadException](MicroEngine.Core.AssetLoadException.md)

The file is missing, wrongly cased or not an image the engine reads.

### <a id="MicroEngine_Core_AssetCache_Unload_System_String_"></a> Unload\(string\)

Releases what this scope holds from <code class="paramref">path</code> (in any form): each object is disposed unless another
scope still holds it, and loads again if asked for later. What only other scopes hold is not touched.

```csharp
public bool Unload(string path)
```

#### Parameters

`path` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

Whether this scope held anything from the file.

### <a id="MicroEngine_Core_AssetCache_Update"></a> Update\(\)

Finishes preloaded assets within [FrameBudgetMilliseconds](MicroEngine.Core.AssetCache.md#MicroEngine_Core_AssetCache_FrameBudgetMilliseconds) (at least one per call). The engine calls it
once per frame for <code>Game.Assets</code>; it also runs child scopes.

```csharp
public void Update()
```

</div>
