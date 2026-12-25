using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.People;

/// <summary>The words over another player's head for what it is seen to do: plain, until the people are drawn doing it.</summary>
public static class DoingText
{
    /// <summary>What is said of one who lies there and has called.</summary>
    public const string HasCalled = "is down, and has called for help";

    /// <summary>"works: break the casing, cutting torch in hand", "waits: lift aboard", "breaching tool in hand", or empty for one who does nothing and holds the carbine.</summary>
    /// <param name="other">The other, as the server told it.</param>
    public static string Of(Other other)
    {
        ArgumentNullException.ThrowIfNull(other);
        var steps = other.WorkJob == (byte)JobKind.Repair ? LockRepair.Steps : Silo.Steps;
        var work = other.WorkStep >= 1 && other.WorkStep <= steps.Count
            ? $"{(other.WorkGoes ? "works" : "waits")}: {steps[other.WorkStep - 1].Safe.Name}"
            : string.Empty;
        var hands = (HandsHold)other.Hands switch
        {
            HandsHold.Torch => "cutting torch in hand",
            HandsHold.Tool => "breaching tool in hand",
            HandsHold.Signal => HasCalled,
            _ => string.Empty,
        };
        return string.Join(", ", new[] { work, hands }.Where(t => t.Length > 0));
    }
}
