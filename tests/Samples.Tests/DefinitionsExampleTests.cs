using System.Numerics;
using System.Text;
using Examples;
using MicroEngine;
using MicroEngine.Core;
using MicroEngine.Definitions;
using MicroEngine.Graphics;
using MicroEngine.Scenes;
using MicroEngine.Testing;

namespace Samples.Tests;

/// <summary>
/// The editorless vertical slice of EDITOR-FOUNDATION-1 (ADR 0085), on the tour's level-as-data example: the same level
/// authored in code and loaded from its file, inspected as data, written and read back, edited through fields,
/// validated, instantiated into a real scene and run, with each guard's C# behaviour (a state machine configured by its
/// data), sprite references owned by the scene's assets and a particle configuration from another subsystem.
/// </summary>
[TestClass]
public sealed class DefinitionsExampleTests
{
    private static string FileText() =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Content", DefinitionsExample.LevelFile));

    [TestMethod]
    public void The_level_built_in_code_and_the_level_file_are_the_same_definition()
    {
        var format = new SceneDefinitionFormat(DefinitionsExample.Types());
        string fromCode = format.Write(DefinitionsExample.BuildInCode());
        var fromFile = format.Read(FileText());
        Assert.AreEqual(DefinitionReadStatus.Loaded, fromFile.Status, fromFile.Error);
        Assert.AreEqual(fromCode, format.Write(fromFile.Definition!));
        Assert.AreEqual(fromCode, format.Write(format.Parse(fromCode)), "a written level reads back to the same text");
    }

    [TestMethod]
    public void A_tool_inspects_edits_and_validates_the_level_without_running_it()
    {
        var types = DefinitionsExample.Types();
        var level = new SceneDefinitionFormat(types).Parse(FileText());

        // Inspection: the entities, their components by type name and every field with its type.
        CollectionAssert.AreEqual(new[] { "hall", "post-west", "post-east", "guard-west", "guard-east", "torch" }, level.Entities.Select(e => e.Id).ToArray());
        var guardType = types["examples.guard"];
        CollectionAssert.AreEqual(new[] { "health: Int32", "speed: Single", "chaseDistance: Single", "sprite: AssetReference", "post: EntityReference", "tint: Color" },
            guardType.Fields.Select(f => f.ToString()).ToArray());
        var east = level.Find("guard-east")!;
        var data = east.Components.Single();
        Assert.AreEqual(45f, guardType.Field("speed")!.Get(data));
        Assert.AreEqual(new EntityReference("post-east"), guardType.Field("post")!.Get(data));
        Assert.AreEqual("examples.torch", types.All[1].Name);

        // An edit through fields, then a check: still valid.
        east.Set(guardType.With(data, "chaseDistance", 200f));
        Assert.AreEqual(200, east.Get<GuardData>()!.ChaseDistance);
        Assert.AreEqual(0, types.Validate(level).Count);

        // A bad edit is reported with the entity, the type and the rule.
        east.Set(guardType.With(east.Components.Single(), "post", new EntityReference("post-north")));
        level.Find("guard-west")!.Set(guardType.With(level.Find("guard-west")!.Components.Single(), "health", 0));
        CollectionAssert.AreEqual(new[]
        {
            "guard-west [examples.guard]: a guard needs health",
            "guard-east [examples.guard]: 'post' names the entity 'post-north', which is not in the definition.",
        }, types.Validate(level).Select(i => i.ToString()).ToArray());
        Assert.ThrowsExactly<DefinitionException>(() => types.Instantiate(level, new SceneWorld()));
    }

    private static (ExamplesGame Game, DefinitionsExample Scene) Open()
    {
        var game = new ExamplesGame();
        game.InitializeForTest(HeadlessPlatform.For(game.Settings));
        var scene = new DefinitionsExample();
        game.Scenes.Push(scene);
        game.StepForTest();
        return (game, scene);
    }

    [TestMethod]
    public void The_level_runs_with_its_guards_behaviour_their_sprites_and_the_torch()
    {
        var (game, scene) = Open();
        var level = scene.Level!;
        var west = scene.Objects.Get<LevelGuard>(level["guard-west"]);
        var east = scene.Objects.Get<LevelGuard>(level["guard-east"]);
        Assert.AreEqual(LevelGuard.Mode.Patrol, west.Current, "the player is beyond the west guard's 60");
        Assert.AreEqual(LevelGuard.Mode.Chase, east.Current, "and within the east guard's 80");
        Assert.AreEqual("hall", level.IdOf(scene.Objects.ParentOf(level["guard-east"])));

        // The sprite reference loaded once, through the scene's own assets.
        Assert.AreSame(west.Sprite, east.Sprite);
        Assert.IsTrue(scene.Assets.Scope.Loaded.Any(a => a.Path == "hero.png" && a.Kind == "texture"));

        // The patrolling guard walks to its post; the torch configures the particles.
        var start = west.Position;
        for (int i = 0; i < 30; i++) game.StepForTest();
        Assert.IsTrue(west.Position.X < start.X, $"the west guard walks toward its post at 70 (now {west.Position})");
        Assert.AreEqual(Color.Hex("ffcd75"), scene.Objects.Get<LevelTorch>(level["torch"]).Spec.StartColor);

        // The player walks to the west guard, which starts chasing.
        game.Input.SetForced("left", true);
        for (int i = 0; i < 60 && west.Current == LevelGuard.Mode.Patrol; i++) game.StepForTest();
        game.Input.SetForced("left", false);
        Assert.AreEqual(LevelGuard.Mode.Chase, west.Current);
    }

    [TestMethod]
    public void An_edited_level_is_instantiated_again_in_the_running_scene()
    {
        var (game, scene) = Open();
        var types = DefinitionsExample.Types();
        var level = new SceneDefinitionFormat(types).Parse(Encoding.UTF8.GetString(scene.Assets.Bytes(DefinitionsExample.LevelFile)));
        var guard = level.Find("guard-west")!;
        guard.Set(types["examples.guard"].With(guard.Components.Single(), "speed", 5f));
        guard.At(new Vector2(20, 60));
        var world = new SceneWorld();
        var copy = types.Instantiate(level, world, scene.Assets.Scope);
        var edited = world.Get<LevelGuard>(copy["guard-west"]);
        Assert.AreEqual(5, edited.Data.Speed);
        Assert.AreEqual(new Vector2(20, 60), edited.Position);
        Assert.AreEqual(30, scene.Objects.Get<LevelGuard>(scene.Level!["guard-west"]).Data.Speed, "the running level keeps its own data");
        game.StepForTest();
    }
}
