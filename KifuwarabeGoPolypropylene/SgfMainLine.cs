using System.Text;

namespace KifuwarabeGoPolypropylene.ThinkEngine;

internal sealed class SgfMainLine(string text)
{
    private int cursor;
    private readonly List<Dictionary<string, List<string>>> nodes = [];

    internal static IReadOnlyList<Dictionary<string, List<string>>> Read(string text)
    {
        var reader = new SgfMainLine(text.TrimStart('\uFEFF'));
        reader.Tree(keep: true, depth: 0);
        while (reader.Peek() != '\0') reader.Tree(keep: false, depth: 0);
        return reader.nodes;
    }

    private char Peek()
    {
        while (cursor < text.Length && char.IsWhiteSpace(text[cursor])) cursor++;
        return cursor < text.Length ? text[cursor] : '\0';
    }

    private bool Take(char expected)
    {
        if (Peek() != expected) return false;
        cursor++;
        return true;
    }

    private void Require(char expected)
    {
        if (!Take(expected)) throw new InvalidDataException($"Expected SGF '{expected}' at character {cursor + 1}.");
    }

    private void Tree(bool keep, int depth)
    {
        if (depth > 512) throw new InvalidDataException("Too many nested SGF variations.");
        Require('(');
        Require(';');
        do
        {
            var node = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            while (char.IsAsciiLetterUpper(Peek()))
            {
                int start = cursor++;
                while (cursor < text.Length && char.IsAsciiLetterUpper(text[cursor])) cursor++;
                string name = text[start..cursor];
                var entries = new List<string>();
                Require('[');
                do { entries.Add(Value()); } while (Take('['));
                if (!node.TryAdd(name, entries))
                    throw new InvalidDataException($"Duplicate SGF property {name}.");
            }
            if (keep) nodes.Add(node);
        } while (Take(';'));
        bool first = true;
        while (Peek() == '(')
        {
            Tree(keep && first, depth + 1);
            first = false;
        }
        Require(')');
    }

    private string Value()
    {
        var value = new StringBuilder();
        while (cursor < text.Length)
        {
            char symbol = text[cursor++];
            if (symbol == ']') return value.ToString();
            if (symbol == '\\')
            {
                if (cursor == text.Length) break;
                symbol = text[cursor++];
                if (symbol is '\r' or '\n')
                {
                    if (cursor < text.Length && (text[cursor] is '\r' or '\n') && text[cursor] != symbol) cursor++;
                    continue;
                }
            }
            value.Append(symbol);
        }
        throw new InvalidDataException("Unclosed SGF property value.");
    }
}
