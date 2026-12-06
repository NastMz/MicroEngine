using System.Text.Json;
using System.Xml.Linq;

namespace MicroEngine.Physics.Box2D.Tests;

/// <summary>
/// The package carries exactly what natives/box2d/native.json builds: one NativeFile item per output of every runtime
/// in MicroEngine.Physics.Box2D.csproj, and the static archives of browser and iOS builds linked by the package's
/// buildTransitive targets. A runtime or output added to one list and not the other fails here, without natives.
/// </summary>
[TestClass]
public sealed class Box2DPackage
{
    private static string Root()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "MicroEngine.slnx"))) return dir.FullName;
        throw new InvalidOperationException("the repository root (MicroEngine.slnx) is not above the test's folder");
    }

    private static List<string> ManifestOutputs()
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root(), "natives", "box2d", "native.json")), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        return manifest.RootElement.GetProperty("runtimes").EnumerateObject()
            .SelectMany(runtime => runtime.Value.GetProperty("build").GetProperty("outputs").EnumerateObject().Select(output => $"{runtime.Name}/{output.Name}"))
            .Order(StringComparer.Ordinal).ToList();
    }

    [TestMethod]
    public void The_package_lists_every_output_the_manifest_builds_and_nothing_else()
    {
        var project = XDocument.Load(Path.Combine(Root(), "src", "MicroEngine.Physics.Box2D", "MicroEngine.Physics.Box2D.csproj"));
        var packed = project.Descendants("NativeFile").SelectMany(item => item.Attribute("Include")!.Value.Split(';'))
            .Order(StringComparer.Ordinal).ToList();
        CollectionAssert.AreEqual(ManifestOutputs(), packed);
    }

    [TestMethod]
    public void Every_static_archive_is_linked_by_the_package_targets()
    {
        var targets = File.ReadAllText(Path.Combine(Root(), "src", "MicroEngine.Physics.Box2D", "build", "MicroEngine.Physics.Box2D.targets"));
        foreach (var archive in ManifestOutputs().Where(o => o.EndsWith(".a", StringComparison.Ordinal)))
            StringAssert.Contains(targets, Path.GetFileName(archive), $"{archive} is packed but not linked");
    }
}
