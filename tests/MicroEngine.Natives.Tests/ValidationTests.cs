using System.Buffers.Binary;
using System.Text;

namespace MicroEngine.Natives.Tests;

/// <summary>
/// The validation gates without a toolchain (natives/README.md, "Validation"): reading a binary's symbols, the imports
/// of generated bindings and the coverage report, the export comparison, the probe's struct list and the manifest's
/// tests section.
/// </summary>
[TestClass]
public sealed class ValidationTests
{
    string _dir = "";

    [TestInitialize]
    public void Setup()
    {
        _dir = Path.Combine(Path.GetTempPath(), "natives-validation-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    string File(string name, byte[] bytes)
    {
        var path = Path.Combine(_dir, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        System.IO.File.WriteAllBytes(path, bytes);
        return path;
    }

    string Text(string name, string text) => File(name, Encoding.UTF8.GetBytes(text));

    /// <summary>A static archive whose symbol index (the GNU "/" member) lists the names.</summary>
    static byte[] Archive(params string[] names)
    {
        var body = new List<byte>();
        var count = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(count, names.Length);
        body.AddRange(count);
        foreach (var _ in names) body.AddRange(new byte[4]);
        foreach (var n in names) { body.AddRange(Encoding.ASCII.GetBytes(n)); body.Add(0); }
        var header = "/".PadRight(16) + "0".PadRight(12) + "0".PadRight(6) + "0".PadRight(6) + "644".PadRight(8) + body.Count.ToString().PadRight(10) + "`\n";
        return [.. Encoding.ASCII.GetBytes("!<arch>\n" + header), .. body];
    }

    /// <summary>A static archive as Apple's libtool writes it: a first member "#1/20" named "__.SYMDEF SORTED" (the
    /// name after the header, padded), whose BSD table lists the Mach-O names (with their C prefix '_').</summary>
    static byte[] AppleArchive(params string[] names)
    {
        var strings = new List<byte>();
        var entries = new List<byte>();
        foreach (var n in names)
        {
            var entry = new byte[8];
            BinaryPrimitives.WriteInt32LittleEndian(entry, strings.Count);
            entries.AddRange(entry);
            strings.AddRange(Encoding.ASCII.GetBytes("_" + n)); strings.Add(0);
        }
        var body = new List<byte>(Encoding.ASCII.GetBytes("__.SYMDEF SORTED\0\0\0\0"));
        var size = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(size, entries.Count); body.AddRange(size); body.AddRange(entries);
        BinaryPrimitives.WriteInt32LittleEndian(size, strings.Count); body.AddRange(size); body.AddRange(strings);
        var header = "#1/20".PadRight(16) + "0".PadRight(12) + "0".PadRight(6) + "0".PadRight(6) + "644".PadRight(8) + body.Count.ToString().PadRight(10) + "`\n";
        return [.. Encoding.ASCII.GetBytes("!<arch>\n" + header), .. body];
    }

    /// <summary>A 64-bit ELF shared object with a dynamic symbol table: (name, section index, visibility).</summary>
    static byte[] Elf(params (string Name, ushort Section, byte Visibility)[] symbols)
    {
        var strings = new List<byte> { 0 };
        var offsets = symbols.Select(s => { var at = strings.Count; strings.AddRange(Encoding.ASCII.GetBytes(s.Name)); strings.Add(0); return at; }).ToList();
        var dynsym = new byte[24 * (symbols.Length + 1)];
        for (var i = 0; i < symbols.Length; i++)
        {
            var at = 24 * (i + 1);
            BinaryPrimitives.WriteInt32LittleEndian(dynsym.AsSpan(at), offsets[i]);
            dynsym[at + 4] = 0x12; // GLOBAL, FUNC
            dynsym[at + 5] = symbols[i].Visibility;
            BinaryPrimitives.WriteUInt16LittleEndian(dynsym.AsSpan(at + 6), symbols[i].Section);
        }
        int symAt = 64, strAt = symAt + dynsym.Length, shAt = strAt + strings.Count;
        var elf = new byte[shAt + 3 * 64];
        Encoding.ASCII.GetBytes("\x7F" + "ELF").CopyTo(elf, 0);
        elf[4] = 2; elf[5] = 1;
        BinaryPrimitives.WriteInt64LittleEndian(elf.AsSpan(0x28), shAt);
        BinaryPrimitives.WriteUInt16LittleEndian(elf.AsSpan(0x3A), 64);
        BinaryPrimitives.WriteUInt16LittleEndian(elf.AsSpan(0x3C), 3);
        dynsym.CopyTo(elf, symAt);
        strings.ToArray().CopyTo(elf, strAt);
        void Section(int index, int type, int offset, int size, int link, int entsize)
        {
            var sh = shAt + index * 64;
            BinaryPrimitives.WriteInt32LittleEndian(elf.AsSpan(sh + 4), type);
            BinaryPrimitives.WriteInt64LittleEndian(elf.AsSpan(sh + 0x18), offset);
            BinaryPrimitives.WriteInt64LittleEndian(elf.AsSpan(sh + 0x20), size);
            BinaryPrimitives.WriteInt32LittleEndian(elf.AsSpan(sh + 0x28), link);
            BinaryPrimitives.WriteInt64LittleEndian(elf.AsSpan(sh + 0x38), entsize);
        }
        Section(1, 11, symAt, dynsym.Length, 2, 24); // .dynsym, strings in section 2
        Section(2, 3, strAt, strings.Count, 0, 0);   // .dynstr
        return elf;
    }

    [TestMethod]
    public void An_archive_offers_the_names_of_its_symbol_index()
    {
        var symbols = Binaries.Read(File("demo.a", Archive("demo_open", "demo_internal")), "browser-wasm");
        Assert.AreEqual(Binaries.Kind.Archive, symbols.Kind);
        Assert.IsFalse(symbols.IsInterface, "a static archive's global symbols include its internals");
        CollectionAssert.AreEquivalent(new[] { "demo_open", "demo_internal" }, symbols.Names.ToList());
    }

    [TestMethod]
    public void An_apple_archive_offers_the_names_of_its_bsd_symbol_index_without_the_c_prefix()
    {
        var symbols = Binaries.Read(File("libdemo.a", AppleArchive("demo_open", "demo_internal")), "ios-arm64");
        Assert.AreEqual(Binaries.Kind.Archive, symbols.Kind);
        CollectionAssert.AreEquivalent(new[] { "demo_open", "demo_internal" }, symbols.Names.ToList());
    }

    [TestMethod]
    public void A_shared_object_offers_its_defined_visible_dynamic_symbols_only()
    {
        var file = File("libdemo.so", Elf(("demo_open", 1, 0), ("demo_hidden", 1, 2), ("strlen", 0, 0), ("DEMO_1.0", 0xFFF1, 0)));
        var symbols = Binaries.Read(file, "linux-x64");
        Assert.AreEqual(Binaries.Kind.Elf, symbols.Kind);
        CollectionAssert.AreEquivalent(new[] { "demo_open" }, symbols.Names.ToList(), "hidden, undefined and version symbols are not the library's");
    }

    [TestMethod]
    public void A_file_that_is_no_binary_is_refused() =>
        StringAssert.Contains(Assert.ThrowsExactly<NativesException>(() => Binaries.Read(Text("x.so", "text"), "linux-x64")).Message, "not a binary");

    [TestMethod]
    public void Each_runtime_names_its_library_file_as_dotnet_looks_for_it()
    {
        Assert.AreEqual("demo.dll", Exports.LibraryFile("win-x64", "demo"));
        Assert.AreEqual("libdemo.so", Exports.LibraryFile("linux-x64", "demo"));
        Assert.AreEqual("libdemo.so", Exports.LibraryFile("android-arm64", "demo"));
        Assert.AreEqual("libdemo.dylib", Exports.LibraryFile("osx-arm64", "demo"));
        Assert.AreEqual("demo.framework/demo", Exports.LibraryFile("iossimulator-arm64", "demo"));
        Assert.AreEqual("demo.a", Exports.LibraryFile("browser-wasm", "demo"));
    }

    [TestMethod]
    public void A_static_runtime_is_checked_as_all_its_archives_together()
    {
        var ios = Path.Combine(_dir, "ios");
        Directory.CreateDirectory(ios);
        foreach (var f in new[] { "libdemo.a", "libupstream.a", "LICENSE.txt" }) System.IO.File.WriteAllText(Path.Combine(ios, f), "");
        CollectionAssert.AreEqual(new[] { "libdemo.a", "libupstream.a" }, Exports.LibraryFiles("ios-arm64", "demo", ios).Select(Path.GetFileName).ToList());
        var linux = Path.Combine(_dir, "linux");
        Directory.CreateDirectory(linux);
        foreach (var f in new[] { "libdemo.so", "libother.a" }) System.IO.File.WriteAllText(Path.Combine(linux, f), "");
        CollectionAssert.AreEqual(new[] { "libdemo.so" }, Exports.LibraryFiles("linux-x64", "demo", linux).Select(Path.GetFileName).ToList());
        Assert.IsEmpty(Exports.LibraryFiles("linux-x64", "missing", linux));
    }

    const string Bindings = """
        namespace Demo;
        public static unsafe partial class Api
        {
            [DllImport("demo", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
            public static extern int demo_open(byte* name);

            [System.Runtime.Versioning.SupportedOSPlatform("windows")]
            [DllImport("demo", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
            public static extern void demo_windows();

            [DllImport("demo", EntryPoint = "demo_real_name")]
            public static extern void DemoAlias();
        }
        """;

    string BindingsFolder(string coverage = "")
    {
        var folder = Path.Combine(_dir, "bindings");
        Text("bindings/Generated/Api.g.cs", Bindings);
        Text("bindings/coverage.md", coverage);
        return folder;
    }

    [TestMethod]
    public void Imports_carry_their_library_symbol_and_platforms()
    {
        var imports = Exports.Imports(BindingsFolder());
        Assert.HasCount(3, imports);
        Assert.IsTrue(imports.All(i => i.Library == "demo"));
        Assert.IsTrue(imports.Single(i => i.Symbol == "demo_open").AppliesTo("linux"));
        var windows = imports.Single(i => i.Symbol == "demo_windows");
        Assert.IsTrue(windows.AppliesTo("windows"));
        Assert.IsFalse(windows.AppliesTo("linux"));
        Assert.IsTrue(imports.Any(i => i.Symbol == "demo_real_name"), "EntryPoint names the symbol");
    }

    [TestMethod]
    public void The_coverage_report_lists_the_names_of_its_not_bound_section_only()
    {
        var names = Exports.CoverageNames(BindingsFolder("""
            ## Not bound

            - variadic (`...`): .NET has no portable call to it (2): `demo_printf`, `demo_log`
            - uses `demo_list`, which is not bound (1): `demo_sum`

            ## Companion

            `DemoCompanion`: `Demo_printf`.
            """));
        CollectionAssert.AreEquivalent(new[] { "demo_printf", "demo_log", "demo_sum" }, names.ToList());
    }

    static Manifest Demo(string bindings, string extra = "")
    {
        var dir = Path.GetDirectoryName(bindings)!;
        System.IO.File.WriteAllText(Path.Combine(dir, "native.json"), $$"""
            {
              "name": "demo",
              "upstream": { "repository": "https://example.org/demo.git", "version": "1.0.0", "tag": "v1.0.0", "commit": "{{new string('0', 40)}}",
                "source": { "url": "https://example.org/demo.tar.gz", "sha256": "{{new string('a', 64)}}" }, "license": "LICENSE" },
              "package": { "id": "Demo.Native", "description": "Demo.", "license": "MIT" },
              "runtimes": {
                "linux-x64": { "official": { "url": "https://example.org/l.zip", "sha256": "{{new string('b', 64)}}", "files": { "libdemo.so": "libdemo.so" } } },
                "win-x64": { "official": { "url": "https://example.org/w.zip", "sha256": "{{new string('c', 64)}}", "files": { "demo.dll": "demo.dll" } } }
              },
              "bindings": { "namespace": "Demo", "class": "Api", "library": "demo", "include": "include", "headers": [ "demo.h" ], "api": "include",
                "privateExports": [ { "name": "demo_jni_*", "reason": "Called by the platform." } ] }{{extra}}
            }
            """);
        return Manifest.Load(dir);
    }

    [TestMethod]
    public void The_export_gate_names_a_missing_import_and_an_export_nothing_accounts_for()
    {
        var manifest = Demo(BindingsFolder("## Not bound\n\n- variadic (1): `demo_printf`\n"));
        var output = Path.Combine(_dir, "out");
        File("out/libdemo.so", Elf(("demo_open", 1, 0), ("demo_printf", 1, 0), ("demo_jni_load", 1, 0), ("demo_secret", 1, 0)));
        var (problems, _) = Exports.Check(manifest, "linux-x64", output);
        Assert.HasCount(2, problems, string.Join("\n", problems));
        Assert.IsTrue(problems.Any(p => p.Contains("demo_real_name is imported") && p.Contains("does not export it")), "the import nobody exports");
        Assert.IsTrue(problems.Any(p => p.Contains("exports demo_secret")), "the export that is neither bound, listed nor private");
    }

    [TestMethod]
    public void The_export_gate_passes_when_every_import_is_exported_and_every_export_accounted_for()
    {
        var manifest = Demo(BindingsFolder());
        File("out/libdemo.so", Elf(("demo_open", 1, 0), ("demo_real_name", 1, 0), ("demo_jni_load", 1, 0)));
        var (problems, report) = Exports.Check(manifest, "linux-x64", Path.Combine(_dir, "out"));
        Assert.IsEmpty(problems, string.Join("\n", problems));
        StringAssert.Contains(report.Single(), "2 imports, 0 missing");
    }

    [TestMethod]
    public void Smoke_calls_and_the_suite_are_validated_against_the_runtimes()
    {
        var bindings = BindingsFolder();
        var tests = """
            ,
              "tests": {
                "smoke": [ { "cSharp": "demo_version()", "value": 1, "runtimes": [ "ios-arm64" ] } ],
                "suite": { "runtimes": [ "linux-x64" ], "command": [ "ctest" ] }
              }
            """;
        var e = Assert.ThrowsExactly<NativesException>(() => Demo(bindings, tests));
        StringAssert.Contains(e.Message, "tests.smoke: demo has no runtime ios-arm64");
        StringAssert.Contains(e.Message, "linux-x64 is not built in the Linux container");
        StringAssert.Contains(e.Message, "win-x64 is neither in runtimes nor in notRun");
    }

    [TestMethod]
    public void A_suite_may_run_nowhere_when_every_runtime_says_why()
    {
        var bindings = BindingsFolder();
        var manifest = Demo(bindings, """
            ,
              "tests": { "suite": { "notRun": { "linux-x64": "no container build", "win-x64": "no container build" } } }
            """);
        var (problems, summary) = new LibraryTests(manifest, null!).Run("win-x64");
        Assert.IsEmpty(problems);
        Assert.AreEqual("not run on win-x64: no container build", summary);

        var e = Assert.ThrowsExactly<NativesException>(() => Demo(bindings, """
            ,
              "tests": { "suite": { "notRun": { "linux-x64": "r", "win-x64": "r" }, "command": [ "ctest" ] } }
            """));
        StringAssert.Contains(e.Message, "tests.suite.command is given but tests.suite.runtimes is empty");
    }

    [TestMethod]
    public void Gates_are_named_and_run_in_their_order()
    {
        CollectionAssert.AreEqual(new[] { "files", "exports" }, Verifier.Parse(null));
        CollectionAssert.AreEqual(new[] { "exports", "smoke", "tests" }, Verifier.Parse("tests,smoke,exports"));
        StringAssert.Contains(Assert.ThrowsExactly<NativesException>(() => Verifier.Parse("exports,speed")).Message, "unknown gate speed");
    }

    [TestMethod]
    public void The_probe_checks_the_structs_C_can_name_with_their_named_fields()
    {
        var folder = Path.Combine(_dir, "probe");
        Text("probe/Generated/Api.g.cs", """
            namespace Demo;
            public partial struct Opaque { }
            public unsafe partial struct Rect { public int x; public int @base; public fixed byte name[8]; public _Anonymous_e__Union Anonymous;
                public partial struct _Anonymous_e__Union { public int a; } }
            [System.Runtime.Versioning.SupportedOSPlatform("windows")]
            public partial struct Message { public uint id; }
            [System.Runtime.CompilerServices.InlineArray(4)]
            public partial struct _items_e__FixedBuffer { public Rect e0; }
            """);
        var structs = Probe.Structs(folder);
        CollectionAssert.AreEqual(new[] { "Rect", "Message" }, structs.Select(s => s.Name).ToList(), "opaque, nested and helper types have no C layout to compare");
        var rect = structs[0];
        CollectionAssert.AreEqual(new[] { ("x", false), ("base", false), ("name", true) }, rect.Fields.ToList(), "anonymous members have no C name");
        CollectionAssert.AreEqual(new[] { "windows" }, structs[1].Platforms.ToList());
    }
}
