using System.Diagnostics;
using System.Text;
using MicroEngine.Graphics.Devices;
using MicroEngine.Native.SpirvCross;
using static MicroEngine.Native.SpirvCross.SpirvCross;

namespace MicroEngine.Cli;

/// <summary>
/// `microengine shaders`: compiles HLSL ahead of time into the <see cref="CompiledShader"/> files games ship. One HLSL
/// source per stage (<c>name.vert.hlsl</c>, <c>name.frag.hlsl</c>, entry point <c>main</c>, shader model 6.0, SDL_GPU's
/// register spaces) becomes <c>name.vert.shader</c> with DXIL and SPIR-V from DXC, MSL and GLSL ES 3.00 (WebGL 2,
/// <see cref="ShaderFormat.GlslEs"/>) from SPIRV-Cross, plus the
/// resource counts and the parameter names, places and sizes SPIRV-Cross reflects. DXC comes from the Microsoft.Direct3D.DXC package, which carries Windows
/// binaries only, so compiling needs Windows; the files it writes load on every platform.
/// </summary>
public static class Shaders
{
    /// <summary>What compiling one folder did.</summary>
    /// <param name="Written">Files written (or, with check, files that would change).</param>
    /// <param name="Unchanged">Files whose bytes were already identical.</param>
    public readonly record struct BuildResult(IReadOnlyList<string> Written, IReadOnlyList<string> Unchanged);

    /// <summary>The DXC version the tool runs, e.g. "dxcompiler.dll: 1.8 - 1.8.2505.32".</summary>
    public static string DxcVersion => Dxc("--version").Trim();

    /// <summary>
    /// Compiles every <c>*.vert.hlsl</c> and <c>*.frag.hlsl</c> directly in <paramref name="source"/>, every shader graph
    /// file (<c>*.shadergraph.json</c>) there, and the graphs the game assembly <paramref name="assembly"/> declares
    /// (<see cref="ShaderGraphSources.ReadAssembly"/>), into <paramref name="output"/>: <c>name.frag.shader</c> for a
    /// graph named <c>name</c>. With <paramref name="check"/> nothing is written and <see cref="BuildResult.Written"/>
    /// lists the files that are missing or differ.
    /// </summary>
    /// <exception cref="CliException">Not on Windows x64, nothing to compile, a graph with errors (its diagnostics), two sources of one file, or a compilation error (the message is DXC's).</exception>
    public static BuildResult Compile(string source, string output, bool check, string? assembly = null)
    {
        RequireHost();
        var files = Directory.Exists(source) ? Directory.GetFiles(source, "*.hlsl").Where(f => StageOf(f) is not null).Order(StringComparer.Ordinal).ToList() : [];
        var graphs = ShaderGraphSources.ReadFolder(source).Concat(assembly is null ? [] : ShaderGraphSources.ReadAssembly(assembly)).ToList();
        if (files.Count == 0 && graphs.Count == 0)
            throw new CliException(Directory.Exists(source) || assembly is not null
                ? $"nothing to compile: no *.vert.hlsl, *.frag.hlsl or *{(global::MicroEngine.Shaders.ShaderGraphFormat.FileExtension)} file in {source}{(assembly is null ? "" : ", and no public static ShaderGraph in " + Path.GetFileName(assembly))}."
                : $"no shader folder {source}.", 2);
        var origins = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in files) origins[Path.GetFileNameWithoutExtension(file) + CompiledShader.FileExtension] = Path.GetFileName(file);
        foreach (var (graph, origin) in graphs)
        {
            var errors = graph.Validate().Where(d => d.IsError).ToList();
            if (errors.Count > 0)
                throw new CliException($"{origin}: the shader graph '{graph.Name}' has {errors.Count} error(s):\n" + string.Join("\n", errors.Select(e => "  " + e)), 1);
            string name = Path.GetFileNameWithoutExtension(global::MicroEngine.Shaders.ShaderGraphHlsl.FileName(graph)) + CompiledShader.FileExtension;
            if (!origins.TryAdd(name, origin))
                throw new CliException($"{origin} and {origins[name]} both compile to {name}: give one of them another name.", 2);
        }
        var written = new List<string>();
        var unchanged = new List<string>();
        if (!check) Directory.CreateDirectory(output);
        void Store(string fileName, CompiledShader shader)
        {
            string target = Path.Combine(output, fileName);
            byte[] bytes = shader.ToBytes();
            if (Same(target, bytes)) { unchanged.Add(target); return; }
            if (!check) File.WriteAllBytes(target, bytes);
            written.Add(target);
        }
        foreach (var file in files) Store(Path.GetFileNameWithoutExtension(file) + CompiledShader.FileExtension, CompileFile(file));
        foreach (var (graph, _) in graphs) Store(Path.GetFileNameWithoutExtension(global::MicroEngine.Shaders.ShaderGraphHlsl.FileName(graph)) + CompiledShader.FileExtension, CompileGraph(graph));
        return new BuildResult(written, unchanged);
    }

    /// <summary>
    /// Compiles a shader graph: its HLSL (<see cref="global::MicroEngine.Shaders.ShaderGraphHlsl.Generate"/>) written to a scratch folder
    /// under the graph's file name, then compiled as <see cref="CompileFile"/> compiles a file of the game's.
    /// </summary>
    /// <exception cref="global::MicroEngine.Shaders.ShaderGraphException">The graph has errors.</exception>
    public static CompiledShader CompileGraph(global::MicroEngine.Shaders.ShaderGraph graph)
    {
        ArgumentNullException.ThrowIfNull(graph);
        string hlsl = global::MicroEngine.Shaders.ShaderGraphHlsl.Generate(graph);
        string scratch = Path.Combine(Path.GetTempPath(), "microengine-graph-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(scratch);
        try
        {
            string file = Path.Combine(scratch, global::MicroEngine.Shaders.ShaderGraphHlsl.FileName(graph));
            File.WriteAllText(file, hlsl);
            return CompileFile(file);
        }
        finally { Directory.Delete(scratch, recursive: true); }
    }

    /// <summary>Stops on a machine the tool cannot compile shaders on, saying why.</summary>
    private static void RequireHost()
    {
        if (!OperatingSystem.IsWindows())
            throw new CliException("compiling shaders needs Windows: DXC comes from the Microsoft.Direct3D.DXC package, which carries Windows binaries only. Compile on Windows and commit the .shader files; games load them on every platform.", 3);
        // The tool carries SPIRV-Cross for win-x64 only (natives/spirv-cross, issue #279).
        if (System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture != System.Runtime.InteropServices.Architecture.X64)
            throw new CliException("compiling shaders needs 64-bit x64 Windows: the tool carries SPIRV-Cross for win-x64 only. Compile on an x64 Windows machine and commit the .shader files; games load them on every platform.", 3);
    }

    /// <summary>Compiles one HLSL file (its name ends in <c>.vert.hlsl</c> or <c>.frag.hlsl</c>).</summary>
    public static CompiledShader CompileFile(string file)
    {
        var stage = StageOf(file) ?? throw new CliException($"{Path.GetFileName(file)}: a shader's name ends in .vert.hlsl or .frag.hlsl.", 2);
        string profile = stage == ShaderStage.Vertex ? "vs_6_0" : "ps_6_0";
        string scratch = Path.Combine(Path.GetTempPath(), "microengine-shaders-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(scratch);
        try
        {
            string dxil = Path.Combine(scratch, "out.dxil"), spirv = Path.Combine(scratch, "out.spv");
            // The source is passed by its file name from its own folder, so no machine path ends up in the output.
            string directory = Path.GetDirectoryName(Path.GetFullPath(file))!, name = Path.GetFileName(file);
            Dxc($"-T {profile} -E main -Qstrip_debug -Fo \"{dxil}\" \"{name}\"", directory);
            Dxc($"-T {profile} -E main -spirv -fspv-target-env=vulkan1.0 -fvk-use-dx-layout -Fo \"{spirv}\" \"{name}\"", directory);
            var spirvBytes = File.ReadAllBytes(spirv);
            var (msl, resources, reflection) = CrossCompile(spirvBytes);
            var code = new Dictionary<ShaderFormat, ShaderCode>
            {
                [ShaderFormat.Dxil] = new(File.ReadAllBytes(dxil), "main"),
                [ShaderFormat.SpirV] = new(spirvBytes, "main"),
                [ShaderFormat.Msl] = new(Encoding.UTF8.GetBytes(msl), "main0"),
                [ShaderFormat.GlslEs] = new(Encoding.UTF8.GetBytes(GlslEs(spirvBytes, stage)), "main"),
            };
            return new CompiledShader(stage, resources, code, name, reflection);
        }
        finally { Directory.Delete(scratch, recursive: true); }
    }

    /// <summary>
    /// Whether <paramref name="file"/> holds this compilation: compared through its parsed content, so a checkout that
    /// changed the JSON's line endings (Git's autocrlf) still counts as up to date.
    /// </summary>
    private static bool Same(string file, byte[] compiled)
    {
        if (!File.Exists(file)) return false;
        try { return CompiledShader.Parse(File.ReadAllBytes(file)).ToBytes().AsSpan().SequenceEqual(compiled); }
        catch (InvalidDataException) { return false; }
    }

    private static ShaderStage? StageOf(string file) => Path.GetFileName(file) switch
    {
        var n when n.EndsWith(".vert.hlsl", StringComparison.OrdinalIgnoreCase) => ShaderStage.Vertex,
        var n when n.EndsWith(".frag.hlsl", StringComparison.OrdinalIgnoreCase) => ShaderStage.Fragment,
        _ => null,
    };

    /// <summary>The Microsoft.Direct3D.DXC version the tool uses (DXC 1.8, May 2025).</summary>
    public const string DxcPackageVersion = "1.8.2505.32";

    private static string? _dxc;

    /// <summary>
    /// Where dxc.exe is: <c>MICROENGINE_DXC</c> when set, otherwise the Microsoft.Direct3D.DXC package of
    /// <see cref="DxcPackageVersion"/> in the NuGet packages folder, restored there first (by <c>dotnet restore</c> of a
    /// throwaway project) when it is missing. The tool never ships DXC itself.
    /// </summary>
    public static string LocateDxc()
    {
        if (_dxc is not null) return _dxc;
        if (Environment.GetEnvironmentVariable("MICROENGINE_DXC") is { Length: > 0 } custom)
            return _dxc = File.Exists(custom) ? custom : throw new CliException($"MICROENGINE_DXC names {custom}, which does not exist.", 3);
        string arch = System.Runtime.InteropServices.RuntimeInformation.OSArchitecture == System.Runtime.InteropServices.Architecture.Arm64 ? "arm64" : "x64";
        string packages = NuGetPackagesFolder();
        string exe = Path.Combine(packages, "microsoft.direct3d.dxc", DxcPackageVersion, "build", "native", "bin", arch, "dxc.exe");
        if (!File.Exists(exe))
        {
            Console.WriteLine($"Restoring Microsoft.Direct3D.DXC {DxcPackageVersion} (Microsoft's shader compiler, under its own licence terms) into {packages}...");
            string scratch = Path.Combine(Path.GetTempPath(), "microengine-dxc-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(scratch);
            try
            {
                File.WriteAllText(Path.Combine(scratch, "Dxc.csproj"), $"""
                    <Project Sdk="Microsoft.NET.Sdk">
                      <PropertyGroup><TargetFramework>netstandard2.0</TargetFramework></PropertyGroup>
                      <ItemGroup><PackageReference Include="Microsoft.Direct3D.DXC" Version="[{DxcPackageVersion}]" ExcludeAssets="all" /></ItemGroup>
                    </Project>
                    """);
                Tool.Run(Tool.Dotnet, ["restore", "--nologo"], scratch, "dotnet restore (Microsoft.Direct3D.DXC)");
            }
            finally { Directory.Delete(scratch, recursive: true); }
            if (!File.Exists(exe)) throw new CliException($"Microsoft.Direct3D.DXC {DxcPackageVersion} was restored but {exe} is missing.", 3);
        }
        return _dxc = exe;
    }

    private static string NuGetPackagesFolder()
    {
        if (Environment.GetEnvironmentVariable("NUGET_PACKAGES") is { Length: > 0 } configured) return configured;
        var line = Tool.Run(Tool.Dotnet, ["nuget", "locals", "global-packages", "--list"], what: "dotnet nuget locals").Trim();
        int colon = line.IndexOf(':');
        return colon >= 0 ? line[(colon + 1)..].Trim() : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
    }

    private static string Dxc(string arguments, string? directory = null)
    {
        string exe = LocateDxc();
        var info = new ProcessStartInfo(exe, arguments) { RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = directory ?? Environment.CurrentDirectory };
        using var process = Process.Start(info) ?? throw new CliException("DXC could not start.", 3);
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0) throw new CliException($"dxc {arguments}:\n{stderr}{stdout.Result}".TrimEnd(), 1);
        return stdout.Result + stderr;
    }

    /// <summary>
    /// GLSL ES 3.00 for the browser's WebGL 2 device, with the conventions <see cref="ShaderFormat.GlslEs"/> names:
    /// uniform blocks flattened to <c>vec4</c> arrays (<c>me_v{slot}</c>, <c>me_f{slot}</c>) so the Direct3D packing
    /// the reflection records is uploaded byte for byte (GLSL ES 3.00 cannot declare member offsets); textures as
    /// combined samplers <c>me_t{slot}</c>; inputs and outputs between the stages named <c>me_io{location}</c>, because
    /// ES 3.00 matches them by name; depth remapped from [0, 1] to [-1, 1]; y negated, because the device renders every
    /// pass into a framebuffer object whose row 0 is the target's top.
    /// </summary>
    public static unsafe string GlslEs(byte[] spirv, ShaderStage stage)
    {
        spvc_context_s* context = null;
        Check(null, spvc_context_create(&context), "context");
        try
        {
            spvc_parsed_ir_s* ir = null;
            fixed (byte* words = spirv)
                Check(context, spvc_context_parse_spirv(context, (uint*)words, (nuint)(spirv.Length / 4), &ir), "parse");
            spvc_compiler_s* compiler = null;
            Check(context, spvc_context_create_compiler(context, spvc_backend.SPVC_BACKEND_GLSL, ir, spvc_capture_mode.SPVC_CAPTURE_MODE_TAKE_OWNERSHIP, &compiler), "glsl compiler");
            spvc_compiler_options_s* options = null;
            Check(context, spvc_compiler_create_compiler_options(compiler, &options), "glsl options");
            Check(context, spvc_compiler_options_set_uint(options, spvc_compiler_option.SPVC_COMPILER_OPTION_GLSL_VERSION, 300), "glsl version");
            Check(context, spvc_compiler_options_set_bool(options, spvc_compiler_option.SPVC_COMPILER_OPTION_GLSL_ES, 1), "glsl es");
            Check(context, spvc_compiler_options_set_bool(options, spvc_compiler_option.SPVC_COMPILER_OPTION_GLSL_ES_DEFAULT_FLOAT_PRECISION_HIGHP, 1), "glsl float precision");
            Check(context, spvc_compiler_options_set_bool(options, spvc_compiler_option.SPVC_COMPILER_OPTION_GLSL_ES_DEFAULT_INT_PRECISION_HIGHP, 1), "glsl int precision");
            Check(context, spvc_compiler_options_set_bool(options, spvc_compiler_option.SPVC_COMPILER_OPTION_GLSL_SUPPORT_NONZERO_BASE_INSTANCE, 0), "glsl base instance");
            Check(context, spvc_compiler_options_set_bool(options, spvc_compiler_option.SPVC_COMPILER_OPTION_GLSL_ENABLE_420PACK_EXTENSION, 0), "glsl 420pack");
            if (stage == ShaderStage.Vertex)
            {
                Check(context, spvc_compiler_options_set_bool(options, spvc_compiler_option.SPVC_COMPILER_OPTION_FIXUP_DEPTH_CONVENTION, 1), "glsl depth");
                Check(context, spvc_compiler_options_set_bool(options, spvc_compiler_option.SPVC_COMPILER_OPTION_FLIP_VERTEX_Y, 1), "glsl flip");
            }
            Check(context, spvc_compiler_install_compiler_options(compiler, options), "glsl install options");

            spvc_resources_s* resources = null;
            Check(context, spvc_compiler_create_shader_resources(compiler, &resources), "glsl resources");
            string prefix = stage == ShaderStage.Vertex ? "me_v" : "me_f";
            foreach (var block in List(context, resources, spvc_resource_type.SPVC_RESOURCE_TYPE_UNIFORM_BUFFER))
            {
                uint slot = spvc_compiler_get_decoration(compiler, block.Id, SpvDecoration_.SpvDecorationBinding);
                Check(context, spvc_compiler_flatten_buffer_block(compiler, block.Id), "flatten uniform block");
                SetName(compiler, block.Id, $"{prefix}{slot}_data");
                SetName(compiler, block.BaseTypeId, $"{prefix}{slot}"); // a flattened block takes its type's name
            }
            var images = new Dictionary<uint, uint>();
            foreach (var image in List(context, resources, spvc_resource_type.SPVC_RESOURCE_TYPE_SEPARATE_IMAGE))
                images[image.Id] = spvc_compiler_get_decoration(compiler, image.Id, SpvDecoration_.SpvDecorationBinding);
            foreach (var image in List(context, resources, spvc_resource_type.SPVC_RESOURCE_TYPE_SAMPLED_IMAGE))
                SetName(compiler, image.Id, $"me_t{spvc_compiler_get_decoration(compiler, image.Id, SpvDecoration_.SpvDecorationBinding)}");
            Check(context, spvc_compiler_build_combined_image_samplers(compiler), "combined samplers");
            spvc_combined_image_sampler* combined = null;
            nuint combinedCount = 0;
            Check(context, spvc_compiler_get_combined_image_samplers(compiler, &combined, &combinedCount), "combined sampler list");
            var named = new HashSet<uint>();
            for (nuint i = 0; i < combinedCount; i++)
            {
                // A texture sampled with two samplers would need two names for one slot: the device binds one sampler per slot.
                uint slot = images[combined[i].image_id];
                if (!named.Add(slot)) throw new CliException($"texture slot {slot} is sampled with two samplers; a shader samples each texture with one sampler.", 1);
                SetName(compiler, combined[i].combined_id, $"me_t{slot}");
            }
            // Vertex inputs keep layout(location); what passes between the stages is matched by name in ES 3.00.
            var between = stage == ShaderStage.Vertex ? spvc_resource_type.SPVC_RESOURCE_TYPE_STAGE_OUTPUT : spvc_resource_type.SPVC_RESOURCE_TYPE_STAGE_INPUT;
            foreach (var io in List(context, resources, between))
                SetName(compiler, io.Id, $"me_io{spvc_compiler_get_decoration(compiler, io.Id, SpvDecoration_.SpvDecorationLocation)}");

            byte* text = null;
            Check(context, spvc_compiler_compile(compiler, &text), "glsl compile");
            return Utf8(text);
        }
        finally { spvc_context_destroy(context); }
    }

    private static unsafe (string Msl, ShaderResources Resources, ShaderReflection Reflection) CrossCompile(byte[] spirv)
    {
        spvc_context_s* context = null;
        Check(null, spvc_context_create(&context), "context");
        try
        {
            spvc_parsed_ir_s* ir = null;
            fixed (byte* words = spirv)
                Check(context, spvc_context_parse_spirv(context, (uint*)words, (nuint)(spirv.Length / 4), &ir), "parse");
            spvc_compiler_s* compiler = null;
            Check(context, spvc_context_create_compiler(context, spvc_backend.SPVC_BACKEND_MSL, ir, spvc_capture_mode.SPVC_CAPTURE_MODE_TAKE_OWNERSHIP, &compiler), "compiler");
            spvc_compiler_options_s* options = null;
            Check(context, spvc_compiler_create_compiler_options(compiler, &options), "options");
            // MSL 2.1 (SPVC_MAKE_MSL_VERSION(2, 1, 0)).
            Check(context, spvc_compiler_options_set_uint(options, spvc_compiler_option.SPVC_COMPILER_OPTION_MSL_VERSION, 2 * 10000 + 1 * 100), "msl version");
            Check(context, spvc_compiler_install_compiler_options(compiler, options), "install options");
            byte* text = null;
            Check(context, spvc_compiler_compile(compiler, &text), "compile");
            var msl = Utf8(text);

            spvc_resources_s* resources = null;
            Check(context, spvc_compiler_create_shader_resources(compiler, &resources), "resources");
            var counts = new ShaderResources(
                Samplers: Count(context, resources, spvc_resource_type.SPVC_RESOURCE_TYPE_SEPARATE_IMAGE) + Count(context, resources, spvc_resource_type.SPVC_RESOURCE_TYPE_SAMPLED_IMAGE),
                UniformBuffers: Count(context, resources, spvc_resource_type.SPVC_RESOURCE_TYPE_UNIFORM_BUFFER),
                StorageTextures: Count(context, resources, spvc_resource_type.SPVC_RESOURCE_TYPE_STORAGE_IMAGE),
                StorageBuffers: Count(context, resources, spvc_resource_type.SPVC_RESOURCE_TYPE_STORAGE_BUFFER));
            return (msl, counts, Reflect(context, compiler, resources));
        }
        finally { spvc_context_destroy(context); }

        // The names, places and sizes of the parameters. The SPIR-V was compiled with Direct3D's layout rules
        // (-fvk-use-dx-layout), so the places found here are also the DXIL's and, through SPIRV-Cross, the MSL's.
        static ShaderReflection Reflect(spvc_context_s* context, spvc_compiler_s* compiler, spvc_resources_s* resources)
        {
            var blocks = new List<ShaderUniformBlock>();
            foreach (var resource in List(context, resources, spvc_resource_type.SPVC_RESOURCE_TYPE_UNIFORM_BUFFER))
            {
                var type = spvc_compiler_get_type_handle(compiler, resource.BaseTypeId);
                nuint size = 0;
                Check(context, spvc_compiler_get_declared_struct_size(compiler, type, &size), "block size");
                var uniforms = new List<ShaderUniform>();
                uint members = spvc_type_get_num_member_types(type);
                for (uint m = 0; m < members; m++)
                {
                    uint offset = 0;
                    nuint memberSize = 0;
                    Check(context, spvc_compiler_type_struct_member_offset(compiler, type, m, &offset), "member offset");
                    Check(context, spvc_compiler_get_declared_struct_member_size(compiler, type, m, &memberSize), "member size");
                    uniforms.Add(new ShaderUniform(Utf8(spvc_compiler_get_member_name(compiler, resource.BaseTypeId, m)), (int)offset, (int)memberSize));
                }
                string name = Utf8(spvc_compiler_get_name(compiler, resource.Id));
                if (name.Length == 0) name = resource.Name;
                if (name.StartsWith("type.", StringComparison.Ordinal)) name = name[5..];
                // Direct3D rounds a block up to whole 16-byte rows; the data a game sends has that size on every API.
                blocks.Add(new ShaderUniformBlock(name, (int)spvc_compiler_get_decoration(compiler, resource.Id, SpvDecoration_.SpvDecorationBinding), ((int)size + 15) / 16 * 16, uniforms));
            }
            var textures = new List<ShaderTextureSlot>();
            foreach (var type in new[] { spvc_resource_type.SPVC_RESOURCE_TYPE_SEPARATE_IMAGE, spvc_resource_type.SPVC_RESOURCE_TYPE_SAMPLED_IMAGE })
                foreach (var resource in List(context, resources, type))
                    textures.Add(new ShaderTextureSlot(resource.Name, (int)spvc_compiler_get_decoration(compiler, resource.Id, SpvDecoration_.SpvDecorationBinding)));
            try { return new ShaderReflection(blocks, textures); }
            catch (ArgumentException e) { throw new CliException($"the shader's parameters cannot be named: {e.Message}", 1); }
        }
    }

    /// <summary>A reflected resource, copied out of SPIRV-Cross's list (whose memory the context owns).</summary>
    private readonly record struct Resource(uint Id, uint BaseTypeId, string Name);

    private static unsafe Resource[] List(spvc_context_s* context, spvc_resources_s* resources, spvc_resource_type type)
    {
        spvc_reflected_resource* list = null;
        nuint count = 0;
        Check(context, spvc_resources_get_resource_list_for_type(resources, type, &list, &count), type.ToString());
        var result = new Resource[(int)count];
        for (int i = 0; i < result.Length; i++) result[i] = new Resource(list[i].id, list[i].base_type_id, Utf8(list[i].name));
        return result;
    }

    private static unsafe int Count(spvc_context_s* context, spvc_resources_s* resources, spvc_resource_type type)
    {
        spvc_reflected_resource* list = null;
        nuint count = 0;
        Check(context, spvc_resources_get_resource_list_for_type(resources, type, &list, &count), type.ToString());
        return (int)count;
    }

    private static unsafe void SetName(spvc_compiler_s* compiler, uint id, string name)
    {
        fixed (byte* text = Encoding.UTF8.GetBytes(name + "\0")) spvc_compiler_set_name(compiler, id, text);
    }

    private static unsafe void Check(spvc_context_s* context, spvc_result result, string what)
    {
        if (result == spvc_result.SPVC_SUCCESS) return;
        var detail = context == null ? "" : Utf8(spvc_context_get_last_error_string(context));
        throw new CliException($"SPIRV-Cross {what}: {result} {detail}", 1);
    }

    private static unsafe string Utf8(byte* text)
    {
        var length = 0;
        while (text[length] != 0) length++;
        return Encoding.UTF8.GetString(text, length);
    }
}
