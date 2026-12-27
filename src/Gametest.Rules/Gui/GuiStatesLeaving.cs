using Gametest.Logic.Outposts;

namespace Gametest.Rules.Gui;

/// <summary>The moments of one who logs out, has no connection, and comes back, for the tests and the bench.</summary>
public static partial class GuiStates
{
    /// <summary>Each of them, in their own order.</summary>
    public static IReadOnlyList<GuiScene> OfLeaving =>
    [
        new("the way out", Outdoors with { Leaving = Out() }) { Still = 0 },
        new("the way out, E held", Outdoors with { Leaving = Out() with { Held = 0.55 } }) { Still = 0 },
        new("the way out, and E was down before", Outdoors with { Leaving = Out(), E = EHeld.Over, Silo = Two(1, 0b001, 0b010) }) { Still = 4 },
        new("the way out in town", InTownNow with { Leaving = Out(0) }) { Still = 3 },
        new("the way out under threat", Outdoors with { Leaving = Out(LogOut.UnderThreatSeconds) }) { Still = 0 },
        new("logging out", Outdoors with { Leaving = Out() with { SecondsLeft = 28 } }) { Still = 0 },
        new("logged out", new GuiState { Word = new(WordKind.Lost), Out = GuiOut.LoggedOut }) { Still = 0 },
        new("the line is lost", new GuiState { Word = new(WordKind.Lost), Out = GuiOut.Lost }) { Still = 0 },
        new("in again in another window", new GuiState { Word = new(WordKind.Lost, GuiWords.InAnotherWindow) }) { Still = 0 },
        new("back where one was", Outdoors with { Word = new(WordKind.BackHere), Leaving = JustBack(30) }) { Still = 0 },
        new("just back at the silo", new GuiState { Silo = Two(0, 0, 0), Carried = [TorchInHand], Leaving = JustBack(12) }) { Still = 4 },
        new("just back, and someone is marked", Outdoors with { Target = new(2, 72), InHand = [GuiWords.AimedShot(12)], Leaving = JustBack(12) }) { Still = 9 },
        new("logging out while your comrade's lock counts", AtTheLock with { Silo = Two(1, 0b001, 0b010), Countdown = TheirLock, Leaving = Out() with { SecondsLeft = 12 } }) { Still = 7 },
        new("logging out beside a lock that is left counting", AtTheLock with { Silo = Two(1, 0b001, 0) with { BegunByOther = true, SecondsDone = 17 }, Countdown = TheirLock, Leaving = Out() with { SecondsLeft = 12 } }) { Still = 7 },
    ];

    private static GuiState Outdoors => new() { Zone = (byte)Zone.FreeLand };

    private static GuiLeaving Out(int seconds = LogOut.Seconds) => new(seconds, null, 0, 0);

    private static GuiLeaving JustBack(int seconds) => new(null, null, 0, seconds);
}
