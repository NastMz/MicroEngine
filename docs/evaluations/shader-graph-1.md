# SHADER-GRAPH-1: the node baseline and its coverage

Issue #190 asks for an industry-standard baseline for shader graphs, measured against mature systems, with each
exclusion recorded and justified. This is that record: the systems surveyed, the baseline drawn from them, what
`MicroEngine.Shaders` covers (the catalog, `ShaderNodes.All`, 136 node types) and what it leaves out and why. The
decision that follows from it is [ADR 0088](../decisions/0088-shader-graphs.md); the task record is
[`odd/tasks/shader-graph-1.md`](../../odd/tasks/shader-graph-1.md).

## Systems surveyed

| System | Node reference | Closest mode to MicroEngine |
| --- | --- | --- |
| Unity Shader Graph | https://docs.unity3d.com/Packages/com.unity.shadergraph@latest/index.html?subfolder=/manual/Node-Library.html | Sprite Unlit (URP 2D) |
| Unreal Engine Material Editor | https://dev.epicgames.com/documentation/en-us/unreal-engine/unreal-engine-material-expressions-reference | User Interface / Unlit domains |
| Godot VisualShader | https://docs.godotengine.org/en/stable/tutorials/shaders/visual_shaders.html | `canvas_item` (2D) |

The baseline is the set of node families all three offer for a 2D or unlit fragment shader, plus the families two of
them offer that a 2D game uses (procedural shapes, blend modes, dithering). Families that exist only for 3D lighting,
vertex work or one engine's renderer are listed under exclusions.

## Coverage matrix

U = Unity Shader Graph, R = Unreal Material Editor, G = Godot VisualShader; "yes" means the system has the family as
nodes. The last column is the MicroEngine node ids (`ShaderNodes.Find(id)`).

| Family | U | R | G | MicroEngine |
| --- | --- | --- | --- | --- |
| Per-pixel inputs: texture coordinates, vertex colour, the sprite's texture | yes | yes | yes | `input.uv`, `input.vertex-color`, `input.main-texture` |
| Screen position, time, screen size | yes | yes | yes | `input.screen-position`, `input.time`, `input.screen-size` (time and size are parameters the game sets) |
| Parameters: float, vectors, colour, texture, matrix; ranges and descriptions | yes | yes | yes | `parameter` with `ShaderGraphParameter` (default, minimum, maximum, description) |
| Constants: numbers, colours, booleans, pi, tau, e, phi, sqrt 2 | yes | yes | yes | `constant`, `constant.color`, `constant.bool`, `constant.math` |
| Arithmetic, multiply-add, negate, reciprocal, one minus, square | yes | yes | yes | `math.add` ... `math.multiply-add`, `math.square` |
| Powers, roots, exponentials, logarithms | yes | yes | yes | `math.power`, `math.square-root`, `math.reciprocal-square-root`, `math.exp`, `math.log` |
| Trigonometry, hyperbolic, degrees and radians | yes | yes | yes | `math.sine` ... `math.hyperbolic-tangent`, `math.degrees-to-radians`, `math.radians-to-degrees` |
| Rounding, sign, fraction, modulo, absolute | yes | yes | yes | `math.floor`, `math.ceiling`, `math.round`, `math.truncate`, `math.sign`, `math.fraction`, `math.modulo`, `math.absolute` |
| Range: min, max, clamp, saturate, step, smoothstep | yes | yes | yes | `math.minimum`, `math.maximum`, `math.clamp`, `math.saturate`, `math.step`, `math.smoothstep` |
| Interpolation and remapping, posterize | yes | yes | partly | `math.lerp`, `math.inverse-lerp`, `math.remap`, `math.posterize` |
| Vectors: build, combine, split, swizzle, append | yes | yes | yes | `vector.float2/3/4`, `vector.combine`, `vector.split`, `vector.swizzle`, `vector.append` |
| Geometry: length, distance, dot, cross, normalize, reflect, refract, project, reject | yes | yes | yes | `vector.*` |
| Matrices: build, multiply, transpose, determinant | yes | yes | yes | `matrix.float2x2/3x3/4x4`, `matrix.multiply`, `matrix.transpose`, `matrix.determinant` |
| Logic: compare, and, or, not, branch, all, any, NaN and infinity | yes | partly | yes | `logic.*` |
| Texture coordinates: tiling and offset, rotate, twirl, spherize, radial shear, polar, flipbook, pixelate | yes | partly | partly | `uv.*` |
| Texture sampling: plain, at a level, with a bias, with gradients | yes | yes | yes | `texture.sample`, `texture.sample-level`, `texture.sample-bias`, `texture.sample-gradient` |
| Screen-space derivatives | yes | yes | yes | `derivative.ddx`, `derivative.ddy`, `derivative.fwidth` |
| Colour spaces: RGB and HSV, sRGB and linear, luminance | yes | partly | yes | `color.rgb-to-hsv`, `color.hsv-to-rgb`, `color.srgb-to-linear`, `color.linear-to-srgb`, `color.luminance` |
| Colour adjustments: hue, saturation, contrast, white balance, invert, replace, channel mixer | yes | partly | partly | `color.hue` ... `color.channel-mixer` |
| Blend modes of image editors | yes | yes (functions) | partly | `color.blend` (22 modes) |
| Gradients, dithering | yes | partly | yes | `color.gradient`, `color.dither` |
| Premultiplied alpha | no | no | no | `color.premultiply`, `color.unpremultiply` (the 2D renderer draws premultiplied colours) |
| Noise: random, value, gradient, fractal, Voronoi | yes | yes | partly | `noise.random`, `noise.random-range`, `noise.value`, `noise.gradient`, `noise.fractal`, `noise.voronoi` |
| Procedural shapes: ellipse, rectangle, rounded rectangle, polygon, checkerboard | yes | no | no | `shape.*` |
| Reusable pieces (sub-graphs, material functions, custom nodes) | yes | yes | yes | graph functions: `function.call`, `function.input`; in C#, a method |
| Alpha clip (alpha clip threshold, opacity mask, alpha scissor) | yes | yes | yes | the graph output `alpha-clip` |

## Exclusions

Each is left out on its own grounds; none is excluded because the demos do not use it.

1. **The vertex stage** (vertex position and offset nodes, custom interpolators). A material in MicroEngine is a
   fragment shader and the engine supplies the vertex stage (render targets and shaders, ADR 0057); a graph that
   asks for the vertex stage is refused with SG0010. A vertex stage for graphs would need a second material contract.
2. **3D lighting and surfaces** (PBR master stacks, normals, tangents, normal maps, fresnel, object, world, view and
   tangent spaces, camera and light nodes, parallax, triplanar). The 2D renderer has no normals, lights or 3D spaces
   to feed them; the 2D/3D boundary is ADR 0085's.
3. **Reading a texture by pixel index and asking its size** (`Load`/`texelFetch`, `GetDimensions`/`textureSize`).
   SPIRV-Cross writes them for GLSL ES only with a combined sampler, which the WebGL 2 device would have to supply as
   a dummy binding; that belongs to the per-backend toolchain (#279) and is noted for it. Until then a game passes a
   texture's size as a parameter and samples at texel centres.
4. **A sampler node** (Unity Sampler State, Unreal sampler settings per sample). How a texture is sampled is given
   with the texture (`Material2D.SetTexture(name, texture, sampler)`), as for hand-written materials; a graph that
   chose samplers would bypass that contract.
5. **Integer values and bit operations.** Material parameters are floats and vectors; integer uniforms and bit
   operations add a second numeric model for little use in 2D effects, and WebGL 2 precision differs across GPUs.
6. **Coarse and fine derivatives.** GLSL ES 3.00 (WebGL 2) has only the plain derivatives, which the catalog has.
   Since a project declares its platforms (`ShaderTargets`), they could become nodes refused only for browser
   targets; not done.
7. **Matrix inverse.** HLSL has no intrinsic; generating one per size is maintenance for a node 2D effects rarely need
   (a game passes the inverse it computed with `System.Numerics`).
8. **Cube maps, 3D textures, texture arrays.** The renderer binds 2D textures only.
9. **Scene depth and scene colour nodes.** The 2D renderer has no depth buffer; the picture under a sprite reaches a
   material as a render target given as a texture parameter, as the water example does.
10. **A custom-code node** (Unity Custom Function, Unreal Custom, Godot Expression). Text in a shading language would
    tie a graph to that language and its registers, which the graph's backend-agnostic design forbids. Reuse is a
    graph function (or a C# method); code of one's own is the HLSL path, which stays.
11. **Keywords and variants** (shader features, static switches). One graph is one compiled shader; a choice at run
    time is a branch, a choice at build time is another graph built by the same C# method.
12. **Engine-specific nodes** (particle colour and age, Unreal's material parameter collections, Godot's light
    functions). They read state the MicroEngine renderer does not have.

## Backends

| Output | State |
| --- | --- |
| DXIL (Direct3D 12) | generated and run (Windows) |
| SPIR-V (Vulkan) | generated and run (Windows, Linux) |
| GLSL ES 3.00 (WebGL 2) | generated and run (browsers) |
| MSL (Metal) | generated by SPIRV-Cross; not run: no Mac in the verified hosts |
| WGSL (WebGPU) | not produced: no WebGPU device exists in the engine |

Graphs reach these formats only through `microengine shaders` (HLSL, then the tool's chain); the graph library calls
no compiler. A future WGSL path would generate from the graph or translate the SPIR-V; neither is assumed here.
