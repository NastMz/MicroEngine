using System.Numerics;
using MicroEngine;
using MicroEngine.Core;
using MicroEngine.Graphics;
using MicroEngine.Scenes;
using MicroEngine.UI;

namespace Examples;

/// <summary>
/// Achievements shown with the engine's widgets: an <see cref="AchievementList"/> (unlocked ones lit, a bar under the
/// progressive one, a secret shown as "???") and an <see cref="AchievementBanner"/> in the game's own widgets, which
/// slides in on each unlock, one at a time, and stays up while scenes change. A button swaps both to a look of the
/// example's own.
/// </summary>
public sealed class AchievementsExample : Scene
{
    private static readonly Achievement[] Catalog =
    [
        new("first", "FIRST GEM", "Collect a gem."),
        new("five", "GEM HOARDER", "Collect five gems.", Goal: 5),
        new("reset", "FRESH START", "Start over once."),
        new("secret", "PATIENCE", "Start over three times.", Goal: 3) { Hidden = true },
    ];

    /// <summary>The achievements; kept in memory, so they start over each visit.</summary>
    public AchievementTracker Tracker { get; } = new(Catalog);
    /// <summary>The unlock banner, in the game's own widgets.</summary>
    public AchievementBanner Banner { get; private set; } = null!;
    /// <summary>The list of achievements, in the scene's widgets.</summary>
    public AchievementList List { get; private set; } = null!;

    public override void Enter()
    {
        #region banner
        // The banner belongs to the game, not to a scene: in a game this is a line of Load, with Game.Achievements.
        Banner = new AchievementBanner(Tracker);
        Banner.Queue.Started += _ => Audio.TryPlay("select", 0.5f);
        Game.Overlay.Content = new Layer().Add(Banner, Anchor.Top, new Vector2(0, 1));
        #endregion

        #region list
        List = new AchievementList(Tracker) { Width = 250, Height = 150 };
        List.Cursor.Moved += () => Audio.TryPlay("select", 0.25f);
        var buttons = new Stack { Orientation = Orientation.Horizontal, Spacing = 6 }
            .Add(new Button("COLLECT A GEM", () => { Tracker.Unlock("first"); Tracker.AddProgress("five"); }))
            .Add(new Button("START OVER", () => { Tracker.Unlock("reset"); Tracker.AddProgress("secret"); }))
            .Add(new Button("OWN LOOK", OwnLook));
        // Under the banner's place, so an unlock covers neither the buttons nor the list.
        Widgets.Content = new Layer().Add(new Stack { Spacing = 6 }.Add(buttons).Add(List), Anchor.Bottom, new Vector2(0, -4));
        #endregion
    }

    /// <summary>
    /// The banner is the game's: a game makes it once in Load and keeps it. This example made it for one scene, so it
    /// takes it down when it leaves and stops it hearing the tracker.
    /// </summary>
    public override void Exit()
    {
        Banner.Detach();
        Game.Overlay.Content = null;
    }

    public override void Update(float dt)
    {
        if (Input.Pressed("pause")) Game.Scenes.Pop();
    }

    #region skin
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
    #endregion

    public override void Draw(IRenderer r) => Heading.Draw(r, Font, "ACHIEVEMENTS");
}
