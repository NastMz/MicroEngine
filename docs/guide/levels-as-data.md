# Levels as data

A level written in C# is quick to start and easy to read, and for many games it is all they need. A level kept as
data is what a level editor, a modding tool, a check in continuous integration or a designer who tunes numbers
without recompiling works with: a file the game loads, that a tool reads and writes without running the game's code.
`MicroEngine.Definitions` gives a level that second form without taking the first away: the same model is built in
C# or read from a file, and the game's behaviour stays ordinary C#.

| To do this | Use |
| --- | --- |
| Describe a level: entities with ids, names, parents, transforms and components | `SceneDefinition`, `EntityDefinition` |
| Name an asset or another entity from a component | `AssetReference(kind, path)`, `EntityReference(id)` |
| Say which component types a level may hold and what each one builds | `DefinitionTypes.Add(name, typeInfo, create, validate)` |
| Read and write a level file, with versions and migration steps | `SceneDefinitionFormat`: `Read`, `Parse`, `Write`, `Migrate` |
| Check a level without loading it | `DefinitionTypes.Validate` |
| Put a level into a scene's world | `DefinitionTypes.Instantiate(level, Objects, Assets.Scope)` |
| List a component's fields, read one, edit one | `DefinitionType.Fields`, `Field(name).Get`, `With(data, name, value)` |
| List what is attached to a live entity, whatever its type | `IWorld.AttachmentsOf(entity, list)` |

It is part of the engine's core package and uses no reflection, so a trimmed or NativeAOT build keeps it. It knows
no game type and no dimension: a component of a 2D game and one of a 3D game are described the same way.

## Data, behaviour and the name between them

A component of a level is a record of the game's: the numbers and references a behaviour needs, and nothing else.
Its metadata comes from the game's `JsonSerializerContext`, which the .NET SDK generates when the game builds; the
converters make vectors and colours read as `[x, y]` and `"#rrggbb"`.

<!-- code: samples/Examples/Examples/DefinitionsExample.cs#data -->
```csharp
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
```

Give a property with a default a `set` accessor, not `init`: the generated reader builds a record with `init`
properties by setting every one of them, so a field the file leaves out would get zero instead of its default.

The behaviour is a normal class. It reads its configuration from the record and keeps everything that runs (here a
state machine whose distances come from the data) in code:

<!-- code: samples/Examples/Examples/DefinitionsExample.cs#behaviour -->
```csharp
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
```

The game registers each record once under a name. The name is what files use, so renaming or moving the C# class
does not break a level; the create function builds what the entity gets, and the rules are checked with the rest of
the level:

<!-- code: samples/Examples/Examples/DefinitionsExample.cs#types -->
```csharp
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
```

## The same level in code and in a file

Built in code, a level reads like the scene that would create it:

<!-- code: samples/Examples/Examples/DefinitionsExample.cs#code -->
```csharp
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
```

`SceneDefinitionFormat.Write` turns it into the file the game then ships (`Content/levels/guards.scene.json`):

```json
{
  "format": 1,
  "@version": 1,
  "entities": [
    { "id": "hall", "name": "Guard hall" },
    { "id": "post-west", "parent": "hall", "position": [70, 120] },
    {
      "id": "guard-west",
      "parent": "hall",
      "position": [90, 120],
      "components": {
        "examples.guard": {
          "health": 3, "speed": 30, "chaseDistance": 60,
          "sprite": { "kind": "texture", "path": "hero.png" },
          "post": "post-west",
          "tint": "#ffffff"
        }
      }
    }
  ]
}
```

A level has one owner: the code that builds it or the file it is read from. Once a level is exported, the file is
what people and tools edit, and the code that built it goes. What the game changes after loading (a difficulty, a
random seed, where the guards have walked) belongs to the running game and is never written back to the level.

The file is meant to be read and written by people too. Comments and trailing commas are allowed. A 2D transform is
written in 2D (`[x, y]`, an angle in radians, `[sx, sy]`), any other in 3D (`[x, y, z]`, a quaternion
`[x, y, z, w]`), and the parts at their defaults are left out. A component whose name the game does not register (a
plugin that is not loaded, a type that was renamed) is kept as it was and written back unchanged; validation reports
it.

## Loading, checking and running

<!-- code: samples/Examples/Examples/DefinitionsExample.cs#load -->
```csharp
public override void Enter()
{
    var types = Types();
    var level = new SceneDefinitionFormat(types).Parse(Encoding.UTF8.GetString(Assets.Bytes(LevelFile)));
    var problems = types.Validate(level, asset => Assets.Source.Exists(asset.Path));
    if (problems.Count > 0) throw new InvalidDataException(string.Join("\n", problems));
    // The scene's world gets the entities; the scene's assets own the textures the level names.
    Level = types.Instantiate(level, Objects, Assets.Scope);
}
```

`Validate` returns every problem at once, each with its entity and component: ids missing or used twice, parents
that do not exist or that make a cycle, component types that are not registered or appear twice on one entity, an
`EntityReference` that names no entity, an `AssetReference` the check you pass refuses, and each type's own rules.
`Instantiate` refuses a level with problems and otherwise creates its entities in order, with their transforms (drawn
where they are, not interpolated from the origin) and parents, then each component. Every entity exists before the
first create function runs, so references resolve in any order. Assets load through the scope you pass, which then
owns them: with `Assets.Scope`, they are released with the scene.

`Instantiate` returns the map from the level's ids to the entities it created (`level["guard-west"]`, `IdOf(entity)`),
and the same level can be instantiated again, in the same world or another.

## Versions

A file records the game's version under `"@version"`, as saves do. When the shape of a component changes, raise the
version and register a step that brings older files up to date; each step works on the file's JSON:

```csharp
var format = new SceneDefinitionFormat(types, version: 2)
    .Migrate(from: 1, file =>
    {
        foreach (var entity in file["entities"]!.AsArray())
            if (entity!["components"]?["examples.guard"] is JsonObject guard)
                guard["chaseDistance"] = guard["sight"]?.DeepClone() ?? 60;
    });
```

`Read` says what it found (`Loaded`, `Migrated`, `TooNew`, `UnsupportedFormat`, `MigrationFailed`, `Corrupt`) and
never throws for a bad file; `Parse` throws `InvalidDataException` with the reason.

## Tools

A tool, an editor or a test works with the same types: it reads a file, walks `Entities` and their `Components`, and
uses `DefinitionTypes` to look a component's type up by name or by its C# type. `DefinitionType.Fields` lists the
fields as files name them, with their C# types, so an inspector knows to show a number, a vector, an asset picker or
an entity picker; `With(data, field, value)` returns an edited copy, and `New()` a component with the type's
defaults. Nothing of this runs the game's behaviour code.

For a running game, `IWorld.AttachmentsOf(entity, list)` lists what is attached to an entity whatever its types, for
a debugger or an inspector of live state.

## Limits

- A level holds data, never code: a guard's state machine, an AI or a callback stays in C#, configured by the numbers
  and references its record holds.
- Layered levels (one file that overrides parts of another) are not part of the format.
- A level of tens of thousands of entities is better kept as tiles or in an entity component store than as one
  entity each.
