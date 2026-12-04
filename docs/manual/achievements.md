# Achievements

The engine keeps score and the game decides what counts. A game declares a catalog of `Achievement`s, turns the
system on with `TrackAchievements`, and reports events where they already happen. `AchievementTracker` owns
progress, guarantees that each achievement unlocks exactly once across sessions, and persists through the game's
`SaveStore`. Two widgets show them: `AchievementBanner` announces each unlock and `AchievementList` lists them all,
in the theme's look or the game's own ([Showing achievements](#showing-achievements)). Each of the four sample games ships five achievements.

## Declaring a catalog

```csharp
public sealed record Achievement(string Id, string Name, string Description, int Goal = 1)
{
    /// <summary>Optional picture for the banner and the list.</summary>
    public Sprite? Icon { get; init; }

    /// <summary>
    /// Whether the achievement is a secret (false by default): a list shows a placeholder instead of its name and
    /// description until it is unlocked. It is tracked, saved and announced like any other.
    /// </summary>
    public bool Hidden { get; init; }
}
```

Source: [`src/MicroEngine.Achievements/Achievements.cs`](../../src/MicroEngine.Achievements/Achievements.cs)

`Goal` 1 is an immediate achievement; a larger goal is progressive. `Id` is the key stored in saves: names and
descriptions may change freely, ids must stay stable. The catalog order is the display order.

```csharp
public static class RiftAchievements
{
    public const string FirstScrap = "first-scrap", ScrapDealer = "scrap-dealer", Rooftops = "rooftops", Untouched = "untouched", Leviathan = "leviathan";
    public const int ScrapGoal = 100;

    public static readonly Achievement[] Catalog =
    [
        new(FirstScrap, "FIRST SCRAP", "Destroy your first robot."),
        new(ScrapDealer, "SCRAP DEALER", $"Destroy {ScrapGoal} robots.", ScrapGoal),
        new(Rooftops, "ROOFTOP RUNNER", "Clear the Neon Rooftops."),
        new(Untouched, "NOT A SCRATCH", "Clear a stage from its start without losing a life."),
        new(Leviathan, "LEVIATHAN DOWN", "Destroy the Leviathan dreadnought."),
    ];
}
```

Source: [`games/NeonRift/Gameplay/Achievements.cs`](../../games/NeonRift/Gameplay/Achievements.cs)

The tracker rejects empty ids, goals below 1 and duplicate ids at construction.

The tracker reads and writes its slot without reflection, so achievements persist the same way in a game published
with .NET's `PublishTrimmed` or `PublishAot`; the game declares nothing for them
([Trimmed and NativeAOT publishing](../guide/platforms.md#trimmed-and-nativeaot-publishing)).

## Turning it on

Call `TrackAchievements(catalog)` before the engine is composed, from the game's `Configure(EngineBuilder)`
override. It creates the tracker over the `"achievements"` slot of the game's store (`Saves`);
`TrackAchievements(catalog, store)` keeps them in a store of your choice, and can also be called from the
constructor. What only exists once the game runs (sounds, widgets) stays in `Load`:

```csharp
public override void Configure(EngineBuilder builder) => TrackAchievements(RiftAchievements.Catalog);

protected override void Load()
{
    // ...
    var banner = new AchievementBanner(Achievements);
    banner.Queue.Started += _ => Audio.TryPlay("powerup", 0.8f);
    Overlay.Content = new Layer().Add(banner, Anchor.Top, new Vector2(0, 4));
}
```

Achievements are an optional engine module. Declared before composition, the engine adds the module: the tracker and the store become services
(`Services.Get<AchievementTracker>()`, `Services.Get<SaveStore>()`), and the `engine.achievements` frame system writes
progress. A game that never calls `TrackAchievements` has no achievement service, no frame system and no achievement
file, and calling it from `Load` or later throws an `InvalidOperationException` that names the fix.

`Game.Achievements` throws until `TrackAchievements` has been called; `Game.HasAchievements` tells whether it was.
A composition of your own (without the `Game` façade) adds the same module itself:
`builder.Add(new AchievementsModule(tracker))` (namespace `MicroEngine.Achievements`).


## Reporting progress

| Method | Use | Returns `true` |
| --- | --- | --- |
| `Unlock(id)` | Something happened once ("defeat the boss") | Only on the first unlock |
| `AddProgress(id, amount = 1)` | Count events ("destroy 100 robots") | Only on the call that reaches the goal |
| `SetProgress(id, value)` | Report an absolute count ("rooms visited: 7"); progress never goes down | Only on the call that unlocks |

```csharp
G.Achievements.Unlock(CourtyardAchievements.FirstFoe);
G.Achievements.AddProgress(CourtyardAchievements.Defender);
```

Source: [`games/CourtyardKey/Scenes/PlayScene.Combat.cs`](../../games/CourtyardKey/Scenes/PlayScene.Combat.cs)

```csharp
G.Achievements.SetProgress(CourtyardAchievements.Cartographer, CourtyardAchievements.VisitedDungeonRooms(Progress));
```

Source: [`games/CourtyardKey/Scenes/PlayScene.Rooms.cs`](../../games/CourtyardKey/Scenes/PlayScene.Rooms.cs)

Unknown ids throw `KeyNotFoundException`, so a typo fails tests instead of silently doing nothing. Reports for an
achievement that is already unlocked are ignored. Read state with `Get(id)` (an `AchievementStatus` with `Progress`,
`Unlocked`, `Goal`, `IsProgressive`, `Fraction`), `IsUnlocked`, `Progress`, `All`, `Count` and `UnlockedCount`.

## Persistence rules

| Rule | Detail |
| --- | --- |
| Unlocks are written at once | `Raise` calls `Flush` on every unlock |
| Progress is written about once a second | The `engine.achievements` frame system calls `Flush` every second of simulated time; the game also flushes on suspension and on shutdown |
| `Unlocked` fires once | Never for achievements loaded as already unlocked |
| Missing or corrupt data starts fresh | The store sets corrupt data aside ([Persistence](persistence.md#failure-handling)) |
| An unreadable save is never overwritten | `Flush` returns `false` and keeps progress in memory for that session |
| Catalog changes are safe | New entries start locked; entries no longer in the catalog are kept untouched; a goal lowered below saved progress unlocks quietly on load |

A tracker created without a store (`new AchievementTracker(catalog)`) keeps progress in memory only, which is
convenient in tests.

## Showing achievements

### The unlock banner

`AchievementBanner` shows every unlock of a tracker for a few seconds, one at a time: unlocks that arrive while a
banner is up wait their turn. It reads no input and lets the pointer through, so play goes on under it. Put it in the
game's own widgets (`Game.Overlay`, [Widgets above every scene](ui.md#widgets-above-every-scene)) and it stays up
while scenes change, pause or are replaced:

```csharp
protected override void Load()
{
    Overlay.Content = new Layer().Add(new AchievementBanner(Achievements), Anchor.Top, new Vector2(0, 4));
    // ...
}
```

A pixel-art game sets `Overlay.Space = UiSpace.Canvas` first, so the banner is drawn in canvas pixels with the rest
of the picture. The layer's anchor says where the banner rests (`Anchor.Top`, `Anchor.Bottom`, a corner); it slides
in from the edge of the view it is nearest to and out the same way.

| Member | Use |
| --- | --- |
| `Queue` | The unlocks, a `NoticeQueue<Achievement>`: `Current`, `Pending`, `ShowTime` (3.4 s, the way in and out included), `SlideTime` (0.25 s), `Started` (raised when a banner starts showing: play the sound there), `Clear()` |
| `Current` | The achievement on screen, or null |
| `Heading` | The first line ("ACHIEVEMENT UNLOCKED" by default) |
| `MaxWidth` | The widest a banner gets (240 units); it is never wider than the view less a margin |
| `Skin` | Draws the banner in the game's own look |
| `Detach()` | Stops hearing the tracker: what shows and what waits go on, nothing is added |

The banner shows the achievement's `Icon`, the heading, the name and up to two lines of the description. While
nothing shows it takes no room and draws nothing. The queue is part of the state hash and advances on the game's
update, so a scripted run shows every banner on the same frames.

Every unlock gets its turn: a game that can unlock many at once (a save imported, a debug key) sets
`banner.Queue.MaxPending` to the number that may wait, and the rest are dropped (`Queue.Dropped` counts them).

A banner is made once, for the game. One made by a scene instead (in `Enter`, for a screen of its own) calls
`Detach()` when the scene leaves, so later unlocks queue nothing in it; the tracker never keeps a banner alive, so one
nobody holds any more is released without it.

`new AchievementBanner()` without a tracker is a banner the game feeds itself (`banner.Queue.Show(achievement)`).
`NoticeQueue<T>` is the same queue for any other notice shown one at a time (a "saved" mark, a pickup line): it keeps
which one shows, for how long and how far in it is (`Shown`, 0 to 1), and draws nothing.

### The list

`AchievementList` is the screen: a box with a title, the count of unlocked achievements and a row per achievement in
catalog order, with its icon, name, description and state. Unlocked ones are lit, locked ones dimmed, a progressive
one shows its count and a bar, and a secret (`Hidden`) shows "???" with no description and no progress until it is
unlocked. Up and down move the cursor, which stops at the ends, and the rows scroll to keep it in sight; a press on a
row puts the cursor there and the wheel moves it. By default the list fills the view less a margin; `Width` and
`Height` give it another size.

```csharp
sealed class AchievementsScreen : Scene
{
    public override bool IsOverlay => true;
    public override void Enter() => Widgets.Content = new AchievementList(Game.Achievements);
    public override void Update(float dt)
    {
        if (Input.Pressed("cancel") || Input.Pressed("confirm")) Game.Scenes.Pop();
    }
    public override void Draw(IRenderer r) => r.FillRect(new RectF(0, 0, r.Width, r.Height), Color.Black.WithAlpha(0.55f));
}
```

| Member | Use |
| --- | --- |
| `Cursor` | A `MenuCursor`: `Index` is the highlighted achievement, `Moved` is raised when it moves (for a sound), `Wrap` (off) makes it go round |
| `Selected`, `FirstVisible`, `VisibleRows` | The highlighted achievement, the first row shown and how many fit |
| `Title`, `LockedLabel`, `UnlockedLabel`, `SecretLabel` | The texts ("ACHIEVEMENTS", "LOCKED", "UNLOCKED", "???") |
| `RowSkin` | Draws each row in the game's own look |

The Achievements example puts both in a scene, with buttons that make progress:

<!-- code: samples/Examples/Examples/AchievementsExample.cs#banner -->
```csharp
// The banner belongs to the game, not to a scene: in a game this is a line of Load, with Game.Achievements.
Banner = new AchievementBanner(Tracker);
Banner.Queue.Started += _ => Audio.TryPlay("select", 0.5f);
Game.Overlay.Content = new Layer().Add(Banner, Anchor.Top, new Vector2(0, 1));
```

<!-- code: samples/Examples/Examples/AchievementsExample.cs#list -->
```csharp
List = new AchievementList(Tracker) { Width = 250, Height = 150 };
List.Cursor.Moved += () => Audio.TryPlay("select", 0.25f);
var buttons = new Stack { Orientation = Orientation.Horizontal, Spacing = 6 }
    .Add(new Button("COLLECT A GEM", () => { Tracker.Unlock("first"); Tracker.AddProgress("five"); }))
    .Add(new Button("START OVER", () => { Tracker.Unlock("reset"); Tracker.AddProgress("secret"); }))
    .Add(new Button("OWN LOOK", OwnLook));
// Under the banner's place, so an unlock covers neither the buttons nor the list.
Widgets.Content = new Layer().Add(new Stack { Spacing = 6 }.Add(buttons).Add(List), Anchor.Bottom, new Vector2(0, -4));
```

### A look of the game's own

The box, the colours and the text come from the root's theme ([`UiTheme`](ui.md#uitheme)), so a game that set its
theme has banners and a list that match its menus. For a look that is not a recolour, `AchievementBanner.Skin` draws
the whole banner from its state (where it rests, the achievement, the wrapped description, how far in it is from 0 to
1 and the size of the view), and `AchievementList.RowSkin` draws each row from its state (its bounds, the
`AchievementStatus`, whether the cursor is on it, whether it is a secret still locked). The widgets keep the queue
and its timing, the cursor, the window and the rows' places:

<!-- code: samples/Examples/Examples/AchievementsExample.cs#skin -->
```csharp
/// <summary>The same banner and the same list in another look: the widgets keep the queue, the cursor and the window.</summary>
private void OwnLook()
{
    var ink = new Color(20, 24, 46);
    var gold = new Color(255, 205, 80);
    Banner.Skin = (IRenderer r, in UiContext ui, in AchievementBannerState banner) =>
    {
        // Fades in and out where it rests instead of sliding.
        r.FillRect(banner.Bounds, ink.WithAlpha(0.9f * banner.Shown));
        r.DrawRect(banner.Bounds, gold.WithAlpha(banner.Shown));
        ui.Font.Draw(r, banner.Achievement.Name, banner.Bounds.Position + new Vector2(8, 8), gold.WithAlpha(banner.Shown));
    };
    List.RowSkin = (IRenderer r, in UiContext ui, in AchievementRowState row) =>
    {
        if (row.Selected) r.FillRect(row.Bounds, ink);
        var status = row.Status;
        string name = row.Secret ? "? ? ?" : status.Definition.Name;
        ui.Font.Draw(r, name, row.Bounds.Position + new Vector2(6, 4), status.Unlocked ? gold : ui.Theme.Muted);
        // A secret keeps its progress to itself, as it keeps its name.
        if (!row.Secret) r.FillRect(new RectF(row.Bounds.X + 6, row.Bounds.Bottom - 5, (row.Bounds.Width - 12) * status.Fraction, 2), gold);
    };
}
```

`Shown` is linear: pass it through an easing function for a slide (`Ease.OutCubic(banner.Shown)`) or use it as an
opacity. A row skin that draws a secret must not draw its name or description: `Secret` says so.

## Limitations

- Local only: no platform services (Steam, consoles, web portals) and no cloud sync.
- No per-achievement unlock timestamps.
- The banner and the list show the names and descriptions of the catalog as they are: they do not follow a language
  that changes while the game runs. The heading, the title and the state labels are properties the game sets.
- The list is a widget, not a scene: the screen around it (what closes it, what is drawn behind) is the game's.
