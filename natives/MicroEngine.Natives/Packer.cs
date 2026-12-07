using System.Security;
using System.Text;

namespace MicroEngine.Natives;

/// <summary>
/// One NuGet package per platform family (&lt;package.id&gt;.Desktop, .Browser, .Android, .iOS), so a game restores only
/// the payloads of the platforms it targets. Shared libraries go to runtimes/&lt;rid&gt;/native, where .NET finds them;
/// what .NET does not pick up by itself gets a buildTransitive item: static archives (NativeFileReference, browser),
/// Apple frameworks and iOS static archives (NativeReference) and Android archives (AndroidLibrary).
/// </summary>
internal static class Packer
{
    public static IEnumerable<string> Families(Manifest manifest) =>
        manifest.Runtimes.Keys.Select(r => Rids.Families[r]).Distinct().Order(StringComparer.Ordinal);

    /// <summary>
    /// Packs <paramref name="family"/>. With <paramref name="partial"/>, only the runtimes made on this machine go in (a
    /// package for local work; a family with none made is skipped and null returned); releases never pass it.
    /// </summary>
    public static string? Pack(Manifest manifest, string family, string version, string outDir, string work, bool partial = false)
    {
        var rids = manifest.Runtimes.Keys.Where(r => Rids.Families[r] == family).Order(StringComparer.Ordinal).ToList();
        if (rids.Count == 0) throw new NativesException($"{manifest.Name} has no {family} runtime.");
        if (partial)
        {
            rids = rids.Where(r => Directory.Exists(Repository.Output(manifest.Name, r))).ToList();
            if (rids.Count == 0) return null;
        }
        foreach (var rid in rids)
        {
            var output = Repository.Output(manifest.Name, rid);
            var problems = Checksums.Verify(output);
            if (problems.Count > 0) throw new NativesException($"{output}: missing or changed ({string.Join(", ", problems)}); run `natives build {manifest.Name} {rid}`.");
            // The export gate runs wherever a package is made, so no path to a package skips it.
            if (manifest.Bindings is null) continue;
            var (mismatches, _) = Exports.Check(manifest, rid, output);
            if (mismatches.Count > 0) throw new NativesException($"{manifest.Name} {rid}: the binary and the bindings disagree:\n  {string.Join("\n  ", mismatches)}");
        }
        var id = $"{manifest.Package.Id}.{family}";
        var project = Path.Combine(work, "pack", id);
        if (Directory.Exists(project)) Directory.Delete(project, recursive: true);
        Directory.CreateDirectory(project);
        var layout = Layout(manifest, rids, id);
        File.WriteAllText(Path.Combine(project, $"{id}.targets"), Targets(layout));
        File.WriteAllText(Path.Combine(project, "native.json"), File.ReadAllText(Path.Combine(manifest.Directory, "native.json")));
        File.WriteAllText(Path.Combine(project, "Pack.csproj"), Project(manifest, id, family, version, layout));
        Shell.Run("dotnet", ["pack", Path.Combine(project, "Pack.csproj"), "-c", "Release", "-o", outDir, "-nologo", "-v", "quiet"]);
        Evict(id, version);
        return Path.Combine(outDir, $"{id}.{version}.nupkg");
    }

    /// <summary>
    /// Removes this package's copy from NuGet's global packages folder: NuGet never reads a package again once it holds
    /// that id and version, so a package packed again (other runtimes, a new revision under the same version) would
    /// otherwise not reach the next restore.
    /// </summary>
    static void Evict(string id, string version)
    {
        var root = System.Environment.GetEnvironmentVariable("NUGET_PACKAGES") is { Length: > 0 } configured ? configured
            : Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile), ".nuget", "packages");
        var cached = Path.Combine(root, id.ToLowerInvariant(), version.ToLowerInvariant());
        if (Directory.Exists(cached)) Directory.Delete(cached, recursive: true);
    }

    internal sealed record Entry(string Source, string PackagePath, string? Item, string? Rid, string Metadata = "");

    /// <summary>Where each runtime file goes in the package, and the MSBuild item that consumes it, if any.</summary>
    internal static List<Entry> Layout(Manifest manifest, IEnumerable<string> rids, string id)
    {
        var entries = new List<Entry>();
        var shared = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var rid in rids)
        {
            var output = Repository.Output(manifest.Name, rid);
            foreach (var name in Top(output))
            {
                var source = Path.Combine(output, name);
                if (name == "LICENSE.txt") { shared.TryAdd(name, source); continue; }
                if (name.EndsWith(".aar", StringComparison.OrdinalIgnoreCase))
                {
                    // The same Java archive serves every Android runtime: packed once.
                    if (shared.TryGetValue(name, out var first))
                    {
                        if (Hashing.Sha256File(first) != Hashing.Sha256File(source)) throw new NativesException($"{name} differs between Android runtimes.");
                        continue;
                    }
                    shared[name] = source;
                    entries.Add(new(source, $"android/{name}", "AndroidLibrary", null, manifest.Package.AndroidBind is null ? " Bind=\"false\"" : " Bind=\"true\""));
                    if (manifest.Package.AndroidBind is { } transforms)
                        entries.Add(new(Path.Combine(manifest.Directory, transforms), $"android/{Path.GetFileName(transforms)}", "TransformFile", null));
                    continue;
                }
                var item = name.EndsWith(".framework", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".xcframework", StringComparison.OrdinalIgnoreCase) ? "NativeReference"
                    : name.EndsWith(".a", StringComparison.Ordinal) && rid == "browser-wasm" ? "NativeFileReference"
                    : name.EndsWith(".a", StringComparison.Ordinal) && Platforms.Names[rid] == "ios" ? "NativeReference"
                    : null;
                entries.Add(new(source, $"runtimes/{rid}/native/{name}", item, rid));
            }
        }
        entries.Add(new(shared["LICENSE.txt"], "LICENSE.txt", null, null));
        return entries;
    }

    static IEnumerable<string> Top(string output) =>
        Directory.EnumerateFileSystemEntries(output).Select(Path.GetFileName).OfType<string>()
            .Where(n => n is not (Checksums.File or Builder.Record)).Order(StringComparer.Ordinal);

    internal static string Targets(List<Entry> layout)
    {
        var text = new StringBuilder("<Project>\n  <!-- Generated by natives pack: hands .NET the native files it does not pick up from runtimes/ by itself. -->\n");
        foreach (var entry in layout.Where(e => e.Item is not null))
        {
            var path = $"$(MSBuildThisFileDirectory)../{entry.PackagePath}";
            var condition = entry.Item switch
            {
                "AndroidLibrary" or "TransformFile" => "'$(TargetPlatformIdentifier)' == 'android'",
                _ => $"'$(RuntimeIdentifier)' == '{entry.Rid}'",
            };
            var metadata = entry.Item switch
            {
                "NativeReference" when entry.PackagePath.EndsWith(".a", StringComparison.Ordinal) => " Kind=\"Static\" ForceLoad=\"true\"",
                "NativeReference" => " Kind=\"Framework\"",
                _ => entry.Metadata,
            };
            text.Append($"  <ItemGroup Condition=\"{SecurityElement.Escape(condition)}\">\n    <{entry.Item} Include=\"{SecurityElement.Escape(path)}\"{metadata} />\n  </ItemGroup>\n");
        }
        return text.Append("</Project>\n").ToString();
    }

    /// <summary>The pack items of a package's files and folders.</summary>
    internal static string Items(List<Entry> layout)
    {
        var items = new StringBuilder();
        foreach (var entry in layout)
        {
            if (Directory.Exists(entry.Source))
                items.Append($"    <None Include=\"{Esc(entry.Source)}/**\" Pack=\"true\" PackagePath=\"{Esc(entry.PackagePath)}/%(RecursiveDir)\" />\n");
            else
            {
                // NuGet reads a PackagePath without an extension as a folder and puts the file inside it under its own
                // name, so an executable with no extension is given its folder (its name is the source's).
                var name = entry.PackagePath[(entry.PackagePath.LastIndexOf('/') + 1)..];
                if (Path.GetExtension(name).Length == 0 && Path.GetFileName(entry.Source) != name)
                    throw new NativesException($"{entry.Source} would be packed as {entry.PackagePath}: a file without an extension keeps its own name.");
                var path = Path.GetExtension(name).Length == 0 ? entry.PackagePath[..^name.Length] : entry.PackagePath;
                items.Append($"    <None Include=\"{Esc(entry.Source)}\" Pack=\"true\" PackagePath=\"{Esc(path)}\" />\n");
            }
        }
        return items.ToString();
    }

    static string Project(Manifest manifest, string id, string family, string version, List<Entry> layout)
    {
        var u = manifest.Upstream;
        var items = Items(layout);
        return $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <PackageId>{Esc(id)}</PackageId>
                <Version>{Esc(version)}</Version>
                <Authors>MicroEngine</Authors>
                <Description>{Esc($"{manifest.Package.Description} {family} runtimes. Upstream {u.Version} ({u.Tag}, commit {u.Commit}), unmodified.")}</Description>
                <PackageLicenseExpression>{Esc(manifest.Package.License)}</PackageLicenseExpression>
                <RepositoryUrl>{Esc(u.Repository)}</RepositoryUrl>
                <IncludeBuildOutput>false</IncludeBuildOutput>
                <SuppressDependenciesWhenPacking>true</SuppressDependenciesWhenPacking>
                <NoWarn>$(NoWarn);NU5128;NU5100</NoWarn>
                <ImportDirectoryBuildProps>false</ImportDirectoryBuildProps>
                <EnableDefaultItems>false</EnableDefaultItems>
              </PropertyGroup>
              <ItemGroup>
            {items}    <None Include="{Esc(id)}.targets" Pack="true" PackagePath="buildTransitive/{Esc(id)}.targets" />
                <None Include="native.json" Pack="true" PackagePath="native.json" />
              </ItemGroup>
            </Project>

            """;
    }

    static string Esc(string s) => SecurityElement.Escape(s.Replace('\\', '/'))!;
}
