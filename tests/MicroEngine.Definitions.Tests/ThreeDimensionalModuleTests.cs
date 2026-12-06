using System.Numerics;
using System.Text.Json.Serialization;
using MicroEngine.Content;
using MicroEngine.Kernel;
using MicroEngine.Platform;
using MicroEngine.Scenes;

namespace MicroEngine.Definitions.Tests;

/// <summary>
/// The 3D spike of EDITOR-FOUNDATION-1 (ADR 0085): a hypothetical 3D module written against public contracts only,
/// in a project with neither the 2D layer nor the core assembly. It registers a mesh-renderer component (3D transform,
/// mesh and material references), loads a scene file, owns its meshes through an asset scope, joins the engine through
/// a module and a frame system, and draws (records) each mesh at its 3D world matrix. What it cannot do (be a scene
/// system, draw inside a scene) is recorded in the evaluation as blockers 1 to 3.
/// </summary>
[TestClass]
public sealed partial class ThreeDimensionalModuleTests
{
    // ------------------------------------------------------------------ the hypothetical module

    /// <summary>The configuration a 3D editor would inspect.</summary>
    public sealed record MeshRendererData
    {
        public AssetReference Mesh { get; set; }
        public AssetReference Material { get; set; }
        public bool CastsShadows { get; set; } = true;
        public Vector3 BoundsCenter { get; set; }
    }

    /// <summary>A loaded mesh: the module's own asset type.</summary>
    public sealed class Mesh(string path, int vertices) : IDisposable
    {
        public string Path { get; } = path;
        public int Vertices { get; } = vertices;
        public bool Released { get; private set; }
        public void Dispose() => Released = true;
    }

    /// <summary>The runtime attachment the module's renderer walks.</summary>
    public sealed class MeshRenderer(Mesh mesh, string material, bool shadows)
    {
        public Mesh Mesh { get; } = mesh;
        public string Material { get; } = material;
        public bool CastsShadows { get; } = shadows;
    }

    /// <summary>The module: its asset kind, its component type and its render system.</summary>
    public sealed class Spike3DModule(IWorld world) : IEngineModule
    {
        public const string MeshKind = "mesh3d";
        public List<(string Mesh, Matrix4x4 World)> Drawn { get; } = [];

        public static void AddAssets(AssetStore store) =>
            store.Loaders.Add(AssetLoader.Background(MeshKind, context => new Mesh(context.Key.Path, context.ReadBytes().Length)));

        public static DefinitionTypes AddTypes(DefinitionTypes types) =>
            types.Add("spike3d.mesh-renderer", SpikeTypes.Default.MeshRendererData,
                create: (context, data) => context.Attach(new MeshRenderer(context.Load<Mesh>(data.Mesh), data.Material.Path, data.CastsShadows)),
                validate: (data, check) =>
                {
                    if (data.Mesh.Kind != MeshKind) check.Error($"'mesh' must be a {MeshKind} asset");
                });

        public void Configure(EngineBuilder builder)
        {
            builder.Services.Add(this);
            builder.Schedule.Add(FramePhase.Render, "spike3d.render", _ =>
            {
                Drawn.Clear();
                for (var walk = world.All<MeshRenderer>().GetEnumerator(); walk.MoveNext();)
                    Drawn.Add((walk.Current.Mesh.Path, world.WorldMatrix(walk.Entity)));
            });
        }
    }

    [JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
        Converters = [typeof(Vector3JsonConverter), typeof(QuaternionJsonConverter)])]
    [JsonSerializable(typeof(MeshRendererData))]
    public sealed partial class SpikeTypes : JsonSerializerContext;

    // ------------------------------------------------------------------ the proof

    private const string SceneFile = """
        { "format": 1, "entities": [
            { "id": "pivot", "position": [0, 1, 0], "rotation": [0, 0.70710677, 0, 0.70710677] },
            { "id": "crate", "parent": "pivot", "position": [2, 0, 0], "scale": [0.5, 0.5, 0.5],
              "components": { "spike3d.mesh-renderer": {
                  "mesh": { "kind": "mesh3d", "path": "models/crate.glb" },
                  "material": { "kind": "material", "path": "materials/wood.mat" },
                  "boundsCenter": [0, 0.5, 0] } } },
            { "id": "lamp", "position": [0, 3, 0],
              "components": { "spike3d.mesh-renderer": {
                  "mesh": { "kind": "mesh3d", "path": "models/lamp.glb" },
                  "material": { "kind": "material", "path": "materials/glow.mat" }, "castsShadows": false } } }
        ] }
        """;

    [TestMethod]
    public void A_3D_module_loads_inspects_instantiates_and_draws_a_scene_without_the_2D_layer()
    {
        var types = Spike3DModule.AddTypes(new DefinitionTypes());
        var format = new SceneDefinitionFormat(types);
        var definition = format.Parse(SceneFile);

        // Inspectable configuration: the fields an editor shows for a 3D component, with their types.
        var meshRenderer = types["spike3d.mesh-renderer"];
        CollectionAssert.AreEqual(new[] { "mesh: AssetReference", "material: AssetReference", "castsShadows: Boolean", "boundsCenter: Vector3" },
            meshRenderer.Fields.Select(f => f.ToString()).ToArray());
        Assert.AreEqual(0, types.Validate(definition, asset => asset.Path.StartsWith("models/") || asset.Path.StartsWith("materials/")).Count);

        // A 3D transform survives a write and a read exactly.
        var crate = format.Parse(format.Write(definition)).Find("crate")!;
        Assert.AreEqual(new Vector3(0.5f), crate.Transform.Scale);
        Assert.AreEqual(new Vector3(0, 0.5f, 0), crate.Get<MeshRendererData>()!.BoundsCenter);

        // The engine lifecycle: a module with a frame system over the world, and assets owned by a scope.
        var world = new SceneWorld();
        using var store = new AssetStore(new ListedContentSource("memory", ["models/crate.glb", "models/lamp.glb"], _ => new MemoryStream(new byte[36])));
        Spike3DModule.AddAssets(store);
        var module = new Spike3DModule(world);
        var engine = new EngineBuilder().Add(module).Build();
        var level = store.Root.CreateScope("level");
        var instance = types.Instantiate(definition, world, level);

        world.BeginDraw(1, 1);
        engine.Run(FramePhase.Render, new FrameContext(1 / 60.0, 1 / 60.0, 1, 1, 1));
        Assert.AreEqual(2, module.Drawn.Count);
        var (mesh, matrix) = module.Drawn[0];
        Assert.AreEqual("models/crate.glb", mesh);
        var expected = Matrix4x4.CreateScale(0.5f) * Matrix4x4.CreateTranslation(2, 0, 0)
            * Matrix4x4.CreateFromQuaternion(new Quaternion(0, 0.70710677f, 0, 0.70710677f)) * Matrix4x4.CreateTranslation(0, 1, 0);
        Assert.AreEqual(expected.Translation.X, matrix.Translation.X, 1e-5f);
        Assert.AreEqual(expected.Translation.Z, matrix.Translation.Z, 1e-5f, "the parent's rotation about Y carries the child into Z");
        Assert.AreEqual(-2, matrix.Translation.Z, 1e-5f);
        Assert.AreEqual(36, world.Get<MeshRenderer>(instance["crate"]).Mesh.Vertices);
        Assert.IsFalse(world.Get<MeshRenderer>(instance["lamp"]).CastsShadows);

        var meshes = level.Objects.Cast<Mesh>().ToList();
        Assert.AreEqual(2, meshes.Count);
        level.Dispose();
        Assert.IsTrue(meshes.All(m => m.Released), "the level's scope released the meshes it loaded");
    }

    [TestMethod]
    public void A_wrong_asset_kind_is_reported_before_anything_is_created()
    {
        var types = Spike3DModule.AddTypes(new DefinitionTypes());
        var definition = new SceneDefinition();
        definition.Entity("x").With(new MeshRendererData { Mesh = new("texture", "x.png") });
        Assert.AreEqual("x [spike3d.mesh-renderer]: 'mesh' must be a mesh3d asset", types.Validate(definition).Single().ToString());
    }

    [TestMethod]
    public void The_spike_depends_on_no_2D_assembly()
    {
        var references = typeof(ThreeDimensionalModuleTests).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToList();
        CollectionAssert.Contains(references, "MicroEngine.Definitions");
        foreach (var forbidden in new[] { "MicroEngine", "MicroEngine.Graphics2D", "MicroEngine.Physics", "MicroEngine.UI", "MicroEngine.Text" })
            CollectionAssert.DoesNotContain(references, forbidden);
        var definitions = typeof(DefinitionTypes).Assembly.GetReferencedAssemblies().Select(a => a.Name!).Where(n => n.StartsWith("MicroEngine")).ToList();
        CollectionAssert.IsSubsetOf(definitions, new[] { "MicroEngine.Content", "MicroEngine.Kernel", "MicroEngine.Platform", "MicroEngine.Scene" });
    }
}
