namespace MicroEngine.Shaders;

/// <summary>How serious a <see cref="ShaderGraphDiagnostic"/> is.</summary>
public enum ShaderGraphSeverity
{
    /// <summary>Something to look at; the graph still generates a shader (a node nothing uses, for instance).</summary>
    Warning,
    /// <summary>The graph cannot generate a shader until it is fixed.</summary>
    Error,
}

/// <summary>
/// One problem of a graph, as <see cref="ShaderGraph.Validate()"/> lists it: a stable code (<c>SG0001</c>...), where it
/// is (a function, a node, a port) and what to do about it. An editor marks the node and port; a build prints
/// <see cref="ToString"/>.
/// </summary>
/// <param name="Severity">Whether the graph still generates a shader.</param>
/// <param name="Code">The stable code: <see cref="ShaderGraphCodes"/> lists them.</param>
/// <param name="Message">What is wrong and what to do, in a sentence or two.</param>
/// <param name="Node">The node's id, or null when the problem is the graph's (a parameter, an output).</param>
/// <param name="Port">The input, output or property concerned, or null.</param>
/// <param name="Function">The function the node is in, or null for the graph's own nodes.</param>
public sealed record ShaderGraphDiagnostic(ShaderGraphSeverity Severity, string Code, string Message, string? Node = null, string? Port = null, string? Function = null)
{
    /// <summary>Whether the graph cannot generate a shader because of it.</summary>
    public bool IsError => Severity == ShaderGraphSeverity.Error;

    /// <summary>"error SG0006 at node 'mix' port 'b' (in function 'ripple'): ...".</summary>
    public override string ToString()
    {
        string where = Node is null ? "" : $" at node '{Node}'" + (Port is null ? "" : $" port '{Port}'");
        if (Node is null && Port is not null) where = $" at '{Port}'";
        if (Function is not null) where += $" (in function '{Function}')";
        return $"{(IsError ? "error" : "warning")} {Code}{where}: {Message}";
    }
}

/// <summary>The codes of <see cref="ShaderGraphDiagnostic"/>s. They never change meaning; new problems get new codes.</summary>
public static class ShaderGraphCodes
{
    /// <summary>A node's type is not in <see cref="ShaderNodes"/>.</summary>
    public const string UnknownNodeType = "SG0001";
    /// <summary>Two nodes of one graph (or function) share an id, or an id is empty.</summary>
    public const string DuplicateId = "SG0002";
    /// <summary>A link names a node that does not exist.</summary>
    public const string MissingNode = "SG0003";
    /// <summary>A link names an output the node does not have.</summary>
    public const string MissingOutput = "SG0004";
    /// <summary>An input, output or stage output that the node type or stage does not have.</summary>
    public const string UnknownPort = "SG0005";
    /// <summary>A value of one type reaches a port of another it cannot become.</summary>
    public const string TypeMismatch = "SG0006";
    /// <summary>Nodes feed each other in a loop, or functions call each other in one.</summary>
    public const string Cycle = "SG0007";
    /// <summary>A required stage output (a fragment graph's <c>color</c>) or function result is not connected.</summary>
    public const string MissingOutputLink = "SG0008";
    /// <summary>A <c>parameter</c> node names no declared parameter, or a parameter's declaration is not valid.</summary>
    public const string MissingParameter = "SG0009";
    /// <summary>The graph's stage is not one the engine generates (vertex graphs, today).</summary>
    public const string UnsupportedStage = "SG0010";
    /// <summary>A node the stage or the place cannot run (a derivative outside a fragment graph, a built-in input in a function).</summary>
    public const string UnsupportedNode = "SG0011";
    /// <summary>A property the node type does not have, or a value it does not accept.</summary>
    public const string InvalidProperty = "SG0012";
    /// <summary>A name that is not a valid, unreserved identifier, or a parameter declared twice.</summary>
    public const string InvalidName = "SG0013";
    /// <summary>More textures or parameter data than every shader-capable device accepts.</summary>
    public const string BackendLimit = "SG0014";
    /// <summary>A node no output depends on (a warning: editors keep unfinished work).</summary>
    public const string UnusedNode = "SG0015";
    /// <summary>A <c>function.call</c> names no function, or a function's declaration is not valid.</summary>
    public const string MissingFunction = "SG0016";
    /// <summary>A value with a number of components its port cannot take, or a number that is not finite.</summary>
    public const string InvalidValue = "SG0017";
    /// <summary>A node one of the targets cannot run (<see cref="ShaderNodeType.UnsupportedTargets"/>): coarse and fine derivatives, texel loads and texture sizes in web browsers.</summary>
    public const string UnsupportedTarget = "SG0018";
}

/// <summary>A graph that cannot generate a shader: its errors, in <see cref="Diagnostics"/>.</summary>
public sealed class ShaderGraphException : Exception
{
    /// <summary>The exception for <paramref name="graph"/>'s <paramref name="diagnostics"/>.</summary>
    public ShaderGraphException(string graph, IReadOnlyList<ShaderGraphDiagnostic> diagnostics)
        : base($"The shader graph '{graph}' has {diagnostics.Count(d => d.IsError)} error(s):{Environment.NewLine}" +
               string.Join(Environment.NewLine, diagnostics.Where(d => d.IsError).Select(d => "  " + d)))
        => Diagnostics = diagnostics;

    /// <summary>Every problem found, errors and warnings.</summary>
    public IReadOnlyList<ShaderGraphDiagnostic> Diagnostics { get; }
}
