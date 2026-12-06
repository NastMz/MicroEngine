using System.Numerics;
using System.Text.Json.Nodes;
using MicroEngine.Scenes;

namespace MicroEngine.Definitions.Tests;

/// <summary>The scene definition file: what it writes, what it reads back, versions, migrations and bad input.</summary>
[TestClass]
public sealed class FormatTests
{
    private static SceneDefinition Level()
    {
        var level = new SceneDefinition();
        level.Entity("room").Named("Guard room");
        level.Entity("post").ChildOf("room").At(new Vector2(-0f, 12.5f));
        level.Entity("guard").ChildOf("room").At(new Vector2(40, 120)).Rotated(0.5f).Scaled(new Vector2(2, 1))
            .With(new GuardData { Health = 5, Sprite = new("texture", "sprites/guard.png"), Patrol = new("post"), Home = new(1.25f, 3) });
        level.Entity("crate").At(new Vector3(1, 0, -4)).Rotated(Quaternion.CreateFromAxisAngle(Vector3.UnitY, 0.785f))
            .Scaled(new Vector3(2, 2, 2)).With(new Tagged { Tag = "loot" });
        return level;
    }

    [TestMethod]
    public void A_planar_transform_is_written_in_2D_and_any_other_in_3D()
    {
        var text = new SceneDefinitionFormat(Types.Level()).Write(Level());
        var root = JsonNode.Parse(text)!.AsObject();
        Assert.AreEqual(1, (int)root["format"]!);
        Assert.AreEqual(1, (int)root["@version"]!);
        var entities = root["entities"]!.AsArray();
        Assert.AreEqual("""{"id":"room","name":"Guard room"}""", entities[0]!.ToJsonString());
        Assert.AreEqual("""[-0,12.5]""", entities[1]!["position"]!.ToJsonString());
        var guard = entities[2]!.AsObject();
        Assert.AreEqual("[40,120]", guard["position"]!.ToJsonString());
        Assert.AreEqual(0.5f, (float)guard["rotation"]!, 1e-6f);
        Assert.AreEqual("[2,1]", guard["scale"]!.ToJsonString());
        Assert.AreEqual("""{"health":5,"speed":40,"sprite":{"kind":"texture","path":"sprites/guard.png"},"patrol":"post","home":[1.25,3]}""",
            guard["components"]!["test.guard"]!.ToJsonString());
        var crate = entities[3]!.AsObject();
        Assert.AreEqual("[1,0,-4]", crate["position"]!.ToJsonString());
        Assert.AreEqual(4, crate["rotation"]!.AsArray().Count);
        Assert.AreEqual("[2,2,2]", crate["scale"]!.ToJsonString());
    }

    [TestMethod]
    public void A_written_definition_reads_back_bit_for_bit_and_writes_the_same_text()
    {
        var format = new SceneDefinitionFormat(Types.Level());
        var original = Level();
        string text = format.Write(original);
        var result = format.Read(text);
        Assert.AreEqual(DefinitionReadStatus.Loaded, result.Status, result.Error);
        var read = result.Definition!;
        Assert.AreEqual(original.Entities.Count, read.Entities.Count);
        for (int i = 0; i < original.Entities.Count; i++)
        {
            var (a, b) = (original.Entities[i], read.Entities[i]);
            Assert.AreEqual(a.Id, b.Id);
            Assert.AreEqual(a.Name, b.Name);
            Assert.AreEqual(a.Parent, b.Parent);
            Assert.IsTrue(Bits(a.Transform) == Bits(b.Transform), $"{a.Id}: the transform changed");
            CollectionAssert.AreEqual(a.Components, b.Components, $"{a.Id}: the components changed");
        }
        Assert.AreEqual(text, format.Write(read));
    }

    private static string Bits(Transform t) => string.Join(",", new[]
    {
        t.Position.X, t.Position.Y, t.Position.Z, t.Rotation.X, t.Rotation.Y, t.Rotation.Z, t.Rotation.W, t.Scale.X, t.Scale.Y, t.Scale.Z,
    }.Select(f => BitConverter.SingleToInt32Bits(f)));

    [TestMethod]
    public void A_file_written_by_hand_reads_with_comments_2D_shorthands_and_defaults()
    {
        var definition = new SceneDefinitionFormat(Types.Level()).Parse("""
            // a level written by hand
            { "format": 1, "entities": [
                { "id": "a", "position": [3, 4], "rotation": 1.5, "scale": [2, 3], },
                { "id": "b", "components": { "test.guard": { "health": 9 } } },
            ] }
            """);
        var a = definition.Find("a")!.Transform;
        Assert.AreEqual(new Vector3(3, 4, 0), a.Position);
        Assert.AreEqual(Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1.5f), a.Rotation);
        Assert.AreEqual(new Vector3(2, 3, 1), a.Scale);
        var b = definition.Find("b")!;
        Assert.AreEqual(Transform.Identity.Scale, b.Transform.Scale);
        Assert.AreEqual(new GuardData { Health = 9 }, b.Get<GuardData>());
    }

    [TestMethod]
    public void A_component_of_an_unknown_type_is_kept_written_back_unchanged_and_reported()
    {
        const string text = """
            { "format": 1, "entities": [ { "id": "a", "components": {
                "test.tagged": { "tag": "x" },
                "plugin.glow": { "radius": 4, "color": [1, 0.5, 0] } } } ] }
            """;
        var types = Types.Level();
        var format = new SceneDefinitionFormat(types);
        var definition = format.Parse(text);
        var unknown = (UnknownComponent)definition.Find("a")!.Components[1];
        Assert.AreEqual("plugin.glow", unknown.Type);
        var written = JsonNode.Parse(format.Write(definition))!;
        Assert.AreEqual("""{"radius":4,"color":[1,0.5,0]}""", written["entities"]![0]!["components"]!["plugin.glow"]!.ToJsonString());
        var issue = types.Validate(definition).Single();
        Assert.AreEqual("a [plugin.glow]: No definition type is registered as 'plugin.glow'.", issue.ToString());
    }

    [TestMethod]
    public void An_earlier_version_goes_through_each_step_and_a_later_one_is_not_read()
    {
        var types = Types.Level();
        var format = new SceneDefinitionFormat(types, version: 3)
            .Migrate(from: 1, file => Rename(file, "old.guard", "test.guard"))
            .Migrate(from: 2, file =>
            {
                foreach (var e in file["entities"]!.AsArray())
                    if (e!["components"]?["test.guard"] is JsonObject guard) guard["health"] = (int)guard["hp"]! * 2;
            });
        var result = format.Read("""{ "format": 1, "entities": [ { "id": "g", "components": { "old.guard": { "hp": 4 } } } ] }""");
        Assert.AreEqual(DefinitionReadStatus.Migrated, result.Status, result.Error);
        Assert.AreEqual(1, result.Version);
        Assert.AreEqual(8, result.Definition!.Find("g")!.Get<GuardData>()!.Health);
        Assert.AreEqual(3, (int)JsonNode.Parse(format.Write(result.Definition))!["@version"]!);

        var newer = format.Read("""{ "format": 1, "@version": 4 }""");
        Assert.AreEqual(DefinitionReadStatus.TooNew, newer.Status);
        Assert.AreEqual(4, newer.Version);
        Assert.IsNull(newer.Definition);

        var failing = new SceneDefinitionFormat(types, version: 2).Migrate(from: 1, _ => throw new InvalidOperationException("no"));
        Assert.AreEqual(DefinitionReadStatus.MigrationFailed, failing.Read("""{ "format": 1 }""").Status);

        var missing = new SceneDefinitionFormat(types, version: 2);
        Assert.ThrowsExactly<InvalidOperationException>(() => missing.Read("""{ "format": 1 }"""));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => missing.Migrate(from: 2, _ => { }));
    }

    private static void Rename(JsonObject file, string from, string to)
    {
        foreach (var e in file["entities"]!.AsArray())
            if (e!["components"] is JsonObject components && components[from] is { } data)
            {
                components.Remove(from);
                components[to] = data;
            }
    }

    [TestMethod]
    [DataRow("not json", DefinitionReadStatus.Corrupt)]
    [DataRow("[]", DefinitionReadStatus.Corrupt)]
    [DataRow("""{ "entities": [] }""", DefinitionReadStatus.Corrupt)]
    [DataRow("""{ "format": 2 }""", DefinitionReadStatus.UnsupportedFormat)]
    [DataRow("""{ "format": 1, "@version": "two" }""", DefinitionReadStatus.Corrupt)]
    [DataRow("""{ "format": 1, "entities": [ { "name": "no id" } ] }""", DefinitionReadStatus.Corrupt)]
    [DataRow("""{ "format": 1, "entities": [ { "id": "a", "position": [1] } ] }""", DefinitionReadStatus.Corrupt)]
    [DataRow("""{ "format": 1, "entities": [ { "id": "a", "components": { "test.guard": { "health": "many" } } } ] }""", DefinitionReadStatus.Corrupt)]
    public void Bad_input_is_a_status_never_an_exception(string text, DefinitionReadStatus expected)
    {
        var result = new SceneDefinitionFormat(Types.Level()).Read(text);
        Assert.AreEqual(expected, result.Status);
        Assert.IsNotNull(result.Error);
        Assert.IsNull(result.Definition);
    }

    [TestMethod]
    public void A_component_that_does_not_fit_names_its_entity_and_type()
    {
        var result = new SceneDefinitionFormat(Types.Level())
            .Read("""{ "format": 1, "entities": [ { "id": "boss", "components": { "test.guard": { "health": "many" } } } ] }""");
        StringAssert.StartsWith(result.Error, "boss: the component 'test.guard' does not fit its type");
        Assert.ThrowsExactly<InvalidDataException>(() => new SceneDefinitionFormat(Types.Level()).Parse("[]"));
    }

    [TestMethod]
    public void Writing_a_component_of_an_unregistered_type_names_it()
    {
        var level = new SceneDefinition();
        level.Entity("a").With(new Uri("https://example.com"));
        var error = Assert.ThrowsExactly<InvalidOperationException>(() => new SceneDefinitionFormat(Types.Level()).Write(level));
        Assert.AreEqual("a: Uri is not a registered definition type.", error.Message);
    }
}
