using System.Formats.Tar;
using System.IO.Compression;

namespace MicroEngine.Natives;

/// <summary>
/// Downloads into a content-addressed cache (the file's SHA-256 is its folder) and refuses any file whose hash is not
/// the pinned one; extracts zip (and aar/jar), tar.gz and disk images; reaches into archives inside archives ("a!/b").
/// </summary>
internal sealed class Fetcher(string work)
{
    static readonly HttpClient Http = CreateClient();

    static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("MicroEngine-natives");
        return client;
    }

    public string Download(Download download)
    {
        var uri = new Uri(download.Url);
        var dir = Path.Combine(work, "downloads", download.Sha256);
        var path = Path.Combine(dir, Path.GetFileName(uri.LocalPath));
        if (File.Exists(path) && Hashing.Sha256File(path) == download.Sha256) return path;
        Directory.CreateDirectory(dir);
        var temp = path + ".part";
        if (Shell.Verbose) Console.Error.WriteLine($"download {download.Url}");
        if (uri.IsFile) File.Copy(uri.LocalPath, temp, overwrite: true);
        else
        {
            using var response = Http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult();
            response.EnsureSuccessStatusCode();
            using var source = response.Content.ReadAsStream();
            using var target = File.Create(temp);
            source.CopyTo(target);
        }
        var actual = Hashing.Sha256File(temp);
        if (actual != download.Sha256)
        {
            File.Delete(temp);
            throw new NativesException($"{download.Url}: SHA-256 is {actual}, the manifest pins {download.Sha256}; nothing was kept.");
        }
        File.Move(temp, path, overwrite: true);
        return path;
    }

    /// <summary>
    /// Downloads a file whose hash is not pinned yet (a new upstream release being pinned) into the same cache and
    /// returns it with its SHA-256. Only `natives update` uses it; everything else downloads by pinned hash.
    /// </summary>
    public (string Path, string Sha256) DownloadUnpinned(string url)
    {
        var uri = new Uri(url);
        var temp = Path.Combine(work, "downloads", "unpinned-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.GetDirectoryName(temp)!);
        if (Shell.Verbose) Console.Error.WriteLine($"download {url}");
        if (uri.IsFile) File.Copy(uri.LocalPath, temp, overwrite: true);
        else
        {
            using var response = Http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult();
            if (!response.IsSuccessStatusCode) throw new NativesException($"{url}: {(int)response.StatusCode} {response.ReasonPhrase}.");
            using var source = response.Content.ReadAsStream();
            using var target = File.Create(temp);
            source.CopyTo(target);
        }
        var sha = Hashing.Sha256File(temp);
        var path = Path.Combine(work, "downloads", sha, Path.GetFileName(uri.LocalPath));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.Move(temp, path, overwrite: true);
        return (path, sha);
    }

    /// <summary>Extracts an archive once into work/extract/&lt;sha256&gt;; later calls reuse it.</summary>
    public string Extract(string archive)
    {
        var dest = Path.Combine(work, "extract", Hashing.Sha256File(archive));
        var done = Path.Combine(dest, ".complete");
        if (File.Exists(done)) return dest;
        if (Directory.Exists(dest)) Directory.Delete(dest, recursive: true);
        Directory.CreateDirectory(dest);
        var name = Path.GetFileName(archive).ToLowerInvariant();
        if (name.EndsWith(".zip") || name.EndsWith(".aar") || name.EndsWith(".jar"))
            ZipFile.ExtractToDirectory(archive, dest);
        else if (name.EndsWith(".tar.gz") || name.EndsWith(".tgz"))
        {
            using var file = File.OpenRead(archive);
            using var gzip = new GZipStream(file, CompressionMode.Decompress);
            TarFile.ExtractToDirectory(gzip, dest, overwriteFiles: false);
        }
        else if (name.EndsWith(".dmg")) ExtractDiskImage(archive, dest);
        else throw new NativesException($"{archive}: unknown archive type.");
        File.WriteAllText(done, "");
        return dest;
    }

    static void ExtractDiskImage(string image, string dest)
    {
        if (OperatingSystem.IsMacOS())
        {
            // Mounted under a root of its own, the image appears as a folder named after its volume: the layout 7-Zip
            // extracts (volume/...), so a manifest's paths are the same on every system.
            var root = Path.Combine(Path.GetTempPath(), "natives-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            Shell.Run("hdiutil", ["attach", "-readonly", "-nobrowse", "-mountroot", root, image], capture: true);
            var volumes = Directory.GetDirectories(root);
            try
            {
                Directory.CreateDirectory(dest);
                foreach (var volume in volumes) Shell.Run("cp", ["-R", volume, dest]);
            }
            finally { foreach (var volume in volumes) Shell.Run("hdiutil", ["detach", volume], capture: true); }
            return;
        }
        var sevenZip = Tools.SevenZip() ?? throw new NativesException($"{image}: a disk image needs macOS (hdiutil) or 7-Zip.");
        Shell.Run(sevenZip, ["x", "-y", "-bso0", "-bsp0", $"-o{dest}", image]);
    }

    /// <summary>
    /// The file or folder a manifest path names inside an extracted archive. Each "!/" opens the archive named before it
    /// and continues inside it.
    /// </summary>
    public string Resolve(string extracted, string path)
    {
        var parts = path.Split("!/");
        var current = Path.Combine(extracted, parts[0]);
        for (var i = 1; i < parts.Length; i++)
        {
            if (!File.Exists(current)) throw new NativesException($"'{path}': {parts[i - 1]} is not in the archive.");
            current = Path.Combine(Extract(current), parts[i]);
        }
        if (!File.Exists(current) && !Directory.Exists(current)) throw new NativesException($"'{path}' is not in the archive.");
        return current;
    }

    public static void Copy(string source, string dest)
    {
        if (File.Exists(source))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            File.Copy(source, dest, overwrite: true);
            return;
        }
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
            Copy(file, Path.Combine(dest, Path.GetRelativePath(source, file)));
    }
}
