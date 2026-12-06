# Enum ShaderFormat

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Graphics.Devices](MicroEngine.Graphics.Devices.md)  
Assembly: MicroEngine.Graphics.dll  
Guide: [The graphics device](../manual/rendering.md#the-graphics-device)  

Offline-compiled shader bytecode formats (produced by the tool from one HLSL source).

```csharp
[Flags]
public enum ShaderFormat
```

## Fields

`Dxil = 2` 

DXIL (Direct3D 12).



`GlslEs = 8` 

GLSL ES 3.00 source (WebGL 2), generated from the SPIR-V by SPIRV-Cross with the conventions of the browser's
tier-1 device: uniform blocks flattened to <code>vec4</code> arrays named <code>me_v{slot}</code> and <code>me_f{slot}</code>,
textures as combined samplers named <code>me_t{slot}</code>, stage inputs and outputs named by location, clip-space
depth remapped to [-1, 1] and y negated (every pass renders into a framebuffer object whose row 0 is its top).



`Msl = 4` 

Metal Shading Language source (Metal).



`None = 0` 

No shader format (tier 0).



`SpirV = 1` 

SPIR-V (Vulkan).

</div>
