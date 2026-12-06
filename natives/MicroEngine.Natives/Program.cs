using System.Text.Json;
using MicroEngine.Natives;

const string Usage = """
    natives: acquire, build, key and pack the native libraries described by natives/<library>/native.json.

      natives check [library...]            validate manifests (all when none is named)
      natives list [library...] [--json]    runtimes with their family, kind, toolchain and CI runner
      natives fetch <library>               download and verify every pinned archive of a library
      natives build <library> [rid...]      make artifacts/natives/<library>/<rid> (all runtimes when none is named);
                                            official artifacts are extracted, the rest built; --force rebuilds
      natives key <library> <rid>           the cache key of a runtime (every input of its bytes)
      natives verify <library> [rid...] [--gates G,...]
                                            the validation gates on made runtimes (natives/README.md): files (their
                                            SHA256SUMS and current key) and exports (the binary against the imports)
                                            by default; layout and smoke (a program run on the runtime: browser under
                                            Node, browser-page in a browser) and tests (the library's own) when named;
                                            a named gate that cannot run here fails
      natives pack <library> [--family F] [--version V] [--out DIR] [--partial]
                                            one NuGet package per platform family from the made runtimes
                                            (--partial: only the runtimes made here, for local work)
      natives outdated [library...]         upstream tags newer than the pin that the update policy accepts
      natives generate <library> [--check]  generate natives/<library>/bindings (C# and coverage.md) from the headers;
                                            --check fails when the committed files differ; both fail the coverage gate
      natives values <library>              compare the ported macros and inline functions with what C computes

    Work folder: $MICROENGINE_NATIVES_WORK, default ~/.microengine/natives-work. Output: artifacts/natives.
    """;

try
{
    if (args.Length == 0 || args[0] is "-h" or "--help" or "help") { Console.WriteLine(Usage); return args.Length == 0 ? 1 : 0; }
    var command = args[0];
    var rest = args.Skip(1).ToList();
    var json = Flag(rest, "--json");
    var check = Flag(rest, "--check");
    var force = Flag(rest, "--force");
    var partial = Flag(rest, "--partial");
    var family = Option(rest, "--family");
    var version = Option(rest, "--version");
    var outDir = Option(rest, "--out");
    var gates = Option(rest, "--gates");
    if (rest.FirstOrDefault(a => a.StartsWith("--", StringComparison.Ordinal)) is { } unknown) throw new NativesException($"unknown option {unknown}.");
    var work = Repository.Work();
    switch (command)
    {
        case "check":
            foreach (var manifest in Libraries(rest)) Console.WriteLine($"{manifest.Name}: ok ({manifest.Upstream.Version}, {manifest.Runtimes.Count} runtimes)");
            Toolchains.Load();
            return 0;
        case "list":
        {
            var toolchains = Toolchains.Load();
            var rows = Libraries(rest).SelectMany(m => m.Runtimes.Select(r => new
            {
                library = m.Name,
                rid = r.Key,
                family = Rids.Families[r.Key],
                kind = r.Value.Official is not null ? "official" : "build",
                toolchain = r.Value.Build?.Toolchain,
                runner = toolchains.Runner(r.Value),
            })).ToList();
            if (json) Console.WriteLine(JsonSerializer.Serialize(rows));
            else foreach (var r in rows) Console.WriteLine($"{r.library} {r.rid} {r.family} {r.kind}{(r.toolchain is null ? "" : " " + r.toolchain)} {r.runner}");
            return 0;
        }
        case "fetch":
        {
            var manifest = One(rest);
            var fetcher = new Fetcher(work);
            Console.WriteLine(fetcher.Download(manifest.Upstream.Source));
            foreach (var official in manifest.Runtimes.Values.Select(r => r.Official).OfType<OfficialArtifact>().DistinctBy(o => o.Sha256))
                Console.WriteLine(fetcher.Download(official));
            return 0;
        }
        case "build":
        {
            var manifest = Manifest.Find(Required(rest, "library"));
            var builder = new Builder(manifest, Toolchains.Load(), new Fetcher(work), work);
            foreach (var rid in rest.Count > 1 ? rest.Skip(1) : manifest.Runtimes.Keys) Console.WriteLine(builder.Make(rid, force));
            return 0;
        }
        case "key":
        {
            if (rest.Count != 2) throw new NativesException("usage: natives key <library> <rid>");
            var manifest = Manifest.Find(rest[0]);
            Console.WriteLine(new Builder(manifest, Toolchains.Load(), new Fetcher(work), work).Key(rest[1]));
            return 0;
        }
        case "verify":
        {
            var manifest = Manifest.Find(Required(rest, "library"));
            var builder = new Builder(manifest, Toolchains.Load(), new Fetcher(work), work);
            var verifier = new Verifier(manifest, Toolchains.Load(), builder, work);
            var failed = 0;
            foreach (var rid in rest.Count > 1 ? rest.Skip(1) : manifest.Runtimes.Keys)
                failed += verifier.Run(rid, Verifier.Parse(gates));
            return failed == 0 ? 0 : 1;
        }
        case "pack":
        {
            var manifest = One(rest);
            version ??= SdkVersion();
            outDir = Path.GetFullPath(outDir ?? Repository.Packages());
            foreach (var f in family is null ? Packer.Families(manifest) : [family])
                Console.WriteLine(Packer.Pack(manifest, f, version, outDir, work, partial) ?? $"{manifest.Package.Id}.{f}: no runtime made here (--partial)");
            return 0;
        }
        case "generate":
        {
            var manifest = One(rest);
            var generator = new Generator(manifest, Toolchains.Load(), new Builder(manifest, Toolchains.Load(), new Fetcher(work), work), work);
            var (files, coverage) = generator.Generate();
            var differences = Generator.Compare(generator.Folder, files);
            if (check)
            {
                foreach (var d in differences) Console.Error.WriteLine($"differs from the headers: {d}");
                if (differences.Count > 0) Console.Error.WriteLine($"The committed bindings are not what the headers generate: run `natives generate {manifest.Name}` and commit the result.");
            }
            else Generator.Write(generator.Folder, files);
            Console.WriteLine($"{manifest.Name}: {coverage.Declared} declarations, {coverage.Bound} bound, {coverage.Ported.Count} ported, {coverage.NotBound.Count} not bound with a reason.");
            foreach (var problem in coverage.Problems) Console.Error.WriteLine($"coverage: {problem}");
            return coverage.Problems.Count > 0 || check && differences.Count > 0 ? 1 : 0;
        }
        case "values":
        {
            var manifest = One(rest);
            var toolchains = Toolchains.Load();
            var builder = new Builder(manifest, toolchains, new Fetcher(work), work);
            var failures = new ValueChecker(manifest, toolchains, builder, new Generator(manifest, toolchains, builder, work), work).Run();
            foreach (var f in failures) Console.Error.WriteLine(f);
            Console.WriteLine($"{manifest.Name}: {manifest.Bindings?.Checks.Count ?? 0} values, {failures.Count} differ.");
            return failures.Count == 0 ? 0 : 1;
        }
        case "outdated":
            foreach (var manifest in Libraries(rest))
            {
                var newer = Outdated.Newer(manifest, Outdated.RemoteTags(manifest.Upstream.Repository));
                Console.WriteLine(manifest.Upstream.Updates is null ? $"{manifest.Name}: no update policy"
                    : newer.Count == 0 ? $"{manifest.Name}: {manifest.Upstream.Tag} is current"
                    : $"{manifest.Name}: {manifest.Upstream.Tag} -> {string.Join(", ", newer)}");
            }
            return 0;
        default:
            throw new NativesException($"unknown command {command}.\n\n{Usage}");
    }
}
catch (NativesException e)
{
    Console.Error.WriteLine($"error: {e.Message}");
    return 2;
}

static bool Flag(List<string> args, string name) => args.Remove(name);

static string? Option(List<string> args, string name)
{
    var i = args.IndexOf(name);
    if (i < 0) return null;
    if (i + 1 >= args.Count) throw new NativesException($"{name} needs a value.");
    var value = args[i + 1];
    args.RemoveRange(i, 2);
    return value;
}

static string Required(List<string> args, string what) => args.Count > 0 ? args[0] : throw new NativesException($"name a {what}.");

static Manifest One(List<string> args) => args.Count == 1 ? Manifest.Find(args[0]) : throw new NativesException("name one library.");

static IEnumerable<Manifest> Libraries(List<string> names) =>
    names.Count > 0
        ? names.Select(Manifest.Find).ToList()
        : Directory.GetDirectories(Repository.NativesRoot()).Where(d => File.Exists(Path.Combine(d, "native.json")))
            .Order(StringComparer.Ordinal).Select(Manifest.Load).ToList();

static string SdkVersion()
{
    var props = File.ReadAllText(Path.Combine(Repository.Root(), "Directory.Build.props"));
    var match = System.Text.RegularExpressions.Regex.Match(props, "<MicroEngineVersion>([^<]+)</MicroEngineVersion>");
    return match.Success ? match.Groups[1].Value : throw new NativesException("no MicroEngineVersion in Directory.Build.props; pass --version.");
}
