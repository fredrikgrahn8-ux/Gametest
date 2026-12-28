using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>The moments of one who falls, calls for help, wakes and walks back to the backpack, and of one who falls where one practises, for the tests and the bench.</summary>
public static partial class GuiStates
{
    /// <summary>Each of them, in their own order.</summary>
    public static IReadOnlyList<GuiScene> WhereOneFell =>
    [
        new("down, and help can be called", Fallen(new(170) { LeavesBackpack = true })) { Still = 9 },
        new("down with nothing to lose", Fallen(new(170))) { Still = 9 },
        new("the call is held", Fallen(new(168) { LeavesBackpack = true, HoldShare = 0.55f, HoldSeconds = 1 })) { Still = 9 },
        new("the call is sent", Fallen(new(167) { LeavesBackpack = true, Calling = true })) { Still = 9 },
        new("the call was lost", Fallen(new(158) { LeavesBackpack = true, WasLost = true })) { Still = 9 },
        new("the call was lost, and E is still down", Fallen(new(160) { LeavesBackpack = true, WasLost = true }) with { E = EHeld.Over }) { Still = 9 },
        new("help is on its way", Fallen(new(14) { LeavesBackpack = true, Called = true })) { Still = 9 },
        new("you wake soon", Fallen(new(0) { LeavesBackpack = true })) { Still = 9 },
        new("down, and the server is silent", Fallen(new(14) { LeavesBackpack = true, Called = true }) with { Word = new(WordKind.Silent, 5) }) { Still = 9 },
        new("down in a trial, and who shot was seen", FallenInATrial(new(6, TrialHit.AimedShot, 1))) { Still = 9 },
        new("down in a trial, and nobody was seen", FallenInATrial(new(3, TrialHit.AimedShot, 0))) { Still = 9 },
        new("you stand up soon", FallenInATrial(new(0, TrialHit.AimedShot, 0))) { Still = 9 },
        new("whole again after a fall", new GuiState { Word = new(WordKind.WholeAgain), Suit = new(100, BodyState.Healthy) }) { Still = 0 },
        new("awake in the outpost", InTownNow with { Word = new(WordKind.Woke, 1), OwnBackpack = new(GuiSide.Right, 822), Goal = new(GoalIs.Fetch, GuiSide.Right, 820) }) { Still = 0 },
        new("the way to your backpack", new GuiState { Zone = (byte)Zone.FreeLand, OwnBackpack = new(GuiSide.Ahead, 340) }) { Still = 0 },
        new("your backpack lies by the silo", new GuiState { Silo = Two(1, 0b001, 0b010), OwnBackpack = new(GuiSide.Left, 7) }) { Still = 4 },
        new("somebody has emptied the backpack you left", new GuiState { Zone = (byte)Zone.FreeLand, Word = new(WordKind.BackpackGone) }) { Still = 0 },
        new("at your backpack", new GuiState { Backpack = Mine }) { Still = 0 },
        new("at your comrade's backpack", new GuiState { Backpack = Theirs }) { Still = 0 },
        new("your comrade's backpack, two things along", new GuiState { Backpack = Theirs with { Ore = 0, Things = 1, Fits = false, Stays = EmptiedStays.Along } }) { Still = 0 },
        new("your comrade's backpack, no room", new GuiState { Backpack = Theirs with { Fits = false, Stays = EmptiedStays.Room | EmptiedStays.Along } }) { Still = 0 },
        new("you took all of it", new GuiState { Word = Came(EmptiedWhat.Took, 450, 2) }) { Still = 0 },
        new("you took a part of it", new GuiState { Word = Came(EmptiedWhat.Took, 450, 0, 0, 2, EmptiedStays.Along), Backpack = Mine with { Ore = 0, Fits = false, Stays = EmptiedStays.Along } }) { Still = 0 },
        new("you took what there was room for", new GuiState { Word = Came(EmptiedWhat.Took, 103, 2, 397, 0, EmptiedStays.Room) }) { Still = 0 },
        new("you took what room and hands let you", new GuiState { Word = Came(EmptiedWhat.Took, 250, 1, 200, 1, EmptiedStays.Room | EmptiedStays.Along) }) { Still = 0 },
        new("there is no room for any of it", new GuiState { Word = Came(EmptiedWhat.NoRoom, 0, 0, 250, 2, EmptiedStays.Room | EmptiedStays.Along) }) { Still = 0 },
    ];

    private static BackpackHere Mine => new(Backpacks.IdOf(1, 1), 450, 2) { IsYours = true, Place = 1, Fits = true };

    private static BackpackHere Theirs => new(Backpacks.IdOf(2, 1), 450, 2) { Place = 2, Fits = true };

    private static Word Came(EmptiedWhat what, int ore = 0, int things = 0, int oreLeft = 0, int thingsLeft = 0, EmptiedStays stays = EmptiedStays.None) =>
        new(WordKind.Emptied) { Emptied = new((byte)what, ore, things, oreLeft, thingsLeft, (byte)stays) };

    private static GuiState FallenInATrial(TrialHere lies) => new() { Word = new(WordKind.Down), Trial = lies, Suit = new(0, BodyState.Downed) };

    private static GuiState Fallen(DistressHere lies) => new() { Word = new(WordKind.Down), Distress = lies, Suit = new(0, BodyState.Downed), Zone = (byte)Zone.FreeLand };
}
