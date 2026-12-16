namespace Gametest.Rules;

/// <summary>The second window of the test match: what it is started with.</summary>
public static class SecondWindow
{
    private const string LogFileFlag = "--log-file";

    /// <summary>
    /// The arguments for the second process: the first window's engine arguments (those before <c>--</c>, without
    /// its own <c>--log-file</c>), a log file of its own, then <c>--</c>, slot 2 and the cluster's address.
    /// </summary>
    public static IReadOnlyList<string> Arguments(IReadOnlyList<string> engineArgs, string logFile, string address)
    {
        ArgumentNullException.ThrowIfNull(engineArgs);
        var args = new List<string>();
        for (var i = 0; i < engineArgs.Count; i++)
        {
            var arg = engineArgs[i];
            if (arg == "--")
            {
                break;
            }

            if (arg == LogFileFlag)
            {
                i++;
                continue;
            }

            args.Add(arg);
        }

        args.AddRange([LogFileFlag, logFile, "--", "--test-match-slot=2", $"--address={address}"]);
        return args;
    }
}
