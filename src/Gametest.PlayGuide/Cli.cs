using System.Globalization;

namespace Gametest.PlayGuide;

/// <summary>The program's commands.</summary>
public static class Cli
{
    private const string Usage = """
        usage: dotnet run --project src/Gametest.PlayGuide -- <command>
          check [number]                 the rules, over one play test or all: 0 when none is broken
          page <number>                  writes the owner's page, HTML, when no rule is broken
          section <number>               writes the pull request's section; it is kept as plays/<number>.md
          check-section <number> <file>  whether the text of a pull request, in the file, holds that section
        A new play test is a copy of the nearest file in plays/, without its "played". What no rule can see: that the
        words of a step speak of one window only, and that no text asks for a second reply.
        """;

    /// <summary>Runs a command.</summary>
    /// <param name="args">The command and what it is given.</param>
    /// <param name="folder">A folder in the repository.</param>
    /// <param name="output">Where the result goes.</param>
    /// <param name="error">Where a refusal goes.</param>
    /// <returns>0 when done and well, 1 when something does not hold, 2 when it could not be done.</returns>
    public static int Run(IReadOnlyList<string> args, string folder, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);
        var number = args.Count > 1 && int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : 0;
        try
        {
            var files = PlayFiles.Above(folder);
            switch (args)
            {
                case ["check"]:
                    return Check(files, files.Numbers(), output);
                case ["check", _] when number > 0:
                    return Check(files, [number], output);
                case ["page", _] when number > 0:
                    return Make(files, number, Page.Html, output);
                case ["section", _] when number > 0:
                    return Make(files, number, Section.Markdown, output);
                case ["check-section", _, var path] when number > 0:
                    return CheckSection(files.Read(number), File.ReadAllText(Path.Combine(folder, path)), output);
                default:
                    error.WriteLine(Usage);
                    return 2;
            }
        }
        catch (Exception e) when (e is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            error.WriteLine(e.Message);
            return 2;
        }
    }

    // Nothing is made of a play test that breaks a rule: the owner never gets a page that cannot be followed.
    private static int Make(PlayFiles files, int number, Func<PlayTest, string> make, TextWriter output)
    {
        var test = files.Read(number);
        if (PlayRules.Check(test, files).Count > 0)
        {
            return Check(files, [number], output);
        }

        output.Write(make(test));
        return 0;
    }

    private static int Check(PlayFiles files, IReadOnlyList<int> numbers, TextWriter output)
    {
        var broken = 0;
        foreach (var number in numbers)
        {
            var test = files.Read(number);
            foreach (var warning in PlayRules.Warnings(test, files))
            {
                output.WriteLine($"plays/{number}.json: warning: {warning}");
            }

            var problems = PlayRules.Check(test, files);
            foreach (var problem in problems)
            {
                output.WriteLine($"plays/{number}.json: {problem}");
            }

            broken += problems.Count;
        }

        output.WriteLine(broken == 0
            ? $"{numbers.Count} play tests can be followed and answered."
            : $"{broken} things to mend.");
        return broken == 0 ? 0 : 1;
    }

    private static int CheckSection(PlayTest test, string text, TextWriter output)
    {
        var difference = Section.Difference(test, text);
        output.WriteLine(difference ?? $"The text holds what plays/{test.Pull}.json gives.");
        return difference is null ? 0 : 1;
    }
}
