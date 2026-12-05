using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using MicroEngine;
using MicroEngine.Core;
using MicroEngine.Graphics;
using MicroEngine.Kernel;
using MicroEngine.Platform;
using MicroEngine.Testing;
using NeonRift.Gameplay;
using NeonRift.Scenes;

namespace NeonRift.Tests;

/// <summary>
/// What happens in a run, update by update, written down without the state it is kept in: the phase, the score, where
/// the player is and what her pose is, which enemies, shots, pickups and effects exist (in order, with their health and
/// frame), which sounds start, what the drawn timers read. The digests are those of the game before the stage's timers,
/// phases and menus moved onto the engine's pieces, and every run must keep giving them: the state hash may change with
/// how state is kept, what happens on each update may not.
/// <para>
/// Only what is the same on every platform is written. The sine, cosine and exponential of the C runtime differ in the
/// last bit between Windows and Linux, so nothing that passes through them is here: the positions of enemies and
/// bosses (hover and strafe curves), the positions and velocities of shots (aimed or rotated directions), where a
/// pickup or an effect is, a sound's pan. The player, the camera and every timer are sums, products and square roots,
/// which are exact, and are written bit for bit. Where those things are on each update is compared per platform by the
/// state traces (<see cref="StateTraceTests"/>) and the captures.
/// </para>
/// Set NEON_PINS_DIR to a folder to get each run's lines (one per update), to find the update a change starts on.
/// </summary>
[TestClass]
public sealed class PinnedBehaviourTests
{
    /// <summary>Each run: its name, the script (or none: stepped until the play scene leaves), the launch options and its digest.</summary>
    public static IEnumerable<object[]> Runs =>
    [
        ["auto1", "", 1, true, true, "Pulse", "15C4F194DB1A6E97"],
        ["auto2", "", 2, true, true, "Pulse", "AF6DA51094E426DB"],
        ["auto3", "", 3, true, true, "Pulse", "FB241345F38D108C"],
        ["mortal1", "", 1, false, true, "Pulse", "0416342E057B69DA"],
        ["mortal2", "", 2, false, true, "Pulse", "AB7A83C96B63AAB1"],
        ["mortal3", "", 3, false, true, "Pulse", "2E6A701FA2513641"],
        ["stage1", "stage1", 1, false, false, "Pulse", "86F7AFDEEE998D64"],
        ["poses", "poses", 1, true, false, "Pulse", "416275626F0F93BB"],
        ["tour", "tour", 1, true, false, "Pulse", "BE7044AC3BF0E20D"],
        ["tour-mortal", "tour", 1, false, false, "Pulse", "05A6018F1E943F2E"],
        ["tour-spread", "tour", 1, true, false, "Spread", "4C870D0DA41697C1"],
        ["tour-lance", "tour", 1, true, false, "Lance", "B80A429E9661F324"],
        ["tour-rapid", "tour", 1, true, false, "Rapid", "63CED156CB35051A"],
        ["touch", "touch", 1, false, false, "Pulse", "ACA40DF0E23E63DB"],
    ];

    [TestMethod]
    [DynamicData(nameof(Runs))]
    public void ARunDoesTheSameThingsOnTheSameUpdates(string name, string script, int stage, bool god, bool auto, string weapon, string digest)
    {
        var game = new RiftGame(new LaunchOptions("stage", stage, Weapon: Enum.Parse<WeaponKind>(weapon), God: god, Auto: auto));
        var log = new RunLog(game);
        if (script.Length == 0)
        {
            game.InitializeForTest(HeadlessPlatform.For(game.Settings));
            for (int i = 0; i < 60 * 60 * 8 && game.Scenes.Current is PlayScene; i++)
            {
                game.StepForTest();
                log.Record();
            }
            Assert.IsNotInstanceOfType<PlayScene>(game.Scenes.Current, $"{name}: the run never left the stage.");
        }
        else
        {
            string captures = Path.Combine(Path.GetTempPath(), "neon-rift-pins", Guid.NewGuid().ToString("N"));
            using var platform = new RecordingPlatform(HeadlessPlatform.For(game.Settings), log);
            var result = GameRunner.Run(game, platform, new RunOptions
            {
                Script = StateTraceRuns.Script($"games/NeonRift/scripts/{script}.script"),
                Seed = 1,
                Mute = true,
                CaptureDirectory = captures,
            });
            if (Directory.Exists(captures)) Directory.Delete(captures, recursive: true);
            if (result.Error is not null) throw new AssertFailedException($"The run failed: {result.Error}", result.Error);
        }
        string text = log.ToString();
        if (Environment.GetEnvironmentVariable("NEON_PINS_DIR") is { Length: > 0 } dir)
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, name + ".txt"), text);
        }
        string actual = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16];
        Assert.IsTrue(log.Updates > 200, $"{name}: only {log.Updates} updates of play were recorded.");
        Assert.AreEqual(digest, actual, $"{name}: {log.Updates} updates of play recorded; what happens on some update changed.");
    }

    /// <summary>Writes one line per update of play.</summary>
    private sealed class RunLog(RiftGame game)
    {
        private readonly StringBuilder _text = new();
        private readonly StringBuilder _heard = new();
        private Stage? _hooked;
        private long _recorded = -1;

        public int Updates { get; private set; }

        public override string ToString() => _text.ToString();

        private static string B(float value) => BitConverter.SingleToUInt32Bits(value).ToString("x8", CultureInfo.InvariantCulture);
        private static string V(Vector2 value) => B(value.X) + B(value.Y);

        /// <summary>Records the update just made, once; called after every step or before every frame.</summary>
        public void Record()
        {
            if (game.UpdateCount == _recorded || game.UpdateCount == 0) return;
            _recorded = game.UpdateCount;
            var t = _text;
            t.Append(CultureInfo.InvariantCulture, $"{game.UpdateCount} {game.Scenes.Current?.GetType().Name}");
            if (game.Scenes.Current is not PlayScene { Stage: { } stage })
            {
                t.Append('\n');
                return;
            }
            Updates++;
            if (_hooked != stage)
            {
                // The sounds and music of the stage, in the order it asks for them.
                _hooked = stage;
                var sound = stage.SoundSink;
                stage.SoundSink = (n, volume, pitch, pan) =>
                {
                    // Not the pan: it follows where an enemy is.
                    _heard.Append(CultureInfo.InvariantCulture, $" snd:{n},{B(volume)},{B(pitch)}");
                    sound?.Invoke(n, volume, pitch, pan);
                };
                var music = stage.MusicSink;
                stage.MusicSink = n =>
                {
                    _heard.Append(CultureInfo.InvariantCulture, $" mus:{n}");
                    music?.Invoke(n);
                };
            }
            var s = stage.Session;
            var p = stage.Player;
            t.Append(CultureInfo.InvariantCulture, $" {stage.Phase} fin={stage.Finished} cam={V(stage.Camera.Position)} cp={stage.CheckpointIndex} ses={s.Score},{s.Lives},{s.Deaths},{s.Weapon}");
            // What drawing reads of the phase's time: the warning's blink, the clear text, the game over's wait.
            t.Append(CultureInfo.InvariantCulture, $" blink={(int)(stage.PhaseTime * 4) % 2} clear={stage.PhaseTime > 3.2f} over={stage.PhaseTime > 1.2f}");
            t.Append(CultureInfo.InvariantCulture, $" | P {p.State} {V(p.Position)} {V(p.Velocity)} f={p.Facing} g={p.Grounded} c={p.Crouching} s={p.Somersault} aim={V(p.Aim)} hp={p.Health} inv={B(p.Invulnerable)} bar={B(p.Barrier)} w={p.Weapon.Kind} run={p.RunFrame} mz={V(p.Muzzle())}");
            if (p.State == PlayerState.Dying) t.Append(CultureInfo.InvariantCulture, $" dying={B(p.StateTime)}");
            // From here on, which actors exist and in which order, never where: see the summary.
            if (stage.Boss is { } boss) t.Append(CultureInfo.InvariantCulture, $" | B {boss.Alive} in={boss.Entering} hp={boss.Health}");
            t.Append(" | E");
            foreach (var e in stage.Enemies)
            {
                t.Append(CultureInfo.InvariantCulture, $" {e.GetType().Name}:{e.Health}:{(e.Armored ? 1 : 0)}");
                if (e is EggPod egg) t.Append(egg.Open ? 'o' : 'c');
            }
            t.Append(CultureInfo.InvariantCulture, $" | S {Actor.Count(stage.PlayerShots)}");
            t.Append(" | X");
            foreach (var shot in stage.EnemyShots) t.Append(shot.Heavy ? " 1" : " 0");
            t.Append(" | C");
            foreach (var c in stage.Pickups) t.Append(CultureInfo.InvariantCulture, $" {c.Letter}");
            t.Append(" | F");
            foreach (var (clip, scale, frame) in ShownEffects(stage)) t.Append(CultureInfo.InvariantCulture, $" {clip}:{B(scale)}:{frame}");
            t.Append(" |").Append(_heard).Append('\n');
            _heard.Clear();
        }

        /// <summary>The effects the stage shows after an update: the clip, how large and which frame.</summary>
        private IEnumerable<(string Clip, float Scale, int Frame)> ShownEffects(Stage stage)
        {
            foreach (var (clip, scale, time) in Harness.Playing(stage))
                yield return (clip, scale, game.Art.Clip(clip).FrameIndexAt(time));
        }
    }

    /// <summary>A headless platform that records the run's log before every frame is drawn (one frame per update in a scripted run).</summary>
    private sealed class RecordingPlatform(HeadlessPlatform inner, RunLog log) : IPlatform
    {
        public IRenderer BeginFrame()
        {
            log.Record();
            return inner.BeginFrame();
        }

        public void EndFrame() => inner.EndFrame();
        public IGraphicsDevice Graphics => inner.Graphics;
        public MicroEngine.Audio.IAudioDevice Audio => inner.Audio;
        public MicroEngine.Input.IInputSource Input => inner.Input;
        public IMonotonicClock Clock => inner.Clock;
        public bool PumpEvents(IEngineEventSink sink) => inner.PumpEvents(sink);
        public ISurface? MainSurface => inner.MainSurface;
        public bool CanBlock => inner.CanBlock;
        public bool TryGetCapability<T>([NotNullWhen(true)] out T? capability) where T : class => inner.TryGetCapability(out capability);
        public Color Letterbox { get => inner.Letterbox; set => inner.Letterbox = value; }
        public void SaveScreenshot(string path) => inner.SaveScreenshot(path);
        public void ToggleFullscreen() => inner.ToggleFullscreen();
        public void Dispose() => inner.Dispose();
    }
}
