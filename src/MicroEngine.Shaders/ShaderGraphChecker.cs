using System.Text.RegularExpressions;

namespace MicroEngine.Shaders;

/// <summary>
/// Validation and type resolution of a graph: what <see cref="ShaderGraph.Validate()"/> reports, and the resolved types
/// and order the HLSL generator works from. One pass serves both, so a graph that validates is exactly one that
/// generates.
/// </summary>
internal static partial class ShaderGraphChecker
{
    /// <summary>The most textures a material's fragment shader may sample, the draw's own included (WebGL 2's guaranteed minimum; SDL_GPU accepts more), checked for <see cref="ShaderTargets.Browser"/> only.</summary>
    internal const int MaxTextures = BrowserShaderLimits.Textures;
    /// <summary>The most 16-byte vectors a material's parameters may take (WebGL 2's guaranteed MAX_FRAGMENT_UNIFORM_VECTORS), checked for <see cref="ShaderTargets.Browser"/> only.</summary>
    internal const int MaxUniformVectors = BrowserShaderLimits.FragmentVectors;
    /// <summary>The parameters the built-in nodes read, which the game sets: <c>input.time</c> and <c>input.screen-size</c>.</summary>
    internal static readonly (string Node, string Name, ShaderType Type)[] BuiltInParameters = [("input.time", "Time", ShaderType.Float), ("input.screen-size", "ScreenSize", ShaderType.Float2)];

    /// <summary>One node as checked: its type, actual ports and resolved types.</summary>
    internal sealed class NodeInfo(ShaderGraphNode node, ShaderNodeType type, ShaderNodePort[] inputs, ShaderNodePort[] outputs)
    {
        public ShaderGraphNode Node { get; } = node;
        public ShaderNodeType Type { get; } = type;
        public ShaderNodePort[] Inputs { get; } = inputs;
        public ShaderNodePort[] Outputs { get; } = outputs;
        /// <summary>The type each input is converted to; filled when resolved.</summary>
        public Dictionary<string, ShaderType> Expected { get; } = new(StringComparer.Ordinal);
        /// <summary>The type of each output; filled when resolved.</summary>
        public Dictionary<string, ShaderType> OutputTypes { get; } = new(StringComparer.Ordinal);
        /// <summary>The node's dynamic type.</summary>
        public ShaderType T { get; set; } = ShaderType.Float;
        public bool Resolved { get; set; }
        public bool Used { get; set; }
    }

    /// <summary>The graph's own nodes, or a function's, as checked.</summary>
    internal sealed class Scope(ShaderGraphFunction? function)
    {
        public ShaderGraphFunction? Function { get; } = function;
        public Dictionary<string, NodeInfo> Nodes { get; } = new(StringComparer.Ordinal);
        /// <summary>The nodes the outputs depend on, each after those it reads.</summary>
        public List<NodeInfo> Order { get; } = [];
    }

    /// <summary>What checking found.</summary>
    internal sealed record Result(List<ShaderGraphDiagnostic> Diagnostics, Scope Main, Dictionary<string, Scope> Functions, List<ShaderGraphParameter> Parameters)
    {
        public bool HasErrors => Diagnostics.Exists(d => d.IsError);
    }

    [GeneratedRegex("^[A-Za-z][A-Za-z0-9_]*$")]
    private static partial Regex Identifier();
    [GeneratedRegex("^[A-Za-z0-9_][A-Za-z0-9_-]*$")]
    private static partial Regex FileName();

    /// <summary>Whether <paramref name="name"/> may name a parameter, a function or a function port: an identifier HLSL and GLSL do not reserve, not starting with <c>me_</c> or <c>gl_</c>.</summary>
    /// <param name="name">The name.</param>
    /// <param name="prefixed">Whether the generated code prefixes it (functions and their ports), so a keyword is fine.</param>
    internal static string? NameProblem(string name, bool prefixed = false)
    {
        if (!Identifier().IsMatch(name)) return $"'{name}' is not an identifier (a letter, then letters, digits and '_').";
        if (name.StartsWith("me_", StringComparison.OrdinalIgnoreCase) || name.StartsWith("gl_", StringComparison.OrdinalIgnoreCase) || name.Contains("__", StringComparison.Ordinal))
            return $"'{name}' is reserved: names starting with me_ or gl_, or containing __, belong to the generated code.";
        if (!prefixed && Reserved.Contains(name)) return $"'{name}' is a reserved word of HLSL or GLSL; choose another name.";
        return null;
    }

    private static readonly HashSet<string> Reserved = new(StringComparer.Ordinal)
    {
        "bool", "int", "uint", "float", "double", "half", "void", "true", "false", "return", "if", "else", "for", "while", "do", "switch", "case", "default",
        "break", "continue", "discard", "struct", "cbuffer", "tbuffer", "register", "static", "const", "uniform", "in", "out", "inout", "input", "output",
        "main", "main0", "texture", "sampler", "sample", "Texture2D", "SamplerState", "packoffset", "precision", "highp", "mediump", "lowp", "layout",
        "attribute", "varying", "centroid", "flat", "smooth", "invariant", "matrix", "vector", "string", "line", "point", "triangle", "namespace", "class",
        "public", "private", "template", "typedef", "union", "enum", "sizeof", "this", "new", "delete", "asm", "goto", "inline", "volatile", "extern",
        "shared", "groupshared", "export", "superp", "filter", "common", "partition", "active", "fixed", "external", "interface", "long", "short", "unsigned",
        "Input", "Output", "Parameters", "MainTexture", "MainSampler",
    };

    /// <summary>
    /// Checks <paramref name="graph"/>: every diagnostic, the resolved scopes and the parameters (declared and built-in)
    /// the shader takes. The limits of a platform's graphics API are checked only when <paramref name="targets"/> has it.
    /// </summary>
    internal static Result Check(ShaderGraph graph, ShaderTargets targets = ShaderTargets.None)
    {
        ArgumentNullException.ThrowIfNull(graph);
        var diagnostics = new List<ShaderGraphDiagnostic>();
        void Error(string code, string message, string? node = null, string? port = null, string? function = null) =>
            diagnostics.Add(new(ShaderGraphSeverity.Error, code, message, node, port, function));

        if (graph.Stage != ShaderGraphStage.Fragment)
            Error(ShaderGraphCodes.UnsupportedStage, $"{graph.Stage} graphs are not generated: a 2D material is a fragment graph, and the engine supplies its vertex stage.");
        if (!FileName().IsMatch(graph.Name ?? ""))
            Error(ShaderGraphCodes.InvalidName, $"the graph's name '{graph.Name}' names its files: use letters, digits, '-' and '_'.");

        var parameters = CheckParameters(graph, Error);
        var functions = new Dictionary<string, Scope>(StringComparer.Ordinal);
        foreach (var function in graph.Functions)
        {
            if (NameProblem(function.Name ?? "", prefixed: true) is { } problem) Error(ShaderGraphCodes.InvalidName, "function name: " + problem, function: function.Name);
            if (!functions.TryAdd(function.Name ?? "", new Scope(function))) Error(ShaderGraphCodes.InvalidName, $"two functions are named '{function.Name}'.", function: function.Name);
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var port in function.Inputs.Concat(function.Outputs))
            {
                if (NameProblem(port.Name ?? "", prefixed: true) is { } portProblem) Error(ShaderGraphCodes.InvalidName, "function port: " + portProblem, port: port.Name, function: function.Name);
                if (!names.Add(port.Name ?? "")) Error(ShaderGraphCodes.InvalidName, $"two ports of the function are named '{port.Name}'.", port: port.Name, function: function.Name);
            }
            foreach (var output in function.Outputs.Where(o => o.Type == ShaderType.Texture2D))
                Error(ShaderGraphCodes.TypeMismatch, "a function takes textures through its inputs but cannot return one.", port: output.Name, function: function.Name);
        }
        foreach (var (name, scope) in functions)
        {
            CheckScope(graph, scope, scope.Function!.Nodes, diagnostics);
            foreach (var output in scope.Function.Outputs)
                CheckResult(scope, scope.Function.Results.GetValueOrDefault(output.Name), output.Name, output.Type, required: true, diagnostics);
            foreach (var result in scope.Function.Results.Keys.Where(k => !scope.Function.Outputs.Exists(o => o.Name == k)))
                Error(ShaderGraphCodes.UnknownPort, $"'{result}' is not one of the function's outputs ({string.Join(", ", scope.Function.Outputs.Select(o => o.Name))}).", port: result, function: name);
            MarkUnused(scope, scope.Function.Results.Values, diagnostics);
        }
        CheckRecursion(graph, functions, Error);

        var main = new Scope(null);
        CheckScope(graph, main, graph.Nodes, diagnostics);
        var stageOutputs = new[] { ("color", ShaderType.Float4, true), ("alpha-clip", ShaderType.Float, false) };
        foreach (var (name, type, required) in stageOutputs)
            CheckResult(main, graph.Outputs.GetValueOrDefault(name), name, type, required, diagnostics);
        foreach (var output in graph.Outputs.Keys.Where(k => !stageOutputs.Any(o => o.Item1 == k)))
            Error(ShaderGraphCodes.UnknownPort, $"'{output}' is not an output of a fragment graph (color, alpha-clip).", port: output);
        MarkUnused(main, graph.Outputs.Values, diagnostics);

        // The built-in inputs read parameters of the game's: declared by the graph, or added for it.
        foreach (var (node, name, type) in BuiltInParameters)
        {
            if (!main.Nodes.Values.Any(n => n.Used && n.Type.Id == node)) continue;
            var declared = parameters.Find(p => p.Name == name);
            if (declared is null) parameters.Add(new ShaderGraphParameter(name, type) { Description = $"Set by the game ({node})." });
            else if (declared.Type != type) Error(ShaderGraphCodes.TypeMismatch, $"{node} reads the parameter '{name}' as a {type.Name()}, but the graph declares it as a {declared.Type.Name()}.", port: name);
        }
        if ((targets & ShaderTargets.Browser) != 0) CheckWebGlLimits(parameters, Error);
        foreach (var scope in functions.Values.Prepend(main))
            foreach (var info in scope.Nodes.Values.Where(n => n.Used && (n.Type.UnsupportedTargets & targets) != 0))
                diagnostics.Add(new(ShaderGraphSeverity.Error, ShaderGraphCodes.UnsupportedTarget,
                    $"{info.Type.Id} does not run on {info.Type.UnsupportedTargets & targets}: {TargetAlternative(info.Type.Id)}, or leave {info.Type.UnsupportedTargets & targets} out of the shader targets.",
                    info.Node.Id, null, scope.Function?.Name));
        return new Result(diagnostics, main, functions, parameters);
    }

    private static List<ShaderGraphParameter> CheckParameters(ShaderGraph graph, Action<string, string, string?, string?, string?> error)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var parameter in graph.Parameters)
        {
            string name = parameter.Name ?? "";
            if (NameProblem(name) is { } problem) error(ShaderGraphCodes.InvalidName, "parameter name: " + problem, null, name, null);
            if (!names.Add(name)) error(ShaderGraphCodes.InvalidName, $"two parameters are named '{name}'.", null, name, null);
            if (!(parameter.Type.IsNumeric() || parameter.Type is ShaderType.Float4x4 or ShaderType.Texture2D))
                error(ShaderGraphCodes.TypeMismatch, $"a parameter is a float, a float vector, a float4x4 or a texture, not a {parameter.Type.Name()} (a bool parameter is a float the graph compares).", null, name, null);
            if (parameter.Default is { } value && parameter.Type != ShaderType.Texture2D)
            {
                if (value.Length != 1 && value.Length != parameter.Type.Components())
                    error(ShaderGraphCodes.InvalidValue, $"the default has {value.Length} numbers; a {parameter.Type.Name()} takes 1 or {parameter.Type.Components()}.", null, name, null);
                if (value.Any(v => !float.IsFinite(v))) error(ShaderGraphCodes.InvalidValue, "the default has a number that is not finite.", null, name, null);
            }
        }
        return [.. graph.Parameters];
    }

    /// <summary>What to use instead of a node some targets cannot run.</summary>
    private static string TargetAlternative(string type) => type switch
    {
        "texture.load" => "sample at the texel's centre with texture.sample-level (uv = (pixel + 0.5) / size, lod 0)",
        "texture.size" => "pass the texture's size as a parameter",
        _ => "use derivative.ddx or derivative.ddy, which every platform runs",
    };

    /// <summary>WebGL 2's guaranteed minimums, which every other target exceeds.</summary>
    private static void CheckWebGlLimits(List<ShaderGraphParameter> parameters, Action<string, string, string?, string?, string?> error)
    {
        int textures = parameters.Count(p => p.Type == ShaderType.Texture2D);
        if (textures > MaxTextures - 1)
            error(ShaderGraphCodes.BackendLimit, $"{textures} texture parameters and the draw's texture make {textures + 1}; a material for web browsers samples at most {MaxTextures} (WebGL 2's guaranteed minimum). Use fewer textures, or leave Browser out of the shader targets.", null, null, null);
        int offset = 0;
        foreach (var p in parameters.Where(p => p.Type != ShaderType.Texture2D))
        {
            int size = p.Type.Components() * 4;
            if (p.Type.IsMatrix() || offset % 16 + size > 16) offset = (offset + 15) / 16 * 16;
            offset += size;
        }
        int vectors = (offset + 15) / 16;
        if (vectors > MaxUniformVectors)
            error(ShaderGraphCodes.BackendLimit, $"the parameters take {vectors} 16-byte vectors; a material for web browsers has at most {MaxUniformVectors} (WebGL 2's guaranteed minimum). Pass large data in a texture, or leave Browser out of the shader targets.", null, null, null);
    }

    private static void CheckRecursion(ShaderGraph graph, Dictionary<string, Scope> functions, Action<string, string, string?, string?, string?> error)
    {
        var state = new Dictionary<string, int>(StringComparer.Ordinal);
        bool Visit(string name, List<string> path)
        {
            if (!functions.TryGetValue(name, out var scope)) return false;
            if (state.GetValueOrDefault(name) == 2) return false;
            if (state.GetValueOrDefault(name) == 1)
            {
                error(ShaderGraphCodes.Cycle, $"functions call each other in a loop: {string.Join(" -> ", path.SkipWhile(p => p != name).Append(name))}; a shader cannot recurse.", null, null, name);
                return true;
            }
            state[name] = 1;
            path.Add(name);
            foreach (var node in scope.Function!.Nodes.Where(n => n.Type == "function.call"))
                if (Visit(node.Properties.GetValueOrDefault("function") ?? "", path)) return true;
            path.RemoveAt(path.Count - 1);
            state[name] = 2;
            return false;
        }
        foreach (var function in graph.Functions)
            if (Visit(function.Name ?? "", [])) return;
    }

    private static void CheckScope(ShaderGraph graph, Scope scope, List<ShaderGraphNode> nodes, List<ShaderGraphDiagnostic> diagnostics)
    {
        string? fn = scope.Function?.Name;
        void Error(string code, string message, string? node, string? port) => diagnostics.Add(new(ShaderGraphSeverity.Error, code, message, node, port, fn));

        foreach (var node in nodes)
        {
            if (string.IsNullOrEmpty(node.Id)) { Error(ShaderGraphCodes.DuplicateId, "a node has no id.", null, null); continue; }
            if (scope.Nodes.ContainsKey(node.Id)) { Error(ShaderGraphCodes.DuplicateId, $"another node has the id '{node.Id}'; ids are unique in a graph and in each function.", node.Id, null); continue; }
            if (ShaderNodes.Find(node.Type) is not { } type)
            {
                Error(ShaderGraphCodes.UnknownNodeType, $"'{node.Type}' is not a node type{Suggest(node.Type)}.", node.Id, null);
                continue;
            }
            if (scope.Function is not null && !type.AllowedInFunctions)
            {
                Error(ShaderGraphCodes.UnsupportedNode, $"{type.Id} cannot be used inside a function: pass the value in through one of the function's inputs.", node.Id, null);
                continue;
            }
            if (type.FragmentOnly && graph.Stage != ShaderGraphStage.Fragment)
                Error(ShaderGraphCodes.UnsupportedNode, $"{type.Id} needs neighbouring pixels and runs in fragment graphs only.", node.Id, null);
            bool valid = CheckProperties(node, type, (code, message, port) => Error(code, message, node.Id, port));
            var ports = type.Ports is null ? (type.Inputs.ToArray(), type.Outputs.ToArray())
                : type.Ports(node, new PortScope(graph, scope.Function), (code, message, port) => Error(code, message, node.Id, port));
            if (ports is not { } p) continue;
            var info = new NodeInfo(node, type, p.Item1, p.Item2);
            foreach (var input in node.Inputs.Keys.Where(k => !info.Inputs.Any(i => i.Name == k)))
            {
                Error(ShaderGraphCodes.UnknownPort, $"{type.Id} has no input '{input}' ({string.Join(", ", info.Inputs.Select(i => i.Name).DefaultIfEmpty("no inputs"))}).", node.Id, input);
                valid = false;
            }
            if (valid) scope.Nodes[node.Id] = info;
        }

        // Links: to existing nodes and outputs.
        foreach (var info in scope.Nodes.Values)
            foreach (var (port, input) in info.Node.Inputs)
                if (input.Link is { } link)
                {
                    var source = nodes.Find(n => n.Id == link.Node);
                    if (source is null) Error(ShaderGraphCodes.MissingNode, $"the link names the node '{link.Node}', which does not exist.", info.Node.Id, port);
                    else if (scope.Nodes.TryGetValue(link.Node, out var from) && !from.Outputs.Any(o => o.Name == link.Output))
                        Error(ShaderGraphCodes.MissingOutput, $"{from.Type.Id} '{from.Node.Id}' has no output '{link.Output}' ({string.Join(", ", from.Outputs.Select(o => o.Name))}).", info.Node.Id, port);
                }

        // Types, in dependency order; a cycle is reported once, where it closes.
        var state = new Dictionary<string, int>(StringComparer.Ordinal);
        var path = new List<string>();
        foreach (var info in scope.Nodes.Values.ToList()) Resolve(info, scope, state, path, Error);
    }

    private static string Suggest(string type)
    {
        // The ids a typo or a shortened name most likely meant: the same last segment, the same title, or a few edits away.
        string last = type.Split('.').Last();
        var near = ShaderNodes.All
            .Where(t => t.Id.EndsWith("." + last, StringComparison.Ordinal) || t.Title.Equals(type, StringComparison.OrdinalIgnoreCase) || Distance(t.Id, type) <= 2)
            .Select(t => t.Id).Take(4).ToList();
        return near.Count > 0 ? $" (did you mean {string.Join(" or ", near)}?)" : "; ShaderNodes.All lists them";
    }

    /// <summary>The Levenshtein distance between two strings: how many single-character edits turn one into the other.</summary>
    private static int Distance(string a, string b)
    {
        var row = new int[b.Length + 1];
        for (int j = 0; j <= b.Length; j++) row[j] = j;
        for (int i = 1; i <= a.Length; i++)
        {
            int diagonal = row[0];
            row[0] = i;
            for (int j = 1; j <= b.Length; j++)
            {
                int above = row[j];
                row[j] = Math.Min(Math.Min(row[j] + 1, row[j - 1] + 1), diagonal + (a[i - 1] == b[j - 1] ? 0 : 1));
                diagonal = above;
            }
        }
        return row[b.Length];
    }

    private static bool CheckProperties(ShaderGraphNode node, ShaderNodeType type, Action<string, string, string?> error)
    {
        bool valid = true;
        foreach (var (name, value) in node.Properties)
        {
            var property = type.Properties.FirstOrDefault(p => p.Name == name);
            if (property is null)
            {
                error(ShaderGraphCodes.InvalidProperty, $"{type.Id} has no property '{name}' ({string.Join(", ", type.Properties.Select(p => p.Name).DefaultIfEmpty("none"))}).", name);
                valid = false;
            }
            else if (property.Choices.Count > 0 && !property.Choices.Contains(value))
            {
                error(ShaderGraphCodes.InvalidProperty, $"'{value}' is not a {name} of {type.Id} ({string.Join(", ", property.Choices)}).", name);
                valid = false;
            }
        }
        if (type.CheckProperties?.Invoke(node) is { } problem)
        {
            error(ShaderGraphCodes.InvalidProperty, problem.Error, problem.Property);
            valid = false;
        }
        return valid;
    }

    /// <summary>Resolves <paramref name="info"/>'s types after those of the nodes it reads; false when they cannot be known.</summary>
    private static bool Resolve(NodeInfo info, Scope scope, Dictionary<string, int> state, List<string> path, Action<string, string, string?, string?> error)
    {
        string id = info.Node.Id;
        switch (state.GetValueOrDefault(id))
        {
            case 2: return info.Resolved;
            case 1:
                error(ShaderGraphCodes.Cycle, $"nodes feed each other in a loop: {string.Join(" -> ", path.SkipWhile(p => p != id).Append(id))}; a graph flows one way.", id, null);
                return false;
        }
        state[id] = 1;
        path.Add(id);
        var actual = new Dictionary<string, ShaderType>(StringComparer.Ordinal);
        bool known = true;
        foreach (var port in info.Inputs)
        {
            var input = info.Node.Inputs.GetValueOrDefault(port.Name);
            if (input?.Link is { } link)
            {
                if (scope.Nodes.TryGetValue(link.Node, out var source) && Resolve(source, scope, state, path, error) && source.OutputTypes.TryGetValue(link.Output, out var type))
                    actual[port.Name] = type;
                else known = false;
            }
            else if (input?.Values is { } values)
            {
                if (ConstantType(port, values) is { } type) actual[port.Name] = type;
                else
                {
                    error(ShaderGraphCodes.InvalidValue, values.Any(v => !float.IsFinite(v)) ? "the value has a number that is not finite."
                        : port.Type.Fixed == ShaderType.Texture2D ? "a texture input takes a link to a texture, not a value."
                        : $"{values.Count} numbers do not make a {port.Type}: give 1{(port.Type.Fixed is { } f && f.Components() > 1 ? $" or {f.Components()}" : " to 4")}.", id, port.Name);
                    known = false;
                }
            }
            else if (port.Type.Fixed == ShaderType.Texture2D)
            {
                error(ShaderGraphCodes.MissingOutputLink, $"the texture input '{port.Name}' must be connected (input.main-texture or a texture parameter).", id, port.Name);
                known = false;
            }
        }
        path.RemoveAt(path.Count - 1);
        state[id] = 2;
        if (!known) return false;

        string? problem = info.Type.Resolve is { } resolve ? resolve(actual, info.Node, info.Expected, info.OutputTypes) : DefaultResolve(info, actual);
        if (problem is not null)
        {
            error(ShaderGraphCodes.TypeMismatch, problem, id, null);
            return false;
        }
        foreach (var port in info.Inputs)
            if (!info.Expected.ContainsKey(port.Name)) info.Expected[port.Name] = port.Type.Fixed ?? info.T;
        foreach (var port in info.Outputs)
            if (!info.OutputTypes.ContainsKey(port.Name)) info.OutputTypes[port.Name] = port.Type.Fixed ?? info.T;
        info.Resolved = true;
        return true;
    }

    /// <summary>The type a value gives a port, or null when it does not fit.</summary>
    private static ShaderType? ConstantType(ShaderNodePort port, IReadOnlyList<float> values)
    {
        if (values.Any(v => !float.IsFinite(v))) return null;
        if (port.Type.Fixed is not { } type) return values.Count <= 4 ? ShaderTypes.Vector(values.Count) : null;
        if (type == ShaderType.Texture2D) return null;
        return values.Count == 1 ? (type is ShaderType.Bool ? type : ShaderType.Float) : values.Count == type.Components() ? type : null;
    }

    private static string? DefaultResolve(NodeInfo info, Dictionary<string, ShaderType> actual)
    {
        var t = ShaderType.Float;
        foreach (var port in info.Inputs.Where(p => p.Type.IsDynamic))
            if (actual.TryGetValue(port.Name, out var type))
            {
                if (!type.IsNumeric()) return $"'{port.Name}' takes a float or a float vector, not a {type.Name()}.";
                if (type.Components() > t.Components()) t = type;
            }
        info.T = t;
        foreach (var port in info.Inputs)
        {
            if (!actual.TryGetValue(port.Name, out var type)) continue;
            var expected = port.Type.Fixed ?? t;
            if (type == expected) continue;
            if (type == ShaderType.Float && expected.IsNumeric()) continue;
            return port.Type.IsDynamic
                ? $"a {type.Name()} reaches '{port.Name}', but the node works on {t.Name()} (its widest input); widths other than 1 are not mixed: use vector.swizzle or vector.append to make them match."
                : $"a {type.Name()} reaches '{port.Name}', which takes a {expected.Name()}.";
        }
        return null;
    }

    private static void CheckResult(Scope scope, ShaderGraphInput? input, string name, ShaderType type, bool required, List<ShaderGraphDiagnostic> diagnostics)
    {
        string? fn = scope.Function?.Name;
        void Error(string code, string message) => diagnostics.Add(new(ShaderGraphSeverity.Error, code, message, null, name, fn));
        if (input is null)
        {
            if (required) Error(ShaderGraphCodes.MissingOutputLink, fn is null ? $"the output '{name}' ({type.Name()}) is not connected: connect the node that gives the pixel's premultiplied colour." : $"the function's output '{name}' is not connected.");
            return;
        }
        ShaderType actual;
        if (input.Link is { } link)
        {
            if (!scope.Nodes.TryGetValue(link.Node, out var source))
            {
                Error(ShaderGraphCodes.MissingNode, $"'{name}' is connected to the node '{link.Node}', which does not exist (or has errors).");
                return;
            }
            if (!source.Resolved) return;
            if (!source.OutputTypes.TryGetValue(link.Output, out actual))
            {
                Error(ShaderGraphCodes.MissingOutput, $"{source.Type.Id} '{source.Node.Id}' has no output '{link.Output}'.");
                return;
            }
        }
        else if (ConstantType(new ShaderNodePort(name, type), input.Values!) is { } constant) actual = constant;
        else
        {
            Error(ShaderGraphCodes.InvalidValue, $"the value does not make a {type.Name()}.");
            return;
        }
        if (actual != type && !(actual == ShaderType.Float && type.IsNumeric()))
            Error(ShaderGraphCodes.TypeMismatch, type == ShaderType.Float4 && actual == ShaderType.Float3
                ? $"'{name}' takes a float4 (premultiplied colour with alpha), not a float3: add the alpha with vector.append."
                : $"'{name}' takes a {type.Name()}, not a {actual.Name()}.");
    }

    /// <summary>Marks the nodes the results depend on as used, in dependency order, and warns about the others.</summary>
    private static void MarkUnused(Scope scope, IEnumerable<ShaderGraphInput> results, List<ShaderGraphDiagnostic> diagnostics)
    {
        void Use(string id)
        {
            if (!scope.Nodes.TryGetValue(id, out var info) || info.Used) return;
            info.Used = true;
            foreach (var input in info.Node.Inputs.Values)
                if (input.Link is { } link) Use(link.Node);
            scope.Order.Add(info);
        }
        foreach (var result in results)
            if (result.Link is { } link) Use(link.Node);
        foreach (var info in scope.Nodes.Values.Where(n => !n.Used))
            diagnostics.Add(new(ShaderGraphSeverity.Warning, ShaderGraphCodes.UnusedNode, "no output depends on this node; it is kept in the graph but not in the shader.", info.Node.Id, null, scope.Function?.Name));
    }
}
