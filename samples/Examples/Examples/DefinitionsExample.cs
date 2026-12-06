using System.Numerics;
using System.Text;
using System.Text.Json.Serialization;
using MicroEngine;
using MicroEngine.Definitions;
using MicroEngine.Graphics;
using MicroEngine.Kernel;
using MicroEngine.Scenes;

namespace Examples;

#region data
/// <summary>A guard's configuration: what a level file holds and a tool edits. No behaviour here.</summary>
public sealed record GuardData
{
    public int Health { get; set; } = 3;
    public float Speed { get; set; } = 30;
    public float ChaseDistance { get; set; } = 60;
    public AssetReference Sprite { get; set; }
    public EntityReference Post { get; set; }
    public Color Tint { get; set; } = Color.White;
}

/// <summary>A torch's particles: a configuration of another subsystem, in the same file.</summary>
public sealed record TorchData
{
    public int PerStep { get; set; } = 1;
    public Color Flame { get; set; } = Color.Hex("ffcd75");
    public float Rise { get; set; } = 30;
}

/// <summary>The game's source-generated metadata for its records: no reflection, so trimmed and NativeAOT builds keep it.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    Converters = [typeof(Vector2JsonConverter), typeof(ColorJsonConverter)])]
[JsonSerializable(typeof(GuardData))]
[JsonSerializable(typeof(TorchData))]
public sealed partial class LevelTypes : JsonSerializerContext;
#endregion

#region behaviour
/// <summary>The behaviour a guard's data configures: ordinary C#, never in a file.</summary>
public sealed class LevelGuard
{
    public enum Mode { Patrol, Chase }

    private readonly IWorld _world;
    private readonly EntityId _self, _post;
    private readonly StateMachine<Mode> _mode = new(Mode.Patrol);
    private Vector2 _player;

    public LevelGuard(DefinitionContext context, GuardData data)
    {
        (_world, _self, Data) = (context.World, context.Entity, data);
        _post = context.Resolve(data.Post);
        Sprite = context.Load<Texture>(data.Sprite);
        // The machine is code; its numbers come from the data.
        _mode.State(Mode.Patrol).When(() => Vector2.Distance(Position, _player) < data.ChaseDistance, Mode.Chase);
        _mode.State(Mode.Chase).When(() => Vector2.Distance(Position, _player) > data.ChaseDistance * 1.5f, Mode.Patrol);
    }

    public GuardData Data { get; }
    public Texture Sprite { get; }
    public Mode Current => _mode.Current;
    public Vector2 Position => _world.Local(_self).Position2D;

    public void Update(Vector2 player, float dt)
    {
        _player = player;
        _mode.Update(dt);
        var target = _mode.Current == Mode.Chase ? player : _world.Local(_post).Position2D;
        var toward = target - Position;
        float step = Data.Speed * (_mode.Current == Mode.Chase ? 1.5f : 1) * dt;
        if (toward.Length() > step) _world.Local(_self).Position2D = Position + Vector2.Normalize(toward) * step;
    }
}

/// <summary>The behaviour a torch's data configures.</summary>
public sealed class LevelTorch(TorchData data)
{
    public ParticleSpec Spec { get; } = new()
    {
        StartColor = data.Flame,
        EndColor = data.Flame.WithAlpha((byte)0),
        Gravity = -data.Rise,
        Angle = (-MathF.PI * 0.7f, -MathF.PI * 0.3f),
        Speed = (6, 14),
        Size = (3f, 1f),
        Life = (0.5f, 0.9f),
        Spread = 2,
    };
    public TorchData Data { get; } = data;
}
#endregion

/// <summary>
/// A level as data: guards and torches read from <c>levels/guards.scene.json</c> into the scene's world, each guard a
/// C# behaviour configured by its record. Move with the arrows: a guard chases you when you come near.
/// </summary>
public sealed class DefinitionsExample : Scene
{
    public const string LevelFile = "levels/guards.scene.json";

    #region types
    /// <summary>The level's component types, under the names its files use.</summary>
    public static DefinitionTypes Types() => new DefinitionTypes()
        .Add("examples.guard", LevelTypes.Default.GuardData,
            create: (context, data) => context.Attach(new LevelGuard(context, data)),
            validate: (data, check) =>
            {
                if (data.Health <= 0) check.Error("a guard needs health");
                if (data.Post.IsNone) check.Error("a guard needs a post");
            })
        .Add("examples.torch", LevelTypes.Default.TorchData, create: (context, data) => context.Attach(new LevelTorch(data)));
    #endregion

    #region code
    /// <summary>The same level, built in code: what a game writes before it has a file, and exports once.</summary>
    public static SceneDefinition BuildInCode()
    {
        var level = new SceneDefinition();
        level.Entity("hall").Named("Guard hall");
        level.Entity("post-west").ChildOf("hall").At(new Vector2(70, 120));
        level.Entity("post-east").ChildOf("hall").At(new Vector2(250, 120));
        level.Entity("guard-west").ChildOf("hall").At(new Vector2(90, 120))
            .With(new GuardData { Sprite = new("texture", "hero.png"), Post = new("post-west") });
        level.Entity("guard-east").ChildOf("hall").At(new Vector2(230, 120))
            .With(new GuardData { Speed = 45, ChaseDistance = 80, Sprite = new("texture", "hero.png"), Post = new("post-east"), Tint = Color.Hex("ef7d57") });
        level.Entity("torch").ChildOf("hall").At(new Vector2(160, 96)).With(new TorchData { PerStep = 2 });
        return level;
    }
    #endregion

    private readonly ParticleSystem _flames = new(capacity: 200);
    private Vector2 _player = new(160, 150);

    public SceneInstance? Level { get; private set; }

    #region load
    public override void Enter()
    {
        var types = Types();
        var level = new SceneDefinitionFormat(types).Parse(Encoding.UTF8.GetString(Assets.Bytes(LevelFile)));
        var problems = types.Validate(level, asset => Assets.Source.Exists(asset.Path));
        if (problems.Count > 0) throw new InvalidDataException(string.Join("\n", problems));
        // The scene's world gets the entities; the scene's assets own the textures the level names.
        Level = types.Instantiate(level, Objects, Assets.Scope);
    }
    #endregion

    public override void Update(float dt)
    {
        if (Input.Pressed("pause")) { Game.Scenes.Pop(); return; }
        _player += new Vector2(Input.Axis("left", "right"), Input.Axis("up", "down")) * 70 * dt;
        _player = Vector2.Clamp(_player, new Vector2(8, 40), new Vector2(312, 172));
        foreach (var guard in Objects.All<LevelGuard>()) guard.Update(_player, dt);
        for (var torches = Objects.All<LevelTorch>().GetEnumerator(); torches.MoveNext();)
            _flames.Emit(Objects.Local(torches.Entity).Position2D, torches.Current.Spec, torches.Current.Data.PerStep);
        _flames.Update(dt);
    }

    public override void HashState(StateHasher hash)
    {
        hash.Add(_player);
        foreach (var guard in Objects.All<LevelGuard>()) hash.Add(guard.Position);
    }

    public override void Draw(IRenderer r)
    {
        r.FillRect(new RectF(0, 132, r.Width, 48), Color.Hex("333c57"));
        for (var torches = Objects.All<LevelTorch>().GetEnumerator(); torches.MoveNext();)
        {
            var at = Objects.Local(torches.Entity).Position2D;
            r.FillRect(new RectF(at.X - 1, at.Y, 3, 36), Color.Hex("5d275d"));
        }
        _flames.Draw(r);
        foreach (var guard in Objects.All<LevelGuard>())
        {
            var tint = guard.Current == LevelGuard.Mode.Chase ? Color.Hex("b13e53") : guard.Data.Tint;
            r.Draw(guard.Sprite, new RectF(0, 0, 16, 16), guard.Position - new Vector2(8, 16), tint);
        }
        r.FillCircle(_player, 6, Color.Hex("41a6f6"));
        Heading.Draw(r, Font, "A LEVEL AS DATA", "ARROWS: MOVE");
    }
}
