using System.Numerics;
using MicroEngine.Content;
using MicroEngine.Platform;
using MicroEngine.Scenes;

namespace MicroEngine.Definitions.Tests;

/// <summary>Validation, inspection and edits through fields, and instantiation into a world.</summary>
[TestClass]
public sealed class ModelTests
{
    [TestMethod]
    public void Validation_reports_every_problem_without_instantiating()
    {
        var level = new SceneDefinition();
        level.Entity("a");
        level.Entity("a");
        level.Entity("");
        level.Entity("orphan").ChildOf("nobody");
        level.Entity("x").ChildOf("y");
        level.Entity("y").ChildOf("x");
        level.Entity("g").With(new GuardData { Health = 0, Patrol = new("ghost"), Sprite = new("texture", "missing.png") });
        level.Entity("twice").With(new Tagged()).With(new Waypoint("w", []));
        level.Find("twice")!.Components.Add(new Tagged { Tag = "again" });
        level.Entity("stranger").With(new Uri("https://example.com"));

        var issues = Types.Level().Validate(level, asset => asset.Path != "missing.png").Select(i => i.ToString()).ToList();
        CollectionAssert.AreEqual(new[]
        {
            "a: The id is used by an earlier entity.",
            "An entity has no id.",
            "orphan: The parent 'nobody' is not an entity of the definition.",
            "x: The entity's parents form a cycle.",
            "y: The entity's parents form a cycle.",
            "g [test.guard]: 'sprite' names the asset texture:missing.png, which does not exist.",
            "g [test.guard]: 'patrol' names the entity 'ghost', which is not in the definition.",
            "g [test.guard]: health must be positive",
            "twice [test.tagged]: The entity has two components of this type.",
            "stranger [Uri]: Uri is not a registered definition type.",
        }, issues, string.Join("\n", issues));
        Assert.AreEqual(0, Types.Level().Validate(new SceneDefinition()).Count);
    }

    [TestMethod]
    public void A_tool_inspects_and_edits_a_component_through_its_fields_without_knowing_its_type()
    {
        var types = Types.Level();
        var guard = types["test.guard"];
        Assert.AreEqual(typeof(GuardData), guard.DataType);
        CollectionAssert.AreEqual(new[] { "health: Int32", "speed: Single", "sprite: AssetReference", "patrol: EntityReference", "home: Vector2" },
            guard.Fields.Select(f => f.ToString()).ToArray());

        object data = guard.New();
        Assert.AreEqual(new GuardData(), data);
        Assert.AreEqual(3, guard.Field("health")!.Get(data));

        object edited = guard.With(data, "health", 12);
        edited = guard.With(edited, "home", new Vector2(5, 6));
        edited = guard.With(edited, "sprite", new AssetReference("texture", "boss.png"));
        Assert.AreEqual(new GuardData { Health = 12, Home = new(5, 6), Sprite = new("texture", "boss.png") }, edited);
        Assert.AreEqual(new GuardData(), data, "the original is not changed");

        var waypoint = types["test.waypoint"];
        object path = waypoint.With(waypoint.FromJson(new() { ["label"] = "loop" }), "points", new List<Vector2> { new(1, 2), new(3, 4) });
        CollectionAssert.AreEqual(new[] { new Vector2(1, 2), new Vector2(3, 4) }, ((Waypoint)path).Points.ToArray());

        Assert.ThrowsExactly<ArgumentException>(() => guard.With(data, "mana", 1));
        Assert.ThrowsExactly<ArgumentException>(() => guard.ToJson(new Tagged()));
        Assert.ThrowsExactly<KeyNotFoundException>(() => types["test.nothing"]);
    }

    [TestMethod]
    public void A_type_name_and_a_data_type_are_registered_once()
    {
        var types = Types.Level();
        Assert.ThrowsExactly<ArgumentException>(() => types.Add("test.guard", LevelTypes.Default.Tagged));
        Assert.ThrowsExactly<ArgumentException>(() => types.Add("test.other", LevelTypes.Default.GuardData));
        Assert.ThrowsExactly<ArgumentException>(() => types.Add("", LevelTypes.Default.GuardData));
        Assert.IsTrue(types.TryGet(typeof(Tagged), out var tagged));
        Assert.AreEqual("test.tagged", tagged.Name);
    }

    private sealed class Picture(string path) : IDisposable
    {
        public string Path { get; } = path;
        public bool Disposed { get; private set; }
        public void Dispose() => Disposed = true;
    }

    private static AssetStore Store(params string[] files)
    {
        var source = new ListedContentSource("memory", files, _ => new MemoryStream([1, 2, 3]));
        var store = new AssetStore(source);
        store.Loaders.Add(AssetLoader.Background("texture", context => new Picture(context.Key.Path)));
        return store;
    }

    [TestMethod]
    public void Instantiation_creates_the_entities_with_parents_transforms_references_assets_and_behaviours()
    {
        var level = new SceneDefinition();
        level.Entity("guard").ChildOf("room").At(new Vector2(40, 120))
            .With(new GuardData { Speed = 60, Sprite = new("texture", "guard.png"), Patrol = new("post") });
        level.Entity("room").At(new Vector2(100, 0));
        level.Entity("post").ChildOf("room").At(new Vector2(-10, 0)).With(new Tagged { Tag = "post" });
        level.Entity("guard2").ChildOf("room").With(new GuardData { Sprite = new("texture", "guard.png") });

        var world = new SceneWorld();
        using var store = Store("guard.png");
        var scope = store.Root.CreateScope("level");
        var instance = Types.Level().Instantiate(level, world, scope);

        Assert.AreEqual(4, world.Count);
        var (room, guard, post) = (instance["room"], instance["guard"], instance["post"]);
        Assert.AreEqual(room, world.ParentOf(guard));
        CollectionAssert.AreEqual(new[] { guard, post, instance["guard2"] }, world.Children(room).ToArray(), "children in document order");
        world.BeginDraw(1, 0);
        Assert.AreEqual(new Vector2(140, 120), world.DrawPosition2D(guard), "drawn where it is, not interpolated from the origin");

        var behaviour = world.Get<Guard>(guard);
        Assert.AreEqual(60, behaviour.Data.Speed);
        Assert.IsFalse(world.TryGet<GuardData>(guard, out _), "the create function decides what is attached");
        Assert.AreEqual("post", world.Get<Tagged>(post).Tag, "without a create function the data is attached");
        Assert.AreEqual("guard", instance.IdOf(guard));
        Assert.IsNull(instance.IdOf(world.Create()));

        Assert.AreEqual(1, scope.Count, "one load shared by both guards");
        var picture = (Picture)scope.Objects.Single();
        Assert.AreEqual("guard.png", picture.Path);
        scope.Dispose();
        Assert.IsTrue(picture.Disposed, "the scope that instantiated the definition owns its assets");
    }

    [TestMethod]
    public void A_create_function_resolves_entity_references_and_loads_assets()
    {
        var types = new DefinitionTypes().Add("test.guard", LevelTypes.Default.GuardData, (context, data) =>
        {
            context.Attach(new Resolved(context.Resolve(data.Patrol), context.Load<Picture>(data.Sprite), context.LoadOrNull<Picture>(default)));
            Assert.IsFalse(context.TryResolve(default, out _));
        });
        var level = new SceneDefinition();
        level.Entity("g").With(new GuardData { Patrol = new("p"), Sprite = new("texture", "a.png") });
        level.Entity("p");
        var world = new SceneWorld();
        using var store = Store("a.png");
        var instance = types.Instantiate(level, world, store.Root);
        var resolved = world.Get<Resolved>(instance["g"]);
        Assert.AreEqual(instance["p"], resolved.Patrol);
        Assert.AreEqual("a.png", resolved.Sprite.Path);
        Assert.IsNull(resolved.None);

        var noAssets = Assert.ThrowsExactly<InvalidOperationException>(() => types.Instantiate(level, new SceneWorld()));
        StringAssert.Contains(noAssets.Message, "without an asset scope");
    }

    private sealed record Resolved(EntityId Patrol, Picture Sprite, Picture? None);

    [TestMethod]
    public void An_invalid_definition_is_not_instantiated()
    {
        var level = new SceneDefinition();
        level.Entity("a").ChildOf("b");
        var world = new SceneWorld();
        var error = Assert.ThrowsExactly<DefinitionException>(() => Types.Level().Instantiate(level, world));
        Assert.AreEqual("a: The parent 'b' is not an entity of the definition.", error.Issues.Single().ToString());
        Assert.AreEqual(0, world.Count);
    }

    [TestMethod]
    public void A_definition_is_instantiated_again_after_an_edit_and_runtime_changes_are_not_written_back()
    {
        var types = Types.Level();
        var level = new SceneDefinition();
        level.Entity("g").With(new GuardData { Speed = 10 });
        var world = new SceneWorld();
        var first = types.Instantiate(level, world);
        world.Get<Guard>(first["g"]).Update(1);
        world.Local(first["g"]).Position2D = new Vector2(99, 99);

        var entity = level.Find("g")!;
        entity.Set(types["test.guard"].With(entity.Get<GuardData>()!, "speed", 20f));
        Assert.AreEqual(Vector3.Zero, entity.Transform.Position, "the world's changes are runtime state");
        var second = types.Instantiate(level, world);
        Assert.AreEqual(20, world.Get<Guard>(second["g"]).Data.Speed);
        Assert.AreEqual(1, level.Find("g")!.Components.Count);
    }
}
