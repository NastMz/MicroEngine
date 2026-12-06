using System.Text.RegularExpressions;

namespace MicroEngine.Natives;

/// <summary>
/// Upstream tags newer than the pin that the manifest's update policy accepts. Read with git ls-remote, so it works for
/// any Git host without an API token. Numeric groups of the policy's pattern are compared in order.
/// </summary>
internal static class Outdated
{
    public static List<string> Newer(Manifest manifest, IEnumerable<string> tags)
    {
        if (manifest.Upstream.Updates is not { } policy) return [];
        var regex = new Regex(policy.TagPattern);
        var current = Numbers(regex, manifest.Upstream.Tag)!;
        return tags.Select(t => (Tag: t, Numbers: Numbers(regex, t)))
            .Where(t => t.Numbers is not null && Compare(t.Numbers, current) > 0)
            .OrderByDescending(t => t.Numbers!, Comparer<long[]>.Create(Compare))
            .Select(t => t.Tag)
            .ToList();
    }

    public static IEnumerable<string> RemoteTags(string repository) =>
        Shell.Run("git", ["ls-remote", "--tags", "--refs", repository], capture: true)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.Split('\t')[^1].Trim())
            .Where(r => r.StartsWith("refs/tags/", StringComparison.Ordinal))
            .Select(r => r["refs/tags/".Length..]);

    static long[]? Numbers(Regex regex, string tag)
    {
        var match = regex.Match(tag);
        if (!match.Success) return null;
        return match.Groups.Cast<Group>().Skip(1).Where(g => g.Success && long.TryParse(g.Value, out _)).Select(g => long.Parse(g.Value)).ToArray();
    }

    static int Compare(long[] a, long[] b)
    {
        for (var i = 0; i < Math.Min(a.Length, b.Length); i++)
            if (a[i] != b[i]) return a[i].CompareTo(b[i]);
        return a.Length.CompareTo(b.Length);
    }
}
