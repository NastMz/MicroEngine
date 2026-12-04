# Focused examples

Small examples, one topic each, so you can learn a single feature without reading a whole game. They are screens of one
project, [`samples/Examples`](../../samples/Examples), which builds against the published SDK and is played by
MicroEngine's automated tests. Every listing on this page is quoted from it.

Run them all from a clone of the repository, or copy the folder anywhere (it references the NuGet packages):

```bash
microengine run --project samples/Examples
```

Pick an example from the list with the arrows and confirm; Esc, P or the gamepad's Start goes back. Each example is an
ordinary `Scene`; the list pushes it, and it pops itself on `pause`.

![The list of examples](images/examples-menu.png)

## Shapes and textures

Every primitive of the renderer, and a texture made from an image in memory: drawn whole, stretched, cropped and tinted,
rotated, and with additive blending. Source: [`ShapesExample.cs`](../../samples/Examples/Examples/ShapesExample.cs).

<!-- code: samples/Examples/Examples/ShapesExample.cs#shapes -->
```csharp
r.FillRect(new RectF(16, 24, 48, 32), Color.Hex("3b5dc9"));
r.DrawRect(new RectF(72, 24, 48, 32), Color.White, thickness: 2);
r.FillCircle(new Vector2(148, 40), 16, Color.Hex("38b764"));
r.FillEllipse(new Vector2(196, 40), 22, 10, Color.Hex("73eff7"));
r.FillTriangle(new Vector2(232, 56), new Vector2(256, 24), new Vector2(280, 56), Color.Hex("ef7d57"));
r.DrawLine(new Vector2(16, 68), new Vector2(304, 76), 2, Color.Hex("a7f070"));
r.FillGradient(new RectF(16, 84, 288, 20), Color.Hex("29366f"), Color.Hex("41a6f6"), bands: 6);
```

A texture you create yourself from a `PixelImage`, and release when the scene leaves:

<!-- code: samples/Examples/Examples/ShapesExample.cs#texture -->
```csharp
private Texture _checker = null!;

public override void Enter()
{
    // A PixelImage is pixels in memory; CreateTexture uploads it to the graphics device once.
    var image = new PixelImage(16, 16).Map((x, y, _) => (x / 4 + y / 4) % 2 == 0 ? Color.Hex("ffcd75") : Color.Hex("b13e53"));
    _checker = Game.Graphics.CreateTexture(image);
}

// A texture you create is yours to release.
public override void Exit() => _checker.Dispose();
```

<!-- code: samples/Examples/Examples/ShapesExample.cs#draw-texture -->
```csharp
r.Draw(_checker, new Vector2(16, 120));                                                   // whole, at its top-left
r.DrawStretched(_checker, _checker.Bounds, new RectF(48, 116, 64, 24), Color.White);     // stretched into a rectangle
r.Draw(_checker, new RectF(0, 0, 8, 8), new Vector2(124, 124), Color.Hex("73eff7"));    // part of it, tinted
r.Draw(_checker, _checker.Bounds, new Vector2(176, 128), Color.White,
    new DrawOptions { Rotation = Age, Origin = new Vector2(8, 8), Scale = new Vector2(2) }); // rotated around its centre

r.SetBlendMode(BlendMode.Additive);                                                      // light adds up
r.FillCircle(new Vector2(250, 128), 14, Color.Hex("b13e53"));
r.FillCircle(new Vector2(266, 128), 14, Color.Hex("3b5dc9"));
r.SetBlendMode(BlendMode.Alpha);                                                         // back to normal
```

Most games draw sprites from an atlas instead of raw textures; textures are for images you build at run time (a
minimap, a generated background). Manual: [Graphics](../manual/rendering.md).

## Sprites from files

A PNG from `Content/` cut into frames, a region cropped by hand, origins, mirroring, tinting and scaling. Source:
[`SpritesExample.cs`](../../samples/Examples/Examples/SpritesExample.cs).

<!-- code: samples/Examples/Examples/SpritesExample.cs#load -->
```csharp
private SpriteAtlas _atlas = null!;

public override void Enter()
{
    // Content/hero.png is a 64x16 strip of four 16x16 frames, copied next to the executable by the project file.
    var content = new ContentFolder();
    var sheet = content.Image("hero.png");
    _atlas = new SpriteAtlasBuilder()
        .AddGrid("hero", sheet, 16, 16, origin: new Vector2(8, 16))      // hero0..hero3, origin at the feet
        .Add("head", sheet.Crop(0, 0, 16, 9), new Vector2(8, 9))         // part of the image
        .Build(Game.Graphics);                                           // one texture for all of them
}

public override void Exit() => _atlas.Dispose();
```

<!-- code: samples/Examples/Examples/SpritesExample.cs#draw -->
```csharp
// Draw puts the sprite's origin at the position: here the feet stand on the line.
r.DrawLine(new Vector2(20, 80), new Vector2(300, 80), 1, Color.Hex("566c86"));
float x = 40;
foreach (var frame in _atlas.Frames("hero"))
{
    r.Draw(frame, new Vector2(x, 80));
    x += 32;
}
r.Draw(_atlas["hero0"], new Vector2(200, 80), flipX: true);                         // mirrored
r.Draw(_atlas["hero0"], new Vector2(240, 80), tint: Color.Hex("ef7d57"));          // tinted
r.DrawPivoted(_atlas["hero0"], new Vector2(280, 80), rotation: 0, scale: new Vector2(2, 2 + MathF.Sin(Age * 4) * 0.2f));
r.Draw(_atlas["head"], new Vector2(160, 130));
```

Manual: [Graphics](../manual/rendering.md#atlases-and-sprites), [Assets](../manual/assets.md).

## Animation

An `Animator` with a looping clip and a one-shot clip, and a speed you change with left and right. Source:
[`AnimationExample.cs`](../../samples/Examples/Examples/AnimationExample.cs).

<!-- code: samples/Examples/Examples/AnimationExample.cs#setup -->
```csharp
private AssetCache _assets = null!;
private Animator _animator = null!;

public override void Enter()
{
    // Content/animation.sheet cuts hero.png into frames and names two clips: "walk" loops, "hop" plays once.
    _assets = Assets.CreateScope("animation");
    _animator = _assets.Atlas("animation.sheet").CreateAnimator("walk");
}

public override void Exit() => _assets.Dispose();
```

<!-- code: samples/Examples/Examples/AnimationExample.cs#update -->
```csharp
public override void Update(float dt)
{
    if (Input.Pressed("pause")) { Game.Scenes.Pop(); return; }
    if (Input.Pressed("confirm")) _animator.Play("hop", restart: true);
    if (_animator.CurrentName == "hop" && _animator.Finished) _animator.Play("walk");
    _animator.Speed = Math.Clamp(_animator.Speed + Input.Axis("left", "right") * dt, 0.25f, 3f);
    _animator.Update(dt);
}
```

## Gamepad and analog input

Actions bound to gamepad buttons, a trigger and the right stick, read as analog values; the left stick moves with
intensity; the bindings of an action listed for display. Keys do the same, so it works without a gamepad. Source:
[`GamepadExample.cs`](../../samples/Examples/Examples/GamepadExample.cs).

<!-- code: samples/Examples/Examples/GamepadExample.cs#bind -->
```csharp
public override void Enter()
{
    // Actions can be bound at any time; usually a game does it once in Game.CreateInput.
    Input.Bind("boost", [Key.LeftShift], [PadButton.A, PadButton.RightShoulder])
         .BindAxis("throttle", PadAxis.RightTrigger)                 // 0..1 as the trigger is pressed
         .BindAxis("throttle", PadAxis.RightY, positive: false);     // or the right stick pushed up
}

public override void Exit() => Input.Unbind("boost").Unbind("throttle");
```

<!-- code: samples/Examples/Examples/GamepadExample.cs#read -->
```csharp
public override void Update(float dt)
{
    if (Input.Pressed("pause")) { Game.Scenes.Pop(); return; }

    var move = Input.Vector("left", "right", "up", "down");   // length 0..1: a light push is a slow move
    float speed = 60 + 120 * Input.Value("throttle") + (Input.Down("boost") ? 60 : 0);
    _position += move * speed * dt;
    _position = Vector2.Clamp(_position, new Vector2(8, 20), new Vector2(312, 172));
}
```

A game usually binds its actions once, in `Game.CreateInput`; binding in a scene, as here, is also allowed. One gamepad
is read at a time. Manual: [Input](../manual/input.md).

## Touch controls

A d-pad, a fixed joystick for a second direction, a toggle button and a back button, for one screen only. Touch controls
are drawn and read where the platform has a touch screen (phones, tablets, touch laptops, mobile browsers). Source:
[`TouchExample.cs`](../../samples/Examples/Examples/TouchExample.cs).

<!-- code: samples/Examples/Examples/TouchExample.cs#layout -->
```csharp
public override void Enter()
{
    // A game normally declares one layout by overriding Game.CreateTouchLayout; a scene may switch to another.
    _previous = Game.Touch.Layout;
    Game.Touch.Layout = TouchLayout.Of(
        new TouchDPad { Offset = new(100, 100), Diagonals = false },
        new TouchStick("aim", "aim-left", "aim-right", "aim-up", "aim-down")
        {
            Placement = StickPlacement.Fixed, Anchor = TouchAnchor.BottomRight, Offset = new(100, 100),
        },
        new TouchButton("shield", "shield", "S") { Anchor = TouchAnchor.TopRight, Offset = new(40, 40), Mode = TouchButtonMode.Toggle },
        new TouchButton("back", "pause", "<") { Anchor = TouchAnchor.TopLeft, Offset = new(30, 30), Radius = 20 })
        with { Visibility = TouchVisibility.Always };
}

public override void Exit() => Game.Touch.Layout = _previous;
```

<!-- code: samples/Examples/Examples/TouchExample.cs#read -->
```csharp
// Touch controls press ordinary actions, so the game reads them like keys...
var walk = new Vector2(Input.Axis("left", "right"), Input.Axis("up", "down"));
// ...and an action no key is bound to (aim-*, shield) still works through the touch source.
var aim = Input.Vector("aim-left", "aim-right", "aim-up", "aim-down");
```

Manual: [Input, touch controls](../manual/input.md#touch-controls).

## Sound and music

A synthesized sound, a WAV file, music that starts and stops with a fade, the music volume and stereo pan. Source:
[`SoundExample.cs`](../../samples/Examples/Examples/SoundExample.cs). `Synth`, `SfxParams`, `Wave`, `Song` and
`Instrument` are in `MicroEngine.Audio.Retro`.

<!-- code: samples/Examples/Examples/SoundExample.cs#register -->
```csharp
public override void Enter()
{
    // Register each sound once by name (a game does this in Load); playing it later is cheap.
    if (!Audio.HasSound("laser"))
    {
        Audio.AddSound("laser", Synth.Render(new SfxParams { Wave = Wave.Saw, Frequency = 900, EndFrequency = 200, Decay = 0.25f }));
        Audio.AddSoundFile("chime", new ContentFolder().PathOf("pickup.wav"));
        Audio.AddMusic("loop", new Song(126)
            .Track(Instrument.Lead, "A4 - C5 - E5 - C5 - | G4 - B4 - D5 - B4 -")
            .Track(Instrument.Bass, "A2 . A2 . A2 . A2 . | G2 . G2 . G2 . G2 .")
            .Drums("k . h . s . h . k k h . s . h .")
            .Render());
    }
}

public override void Exit() => Audio.StopMusic();
```

<!-- code: samples/Examples/Examples/SoundExample.cs#play -->
```csharp
public override void Update(float dt)
{
    if (Input.Pressed("pause")) { Game.Scenes.Pop(); return; }
    if (Input.Pressed("confirm")) Audio.Play("laser", pitchJitter: 0.1f);                    // a little variation
    if (Input.Pressed("action")) Audio.Play("chime", pan: Game.Random.NextSingle());        // 0 left .. 1 right
    if (Input.Pressed("cancel"))
    {
        if (Audio.CurrentMusic is null) Audio.PlayMusic("loop");
        else Audio.StopMusic(fadeSeconds: 1);
    }
    Audio.MusicVolume += Input.Axis("left", "right") * dt;                                  // clamped to 0..1
}
```

Manual: [Audio](../manual/audio.md).

## Text

The built-in pixel font: plain, shadowed, outlined, scaled, centred, measured and wrapped text. Source:
[`TextExample.cs`](../../samples/Examples/Examples/TextExample.cs).

<!-- code: samples/Examples/Examples/TextExample.cs#text -->
```csharp
Font.Draw(r, "Plain text, upper and lower case: 0123456789 !?.,:;()+-*/", new Vector2(8, 20), Color.White);
Font.DrawShadowed(r, "Shadowed text reads on any background", new Vector2(8, 32), Color.Hex("ffcd75"), Color.Black);
Font.DrawOutlined(r, "Outlined", new Vector2(8, 44), Color.White, Color.Hex("b13e53"));
Font.Draw(r, "x2", new Vector2(70, 40), Color.Hex("a7f070"), scale: 2);
Font.DrawCentered(r, "CENTRED ON A POINT", new Vector2(240, 48), Color.Hex("73eff7"), shadow: Color.Black);

// Measure: the size of a string, for boxes and right alignment.
var score = $"SCORE {Game.UpdateCount}";
Font.Draw(r, score, new Vector2(312 - Font.MeasureWidth(score), 62), Color.White);

// Wrap: lines that fit a width; LineHeight spaces them.
var box = new RectF(8, 78, 180, 60);
r.Panel(box, MicroEngine.UI.UiTheme.Default.Panel);
var lines = Font.Wrap(Story, (int)box.Width - 12);
for (int i = 0; i < lines.Count; i++)
    Font.Draw(r, lines[i], new Vector2(box.X + 6, box.Y + 6 + i * (Font.LineHeight + 1)), Color.White);
```

Manual: [Text](../manual/text.md).

## Saving

A save slot with a small class in the game's store (`Game.Saves`): loading it on entry, saving and deleting it, and
where the file lives. Source: [`SaveExample.cs`](../../samples/Examples/Examples/SaveExample.cs).

<!-- code: samples/Examples/Examples/SaveExample.cs#data -->
```csharp
/// <summary>The saved data: any class System.Text.Json can write (public properties with getters and setters).</summary>
public sealed class Progress
{
    public int Coins { get; set; }
    public List<string> Visited { get; set; } = [];
    public DateTime SavedAt { get; set; }
}
```

<!-- code: samples/Examples/Examples/SaveExample.cs#use -->
```csharp
private SaveStore _store = null!;
private Progress _progress = null!;
private string _status = "";

public override void Enter()
{
    // The game's store: one per game, in the save folder of the system it runs on (the page's storage in a browser).
    _store = Game.Saves;
    _progress = _store.Load<Progress>("example") ?? new Progress();   // null: no save yet, or unreadable
    _status = _store.Exists("example") ? "LOADED" : "NO SAVE YET";
}

public override void Update(float dt)
{
    if (Input.Pressed("pause")) { Game.Scenes.Pop(); return; }
    if (Input.Pressed("right")) _progress.Coins++;
    if (Input.Pressed("confirm"))
    {
        _progress.SavedAt = DateTime.UtcNow;
        _progress.Visited.Add($"room {_progress.Visited.Count + 1}");
        // Save writes the whole slot at once; false means the disk or the browser refused (keep playing).
        _status = _store.Save("example", _progress) ? "SAVED" : "COULD NOT SAVE";
    }
    if (Input.Pressed("cancel"))
    {
        _store.Delete("example");
        _progress = new Progress();
        _status = "DELETED";
    }
}
```

A save whose shape changed between releases declares its version and one step per earlier version; the store brings
an old save up to date when it loads it and never replaces one from a newer release. Source:
[`SaveVersions.cs`](../../samples/Examples/SaveVersions.cs).

<!-- code: samples/Examples/SaveVersions.cs#schema -->
```csharp
public const string Slot = "profile";

/// <summary>
/// This build writes version 3. One step for each earlier version: append a step for every change, and never edit
/// one that has shipped.
/// </summary>
public static readonly SaveSchema<Profile> Schema = new SaveSchema<Profile>(version: 3, SaveTypes.Default.Profile)
    .Migrate(from: 1, AddLives)
    .Migrate(from: 2, RenameCoins);

/// <summary>1 to 2: lives arrived; saves from before start with three.</summary>
public static void AddLives(JsonObject save) => save["Lives"] = 3;

/// <summary>2 to 3: "Coins" was renamed "Gold".</summary>
public static void RenameCoins(JsonObject save)
{
    save["Gold"] = save["Coins"]?.DeepClone();
    save.Remove("Coins");
}
```

<!-- code: samples/Examples/SaveVersions.cs#use -->
```csharp
/// <summary>The saved profile, or a new one; <paramref name="notice"/> is what to tell the player, if anything.</summary>
public static Profile Load(SaveStore store, out string notice)
{
    var loaded = store.Load(Slot, Schema);
    notice = loaded.Status switch
    {
        SaveLoadStatus.Migrated => $"Your save was updated from version {loaded.Version}.",
        SaveLoadStatus.TooNew => "This save is from a newer version of the game. Progress will not be saved.",
        SaveLoadStatus.MigrationFailed or SaveLoadStatus.Unreadable => "The save could not be read. Progress will not be saved.",
        SaveLoadStatus.Corrupt => "The save was damaged and has been set aside.",
        _ => "",   // Loaded, Missing
    };
    return loaded.Value ?? new Profile();
}

/// <summary>False when nothing was written: the medium refused, or the slot holds a save this build must not replace.</summary>
public static bool Save(SaveStore store, Profile profile) => store.Save(Slot, profile, Schema);
```

The save games for a "load game" screen, and the settings as one more slot of the same store. Source:
[`SaveSlots.cs`](../../samples/Examples/SaveSlots.cs).

<!-- code: samples/Examples/SaveSlots.cs#slots -->
```csharp
/// <summary>The save games, newest first: every slot whose name starts with "save-".</summary>
public static IReadOnlyList<SlotInfo> SaveGames(SaveStore store) =>
    [.. store.Slots("save-").OrderByDescending(slot => slot.LastWrite)];

/// <summary>A line of the list: the slot and when it was last saved, when the medium knows.</summary>
public static string Describe(SlotInfo slot) =>
    slot.LastWrite is { } time ? $"{slot.Name}   {time.LocalDateTime:g}" : slot.Name;
```

Manual: [Saving data](../manual/persistence.md).

## Camera

A world three screens wide and high, a camera that follows a marker inside the world's bounds with a dead zone, screen
shake, and conversions between world and screen coordinates (including the mouse). Source:
[`CameraExample.cs`](../../samples/Examples/Examples/CameraExample.cs).

<!-- code: samples/Examples/Examples/CameraExample.cs#setup -->
```csharp
private static readonly RectF World = new(0, 0, 960, 540);   // three screens wide, three high
private readonly Camera2D _camera = new(320, 180)
{
    Bounds = World,                       // never shows outside the world
    DeadZone = new Vector2(40, 24),       // the target moves freely in the middle before the camera follows
    FollowSharpness = 6,                  // higher catches up faster; 0 snaps
};
private Vector2 _target = new(160, 90);
```

<!-- code: samples/Examples/Examples/CameraExample.cs#update -->
```csharp
public override void Update(float dt)
{
    if (Input.Pressed("pause")) { Game.Scenes.Pop(); return; }
    _target += Input.Vector("left", "right", "up", "down") * 140 * dt;
    _target = Vector2.Clamp(_target, World.Position, World.Position + World.Size);
    if (Input.Pressed("confirm")) _camera.Shake(0.6f);   // trauma 0..1, fades by itself
    _camera.Follow(_target, dt);
    _camera.Update(dt);                                   // advances the shake
}
```

<!-- code: samples/Examples/Examples/CameraExample.cs#draw -->
```csharp
r.PushCamera(_camera);                                // from here on, positions are world pixels
for (int y = 0; y < World.Height; y += 30)
for (int x = 0; x < World.Width; x += 30)
    if (_camera.IsVisible(new RectF(x, y, 2, 2)))     // skip what is off screen
        r.FillRect(new RectF(x, y, 2, 2), Color.Hex("566c86"));
r.DrawRect(World, Color.Hex("ef7d57"), 2);
r.FillCircle(_target, 5, Color.Hex("ffcd75"));
r.PopCamera();                                        // back to screen pixels for the HUD

var screen = _camera.WorldToScreen(_target);
Font.Draw(r, $"WORLD {_target.X:0},{_target.Y:0}  SCREEN {screen.X:0},{screen.Y:0}", new Vector2(4, 168), UiTheme.Default.Text);
if (Input.Pointer.Present)
{
    var world = _camera.ScreenToWorld(Input.Pointer.Position);
    Font.Draw(r, $"MOUSE IN WORLD {world.X:0},{world.Y:0}", new Vector2(4, 156), UiTheme.Default.Muted);
}
```

## Platformer character

`PlatformerExample` moves its player with the engine's character controller on the scene's physics world: gravity,
jumps, one-way platforms to drop through and a moving platform that carries the player, in a dozen lines of game code.
The code and the rules are in [Physics](../manual/physics.md#a-character); the level is in
[Tile maps and collision](../manual/world.md#maps-as-text).

## Particles and light

A particle fountain and bursts with additive blending, under a light map that darkens the scene around two lights.
Source: [`ParticlesExample.cs`](../../samples/Examples/Examples/ParticlesExample.cs).

<!-- code: samples/Examples/Examples/ParticlesExample.cs#setup -->
```csharp
private static readonly ParticleSpec Spark = new()
{
    StartColor = Color.Hex("ffcd75"), EndColor = Color.Hex("b13e5300"),   // fades to transparent
    Speed = (40, 90), Angle = (-MathF.PI * 0.75f, -MathF.PI * 0.25f),      // upwards (y grows down)
    Life = (0.6f, 1.2f), Gravity = 120, Size = (2, 1), Round = true,
};
private static readonly ParticleSpec Burst = Spark with { Angle = (0, MathF.Tau), Gravity = 0, Drag = 2, Speed = (60, 140) };

private readonly ParticleSystem _particles = new(capacity: 400) { Additive = true };   // glows add up
private LightMap _light = null!;
private Vector2 _lamp = new(160, 100);

public override void Enter() => _light = new LightMap(Game.Graphics) { Darkness = 0.85f, Shade = Color.Hex("101028") };
public override void Exit() => _light.Dispose();
```

<!-- code: samples/Examples/Examples/ParticlesExample.cs#update -->
```csharp
public override void Update(float dt)
{
    if (Input.Pressed("pause")) { Game.Scenes.Pop(); return; }
    _lamp += Input.Vector("left", "right", "up", "down") * 100 * dt;
    _particles.Emit(new Vector2(80, 150), Spark, count: 2);
    if (Input.Pressed("confirm")) _particles.Emit(_lamp, Burst, count: 60);
    _particles.Update(dt);
}
```

<!-- code: samples/Examples/Examples/ParticlesExample.cs#draw -->
```csharp
r.FillGradient(new RectF(0, 0, 320, 180), Color.Hex("3b5dc9"), Color.Hex("29366f"));
r.FillRect(new RectF(0, 150, 320, 30), Color.Hex("257179"));
_particles.Draw(r);

// Lights: rebuilt every frame, drawn over the finished scene.
_light.Clear();
_light.Add(new Vector2(80, 140), radius: 50, brightness: 1, glow: Color.Hex("ffcd75"));
_light.Add(_lamp, radius: 40, brightness: 0.9f, glow: Color.Hex("73eff7"));
_light.Draw(r, Vector2.Zero, new RectF(0, 0, 320, 180));   // no camera: world and screen are the same
```

![Particles and two lights over a dark scene](images/examples-particles.png)

## Tweens and coroutines

A tween animates a value with an easing curve; a coroutine runs a sequence (a countdown, then wait for a key) over many
updates without a hand-written state machine. Source: [`TweensExample.cs`](../../samples/Examples/Examples/TweensExample.cs).

<!-- code: samples/Examples/Examples/TweensExample.cs#tween -->
```csharp
private void Slide()
{
    float from = _x, to = _x < 160 ? 280 : 40;
    // Every update until the duration ends: apply(eased progress 0..1). Then done.
    Tweens.Add(0.8f, t => _x = MathX.Lerp(from, to, t), Ease.OutBounce, done: () => _caption = "LANDED");
}
```

<!-- code: samples/Examples/Examples/TweensExample.cs#coroutine -->
```csharp
private IEnumerator Countdown()
{
    foreach (var word in new[] { "THREE", "TWO", "ONE" })
    {
        _caption = word;
        Tweens.Add(0.3f, t => _scale = 1 + (1 - t));           // a little pop on each word
        yield return Wait.Seconds(0.6f);                        // simulated seconds, not frames
    }
    _caption = "PRESS CONFIRM";
    yield return Wait.Until(() => Input.Pressed("confirm"));    // checked every update
    _caption = "GO!";
    Slide();
}
```

Both belong to the scene: they stop when the scene leaves the stack. Manual: [Scenes](../manual/scenes.md#coroutines).

## Tracks and timelines

A figure that strikes an anvil when you confirm: one timeline moves the arm's angle, the anvil's colour and the pose's
name through their keys, and a named event at the moment of the hit counts it; a second, looping timeline makes the
figure breathe underneath. Source: [`TimelineExample.cs`](../../samples/Examples/Examples/TimelineExample.cs).

<!-- code: samples/Examples/Examples/TimelineExample.cs#timeline -->
```csharp
private readonly Timeline _strike = new(0.9f);
private readonly Timeline _breath = new(1.6f, loop: true);

public override void Enter()
{
    _strike
        .Add(Swing, angle => Arm = angle)        // each update: the track's value at the playhead
        .Add(Glow, colour => _anvil = colour)
        .Add(Poses, pose => Pose = pose)
        .At(0.5f, "hit");                        // a named moment the game reacts to
    _strike.Reached += name => { if (name == "hit") Hits++; };
    _strike.Seek(_strike.Duration);              // starts finished, at rest

    _breath.Add(Breath, y => Bob = y);           // another timeline over another value: a layer
}
```

Guide: [Animation](../guide/animation.md).

## Effects and HUD numbers

Three things a game draws every frame, with no class of its own and no garbage: one-shot effects played from a named
point of the sprite, a row of torches that share one clip and each start on their own frame, and a HUD of numbers
written where they are drawn. Source: [`EffectsExample.cs`](../../samples/Examples/Examples/EffectsExample.cs); the
sheet that names the hand and the body is [`effects.sheet`](../../samples/Examples/Content/effects.sheet).

<!-- code: samples/Examples/Examples/EffectsExample.cs#setup -->
```csharp
public override void Enter()
{
    _assets = Assets.CreateScope("effects");
    // effects.sheet gives every frame a point "hand" and a box "body".
    _caster = _assets.Atlas("effects.sheet");
    // Strips drawn in code are clips as soon as they are added with a rate.
    _art = new SpriteAtlasBuilder()
        .AddFrames("burst", Enumerable.Range(0, 6).Select(Burst), 18, new Vector2(8, 8), loop: false)
        .AddFrames("torch", Enumerable.Range(0, 3).Select(Torch), 9, new Vector2(3, 10))
        .Build(Game.Graphics);
}
```

<!-- code: samples/Examples/Examples/EffectsExample.cs#play -->
```csharp
public override void Update(float dt)
{
    if (Input.Pressed("pause")) { Game.Scenes.Pop(); return; }
    _time += dt;
    int turn = Input.Axis("left", "right");
    if (turn != 0) _facingLeft = turn < 0;
    if (!Input.Pressed("confirm")) return;

    // Three bursts from the caster's hand: the point of the frame showing now, mirrored with the sprite.
    var frame = _caster.Clip("caster").FrameAt(_time);
    var hand = Feet + frame.Point("hand", _facingLeft) * Scale;
    var burst = _art.Clip("burst");
    Effects.Play(burst, hand);
    Effects.Play(burst, hand + new Vector2(_facingLeft ? -22 : 22, -6), delay: 0.08f, flipX: true, tint: Gold);
    Effects.Play(burst, hand + new Vector2(_facingLeft ? -44 : 44, 2), delay: 0.16f, tint: Sky, framesPerSecond: 12);
    Casts++;
    Score += 125;
}
```

<!-- code: samples/Examples/Examples/EffectsExample.cs#draw -->
```csharp
public override void Draw(IRenderer r)
{
    // One clip, one clock: each torch starts as many frames in as its place in the row.
    var torch = _art.Clip("torch");
    for (int i = 0; i < 7; i++) r.Draw(torch.FrameAt(_time, frameOffset: i), new Vector2(40 + i * 40, 150));

    var frame = _caster.Clip("caster").FrameAt(_time);
    r.DrawPivoted(frame, Feet, scale: new Vector2(Scale), flipX: _facingLeft);
    Effects.Draw(r);

    // Numbers written where they are drawn: no string is made, whatever the values.
    Font.DrawRight(r, $"{Score}", new Vector2(312, 30), Color.White, shadow: Color.Black);
    Font.Draw(r, $"CASTS {Casts}   EFFECTS {Effects.Count}", new Vector2(8, 30), Color.White);
    Font.DrawCentered(r, $"{(int)_time / 60}:{(int)_time % 60:00}.{(int)(_time * 10) % 10}", new Vector2(160, 34), Gold);
    // A hint is built once and kept until the player changes device.
    Font.DrawCentered(r, Game.Prompts.Cached("{confirm}: CAST   {left} {right}: TURN"), new Vector2(160, 168), Color.White);
    Heading.Draw(r, Font, "EFFECTS", "CLIPS, OFFSETS, POINTS");
}
```

Manual: [One-shot effects](../manual/rendering.md#one-shot-effects),
[Points and boxes on frames](../manual/assets.md#points-and-boxes-on-frames),
[Numbers and other text that changes every frame](../manual/text.md#numbers-and-other-text-that-changes-every-frame).

## Dialogue

A dialogue box built from widgets: a panel with a name tag over it, pages revealed letter by letter by the label's
`TextReveal` with a sound per letter, a long page continued in a second box, and a yes/no answer with two buttons. Source:
[`DialogueExample.cs`](../../samples/Examples/Examples/DialogueExample.cs).

<!-- code: samples/Examples/Examples/DialogueExample.cs#build -->
```csharp
public override void Enter()
{
    var theme = UiTheme.Default;
    Speaker = new Label { Color = theme.Panel.Fill, Shadow = false };
    // Three lines high whatever the box holds, so the box never jumps.
    Text = new Label
    {
        Width = TextWidth, Height = LinesPerBox * Font.LineHeight + (LinesPerBox - 1),
        Reveal = new TextReveal { CharactersPerSecond = LettersPerSecond },   // the label reveals whatever text it is given
    };
    Text.Reveal.CharacterRevealed += _ => Audio.TryPlay("select", 0.3f);       // a blip per letter, if the game has one
    _more = new Label("▼") { Color = theme.Accent, Shadow = false };
    Dialogue = new Stack { Spacing = 0, Align = Align.Start }
        .Add(new Panel(Speaker) { Padding = 3, Style = theme.Panel with { Fill = theme.Accent, Highlight = default } })
        .Add(new Panel(new Stack { Spacing = 0, Align = Align.End }.Add(Text).Add(_more)));
    Answers = new Stack { Orientation = Orientation.Horizontal, Visible = false }
        .Add(new Button("YES", () => Answer("THANK YOU!")))
        .Add(new Button("NO", () => Answer("OH... MAYBE TOMORROW.")));
    Result = new Label { Color = theme.Accent };
    Widgets.Content = new Layer()
        .Add(Dialogue, Anchor.Bottom, new Vector2(0, -4))
        .Add(Answers, Anchor.Center, new Vector2(0, -20))
        .Add(Result, Anchor.Center, new Vector2(0, 10));

    Say("GARDENER", "Welcome! The gems only grow at night, and only where the moonlight touches the soil of the " +
        "old garden behind the well. My lantern broke last winter, so I cannot find them on my own any more.",
        "Will you help me collect them before sunrise?");
}
```

Manual: [Text that wraps and reveals](../manual/ui.md#text-that-wraps-and-reveals).

## Custom input source

Anything that is not a key can press actions: an accessibility switch, a network player, a replay. This source presses
`confirm` once a second, and the game reads it like the keyboard. Source:
[`CustomSourceExample.cs`](../../samples/Examples/Examples/CustomSourceExample.cs).

<!-- code: samples/Examples/Examples/CustomSourceExample.cs#source -->
```csharp
/// <summary>
/// An action source of your own: anything that is not a key can press actions (an accessibility switch, a network
/// player, a replay). This one presses "confirm" once a second. The game reads it like any key.
/// </summary>
public sealed class Metronome : IActionSource
{
    public float Time;
    public bool IsDown(string action) => action == "confirm" && Time % 1f < 0.1f;
    public InputDevice Device => InputDevice.Other;
}
```

<!-- code: samples/Examples/Examples/CustomSourceExample.cs#use -->
```csharp
public override void Enter() => Input.AddSource(_metronome);
public override void Exit() => Input.RemoveSource(_metronome);

public override void Update(float dt)
{
    if (Input.Pressed("pause")) { Game.Scenes.Pop(); return; }
    _metronome.Time += dt;
    if (Input.Pressed("confirm")) _beats++;   // the metronome and the keyboard both count
}
```

More ways to extend the engine (save storage, transitions, platforms): [Extending the engine](../manual/extending.md).

## Controls and rebinding

A controls screen: pick `jump` or `fire`, press the key or gamepad button it should use. A control the other action
had is swapped between them, "reset to defaults" restores the game's own defaults, and every change is saved. Source:
[`RebindExample.cs`](../../samples/Examples/Examples/RebindExample.cs).

<!-- code: samples/Examples/Examples/RebindExample.cs#listen -->
```csharp
private void Listen(string action)
{
    if (_listening is not null) return;                       // already waiting for a press
    _status.Text = $"PRESS A KEY OR BUTTON FOR {action.ToUpperInvariant()} (ESC: KEEP)";
    // The next press goes to the listener: not to gameplay, and not to the buttons.
    _listening = Game.InputSystem.ListenForPress(press =>
    {
        _listening = null;
        if (press is { Kind: InputEventKind.KeyDown, Key: Key.Escape }) { _status.Text = "UNCHANGED"; return; }
        Assign(Input, action, press);
        Save($"{action.ToUpperInvariant()} CHANGED");
    });
}

private void Reset()
{
    BindDefaults(Input);
    Save("DEFAULTS RESTORED");
}

public override void Update(float dt)
{
    if (_listening is null && Input.Pressed("pause")) { Game.Scenes.Pop(); return; }
    foreach (var (action, label) in _shown)
    {
        var b = Input.GetBindings(action)!;
        label.Text = string.Join(" ", b.Keys.Select(k => k.ToString()).Concat(b.Buttons.Select(p => "PAD " + p))).ToUpperInvariant();
    }
}
```

Manual: [A rebinding screen](../manual/input.md#a-rebinding-screen).

## Settings screen

A settings screen on the widget tree: sliders for the music and effects volumes, a toggle and a value selector. The
three controls are small widgets of the example's own, built on the widget primitives (left and right while focused,
the pointer's press and drag, the wheel); copy them and draw them your way. Source:
[`SettingsExample.cs`](../../samples/Examples/Examples/SettingsExample.cs).

<!-- code: samples/Examples/Examples/SettingsExample.cs#toggle -->
```csharp
/// <summary>On or off: confirm while it has the focus, or a click, switches it.</summary>
public sealed class Toggle(bool on = false) : Widget
{
    private bool _on = on;

    public bool On
    {
        get => _on;
        set
        {
            if (value == _on) return;
            _on = value;
            Changed?.Invoke(value);
        }
    }

    public event Action<bool>? Changed;
    public override bool Focusable => true;

    protected override Vector2 MeasureContent(UiContext context) => new(context.Font.LineHeight + 4 * context.Unit);
    protected override bool OnAction(UiAction action)
    {
        if (action != UiAction.Confirm) return false;
        On = !On;
        return true;
    }

    protected override void OnClick() => On = !On;

    protected override void DrawContent(IRenderer r, UiContext context)
    {
        var theme = context.Theme;
        var box = new RectF(Bounds.X, Bounds.Y, Bounds.Height, Bounds.Height);   // a square at the start of its bounds
        r.Panel(box, IsFocused ? theme.Panel with { Border = theme.Accent } : theme.Panel);
        float inset = 3 * context.Unit;
        if (On) r.FillRect(new RectF(box.X + inset, box.Y + inset, box.Width - 2 * inset, box.Height - 2 * inset), theme.Accent);
    }

    protected override void HashState(StateHasher hash) => hash.Add(_on);
}
```

<!-- code: samples/Examples/Examples/SettingsExample.cs#choice -->
```csharp
/// <summary>One of several values: left and right while it has the focus, or a click, change it.</summary>
public sealed class Choice(params string[] options) : Widget
{
    private int _index;

    public IReadOnlyList<string> Options { get; } = options;
    public int Index { get => _index; set => _index = ((value % Options.Count) + Options.Count) % Options.Count; }
    public string Value => Options[_index];
    public override bool Focusable => true;

    protected override Vector2 MeasureContent(UiContext context) =>
        new(Options.Max(o => context.Font.MeasureWidth(o)) + context.Font.MeasureWidth("<  >"), context.Font.LineHeight + 4 * context.Unit);

    protected override bool OnAction(UiAction action)
    {
        if (action is not (UiAction.Left or UiAction.Right)) return false;
        Index += action == UiAction.Right ? 1 : -1;
        return true;
    }

    protected override void OnClick() => Index++;

    protected override void DrawContent(IRenderer r, UiContext context)
    {
        var color = IsFocused ? context.Theme.Accent : context.Theme.Text;
        string text = $"< {Value} >";
        float x = MathF.Round(Bounds.X + (Bounds.Width - context.Font.MeasureWidth(text)) / 2);
        context.Font.Draw(r, text, new Vector2(x, Bounds.Y + 2 * context.Unit), color);
    }

    protected override void HashState(StateHasher hash) => hash.Add(_index);
}
```

Manual: [Controls of your own](../manual/ui.md#controls-of-your-own).

## Long list

Thirty levels in a scrolling view. Up and down move the focus and the view follows it; the wheel and a drag (a finger
on a phone) scroll it; a click or confirm picks a level. Source:
[`LongListExample.cs`](../../samples/Examples/Examples/LongListExample.cs).

<!-- code: samples/Examples/Examples/LongListExample.cs#list -->
```csharp
public override void Enter()
{
    var levels = new Stack();
    for (int i = 1; i <= 30; i++)
    {
        string name = $"LEVEL {i:00}";
        levels.Add(new Button(name, () => Picked = name) { Width = 120 });
    }
    // A fixed height: the list is longer, so the view scrolls and cuts it at its edges.
    List = new ScrollView(levels) { Height = 110 };
    Widgets.Content = new Panel(List);
    Widgets.Cancelled += () => Game.Scenes.Pop();
}
```

Manual: [Long content](../manual/ui.md#long-content).

## Inventory

Twelve slots in a grid of four columns, the focused slot's description below it. The arrows move between slots by
rows and columns; confirm or a click uses one item. The slot is a small widget of the example's own. Source:
[`InventoryExample.cs`](../../samples/Examples/Examples/InventoryExample.cs).

<!-- code: samples/Examples/Examples/InventoryExample.cs#grid -->
```csharp
public override void Enter()
{
    _about = new Label(" ");
    var grid = new Grid(columns: 4);
    foreach (var (name, count, about) in Items)
    {
        var slot = new ItemSlot(name, count);
        slot.Focused += () => _about.Text = about;                // the description follows the focus
        slot.Used += () => _about.Text = slot.Count > 0 ? $"USED {name}, {slot.Count} LEFT" : $"NO {name} LEFT";
        grid.Add(slot);
    }
    Widgets.Content = new Panel(new Stack().Add(grid).Add(_about));
    Widgets.Cancelled += () => Game.Scenes.Pop();
}
```

Manual: [Grids](../manual/ui.md#grids).

## Bubbles and banners

A speech bubble that follows a character walking in the world, and a banner that slides into the top-right corner and
fades away (confirm shows it). Both are plain panels on a `Layer`; tweens move them through their offset and opacity.
Source: [`LayerExample.cs`](../../samples/Examples/Examples/LayerExample.cs).

<!-- code: samples/Examples/Examples/LayerExample.cs#banner -->
```csharp
/// <summary>Slides the banner in from the right as it fades in, then fades it out two seconds later.</summary>
private void ShowBanner()
{
    Tweens.Add(0.4f, t =>
    {
        Banner.Offset = new Vector2((1 - t) * 60, 0);
        Banner.Opacity = t;
    }, Ease.OutCubic);
    Tweens.Add(0.4f, t => Banner.Opacity = 1 - t, delay: 2.4f);
}
```

Manual: [Placing widgets anywhere](../manual/ui.md#placing-widgets-anywhere).

## Your own look

A pause menu whose buttons are a wooden frame and whose panel is parchment, both cut from one 24×12 image and
stretched as nine-slices to the size the widgets measure. Source:
[`SkinExample.cs`](../../samples/Examples/Examples/SkinExample.cs).

Manual: [Your own look](../manual/ui.md#your-own-look).

## Title menu

A title menu on the widget tree: buttons drawn by a skin as a line of text with a cursor that bobs beside the focused
one, a sound when it moves, an option that cannot be chosen yet, and the mouse moving the cursor. Source:
[`MenuExample.cs`](../../samples/Examples/Examples/MenuExample.cs).

Manual: [Menus](../manual/ui.md#menus).

## Pixel menu and dialogue

A menu and a dialogue box of widgets on the 320x180 canvas, so every pixel of them is a canvas pixel at any window
size: rows drawn by a skin as a bar, an underline and a bobbing cursor, boxes with a double border, a text that
reveals itself, and the keyboard, a gamepad, the mouse and touch through the same buttons. Source:
[`PixelMenuExample.cs`](../../samples/Examples/Examples/PixelMenuExample.cs); `scripts/pixel-menu.script` plays it.

<!-- code: samples/Examples/Examples/PixelMenuExample.cs#canvas -->
```csharp
public override void Enter()
{
    Widgets.Space = UiSpace.Canvas;                       // canvas pixels: the interface is part of the picture
    Widgets.Theme = new UiTheme(new PanelStyle(Night, Cream, Night, Ink), Cream, Ink, Gold, Dusk)
    {
        ButtonSkin = Row,                                 // every button is a menu row
        PanelSkin = Box,                                  // every panel is the game's box
    };

    Rows =
    [
        new Button("TALK", Talk),
        new Button("TRADE") { Enabled = false },          // nothing to trade yet: muted, and the cursor skips it
        new Button("LEAVE", () => Game.Scenes.Pop()),
    ];
    var rows = new Stack { Spacing = 2 };
    foreach (var row in Rows)
    {
        row.Width = 96;
        row.Padding = new Vector2(0, 2);                  // a row is a line of text and two pixels above and below
        rows.Add(row);
    }
    Menu = new Panel(rows) { Padding = 6 };

    Text = new Label
    {
        Width = 236, Height = 3 * Font.LineHeight + 2, Wrap = true,
        Reveal = new TextReveal { CharactersPerSecond = 45 },
    };
    Text.Reveal.CharacterRevealed += _ =>
    {
        Blips++;
        Audio.TryPlay("select", 0.3f);                    // a blip per letter, if the game has the sound
    };
    More = new Button("▼", Advance) { Padding = new Vector2(2, 0), Skin = Arrow };
    Dialogue = new Stack { Spacing = 0, Align = Align.Start, Visible = false }
        .Add(new Panel(new Label("GARDENER") { Color = Ink, Shadow = false }) { Padding = 3, Skin = Tag })
        .Add(new Panel(new Stack { Spacing = 0, Align = Align.End }.Add(Text).Add(More)) { Padding = 6 });

    Widgets.Content = new Layer()
        .Add(Menu, Anchor.Center, new Vector2(0, -24))
        .Add(Dialogue, Anchor.Bottom, new Vector2(0, -6));
}

public override void Draw(IRenderer r)
{
    Backdrop(r);
    Heading.Draw(r, Font, "PIXEL MENU");
}                                                         // the engine draws the widgets over this, in the canvas
```

Manual: [Widgets on the canvas](../manual/ui.md#widgets-on-the-canvas), [Skins](../manual/ui.md#skins).

## Achievements

Achievements shown with widgets: every achievement in a scrolling list, lit once unlocked, the progressive one with
its count, and a banner that slides in for each unlock, one at a time. The tracker keeps the rules; the look is the
example's. Source: [`AchievementsExample.cs`](../../samples/Examples/Examples/AchievementsExample.cs).

<!-- code: samples/Examples/Examples/AchievementsExample.cs#banner -->
```csharp
/// <summary>The banner: hidden until an unlock slides it in.</summary>
private Panel CreateBanner()
{
    _bannerName = new Label();
    return Banner = new Panel(new Stack { Spacing = 1, Align = Align.Start }
        .Add(new Label("ACHIEVEMENT UNLOCKED") { Color = UiTheme.Default.Accent })
        .Add(_bannerName)) { Opacity = 0 };
}

private void ShowNext()
{
    if (!_waiting.TryDequeue(out var achievement)) { _showing = false; return; }
    _showing = true;
    _bannerName.Text = achievement.Name;
    Audio.TryPlay("select", 0.5f);
    Tweens.Add(0.3f, t => { Banner.Offset = new Vector2(0, (t - 1) * 20); Banner.Opacity = t; }, Ease.OutCubic);
    Tweens.Add(0.3f, t => Banner.Opacity = 1 - t, delay: 2f, done: ShowNext);
}
```

Manual: [Showing achievements](../manual/achievements.md#showing-achievements).

## A scene system and timers

A day that turns to night and stars that appear while it is dark. The time of day is a scene system: the engine steps
it before the scene, adds it to the state hash and stops it with the scene. The stars come from one of the scene's
timers. Source: [`SystemsExample.cs`](../../samples/Examples/Examples/SystemsExample.cs).

<!-- code: samples/Examples/Examples/SystemsExample.cs#system -->
```csharp
/// <summary>The time of day, shared by whatever in the scene wants to read it.</summary>
public sealed class DayCycle : SceneSystem
{
    /// <summary>0 at dawn, 0.5 at dusk, back to 0 after a full day.</summary>
    public float Time { get; private set; }
    public float DayLength { get; init; } = 4f;
    public bool IsNight => Time >= 0.5f;

    // Called by the engine before the scene's Update, with the same step.
    protected override void Update(float dt) => Time = (Time + dt / DayLength) % 1f;

    // The engine adds it to the scene's state hash: a deterministic run covers the system with no code in the scene.
    public override void HashState(StateHasher hash) => hash.Add(Time);
}
```

<!-- code: samples/Examples/Examples/SystemsExample.cs#use -->
```csharp
public override void Enter()
{
    _day = Systems.Add(new DayCycle());          // started now, stepped every update, stopped when the scene leaves
    Timers.Every(0.5f, () =>                     // the scene's time: it slows and freezes with the world's clock
    {
        if (_day.IsNight) _stars.Add(new Vector2(Game.Random.Next(20, 300), Game.Random.Next(30, 110)));
        else _stars.Clear();
    });
}

public override void Update(float dt)
{
    if (Input.Pressed("pause")) Game.Scenes.Pop();
}
```

Manual: [Scene systems](../manual/scenes.md#scene-systems).

## A cutscene

A curtain opens, three dancers hop one after another, sparks fall on the beat, the troupe bows and the curtain closes.
The cutscene is one coroutine that waits for each tween; the show's rules are a plain class with its own timers and
state machine, which a test steps with no scene; the dancers are the children of one entity. Source:
[`CutsceneExample.cs`](../../samples/Examples/Examples/CutsceneExample.cs).

<!-- code: samples/Examples/Examples/CutsceneExample.cs#cutscene -->
```csharp
private IEnumerator Play()
{
    // A tween is something a coroutine waits for: the next line runs in the update the curtain is fully open.
    yield return Tweens.Add(0.5f, t => Curtain = 1 - t, Ease.OutCubic);
    _show.Begin();
    foreach (var dancer in Dancers)                                         // one after another
        yield return Tweens.Add(0.25f, t => dancer.Hop = 4 * t * (1 - t), Ease.Linear);
    yield return Wait.Until(() => _show.Current == Show.Act.Over);
    yield return Wait.Steps(10);                                            // ten updates, whatever the rate
    yield return Tweens.Add(0.5f, t => Curtain = t, Ease.InQuad);
    Finished = true;
}
```

<!-- code: samples/Examples/Examples/CutsceneExample.cs#rules -->
```csharp
/// <summary>
/// The rules of the show as a plain class: it owns its timers and its machine, and whatever steps it calls Update (the
/// scene below, or a test with no scene and no game).
/// </summary>
public sealed class Show : IStateHashed
{
    public enum Act { Waiting, Dance, Bow, Over }

    private readonly Timers _timers = new();
    private readonly StateMachine<Act> _act = new(Act.Waiting);

    public Show()
    {
        _act.State(Act.Dance)
            .OnEnter(() => _timers.EverySteps(20, () => Sparks++, times: 3))   // on the beat: every 20 updates
            .After(1.5f, Act.Bow);                                             // 90 updates at 60 a second, exactly
        _act.State(Act.Bow)
            .AfterSteps(45, Act.Over);                                         // a length in updates
    }

    public Act Current => _act.Current;
    public int Sparks { get; private set; }

    public void Begin() => _act.Go(Act.Dance);

    public void Update(float dt)
    {
        _timers.Update(dt);
        _act.Update(dt);
    }

    public void HashState(StateHasher hash)
    {
        hash.Add(_timers);
        hash.Add(_act);
        hash.Add(Sparks);
    }
}
```

<!-- code: samples/Examples/Examples/CutsceneExample.cs#group -->
```csharp
public override void Enter()
{
    // A group is an entity with children: destroying the troupe destroys its dancers.
    _troupe = Objects.Create();
    string[] colors = ["ef7d57", "ffcd75", "73eff7"];
    for (int i = 0; i < colors.Length; i++)
    {
        var dancer = Objects.Create(_troupe);
        Objects.Local(dancer).Position2D = new Vector2(110 + i * 50, 130);
        Objects.Attach(dancer, new Dancer(Color.Hex(colors[i])));
    }
    Coroutines.Start(Play());
}

/// <summary>The dancers of the troupe, in the order they joined it; walking them allocates nothing.</summary>
public ChildAttachments<Dancer> Dancers => Objects.Children<Dancer>(_troupe);
```

Manual: [Tweens](../manual/scenes.md#tweens), [Timers](../manual/scenes.md#timers),
[The scene world](../manual/scenes.md#the-scene-world). Guide: [State machines](../guide/state-machines.md).

## A duel

A warden walks up to the hero, charges and rests; step out of its reach with the arrows, and ACTION heals. The rules
are a plain class a test steps with no scene. Source:
[`PhasesExample.cs`](../../samples/Examples/Examples/PhasesExample.cs).

The aiming phase ends in the middle of its own update: `Go` changes the state before it returns, so the lines after
the call read the phase back and leave what is no longer theirs.

<!-- code: samples/Examples/Examples/PhasesExample.cs#phases -->
```csharp
_phase.State(Phase.Aim).OnUpdate(dt =>
{
    WardenX += MathF.Sign(HeroX - WardenX) * MathF.Min(50 * dt, MathF.Abs(HeroX - WardenX));
    if (MathF.Abs(HeroX - WardenX) < 60) Strike();      // may end the phase
    if (_phase.Current != Phase.Aim) return;            // it did: the rest of this update is not for it
    Aimed += dt;
});
```

<!-- code: samples/Examples/Examples/PhasesExample.cs#go -->
```csharp
private void Strike()
{
    Strikes++;
    _phase.Go(Phase.Charge);                                // entered when this line returns
}
```

The charge keeps the length it had as a timer kept by hand, and the rest follows the exact rule:

<!-- code: samples/Examples/Examples/PhasesExample.cs#kept -->
```csharp
// The charge was a timer kept by hand (t += dt; if (t > 0.9f)): SummedTime is that float, so the charge ends
// on the update it always did (55 at 60 updates a second) and moves by the same values.
_phase.State(Phase.Charge)
    .OnUpdate(_ => Lunge = _phase.SummedTime / ChargeTime)
    .When(() => _phase.SummedTime > ChargeTime, Phase.Rest);

_phase.State(Phase.Rest)
    .OnEnter(Land)
    .After(RestTime, Phase.Aim);                        // the exact rule: 60 updates at 60 a second
```

The heartbeat is a repeating timer that starts at once and counts only while the hero is at one heart:

<!-- code: samples/Examples/Examples/PhasesExample.cs#beat -->
```csharp
// At once, then every half second of the time the hero spends at one heart.
_beat = _timers.Every(BeatTime, () => Beats++, first: 0);
_timers.SetPaused(_beat, true);
```

<!-- code: samples/Examples/Examples/PhasesExample.cs#step -->
```csharp
public void Update(float dt)
{
    _timers.SetPaused(_beat, Health != 1);                  // the beat keeps what it counted while it is held
    _timers.Update(dt);
    _phase.Update(dt);
}

public void HashState(StateHasher hash)
{
    hash.Add(_phase);
    hash.Add(_timers);
    hash.Add(WardenX);
    hash.Add(HeroX);
    hash.Add(Health);
    hash.Add(Aimed);
    hash.Add(Beats);
}
```

The scene fades in with a tween added in `Enter`, and its banner is a tween that applies nothing: the drawing reads
the seconds it has been up (`Elapsed`), and its time stops while the warden charges (`Paused`).

<!-- code: samples/Examples/Examples/PhasesExample.cs#scene -->
```csharp
public override void Enter()
{
    // A tween added in Enter holds its starting value now and advances on the scene's first update.
    Tweens.Add(0.5f, t => Fade = 1 - t, Ease.Linear);
    // Nothing to apply: the drawing reads the seconds the banner has been up.
    _round = Tweens.Add(2f, _ => { }, delaySteps: 30);
}

public override void Update(float dt)
{
    if (Input.Pressed("pause")) { Game.Scenes.Pop(); return; }
    _duel.HeroX = Math.Clamp(_duel.HeroX + Input.Axis("left", "right") * 110 * dt, 20, 300);
    if (Input.Pressed("action")) _duel.Heal();
    _round!.Paused = _duel.Current == Duel.Phase.Charge;    // the banner's time stops during a charge
    _duel.Update(dt);
    for (; _beatsHeard < _duel.Beats; _beatsHeard++) Audio.TryPlay("select", 0.3f);
}
```

Manual: [Changing the state from the rules](../guide/state-machines.md#changing-the-state-from-the-rules),
[A timer that counts only at times](../manual/scenes.md#a-timer-that-counts-only-at-times),
[How seconds are counted](../manual/scenes.md#how-seconds-are-counted).

## A state machine

A guard that patrols, chases what comes near, winds up, strikes, and is stunned by a stomp whatever it was doing.
Its states, what each does and the ways out of them are declared once; the machine keeps the time in the state and
runs a state's exit however it ends. Source:
[`StateMachineExample.cs`](../../samples/Examples/Examples/StateMachineExample.cs).

<!-- code: samples/Examples/Examples/StateMachineExample.cs#declare -->
```csharp
public override void Enter()
{
    // What every waking state shares: a stomp interrupts any of them.
    _guard.State(Guard.Awake)
        .On(Blow.Stomp, Guard.Stunned);

    _guard.State(Guard.Patrol).SubstateOf(Guard.Awake)
        .OnUpdate(dt => Walk(_patrolDirection, 30, dt))
        .When(() => Distance < 90, Guard.Chase);

    _guard.State(Guard.Chase).SubstateOf(Guard.Awake)
        .OnEnter(() => Audio.TryPlay("select", 0.4f))
        .OnUpdate(dt => Walk(MathF.Sign(_playerAt.X - _guardAt.X), 55, dt))
        .When(() => Distance < 22, Guard.WindUp)         // declared first: checked first
        .When(() => Distance > 130, Guard.Patrol);

    _guard.State(Guard.WindUp).SubstateOf(Guard.Awake)
        .After(0.35f, Guard.Strike);                      // the machine keeps the time in the state

    _guard.State(Guard.Strike).SubstateOf(Guard.Awake)
        .OnEnter(() => _flash = 1)
        .OnExit(() => _flash = 0)                         // runs however the state ends, a stomp included
        .After(0.2f, Guard.Chase);

    _guard.State(Guard.Stunned)                           // not a part of Awake: a second stomp is not taken
        .After(1.2f, Guard.Patrol);
}
```

Guide: [State machines](../guide/state-machines.md).
## Mouse actions

The mouse through actions, as a strategy or point-and-click game uses it: a click sends the scout to a place, the
wheel zooms, holding the other button drags the view with the cursor locked, and the button that gives the order is
chosen by pressing it. A click on the widget is the widget's, never an order. Source:
[`MouseActionsExample.cs`](../../samples/Examples/Examples/MouseActionsExample.cs).

<!-- code: samples/Examples/Examples/MouseActionsExample.cs#bind -->
```csharp
/// <summary>Mouse buttons and the wheel are bound like keys, next to the keys that do the same.</summary>
public static void BindDefaults(InputMap map) => map
    .Unbind("order").Bind("order", PointerButton.Primary)             // a click; on a touch screen, a tap
    .Unbind("grab").Bind("grab", PointerButton.Secondary)             // held to drag the view
    .Unbind("zoom-in").Bind("zoom-in", InputControl.WheelUp, Key.Equals)
    .Unbind("zoom-out").Bind("zoom-out", InputControl.WheelDown, Key.Minus);
```

<!-- code: samples/Examples/Examples/MouseActionsExample.cs#rebind -->
```csharp
/// <summary>Waits for the next mouse button or wheel turn, wherever the pointer is, and gives it the order.</summary>
public void Listen()
{
    if (_listening is not null) return;
    // The press goes to the listener alone: it is not an order, and it does not click the button again.
    _listening = Game.InputSystem.ListenForPress(press =>
    {
        _listening = null;
        if (press.Kind != InputEventKind.KeyDown) Assign(Input, "order", press);   // a key keeps the binding
    }, PressKinds.All);
}

/// <summary>
/// Gives <paramref name="action"/> the mouse control of <paramref name="press"/> in place of the ones it had. An
/// action that used that control gets the ones given up, so no button does two things.
/// </summary>
public static void Assign(InputMap map, string action, in InputEvent press)
{
    if (InputControl.FromPress(press) is not { Device: InputDevice.Mouse } control) return;
    var given = map.GetBindings(action)!.Controls.Where(c => c.Device == InputDevice.Mouse).ToArray();
    if (given.Contains(control)) return;
    foreach (var other in Actions.Where(a => a != action))
        if (map.Unbind(other, control)) map.Bind(other, given);
    map.BindFrom(action, press, replace: true);
}
```

Manual: [The mouse in actions](../manual/input.md#the-mouse-in-actions).

## Effects on buses

A reverb on the sound effects, music that drops under a voice line and goes muffled behind a pause, and a chime that
crosses the screen on a pan ramp. Source: [`MixExample.cs`](../../samples/Examples/Examples/MixExample.cs).

<!-- code: samples/Examples/Examples/MixExample.cs#mix-setup -->
```csharp
public override void Enter()
{
    if (!Audio.HasBus("voice"))
    {
        Audio.AddBus("voice");                                 // the bus of spoken lines, beside "sfx" and "music"
        Audio.AddMusic("mix-loop", MixSounds.Loop());
        Audio.AddSound("mix-line", MixSounds.Line());
        Audio.AddSound("mix-chime", MixSounds.Chime());
    }
    Audio.Bus("sfx").Add(_room);                               // every sound effect is heard in a room
    Audio.Bus("music").Add(_muffle).Add(_duck);                // the music: muffled on demand, and under the voice
    _music = Audio.PlayMusicVoice("mix-loop", new PlayParameters { Loop = true, Bus = "music", Volume = 0.6f, FadeIn = 0.5f });
}

public override void Exit()
{
    Audio.Stop(_music, fadeSeconds: 0.3f);
    Audio.Bus("sfx").Remove(_room);                            // the buses go back to what they were
    Audio.Bus("music").Remove(_muffle);
    Audio.Bus("music").Remove(_duck);
    Audio.Bus("sfx").Volume = 1;
}
```

<!-- code: samples/Examples/Examples/MixExample.cs#mix-pause -->
```csharp
private void SetPaused(bool paused)
{
    Paused = paused;
    _muffle.Bypass = !paused;                                  // the filter is switched in, not added again
    Audio.Bus("sfx").FadeTo(paused ? 0.3f : 1f, seconds: 0.3f); // and the sound effects fade down, without a step
}
```

Manual: [Buses and effects](../manual/audio.md#buses-and-effects), [Fades and crossfades](../manual/audio.md#fades-and-crossfades).

## Music time

Music with an intro that plays once and a part that repeats, and four boxes that light up on the beat the player
hears; a key plays the intro again, another jumps a beat ahead. Source:
[`MusicTimeExample.cs`](../../samples/Examples/Examples/MusicTimeExample.cs).

<!-- code: samples/Examples/Examples/MusicTimeExample.cs#time-setup -->
```csharp
public override void Enter()
{
    // The clip names the part that repeats; the music plays its intro once and then stays in that part.
    if (!Audio.HasMusic("time-track"))
        Audio.AddMusic("time-track", TimeSounds.Track(), loop: true);
    Audio.PlayMusic("time-track", fadeSeconds: 0);
}

public override void Exit() => Audio.StopMusic(0.2f);
```

<!-- code: samples/Examples/Examples/MusicTimeExample.cs#time-follow -->
```csharp
// What the player hears at this update: the music's position less the time sound takes to reach the speaker.
double heard = Audio.MusicHeardPosition;
if (heard < IntroSeconds) (Beat, Phase) = (-1, 0);
else
{
    double beats = (heard - IntroSeconds) / BeatSeconds;
    Beat = (int)beats;
    Phase = (float)(beats - Beat);
}
```

Manual: [Time: position, seeking and loops](../manual/audio.md#time-position-seeking-and-loops).

## Sounds with a place

A listener that walks, a generator that hums where it stands, a drone that flies past and a knock at a place: each
louder the closer it is, and heard from its side. Source:
[`SpatialSoundExample.cs`](../../samples/Examples/Examples/SpatialSoundExample.cs).

<!-- code: samples/Examples/Examples/SpatialSoundExample.cs#spatial-setup -->
```csharp
public override void Enter()
{
    if (!Audio.HasSound("spatial-hum"))
    {
        Audio.AddSound("spatial-hum", SpatialSounds.Tone(SpatialSounds.Hum, 1f));
        Audio.AddSound("spatial-drone", SpatialSounds.Tone(SpatialSounds.DroneTone, 1f));
        Audio.AddSound("spatial-knock", SpatialSounds.Knock());
    }
    _listener = Objects.Create();
    Objects.Local(_listener).Position2D = new Vector2(60, Ground);
    _generator = Objects.Create();
    Objects.Local(_generator).Position2D = new Vector2(250, Ground);
    _drone = Objects.Create();

    Sounds.Follow(_listener);                 // the listener is this entity
    Sounds.MaxDistance = 220;                 // silent from here on, in the world's units
    Sounds.PanDistance = 160;                 // half the view: a sound at the screen's edge is all on that side
    Generator = Sounds.Emit("spatial-hum", _generator, loop: true, volume: 0.6f);   // this entity makes this sound
    Drone = Sounds.Emit("spatial-drone", _drone, loop: true, volume: 0.5f);
    Drone.Rolloff = SoundRolloff.Smooth;
}
```

Manual: [Sounds with a place](../manual/audio.md#sounds-with-a-place).


## Languages

A screen in English, Spanish, Russian and Arabic: widgets that follow the language, a count with each language's
plural forms, a hint naming keys in the language, the fonts each table names and an arrow with a variant for the
language that reads right to left. Source:
[`LocalizationExample.cs`](../../samples/Examples/Examples/LocalizationExample.cs) and the tables in
[`Content/text`](../../samples/Examples/Content/text).

<!-- code: samples/Examples/Examples/LocalizationExample.cs#localization -->
```csharp
// A widget made with a key shows that key's text in the language in use; the others get theirs below.
public Label Title { get; } = new(new LocalizedText("loc.title"));
public Label Language { get; } = new();
public Label Gems { get; } = new();
public Label Hint { get; } = new() { Wrap = true, Width = 200 };
public Button Next { get; private set; } = null!;

public override void Enter()
{
    var text = Game.Localization;
    text.Load("text");                                                    // Content/text/<language>.strings.json
    text.TrySetLanguage(GameSaves.LoadSettings(Game.Saves).Language);     // the saved choice, else the system's language
    text.Changed += UseFonts;
    UseFonts();

    Next = new Button(new LocalizedText("loc.next"), NextLanguage);
    Widgets.Content = new Panel(new Stack { Width = 200 }.Add(Title).Add(Language).Add(Gems).Add(Hint).Add(Next));
}

private void NextLanguage()
{
    var text = Game.Localization;
    int at = 0;
    while (text.Languages[at].Code != text.Language) at++;
    text.Language = text.Languages[(at + 1) % text.Languages.Count].Code;

    var settings = GameSaves.LoadSettings(Game.Saves);
    settings.Language = text.Language;
    GameSaves.SaveSettings(Game.Saves, settings);
}

/// <summary>The fonts the language's table names: the first face, then those that fill in the letters it lacks.</summary>
private void UseFonts()
{
    var language = Game.Localization.Current;
    if (!_fonts.TryGetValue(language.Code, out var font))
    {
        font = ShapedFont.FromBytes(Game.Graphics, Game.Assets.Bytes(language.Fonts[0]));
        foreach (var more in language.Fonts.Skip(1)) font.AddFallback(Game.Assets.Bytes(more));
        _fonts[language.Code] = font;
    }
    Widgets.Font = font.At(12);
    Language.Localized = new("loc.language", ("name", language.Name));
}

public override void Update(float dt)
{
    if (Input.Pressed("pause")) { Game.Scenes.Pop(); return; }
    if (Input.Pressed("action")) _gems++;

    // A value that changes is given again: the plural form is chosen for the number, in the language in use.
    if (_gems != _gemsShown) Gems.Localized = new("loc.gems", ("count", _gemsShown = _gems));

    // Text written by hand: a value of the game's own ({keys}), then the control that presses {action}. Both change
    // with the language and with the device in the player's hands.
    var text = Game.Localization;
    int version = HashCode.Combine(text.Version, Game.Prompts.Version);
    if (version == _hintOf) return;
    _hintOf = version;
    Hint.Text = Game.Prompts.Format(text.Format("loc.hint", ("keys", Game.Prompts.TextAll("confirm"))));
}

/// <summary>The image for the language in use: <c>next.ar.png</c> in Arabic, <c>next.png</c> in the others.</summary>
public string ImagePath => Game.Localization.Path("localization/next.png");

public override void DrawUi(IRenderer ui)
{
    var frame = Game.Views.CanvasToUi(Vector2.Zero);
    var end = Game.Views.CanvasToUi(new Vector2(Game.Settings.VirtualWidth, Game.Settings.VirtualHeight));
    var arrow = Game.Assets.Texture(ImagePath);
    ui.Draw(arrow, new Vector2(MathF.Round((frame.X + end.X - arrow.Width) / 2), end.Y - arrow.Height - 6));

    // A hint whose control is a glyph (a key cap, a pad button), drawn with the language's font; the pieces of a
    // right-to-left line follow each other from the right.
    var font = Widgets.Font!;
    PromptText.DrawCentered(ui, font, Game.Prompts, Game.Localization["loc.glyph"], (frame.X + end.X) / 2,
        end.Y - arrow.Height - 12 - font.LineHeight, UiTheme.Default.Text, rightToLeft: Game.Localization.RightToLeft);
}
```

Manual: [Localization](../manual/localization.md).
