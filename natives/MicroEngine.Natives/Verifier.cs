namespace MicroEngine.Natives;

/// <summary>
/// The validation gates of one made runtime (NATIVES-1 §6.5, ADR 0084), the same locally, in pull requests and in
/// releases. Each prints one line with its result; a gate fails the command when it finds a problem, and a gate named
/// with --gates that cannot run on this machine fails too, so nothing asked for passes unrun.
/// </summary>
internal sealed class Verifier(Manifest manifest, Toolchains toolchains, Builder builder, string work)
{
    /// <summary>The gates, in the order they run.</summary>
    public static readonly string[] All = ["files", "exports", "layout", "smoke", "browser-page", "tests"];

    /// <summary>What runs when no gate is named: the gates that read files and run nothing.</summary>
    public static readonly string[] Default = ["files", "exports"];

    public static List<string> Parse(string? gates)
    {
        if (gates is null) return [.. Default];
        var named = gates.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        foreach (var g in named.Where(g => !All.Contains(g)))
            throw new NativesException($"unknown gate {g} (gates: {string.Join(", ", All)}).");
        return [.. All.Where(named.Contains)];
    }

    /// <summary>Runs the gates on one runtime; the number of gates that failed.</summary>
    public int Run(string rid, List<string> gates)
    {
        manifest.Runtime(rid);
        var output = Repository.Output(manifest.Name, rid);
        var failed = 0;
        // One run of the program serves the layout and smoke gates, whether it succeeded or not.
        var probe = new Lazy<Probe.Result>(() => Probe(rid, output, browser: false), LazyThreadSafetyMode.PublicationOnly);
        NativesException? probeError = null;
        Probe.Result Ran()
        {
            if (probeError is not null) throw probeError;
            try { return probe.Value; }
            catch (NativesException e) { probeError = e; throw; }
        }
        foreach (var gate in gates)
        {
            List<string> problems;
            string summary;
            try
            {
                (problems, summary) = gate switch
                {
                    // A library without bindings (a compiler the tool runs as a program) has no C# to compare or call.
                    "layout" or "smoke" or "browser-page" when manifest.Bindings is null => ([], "no bindings"),
                    "files" => Files(rid, output),
                    "exports" => ExportsGate(rid, output),
                    "layout" => Ran().Layout(toolchains, manifest, builder, work),
                    "smoke" => Ran().Smoke(),
                    "browser-page" => Probe(rid, output, browser: true).Smoke(),
                    "tests" => new LibraryTests(manifest, builder).Run(rid),
                    _ => throw new NativesException($"unknown gate {gate}."),
                };
            }
            catch (NativesException e)
            {
                (problems, summary) = ([e.Message], "could not run");
            }
            Console.WriteLine($"{manifest.Name} {rid} {gate}: {(problems.Count == 0 ? "ok" : "FAILED")} ({summary})");
            foreach (var p in problems) Console.WriteLine($"  {p}");
            if (problems.Count > 0) failed++;
        }
        return failed;
    }

    (List<string>, string) Files(string rid, string output)
    {
        var problems = Checksums.Verify(output);
        if (problems.Count > 0) return ([$"changed or missing: {string.Join(", ", problems)}"], "SHA256SUMS");
        return Builder.IsCurrent(output, builder.Key(rid)) ? ([], "SHA256SUMS and key") : (["stale: the key changed; run `natives build`."], "key");
    }

    (List<string>, string) ExportsGate(string rid, string output)
    {
        if (manifest.Bindings is null) return ([], "no bindings");
        var (problems, report) = Exports.Check(manifest, rid, output);
        return (problems, string.Join("; ", report));
    }

    Probe.Result Probe(string rid, string output, bool browser) =>
        new Probe(manifest, toolchains, work).Run(rid, output, browser);
}
