using System.Numerics;
using NeonRift.Content;
using MicroEngine;
using MicroEngine.Graphics;
using MicroEngine.Input;
using MicroEngine.Kernel;
using MicroEngine.Scenes;
using MicroEngine.UI;
using Names = NeonRift.Art.GameContent.Sprites;

namespace NeonRift.Scenes;

/// <summary>The achievements, listed over the title: up and down move the cursor, any menu button closes the list.</summary>
internal sealed class AchievementsScene(RiftGame game) : Scene
{
    private static readonly string[] CloseActions = ["cancel", "pause", "confirm", "fire"];
    public override bool IsOverlay => true;

    public override void Enter()
    {
        var list = new AchievementList(game.Achievements);
        list.Cursor.Moved += () => game.Sfx("menu-move", 0.6f);
        Widgets.Space = UiSpace.Canvas;
        Widgets.Theme = Ui.Theme;
        Widgets.PointerInput = false;
        Widgets.Content = list;
    }

    public override void Update(float dt)
    {
        // The press that closes the list is consumed, so the title does not act on it as well.
        if (CloseActions.FirstOrDefault(Input.Pressed) is not { } close) return;
        Input.Consume(close);
        game.Sfx("menu-move", 0.6f);
        Game.Scenes.Pop();
    }

    public override void Draw(IRenderer r) => r.FillRect(new RectF(0, 0, r.Width, r.Height), Color.Black.WithAlpha(0.55f));
}

/// <summary>Title: drifting skyline, neon logo, start/controls/quit.</summary>
internal sealed class TitleScene(RiftGame game) : Scene
{
    private static readonly string[] Options = ["START", "CONTROLS", "ACHIEVEMENTS", "QUIT"];
    private readonly MenuCursor _menu = new(Options.Length);
    private bool _controls, _leaving;
    private EntityId _skyline;
    private StageView? _view;
    private readonly NumberText _high = new(static (high, _) => "HI " + Ui.N(high, 7));
    private static readonly string[] TouchControlNames = ["MOVE / AIM", "JUMP", "FIRE", "FIRE + JUMP", "KNEEL", "DROP DOWN", "PLANT FEET", "PAUSE"];
    private static readonly string[] ButtonControlNames = ["MOVE", "JUMP", "FIRE", "AIM", "KNEEL", "DROP DOWN", "PLANT FEET", "PAUSE"];
    // The controls panel's lines and the prompts version they were built for (drawing only).
    private (string Action, string Keys)[] _lines = [];
    private int _linesVersion = -1;

    /// <summary>Adds the menu cursor and whether the controls panel is open or the scene is leaving; the backdrop view and the high-score text are drawing only (the engine hashes the skyline's entity with the scene).</summary>
    public override void HashState(StateHasher hash)
    {
        hash.Add(_menu.Index);
        hash.Add(_controls);
        hash.Add(_leaving);
    }

    public override void Enter()
    {
        _menu.Moved += () => game.Sfx("menu-move", 0.6f);
        // The skyline drifts 40 pixels a second: an entity, so the world draws its scroll between updates.
        _skyline = Objects.Create();
        game.Music("title");
        // Back from a run (quit from the pause menu, game over, the ending): keep its high score.
        game.SaveHighScore();
    }

    public override void Update(float dt)
    {
        Objects.Local(_skyline).Position2D = new Vector2(Age * 40, 0);
        if (_leaving) return;
        if (_controls)
        {
            if (Input.Pressed("confirm") || Input.Pressed("cancel") || Input.Pressed("fire")) { _controls = false; game.Sfx("menu-move", 0.6f); }
            return;
        }
        if (_menu.Update(Input) is not { } choice) return;
        game.Sfx("menu-select", 0.8f);
        switch (choice)
        {
            case 0:
                _leaving = true;
                game.NewGame();
                Game.Scenes.Replace(new StageCardScene(game, 0), Transition.Fade(0.8f));
                break;
            case 1: _controls = true; break;
            case 2: Game.Scenes.Push(new AchievementsScene(game)); break;
            default: Game.Quit(); break;
        }
    }

    public override void Draw(IRenderer r)
    {
        _view ??= new StageView(game.Art, Font);
        _view.DrawBackdrop(r, "city", Objects.DrawPosition2D(_skyline), Age, false);
        r.FillGradient(new RectF(0, 150, r.Width, 120), Ui.Ink.WithAlpha(0f), Ui.Ink.WithAlpha(0.9f), 8);
        r.Draw(game.Art.Clip(Names.Clips.HeroIdle).FrameAt(Age), new Vector2(70, 250));
        r.Draw(game.Art.Clip(Names.Clips.TrooperIdle).FrameAt(Age), new Vector2(410, 250));
        Ui.Neon(r, Font, "NEON RIFT", r.Width / 2f, 48, 5, Ui.Magenta, Age);
        Ui.Centered(r, Font, "A RUN & GUN THROUGH HALCYON CITY", r.Width / 2f, 96, Ui.Cyan);
        if (_controls)
        {
            r.Panel(new RectF(110, 118, 260, 120), Ui.Theme.Panel);
            var lines = ControlLines();
            for (int i = 0; i < lines.Length; i++)
            {
                Ui.Label(r, Font, lines[i].Action, new Vector2(124, 128 + i * 13), Ui.Cyan);
                Ui.Label(r, Font, lines[i].Keys, new Vector2(204, 128 + i * 13));
            }
        }
        else
        {
            Ui.Menu(r, Font, Options, _menu, r.Width / 2f, 150, Age);
            Ui.Centered(r, Font, _high.Get(game.Session.HighScore), r.Width / 2f, 220, Ui.Muted);
        }
        Ui.Centered(r, Font, "ART & AUDIO: ANSIMUZ, JUHANI JUNKALA (CC0)  -  ENGINE: MICROENGINE", r.Width / 2f, 256, Ui.Muted);
        Ui.Scanlines(r);
    }

    /// <summary>
    /// The controls of the device being played (keys, a gamepad's buttons, or the on-screen controls), built again only
    /// when the prompts change (<see cref="ActionPrompts.Version"/>: another device or pad family).
    /// </summary>
    private (string Action, string Keys)[] ControlLines()
    {
        var p = Game.Prompts;
        int version = p.Version;
        if (version == _linesVersion) return _lines;
        bool touch = p.Device == InputDevice.Touch;
        string[] keys = touch
            ?
            [
                "STICK, 8 DIRECTIONS",
                p.TextAll("jump"),
                $"{p.TextAll("fire")} (HOLD), AIM WITH STICK",
                $"SLIDE THUMB FROM {p.Text("fire")}",
                "STICK DOWN ON THE GROUND",
                $"STICK DOWN + {p.Text("jump")}",
                $"{p.TextAll("lock")} (TAP ON, TAP OFF)",
                p.TextAll("pause"),
            ]
            :
            [
                p.Directions(separator: " / "),
                p.TextAll("jump"),
                $"{p.TextAll("fire")}  (HOLD)",
                "UP, DIAGONALS, DOWN IN AIR",
                "DOWN ON THE GROUND",
                p.Format("{down} + {jump} ON A LEDGE"),
                p.TextAll("lock"),
                p.TextAll("pause"),
            ];
        var actions = touch ? TouchControlNames : ButtonControlNames;
        _lines = new (string, string)[actions.Length];
        for (int i = 0; i < actions.Length; i++) _lines[i] = (actions[i], keys[i].ToUpperInvariant());
        _linesVersion = version;
        return _lines;
    }
}

/// <summary>Stage introduction card with the hero running in place.</summary>
internal sealed class StageCardScene(RiftGame game, int stageIndex) : Scene
{
    private static readonly string[] StageTitles = [.. Enumerable.Range(1, Stages.Count).Select(n => $"STAGE {n}")];
    private bool _leaving;
    private readonly NumberText _rest = new(static (lives, score) => $"REST {lives}   SCORE {Ui.N(score, 7)}");

    /// <summary>Adds which stage the card leads to and whether it is leaving (its timing is the scene's age); the text cache is drawing only.</summary>
    public override void HashState(StateHasher hash)
    {
        hash.Add(stageIndex);
        hash.Add(_leaving);
    }

    public override void Enter() => game.Music("");

    public override void Update(float dt)
    {
        if (_leaving || Age < 2.8f && !(Age > 0.6f && Input.Pressed("confirm"))) return;
        _leaving = true;
        Game.Scenes.Replace(new PlayScene(game, stageIndex), Transition.Fade(0.7f));
    }

    public override void Draw(IRenderer r)
    {
        var def = Stages.All[stageIndex];
        r.FillRect(new RectF(0, 0, r.Width, r.Height), Ui.Ink);
        Ui.Centered(r, Font, StageTitles[stageIndex], r.Width / 2f, 70, Ui.Cyan, 2);
        Ui.Neon(r, Font, def.Name, r.Width / 2f, 96, 3, Ui.Magenta, Age);
        Ui.Centered(r, Font, def.Subtitle, r.Width / 2f, 128, Ui.Muted);
        r.Draw(game.Art.Clip(Names.Clips.HeroRun).FrameAt(Age), new Vector2(r.Width / 2f, 214));
        r.FillRect(new RectF(r.Width / 2f - 60, 214, 120, 1), Ui.Magenta.WithAlpha(0.6f));
        Ui.Centered(r, Font, _rest.Get(game.Session.Lives, game.Session.Score), r.Width / 2f, 232, Ui.Text);
        Ui.Scanlines(r);
    }
}

/// <summary>Game over: continue from the last checkpoint while continues remain, otherwise back to the title.</summary>
internal sealed class GameOverScene(RiftGame game, int stageIndex, int checkpoint = 0) : Scene
{
    private static readonly Color Red = Color.Hex("ff3050");
    private static readonly string[] Options = ["CONTINUE", "QUIT"];
    private readonly MenuCursor _menu = new(Options.Length);
    private readonly NumberText _score = new(static (score, _) => $"SCORE {Ui.N(score, 7)}");
    private readonly NumberText _continues = new(static (left, _) => $"CONTINUES LEFT {left}");
    private bool _leaving;

    /// <summary>Adds the stage and checkpoint a continue returns to, the menu cursor, whether CONTINUE is offered and whether the scene is leaving; the text caches are drawing only.</summary>
    public override void HashState(StateHasher hash)
    {
        hash.Add(stageIndex);
        hash.Add(checkpoint);
        hash.Add(_menu.Index);
        hash.Add(_menu.IsEnabled(0));
        hash.Add(_leaving);
    }

    public override void Enter()
    {
        _menu.SetEnabled(0, game.Session.Continues > 0);
        if (game.Session.Continues <= 0) _menu.Index = 1;
        _menu.Moved += () => game.Sfx("menu-move", 0.6f);
        game.Music("");
        game.SaveHighScore();
    }

    public override void Update(float dt)
    {
        if (_leaving || Age < 1f || _menu.Update(Input) is not { } choice) return;
        game.Sfx("menu-select", 0.8f);
        _leaving = true;
        if (choice == 0 && game.Session.UseContinue())
            Game.Scenes.Replace(new PlayScene(game, stageIndex, checkpoint), Transition.Fade(0.7f));
        else
            Game.Scenes.Reset(new TitleScene(game), Transition.Fade(0.8f));
    }

    public override void Draw(IRenderer r)
    {
        r.FillRect(new RectF(0, 0, r.Width, r.Height), Ui.Ink);
        Ui.Neon(r, Font, "GAME OVER", r.Width / 2f, 80, 4, Red, Age);
        Ui.Centered(r, Font, _score.Get(game.Session.Score), r.Width / 2f, 130, Ui.Text);
        Ui.Centered(r, Font, _continues.Get(game.Session.Continues), r.Width / 2f, 146, Ui.Muted);
        Ui.Menu(r, Font, Options, _menu, r.Width / 2f, 180, Age);
        Ui.Scanlines(r);
    }
}

/// <summary>Ending: the Leviathan falls, the city skyline scrolls by with the credits.</summary>
internal sealed class EndingScene(RiftGame game) : Scene
{
    private static readonly string[] Credits =
    [
        "MISSION COMPLETE",
        "",
        "THE LEVIATHAN IS DOWN.",
        "HALCYON'S LIGHTS GO DARK ONE BY ONE,",
        "AND VELA WALKS HOME AT DAWN.",
        "",
        "- CREDITS -",
        "",
        "GAME DESIGN & CODE",
        "BUILT ON MICROENGINE",
        "",
        "PIXEL ART",
        "LUIS ZUNO (ANSIMUZ) - WARPED SERIES, CC0",
        "",
        "MUSIC",
        "ANSIMUZ - CYBER RUNNER, UP AND RIGHT,",
        "JUMP RUN DUCK, BOSS FIGHT 2 (CC0)",
        "JUHANI JUNKALA - RETRO GAME MUSIC PACK (CC0)",
        "",
        "SOUND EFFECTS",
        "JUHANI JUNKALA - 512 SOUND EFFECTS (CC0)",
        "",
        "THANK YOU FOR PLAYING",
    ];

    private bool _leaving;
    private EntityId _roll;
    private StageView? _view;
    private readonly NumberText _final = new(static (score, deaths) => $"FINAL SCORE {Ui.N(score, 7)}   DEATHS {deaths}");

    /// <summary>Adds whether the scene is leaving (the credits roll with the scene's age); the backdrop view and the text cache are drawing only (the engine hashes the roll's entity with the scene).</summary>
    public override void HashState(StateHasher hash) => hash.Add(_leaving);

    public override void Enter()
    {
        // The roll's X is the scene's age in seconds: an entity, so the world draws the scrolling credits, backdrop and
        // runner at the drawn instant between updates.
        _roll = Objects.Create();
        game.Music("ending");
    }

    public override void Update(float dt)
    {
        Objects.Local(_roll).Position2D = new Vector2(Age, 0);
        if (_leaving || Age < 4 || !(Input.Pressed("confirm") || Input.Pressed("pause"))) return;
        _leaving = true;
        Game.Scenes.Reset(new TitleScene(game), Transition.Fade(1f));
    }

    public override void Draw(IRenderer r)
    {
        _view ??= new StageView(game.Art, Font);
        float age = Objects.DrawPosition2D(_roll).X;
        _view.DrawBackdrop(r, "city", new Vector2(age * 20, 0), Age, false);
        r.FillRect(new RectF(0, 0, r.Width, r.Height), Ui.Ink.WithAlpha(0.45f));
        float y = r.Height - age * 22;
        for (int i = 0; i < Credits.Length; i++)
        {
            float ly = y + i * 16;
            if (ly < -16 || ly > r.Height) continue;
            var color = i == 0 ? Ui.Gold : Credits[i].StartsWith('-') ? Ui.Magenta : Credits[i].Length > 0 && char.IsUpper(Credits[i][0]) && i is 8 or 11 or 14 or 19 ? Ui.Cyan : Ui.Text;
            Ui.Centered(r, Font, Credits[i], r.Width / 2f, ly, color, i == 0 ? 2 : 1);
        }
        float end = Credits.Length * 16 + r.Height;
        if (Age * 22 > end - 60)
        {
            Ui.Centered(r, Font, _final.Get(game.Session.Score, game.Session.Deaths), r.Width / 2f, 120, Ui.Gold);
            if ((int)(Age * 2) % 2 == 0) Ui.Centered(r, Font, Game.Prompts.Format("PRESS {confirm}").ToUpperInvariant(), r.Width / 2f, 150, Ui.Text);
        }
        r.Draw(game.Art.Clip(Names.Clips.HeroRunCredits).FrameAt(Age), new Vector2(60 + (age * 8 % 400), 262));
        Ui.Scanlines(r);
    }
}
