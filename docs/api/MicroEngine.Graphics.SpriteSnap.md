# Enum SpriteSnap

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Graphics](MicroEngine.Graphics.md)  
Assembly: MicroEngine.Graphics2D.dll  
Guide: [Graphics](../manual/rendering.md)  

What a [SpriteEffects](MicroEngine.Graphics.SpriteEffects.md) rounds to whole pixels when it draws ([Snap](MicroEngine.Graphics.SpriteEffects.md#MicroEngine_Graphics_SpriteEffects_Snap)).

```csharp
public enum SpriteSnap
```

## Fields

`Corner = 1` 

The frame's top-left corner, as it is drawn (mirrored and scaled): the position less the distance to the anchor,
rounded once to the nearest whole pixel, a half going up (<code>floor(x + 0.5)</code>). Every texel of the frame
covers whole pixels whatever the anchor. What pixel art on a low-resolution canvas wants.



`None = 0` 

Nothing: an effect is drawn where it was played, on a fraction of a pixel if that is where it is.



`Position = 2` 

The position alone, to the nearest whole pixel, a half going to the even one; the anchor is subtracted as the
sheet has it. A frame anchored on a whole pixel is on whole pixels; one anchored on a fraction lies between two,
where graphics hardware and software renderers pick different texels. For a game whose recorded pictures were
made this way.

</div>
