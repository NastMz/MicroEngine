# Delegate AchievementRowSkin

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.UI](MicroEngine.UI.md)  
Assembly: MicroEngine.dll  
Guide: [UI widgets](../manual/ui.md)  

Draws one row of an [AchievementList](MicroEngine.UI.AchievementList.md) in the game's own look, from its <code class="paramref">state</code>. Set on
[RowSkin](MicroEngine.UI.AchievementList.md#MicroEngine_UI_AchievementList_RowSkin); the list keeps its cursor, its window and the rows' places.

```csharp
public delegate void AchievementRowSkin(IRenderer renderer, in UiContext context, in AchievementRowState state)
```

#### Parameters

`renderer` [IRenderer](MicroEngine.Graphics.IRenderer.md)

The renderer of the view the list is drawn in.

`context` [UiContext](MicroEngine.UI.UiContext.md)

The font, the theme, the layout unit and the root's clock.

`state` [AchievementRowState](MicroEngine.UI.AchievementRowState.md)

The row's bounds and the achievement's state.

</div>
