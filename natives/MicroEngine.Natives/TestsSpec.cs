namespace MicroEngine.Natives;

/// <summary>
/// What a library's validation runs besides the checks every library gets (NATIVES-1 §6.5): calls into the loaded
/// binary with the values they must return, and the library's own test suite.
/// </summary>
internal sealed record TestsSpec
{
    /// <summary>C# expressions that call the library through its bindings, each with the value it must give.</summary>
    public List<SmokeCall> Smoke { get; init; } = [];
    /// <summary>The library's own tests, built from the pinned sources and run where the toolchain can run them.</summary>
    public SuiteSpec? Suite { get; init; }

    public void Validate(List<string> errors, Manifest manifest)
    {
        foreach (var call in Smoke)
        {
            if (string.IsNullOrWhiteSpace(call.CSharp)) errors.Add("tests.smoke: every call needs its cSharp expression.");
            foreach (var rid in call.Runtimes ?? [])
                if (!manifest.Runtimes.ContainsKey(rid)) errors.Add($"tests.smoke: {manifest.Name} has no runtime {rid}.");
        }
        if (Suite is not { } suite) return;
        // A library none of whose runtimes is built in the Linux container runs its suite nowhere: every runtime is
        // in notRun with its reason, and there is no command.
        if (suite.Runtimes.Count > 0 && suite.Command.Count == 0) errors.Add("tests.suite.command is empty.");
        if (suite.Runtimes.Count == 0 && suite.Command.Count > 0)
            errors.Add("tests.suite.command is given but tests.suite.runtimes is empty: list the runtimes it runs on.");
        foreach (var rid in suite.Runtimes)
        {
            if (!manifest.Runtimes.TryGetValue(rid, out var entry)) errors.Add($"tests.suite.runtimes: {manifest.Name} has no runtime {rid}.");
            else if (entry.Build?.Toolchain != "linux-container")
                errors.Add($"tests.suite.runtimes: {rid} is not built in the Linux container, the only toolchain whose programs the driver runs.");
        }
        foreach (var (rid, reason) in suite.NotRun)
        {
            if (!manifest.Runtimes.ContainsKey(rid)) errors.Add($"tests.suite.notRun: {manifest.Name} has no runtime {rid}.");
            if (string.IsNullOrWhiteSpace(reason)) errors.Add($"tests.suite.notRun: {rid} has no reason.");
            if (suite.Runtimes.Contains(rid)) errors.Add($"tests.suite: {rid} is both run and not run.");
        }
        foreach (var rid in manifest.Runtimes.Keys.Where(r => !suite.Runtimes.Contains(r) && !suite.NotRun.ContainsKey(r)))
            errors.Add($"tests.suite: {rid} is neither in runtimes nor in notRun with its reason.");
    }
}

/// <summary>One call: a C# expression (integer, bool or enum) and the value it must give; on every runtime unless listed.</summary>
internal sealed record SmokeCall
{
    public required string CSharp { get; init; }
    public required long Value { get; init; }
    public List<string>? Runtimes { get; init; }
    public string? Note { get; init; }

    public bool AppliesTo(string rid) => Runtimes is null || Runtimes.Contains(rid);
}

/// <summary>
/// The library's own tests: the runtime's recipe built again with <see cref="Options"/> (its tests switched on), then
/// <see cref="Command"/> run in the build tree, in the same toolchain, with <see cref="Environment"/>.
/// </summary>
internal sealed record SuiteSpec
{
    /// <summary>The runtimes the suite runs on; empty when every runtime is in <see cref="NotRun"/>.</summary>
    public List<string> Runtimes { get; init; } = [];
    /// <summary>The runtimes whose tests do not run here, each with why (every runtime is in one list or the other).</summary>
    public Dictionary<string, string> NotRun { get; init; } = [];
    public Dictionary<string, string> Options { get; init; } = [];
    public List<string> Command { get; init; } = [];
    public Dictionary<string, string> Environment { get; init; } = [];
}
