using System.Collections;

namespace MicroEngine.UI;

/// <summary>
/// The lines of a text, as a <see cref="Label"/> or a <see cref="TextReveal"/> gives them: a list of strings that
/// <c>foreach</c> walks without making anything (its enumerator is a value), so a box that draws its lines every frame
/// writes the obvious loop. Read through <see cref="IReadOnlyList{T}"/> it is a list like any other.
/// </summary>
public sealed class TextLines : IReadOnlyList<string>
{
    private readonly string[] _lines;

    internal TextLines(string[] lines) => _lines = lines;

    /// <summary>How many lines there are.</summary>
    public int Count => _lines.Length;

    /// <summary>Line <paramref name="index"/>, from zero.</summary>
    /// <exception cref="IndexOutOfRangeException">There is no such line.</exception>
    public string this[int index] => _lines[index];

    /// <summary>Walks the lines in order; what <c>foreach</c> uses, without making anything.</summary>
    public Enumerator GetEnumerator() => new(_lines);

    /// <summary>
    /// Walks the lines of a <see cref="TextLines"/>. A value: <c>foreach</c> makes nothing. It is also an
    /// <see cref="IEnumerator{T}"/> of strings, for code that keeps one in a variable of that type (which boxes it).
    /// </summary>
    public struct Enumerator : IEnumerator<string>
    {
        private readonly string[] _lines;
        private int _index;

        internal Enumerator(string[] lines) => (_lines, _index) = (lines, -1);

        /// <summary>The line the walk is on.</summary>
        public readonly string Current => _lines[_index];

        /// <summary>Goes on to the next line; false after the last.</summary>
        public bool MoveNext() => ++_index < _lines.Length;

        /// <summary>Goes back to before the first line.</summary>
        public void Reset() => _index = -1;

        /// <summary>Does nothing: a walk holds nothing to release.</summary>
        public readonly void Dispose() { }

        readonly object IEnumerator.Current => Current;
    }

    IEnumerator<string> IEnumerable<string>.GetEnumerator() => ((IEnumerable<string>)_lines).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => _lines.GetEnumerator();
}
