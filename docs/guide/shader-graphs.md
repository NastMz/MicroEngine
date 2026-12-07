# Shader graphs

A shader graph is a material written in C#: nodes (a texture sample, a sine, a noise, a blend) joined by typed wires,
with parameters the game sets by name. The SDK turns the graph into the same compiled shader a hand-written HLSL
file becomes, so it draws through `Assets.Material` and `PushState` like [any material](render-targets-and-shaders.md),
on the same devices, with the same fallback where shaders cannot run. There is no HLSL to write and, with one line in
the project file, no command to run.

| You want | Use |
| --- | --- |
| A material from a few lines of C# | [A graph in C#](#a-graph-in-c) and [`Assets.Material(graph)`](#drawing-with-a-graph) |
| The compiled file to follow the C# at each build | [`MicroEngineShaderGraphs`](#compiled-at-each-build) |
| Shaders only for the platforms the game ships on | [`MicroEngineShaderTargets`](#the-platforms-a-game-ships-on) |
| Graphs an editor or a tool writes | [Graph files](#graph-files) |
| Something the catalog does not have | [HLSL of your own](render-targets-and-shaders.md#a-shader-of-your-own-water): it stays the advanced path |

Each graph below is an example in `samples/Examples` (ShaderGraphs.cs and Examples/ShaderGraphExample.cs).

## A graph in C#

`ShaderGraphBuilder.Fragment(name, g => ...)` builds a graph from a lambda that returns the pixel's colour. The
builder `g` gives the inputs every pixel has (`g.UV`, `g.VertexColor`, `g.MainTexture`, `g.Time`...) and declares
parameters (`g.Float`, `g.Color`, `g.Texture`...); the values are typed (`ShaderFloat` to `ShaderFloat4`,
`ShaderBool`, `ShaderTexture`, matrices) and combine with C# operators. `ShaderMath`, imported with `using static`,
has a method for each node of the catalog. This one pulls a sprite toward a glow colour and back:

<!-- code: samples/Examples/ShaderGraphs.cs#pulse -->
```csharp
// Tint and pulse: the sprite's colour, pulled toward a glow colour and back with the game's clock.
public static readonly ShaderGraph Pulse = ShaderGraphBuilder.Fragment("graph-pulse", g =>
{
    var colour = g.MainTexture.Sample(g.UV) * g.VertexColor;
    var glow = g.Color("Glow", new Vector4(1f, 0.85f, 0.3f, 1f), "The colour the sprite pulses toward.");
    var pulse = Sin(g.Time * g.Float("Speed", 4f, description: "Radians per second.")) * 0.5f + 0.5f;
    // Colours are premultiplied: the glow is scaled by the sprite's alpha, so transparent pixels stay transparent.
    return Float4(Lerp(colour.RGB, glow.RGB * colour.A, pulse * g.Float("Strength", 0.6f, 0f, 1f)), colour.A);
});
```

The lambda runs once, when the field is initialised: it records nodes, it does not run per pixel. A C# number stays a
value of the graph; a C# method that takes and returns shader values is the reusable piece. Most mistakes do not
compile (the values are typed); a graph the checks still refuse (a parameter name HLSL reserves, a link to nothing)
throws `ShaderGraphException` with every problem, each with a code, the node and the port ([Problems](#problems)). The
limits of one platform are not checked there, where the game's platforms are not known: the tool checks them for the
platforms the project names ([The platforms a game ships on](#the-platforms-a-game-ships-on)).

Declare graphs as `public static` fields or properties of a public type: that is where the tool finds them.

### Distortion and several inputs

The water of [Render targets and shaders](render-targets-and-shaders.md#a-shader-of-your-own-water), node for node,
reads the picture at a place that moves with time:

<!-- code: samples/Examples/ShaderGraphs.cs#water -->
```csharp
// Distortion: the water of Shaders/water.frag.hlsl, node for node. The picture above the surface, mirrored about
// it and pushed sideways by a sine wave that travels with time, then mixed with the water's colour.
public static readonly ShaderGraph Water = ShaderGraphBuilder.Fragment("graph-water", g =>
{
    var surface = g.Float("Surface", 0.65f, 0f, 1f, "The v coordinate of the water line.");
    var depth = g.UV.Y - surface;
    var wave = Sin(depth * g.Float("Frequency", 9f) * Tau + g.Time * g.Float("Speed", 3f))
        * g.Float("Amplitude", 0.006f, 0f, 0.03f) * Saturate(depth * 8f);
    var mirrored = g.MainTexture.Sample(Float2(g.UV.X + wave, surface - depth));
    var tint = g.Color("Tint", new Vector4(0.16f, 0.30f, 0.62f, 0.45f), "The water's colour; its alpha is how much of it covers the reflection.");
    return Float4(Lerp(mirrored.RGB, tint.RGB, tint.A), 1f) * g.VertexColor;
});
```

A graph can read textures of the game's besides the draw's own, mix them with blend modes and drop pixels with an
alpha clip:

<!-- code: samples/Examples/ShaderGraphs.cs#dissolve -->
```csharp
// Compositing several inputs: the sprite, a second texture laid over it, procedural noise that burns it away and an
// alpha clip that removes the burnt pixels.
public static readonly ShaderGraph Dissolve = ShaderGraphBuilder.Fragment("graph-dissolve", g =>
{
    var colour = g.MainTexture.Sample(g.UV) * g.VertexColor;
    var pattern = g.Texture("Pattern", "A texture laid over the sprite in overlay mode.").Sample(g.UV * 2f);
    var lit = Blend(colour, pattern * colour.A, 0.5f, "overlay");
    var amount = g.Float("Amount", 0.4f, 0f, 1f, "How much is burnt away.");
    var noise = FractalNoise(g.UV, 10f);
    // 0 at the burning edge, 1 a little inside it; the edge glows.
    var inside = Smoothstep(amount, amount + 0.08f, noise);
    var edge = g.Color("Edge", new Vector4(1f, 0.45f, 0.1f, 1f));
    var burnt = Lerp(Float4(edge.RGB * colour.A, colour.A), lit, inside) * Step(amount, noise);
    g.AlphaClip(0.01f);   // pixels with less alpha than this are not drawn at all
    return burnt;
});
```

## Drawing with a graph

`Assets.Material(graph)` is the material of the graph's compiled file, `Content/shaders/<name>.frag.shader`, owned by
the asset scope like any material. When it creates the material it sets each parameter to the default the graph
gives, so a graph draws as written before the game sets anything; what the game sets afterwards stays. A texture
parameter is given with `SetTexture` by its name:

<!-- code: samples/Examples/Examples/ShaderGraphExample.cs#setup -->
```csharp
public override void Enter()
{
    _assets = Assets.CreateScope("graphs");
    // Each graph's compiled file, Content/shaders/<name>.frag.shader, with the defaults the graph gives.
    _water = _assets.Material(GraphLooks.Water);
    _pulse = _assets.Material(GraphLooks.Pulse, new MaterialFallback(Tint: Color.Hex("ffcd75")));
    _dissolve = _assets.Material(GraphLooks.Dissolve);
    _above = _assets.RenderTarget("graphs/above", 320, 180, TextureFilter.Nearest);
    _hero = _assets.Texture("hero.png");
    // The dissolve's second input: a texture of the game's, given by the name the graph declares.
    _pattern = _assets.RenderTarget("graphs/pattern", 8, 8, TextureFilter.Nearest);
    _dissolve.SetTexture("Pattern", _pattern.Texture);
}

public override void Exit() => _assets?.Dispose();
```

The draw is the one of any material. `g.Time` is the parameter `Time`, which the game sets from its own clock, so a
paused or slowed game keeps its effects in step:

<!-- code: samples/Examples/Examples/ShaderGraphExample.cs#draw -->
```csharp
// Parameters by the names the graphs give; Time is the game's clock, set like any parameter.
_water.Set("Time", Age);
_water.Set("Surface", Surface / 180);
r.PushState(DrawState.Opaque with { Material = _water });
r.Draw(_above.Texture, Water, new Vector2(0, Surface), Color.White);
r.PopState();

_pulse.Set("Time", Age);
r.PushState(new DrawState(Material: _pulse));
r.DrawStretched(_hero, Frame, new RectF(96, 44, 48, 48), Color.White);
r.PopState();

_dissolve.Set("Amount", _amount);
r.PushState(new DrawState(Material: _dissolve));
r.DrawStretched(_hero, Frame, new RectF(176, 44, 48, 48), Color.White);
r.PopState();
```

If the compiled file lacks a parameter the graph declares, it was compiled from an older version of the graph:
`Assets.Material(graph)` refuses it and says to build again. `g.ScreenSize` is the parameter `ScreenSize` (the
target's size in pixels), set the same way.

## Compiled at each build

One property in the game's project file compiles every graph when the game builds:

```xml
<PropertyGroup>
  <MicroEngineShaderGraphs>true</MicroEngineShaderGraphs>
</PropertyGroup>
```

After the build, the `microengine` tool (`dotnet tool install -g MicroEngine.Cli`) reads the built game, finds its
public static graphs, and writes each one's compiled file into `Content/shaders`, along with the `Shaders` folder's
HLSL files and graph files; a build that changed nothing does not run it. `MicroEngineTool` names another command for
the tool. Compiling runs on x64 Windows, x64 Linux and macOS, as for HLSL ([the tool's page](cli.md#shaders)); on another
machine the build says so and uses the compiled files already in `Content/shaders`, so commit them. The same compilation by hand is
`microengine shaders --assembly bin/Debug/net10.0/YourGame.dll`.

A graph with an error stops the build with its problems; a graph and an HLSL file that would write the same file are
refused. Nothing compiles while the game runs.

### The platforms a game ships on

By default each compiled file carries code for every platform, and graphs are held to the strictest limits, those of
WebGL 2 in web browsers: at most 16 textures per material, the draw's own included, and 224 four-number vectors of
parameters. A game that does not ship in browsers names its platforms, and those limits no longer apply:

```xml
<PropertyGroup>
  <MicroEngineShaderGraphs>true</MicroEngineShaderGraphs>
  <MicroEngineShaderTargets>windows;linux;android</MicroEngineShaderTargets>
</PropertyGroup>
```

The names are `windows`, `linux`, `macos`, `android`, `ios` and `browser` (or `all`, the default). Each file then
carries only the code those platforms run: Direct3D 12 and Vulkan for Windows, Vulkan for Linux and Android, Metal for
macOS and iOS, WebGL 2 for browsers. Hand-written HLSL files are held to the same limits as graphs when `browser` is
named: the tool reads how many textures and parameters each one compiled to, and stops with what to change.

A build for a platform the list leaves out (`dotnet publish -r browser-wasm`, `microengine package web`) warns
(`ME0022`): its materials have no code that platform runs, and creating one there fails. By hand, the same choice is
`microengine shaders --targets windows,linux,android`.

## Graph files

`ShaderGraphFormat.Write(graph)` writes a graph as JSON, and `ShaderGraphFormat.Read(text)` reads it back, or says what
is wrong and where: the format a node editor, or a tool of your own, reads and writes. The same graph
always gives the same text (inputs and properties in name order), with a format version, and keeps what an editor
stores with a node (its place, a comment, metadata). Hand-written files may have comments and trailing commas;
unknown fields are refused by name. A file named `<name>.shadergraph.json` in the `Shaders` folder compiles like a
graph declared in C#.

A graph can also be built node by node (`new ShaderGraph(name)`, `graph.Node(id, type)`, `node.Link(...)`), the way an
editor builds one; `ShaderNodes.All` lists every node type with its ports, and `ShaderGraph.TypeOf` gives the type a
wire carries.

## The nodes

`ShaderNodes.All` holds the catalog, each node with a stable id ("math.sine", "noise.fractal"), a title, a description
and typed ports; most ports take any size of vector and give the size they are given.

| Group | Nodes |
| --- | --- |
| Inputs | texture coordinates, vertex colour, the draw's texture, screen position, time, screen size, parameters, constants (numbers, colours, booleans, pi and other constants) |
| Math | arithmetic, multiply-add, powers, roots, exponentials and logarithms, trigonometry, rounding, sign, min and max, clamp, saturate, steps, interpolation, remapping, posterize |
| Vectors and matrices | build, combine, split, swizzle and append; length, distance, dot and cross products, normalize, reflect, refract, project and reject; matrices, their products, transpose and determinant |
| Logic | comparisons, and, or, nand, not, branch, all, any, NaN and infinity tests, a boolean as a number |
| Texture coordinates | tiling and offset, rotate, twirl, spherize, radial shear, polar coordinates, flipbook frames, pixelate |
| Textures | sample, sample at a level, with a bias and with gradients; screen-space derivatives; reading a texel by pixel, a texture's size and coarse and fine derivatives (not in browsers) |
| Colour | luminance, RGB and HSV, sRGB and linear, hue, saturation, contrast, white balance, invert, replace, channel mixer, premultiply and back, gradients, dithering and the blend modes of image editors |
| Noise | random values, value, gradient and fractal noise, Voronoi cells |
| Shapes | ellipse, rectangle, rounded rectangle, polygon, checkerboard |
| Functions | a graph of nodes called like one node, with its own inputs |

## Problems

`graph.Validate()` lists every problem with a code (`SG0001`...), a message that says what to do, and the node and
port it concerns: an unknown node type (with the closest names), a link to nothing, a type that does not fit, a cycle,
a colour that is not connected, an undeclared parameter, a node the fragment stage cannot run, a limit of WebGL 2.
`graph.Validate()` checks for every platform; `graph.Validate(ShaderTargets.Windows | ShaderTargets.Linux)` checks for
those only, so a limit of browsers is reported only when `ShaderTargets.Browser` is among them. The builder throws what
every platform refuses, the tool prints the problems for the project's platforms, and an editor can show them on the
nodes.

## Limits

- A graph is a fragment shader, a material; the vertex stage is the engine's. Graphs draw 2D: there are no nodes for
  normals, lights or 3D spaces.
- Graphs run where materials run: the `sdl-gpu` device, with Direct3D 12 or Vulkan on Windows, Vulkan on Linux and
  WebGL 2 in browsers. The Metal shaders are generated but have not been run on a Mac, and no WebGPU shaders are
  produced. Elsewhere, a browser game on the default device included, the material draws with its fallback.
- Compiling runs on x64 Windows, x64 Linux and macOS; the compiled files load everywhere.
- In browsers a material samples at most 16 textures and takes at most 224 vectors of parameters; the other platforms
  accept more. These limits hold only when browsers are among the [platforms](#the-platforms-a-game-ships-on).
- Values are floats and booleans: there are no integer nodes, and no node that chooses a sampler (a texture is
  sampled the way the game gives it).
- WebGL 2 cannot read a texel by pixel, ask a texture's size or take coarse and fine derivatives: `texture.load`,
  `texture.size` and the `-coarse` and `-fine` derivatives run on every other platform, and a graph that uses one is
  refused when browsers are among the [platforms](#the-platforms-a-game-ships-on), with what to use instead (sample at
  the texel's centre, pass the size as a parameter, the plain derivatives).
- At run time a game only loads compiled files: building a graph uses no reflection, so a trimmed or NativeAOT game
  draws with graphs as with any material. Only the tool, at build time, loads the game.
