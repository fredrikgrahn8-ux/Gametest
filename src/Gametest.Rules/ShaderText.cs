using System.Text;

namespace Gametest.Rules;

/// <summary>
/// A shader's text as one piece, with what it includes set in and what its own names switch off left out. The engine does this by itself for shaders of its own; an extension that is handed a shader's text hands it on
/// as it stands, and the engine then stops at the first <c>#</c>.
/// </summary>
/// <remarks>It knows <c>#include "file"</c> with files side by side, <c>#define NAME</c> without a value, <c>#ifdef</c>, <c>#ifndef</c>, <c>#else</c> and <c>#endif</c>, which is all that our shaders use.</remarks>
public static class ShaderText
{
    /// <summary>The whole of it.</summary>
    /// <param name="file">The file to begin with.</param>
    /// <param name="read">Gives a file's text by its name.</param>
    /// <returns>The text.</returns>
    /// <exception cref="FormatException">It has something else that begins with <c>#</c>, or an unended part.</exception>
    public static string Whole(string file, Func<string, string> read)
    {
        ArgumentNullException.ThrowIfNull(read);
        var (text, names) = (new StringBuilder(), new HashSet<string>(StringComparer.Ordinal));
        Add(file, read, text, names);
        return text.ToString();
    }

    private static void Add(string file, Func<string, string> read, StringBuilder text, HashSet<string> names)
    {
        // For each part that has begun, whether it is to be there.
        var parts = new Stack<bool>();
        foreach (var line in read(file).Split('\n'))
        {
            var words = line.TrimStart();
            if (!words.StartsWith('#'))
            {
                if (parts.All(p => p))
                {
                    text.Append(line).Append('\n');
                }

                continue;
            }

            var (order, rest) = Split(words.TrimEnd());
            switch (order)
            {
                case "#ifdef":
                    parts.Push(names.Contains(rest));
                    break;
                case "#ifndef":
                    parts.Push(!names.Contains(rest));
                    break;
                case "#else" when parts.Count > 0:
                    parts.Push(!parts.Pop());
                    break;
                case "#endif" when parts.Count > 0:
                    parts.Pop();
                    break;
                case "#define" when !rest.Contains(' ', StringComparison.Ordinal):
                    _ = parts.All(p => p) && names.Add(rest);
                    break;
                case "#include":
                    if (parts.All(p => p))
                    {
                        Add(rest.Trim('"'), read, text, names);
                    }

                    break;
                default:
                    throw new FormatException($"'{words}' in {file} is not understood");
            }
        }

        if (parts.Count > 0)
        {
            throw new FormatException($"a part of {file} is not ended");
        }
    }

    private static (string Order, string Given) Split(string words)
    {
        var at = words.IndexOf(' ', StringComparison.Ordinal);
        return at < 0 ? (words, string.Empty) : (words[..at], words[(at + 1)..].Trim());
    }
}
