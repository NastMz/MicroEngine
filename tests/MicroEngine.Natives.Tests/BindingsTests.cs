namespace MicroEngine.Natives.Tests;

/// <summary>
/// The bindings step without a toolchain: merging the runtimes' generated code, dropping what does not compile,
/// reading the headers' macros, and the coverage gate.
/// </summary>
[TestClass]
public sealed class BindingsTests
{
    static Generator.Pass Pass(string rid, string body, string types = "") => new(rid, $$"""
        namespace Demo;
        {{types}}
        public static unsafe partial class Api
        {
        {{body}}
        }
        """);

    static Generator.Merged Merge(params Generator.Pass[] passes) => Generator.Merge([.. passes], "Api");

    [TestMethod]
    public void Enum_values_written_with_casts_or_suffixes_merge_into_one_binding()
    {
        // ClangSharp casts an enum's values when its underlying type differs from the literal's (int on Windows).
        var windows = Pass("win-x64", "", "public enum Format { A = ((int)(0x11100100U)), B = 2 }");
        var unix = Pass("linux-x64", "", "public enum Format : uint { A = 0x11100100, B = 2 }");
        var merged = Merge(windows, unix, unix with { Rid = "browser-wasm" });
        Assert.AreEqual(0, merged.Dropped.Count, string.Join("; ", merged.Dropped));
        StringAssert.Contains(merged.Types.Single().Text, ": uint", "the text most runtimes generated is emitted");
    }

    [TestMethod]
    public void A_constant_whose_type_follows_the_literal_spelling_merges_on_its_value()
    {
        var lp64 = Pass("linux-x64", "public const nuint FLAG = 0x0000000000000001U;");
        var others = Pass("win-x64", "public const ulong FLAG = 0x0000000000000001UL;");
        var merged = Merge(lp64, others, others with { Rid = "browser-wasm" });
        Assert.AreEqual(0, merged.Dropped.Count);
        StringAssert.Contains(merged.Members.Single().Text, "ulong");
    }

    [TestMethod]
    public void A_declaration_that_differs_is_dropped_with_the_runtimes_and_its_users_follow()
    {
        var a = Pass("win-x64", "public static extern void Use(Handle h);", "public struct Handle { public ulong value; }");
        var b = Pass("browser-wasm", "public static extern void Use(Handle h);", "public struct Handle { public uint value; }");
        var merged = Merge(a, b);
        Assert.AreEqual(0, merged.Types.Count + merged.Members.Count);
        StringAssert.Contains(merged.Dropped.Single(d => d.Name == "Handle").Reason, "differs between runtimes (win-x64; browser-wasm)");
        Assert.AreEqual("uses `Handle`, which is not bound", merged.Dropped.Single(d => d.Name == "Use").Reason);
    }

    [TestMethod]
    public void A_va_list_difference_names_the_va_list()
    {
        var a = Pass("win-x64", "public static extern void Log([NativeTypeName(\"va_list\")] sbyte* ap);");
        var b = Pass("linux-x64", "public static extern void Log([NativeTypeName(\"va_list\")] void* ap);");
        StringAssert.Contains(Merge(a, b).Dropped.Single().Reason, "va_list");
    }

    [TestMethod]
    public void A_declaration_some_runtimes_lack_is_marked_with_their_platforms()
    {
        var merged = Generator.Merge([Pass("win-x64", "public static extern void OnlyWindows();"), Pass("linux-x64", "")], "Api", ["win-x64", "linux-x64"]);
        StringAssert.StartsWith(merged.Members.Single().Text, "[System.Runtime.Versioning.SupportedOSPlatform(\"windows\")]");
    }

    [TestMethod]
    public void C_long_becomes_CLong_so_one_declaration_serves_every_runtime()
    {
        var windows = Pass("win-x64", "public static extern int Size([NativeTypeName(\"long\")] int v);");
        var unix = Pass("linux-x64", "public static extern int Size([NativeTypeName(\"long\")] nint v);");
        var merged = Merge(windows, unix);
        Assert.AreEqual(0, merged.Dropped.Count);
        StringAssert.Contains(merged.Members.Single().Text, "CLong v");
    }

    [TestMethod]
    public void What_the_CSharp_compiler_rejects_is_dropped_with_its_message_and_the_rest_compiles()
    {
        var merged = Generator.Compilable(Merge(Pass("win-x64", """
            public const int GOOD = 1;
            public const int BAD = (1) || (4 > 4);
            public const int USES_BAD = BAD + 1;
            """)), "Demo", "Api");
        CollectionAssert.AreEqual(new[] { "GOOD" }, merged.Members.Select(m => m.Name).ToArray());
        StringAssert.Contains(merged.Dropped.Single(d => d.Name == "BAD").Reason, "does not compile");
        Assert.IsTrue(merged.Dropped.Any(d => d.Name == "USES_BAD"), "a declaration that used a dropped one is dropped in a later round");
    }

    [TestMethod]
    public void Macros_are_read_per_header_by_kind()
    {
        var header = Path.Combine(Path.GetTempPath(), "demo", "include", "demo.h");
        var other = Path.Combine(Path.GetTempPath(), "demo", "include", "other.h");
        var inventory = new Inventory();
        inventory.ReadMacros([
            $"# 1 \"{header.Replace("\\", "\\\\")}\" 1",
            "#define DEMO_H",
            "#define DEMO_VALUE 42",
            "#define DEMO_TWICE(x) ((x) * 2)",
            $"# 1 \"{other.Replace("\\", "\\\\")}\" 1",
            "#define NOT_API 1",
        ], new Dictionary<string, string> { [Inventory.Normalize(header)] = "demo.h" }, "linux-x64");
        Assert.AreEqual("empty-macro", inventory.Items["DEMO_H"].Kind);
        Assert.AreEqual("macro", inventory.Items["DEMO_VALUE"].Kind);
        Assert.AreEqual("function-macro", inventory.Items["DEMO_TWICE"].Kind);
        Assert.AreEqual("demo.h", inventory.Items["DEMO_VALUE"].File);
        Assert.IsFalse(inventory.Items.ContainsKey("NOT_API"), "only the API headers' declarations count");
    }

    static BindingsSpec Spec(List<Reasoned>? notBound = null, List<ValueCheck>? checks = null) => new()
    {
        Namespace = "Demo", Class = "Api", Library = "demo", Include = "include", Headers = ["demo.h"], Api = "include",
        NotBound = notBound ?? [], Checks = checks ?? [],
    };

    static Inventory Declared(params (string Name, string Kind)[] items)
    {
        var inventory = new Inventory();
        var header = Path.Combine(Path.GetTempPath(), "demo.h");
        inventory.ReadMacros([$"# 1 \"{header.Replace("\\", "\\\\")}\" 1", .. items.Select(i => i.Kind switch
        {
            "macro" => $"#define {i.Name} 1",
            "function-macro" => $"#define {i.Name}(x) (x)",
            _ => $"#define {i.Name}",
        })], new Dictionary<string, string> { [Inventory.Normalize(header)] = "demo.h" }, "linux-x64");
        return inventory;
    }

    static Coverage Compute(BindingsSpec spec, Inventory inventory, SortedDictionary<string, string>? ported = null, params string[] bound) =>
        Coverage.Compute(spec, inventory, new Generator.Merged([], [.. bound.Select(b => new Generator.Unit("member:" + b, b, false, "", ["linux-x64"]))], []),
            null, ported ?? [], [], ["linux-x64"]);

    [TestMethod]
    public void The_gate_passes_when_every_declaration_is_bound_ported_or_reasoned()
    {
        var spec = Spec(notBound: [new() { Name = "DEMO_ASSERT", Reason = "Expands to code in the caller." }],
            checks: [new() { Expression = "DEMO_TWICE(3)" }]);
        var coverage = Compute(spec, Declared(("DEMO_VALUE", "macro"), ("DEMO_TWICE", "function-macro"), ("DEMO_ASSERT", "function-macro"), ("DEMO_H", "empty")),
            new SortedDictionary<string, string> { ["DEMO_TWICE"] = "Api.Macros.cs" }, "DEMO_VALUE");
        CollectionAssert.AreEqual(Array.Empty<string>(), coverage.Problems);
        Assert.AreEqual((4, 1, 1, 2), (coverage.Declared, coverage.Bound, coverage.Ported.Count, coverage.NotBound.Count));
    }

    [TestMethod]
    public void The_gate_fails_on_a_declaration_without_reason_a_stale_reason_and_an_unchecked_port()
    {
        var spec = Spec(notBound: [new() { Name = "GONE", Reason = "Was in an older version." }, new() { Name = "DEMO_VALUE", Reason = "Stale." }]);
        var coverage = Compute(spec, Declared(("DEMO_VALUE", "macro"), ("DEMO_NEW", "function-macro"), ("DEMO_PORTED", "function-macro")),
            new SortedDictionary<string, string> { ["DEMO_PORTED"] = "Api.Macros.cs", ["DEMO_REMOVED"] = "Api.Macros.cs" }, "DEMO_VALUE");
        var problems = string.Join("\n", coverage.Problems);
        StringAssert.Contains(problems, "DEMO_NEW (function-macro, demo.h) is not bound and has no reason");
        StringAssert.Contains(problems, "GONE is listed in the manifest but no API header declares it");
        StringAssert.Contains(problems, "DEMO_VALUE is bound; remove it from bindings.notBound");
        StringAssert.Contains(problems, "DEMO_REMOVED in Api.Macros.cs is not declared by an API header");
        StringAssert.Contains(problems, "DEMO_PORTED is ported in Api.Macros.cs but no bindings.checks expression uses it");
        Assert.AreEqual(5, coverage.Problems.Count, problems);
    }

    [TestMethod]
    public void A_manifest_entry_without_reason_or_listed_twice_is_rejected()
    {
        var errors = new List<string>();
        Spec(notBound: [new() { Name = "A", Reason = " " }, new() { Name = "B", Reason = "x" }, new() { Name = "B", Reason = "y" }],
            checks: [new() { C = "A", CSharp = "" }]).Validate(errors);
        CollectionAssert.AreEquivalent(new[]
        {
            "bindings.notBound: A has no reason.",
            "bindings.notBound: B is listed twice.",
            "bindings.checks: every check needs both expressions.",
        }, errors);
    }
}
