using System.Reflection;
using System.Runtime.Loader;
using MicroEngine.Shaders;

namespace MicroEngine.Cli;

/// <summary>
/// Where `microengine shaders` finds shader graphs: <c>*.shadergraph.json</c> files in the game's <c>Shaders</c> folder,
/// and the graphs a game declares in C# as public static fields or properties of type <see cref="ShaderGraph"/> on its
/// public types. A game's graphs are read by loading its built assembly into a context of its own that resolves the
/// game's dependencies from its <c>.deps.json</c>, running only those members, and passing each graph through its file
/// format, so the game's copy of <c>MicroEngine.Shaders</c> may be another version than the tool's.
/// </summary>
public static class ShaderGraphSources
{
    private const string GraphType = "MicroEngine.Shaders.ShaderGraph";
    private const string FormatType = "MicroEngine.Shaders.ShaderGraphFormat";

    /// <summary>The graph files directly in <paramref name="folder"/>, in name order; none when it does not exist.</summary>
    /// <exception cref="CliException">A file that is not a shader graph of a format this tool reads.</exception>
    public static IReadOnlyList<(ShaderGraph Graph, string Origin)> ReadFolder(string folder)
    {
        if (!Directory.Exists(folder)) return [];
        var found = new List<(ShaderGraph, string)>();
        foreach (string file in Directory.GetFiles(folder, "*" + ShaderGraphFormat.FileExtension).Order(StringComparer.Ordinal))
        {
            var read = ShaderGraphFormat.Read(File.ReadAllText(file));
            if (!read.Succeeded) throw new CliException($"{Path.GetFileName(file)}: {read.Error}", 2);
            found.Add((read.Graph!, Path.GetFileName(file)));
        }
        return found;
    }

    /// <summary>
    /// The graphs the game assembly at <paramref name="assemblyPath"/> declares: the values of its public static fields
    /// and properties of type <see cref="ShaderGraph"/>, in metadata order, named as <c>Type.Member</c> for messages.
    /// </summary>
    /// <exception cref="CliException">The assembly is missing, or a member throws (a builder graph with errors throws its diagnostics).</exception>
    public static IReadOnlyList<(ShaderGraph Graph, string Origin)> ReadAssembly(string assemblyPath)
    {
        assemblyPath = Path.GetFullPath(assemblyPath);
        if (!File.Exists(assemblyPath)) throw new CliException($"no assembly {assemblyPath}: build the game first.", 2);
        var context = new GameContext(assemblyPath);
        try
        {
            var assembly = context.LoadFromAssemblyPath(assemblyPath);
            var found = new List<(ShaderGraph, string)>();
            foreach (var type in ExportedTypes(assembly))
            {
                if (type.ContainsGenericParameters) continue;
                const BindingFlags flags = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;
                var members = type.GetFields(flags).Where(f => f.FieldType.FullName == GraphType).Select(f => (f.Name, Get: (Func<object?>)(() => f.GetValue(null))))
                    .Concat(type.GetProperties(flags).Where(p => p.PropertyType.FullName == GraphType && p.GetMethod is { IsPublic: true } && p.GetIndexParameters().Length == 0)
                        .Select(p => (p.Name, Get: (Func<object?>)(() => p.GetValue(null)))));
                foreach (var (name, get) in members)
                {
                    string origin = $"{type.FullName}.{name}";
                    object? graph;
                    try { graph = get(); }
                    catch (TargetInvocationException e) { throw new CliException($"{origin}: {e.InnerException?.Message ?? e.Message}", 1); }
                    catch (TypeInitializationException e) { throw new CliException($"{origin}: {(e.InnerException ?? e).Message}", 1); }
                    if (graph is null) throw new CliException($"{origin} is null when the tool reads it: give it its graph where it is declared.", 1);
                    found.Add((Copy(graph, origin), origin));
                }
            }
            return found;
        }
        finally { context.Unload(); }
    }

    /// <summary>The graph a game built, as the tool's own model: written by the game's copy of the format, read by the tool's.</summary>
    private static ShaderGraph Copy(object graph, string origin)
    {
        var write = graph.GetType().Assembly.GetType(FormatType)?.GetMethod("Write", [graph.GetType()])
            ?? throw new CliException($"{origin}: the game's MicroEngine.Shaders has no ShaderGraphFormat.Write; update the game's MicroEngine package.", 1);
        string json = (string)write.Invoke(null, [graph])!;
        var read = ShaderGraphFormat.Read(json);
        return read.Succeeded ? read.Graph! : throw new CliException($"{origin}: {read.Error} (the game's MicroEngine package is newer than this tool: update the tool).", 1);
    }

    private static Type[] ExportedTypes(Assembly assembly)
    {
        try { return assembly.GetExportedTypes(); }
        catch (ReflectionTypeLoadException e) { return [.. e.Types.Where(t => t is { IsPublic: true })!]; }
    }

    /// <summary>A collectible context that loads the game's dependencies from its build output.</summary>
    private sealed class GameContext(string assemblyPath) : AssemblyLoadContext("microengine-shader-graphs", isCollectible: true)
    {
        private readonly AssemblyDependencyResolver _resolver = new(assemblyPath);
        private readonly string _directory = Path.GetDirectoryName(assemblyPath)!;

        protected override Assembly? Load(AssemblyName name)
        {
            string? path = _resolver.ResolveAssemblyToPath(name);
            if (path is null)
            {
                string local = Path.Combine(_directory, name.Name + ".dll");
                if (File.Exists(local)) path = local;
            }
            return path is null ? null : LoadFromAssemblyPath(path);
        }

        protected override IntPtr LoadUnmanagedDll(string unmanagedDllName) =>
            _resolver.ResolveUnmanagedDllToPath(unmanagedDllName) is { } path ? LoadUnmanagedDllFromPath(path) : IntPtr.Zero;
    }
}
