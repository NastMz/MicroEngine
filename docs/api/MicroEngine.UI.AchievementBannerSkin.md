# Delegate AchievementBannerSkin

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.UI](MicroEngine.UI.md)  
Assembly: MicroEngine.dll  
Guide: [UI widgets](../manual/ui.md)  

Draws an unlock banner in the game's own look, from its <code class="paramref">state</code>: the box, the icon, the lines and
the way it comes in and goes out. Set on [Skin](MicroEngine.UI.AchievementBanner.md#MicroEngine_UI_AchievementBanner_Skin); the banner keeps its queue, its
timing and its size.

```csharp
public delegate void AchievementBannerSkin(IRenderer renderer, in UiContext context, in AchievementBannerState state)
```

#### Parameters

`renderer` [IRenderer](MicroEngine.Graphics.IRenderer.md)

The renderer of the view the banner is drawn in.

`context` [UiContext](MicroEngine.UI.UiContext.md)

The font, the theme, the layout unit and the root's clock.

`state` [AchievementBannerState](MicroEngine.UI.AchievementBannerState.md)

The achievement, where the banner rests and how far in it is.

</div>
