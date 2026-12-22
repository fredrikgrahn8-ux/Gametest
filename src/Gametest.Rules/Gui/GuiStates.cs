using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;

namespace Gametest.Rules.Gui;

/// <summary>One moment for the bench to show.</summary>
/// <param name="Name">Its name.</param>
/// <param name="State">What the client would know.</param>
/// <param name="More">Whether Alt is held in it.</param>
public sealed record GuiScene(string Name, GuiState State, bool More = false);

/// <summary>
/// The twelve moments that the tests and the bench measure. That the fast way breaks the lock and that the lift takes two
/// are as in #120.
/// </summary>
public static class GuiStates
{
    private static readonly Carried TorchInHand = new(GearThings.CuttingTorch, GearPlace.Tool);
    private static readonly Carried ToolInBag = new(GearThings.TestTool, GearPlace.None);
    private static readonly Carried ToolInHand = new(GearThings.TestTool, GearPlace.Tool);
    private static readonly Carried Cassette = new(CellThings.Cassette, GearPlace.None, 7000);

    private static readonly GuiState AtTheLock = new()
    {
        InHand = GuiWords.AbilitiesOf(ThingKind.Tool),
        Carried = [ToolInHand, TorchInHand with { Place = GearPlace.None }],
        Silo = new SiloHere(1, WorkWay.Fast, Silo.Ore) { ToolNeeded = ThingKind.Tool, BreaksLock = true },
    };

    private static readonly GuiState Combat = new() { InHand = GuiWords.Carbine(0, 6), Target = new(2, 72) };

    /// <summary>The twelve, in the plan's order.</summary>
    public static IReadOnlyList<GuiScene> All { get; } =
    [
        new("empty hands", new GuiState()),
        new("carbine at rest", new GuiState { InHand = GuiWords.Carbine(0, 0) }),
        new("heard by the buoy", new GuiState { InHand = GuiWords.Carbine(0, 0), Notice = new(NoticedBy.Buoy, 1, Channels.Sound, GuiSide.Right) }),
        new("a thing to pick up", new GuiState { Thing = GearThings.CuttingTorch }),
        new("the wrong tool in hand", AtTheLock with { InHand = GuiWords.AbilitiesOf(ThingKind.Torch), Carried = [TorchInHand, ToolInBag] }),
        new("the silo's lock", AtTheLock),
        new("working", AtTheLock with { Silo = AtTheLock.Silo! with { Working = true, SecondsDone = 9 } }),
        new("the lock counts", AtTheLock with { Silo = AtTheLock.Silo! with { Working = true, SecondsDone = 17 }, Countdown = new(DisturbanceKind.LockCountdown, 8) }),
        new("the lift needs a second hand", AtTheLock with { Silo = new SiloHere(3, WorkWay.Fast, 900) { NeedsTwo = true } }),
        new("combat", Combat),
        new("the bag", new GuiState { BagOpen = true, Carried = [ToolInHand, TorchInHand with { Place = GearPlace.None, Chosen = true }, Cassette] }),
        new("Alt held in combat", Combat, true),
    ];
}
