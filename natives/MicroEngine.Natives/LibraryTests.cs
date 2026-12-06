using System.Text.RegularExpressions;

namespace MicroEngine.Natives;

/// <summary>The library's own tests on one runtime (tests.suite), or the reason they do not run there.</summary>
internal sealed class LibraryTests(Manifest manifest, Builder builder)
{
    public (List<string>, string) Run(string rid)
    {
        var suite = manifest.Tests?.Suite ?? throw new NativesException($"{manifest.Name} declares no tests (tests.suite).");
        if (suite.NotRun.TryGetValue(rid, out var reason)) return ([], $"not run on {rid}: {reason}");
        var log = builder.RunSuite(rid, suite);
        var summary = Regex.Matches(log, @"^.*tests passed.*$", RegexOptions.Multiline).Select(m => m.Value.Trim()).LastOrDefault();
        return ([], $"{string.Join(' ', suite.Command)}: {summary ?? "passed"}");
    }
}
