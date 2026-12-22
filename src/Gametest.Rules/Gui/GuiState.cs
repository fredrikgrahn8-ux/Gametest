using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>What the client knows that bears on the screen. Everything left out is not there.</summary>
public sealed record GuiState
{
    /// <summary>The abilities of what is in hand, keys 1 and 2; empty for empty hands.</summary>
    public IReadOnlyList<AbilityNow> InHand { get; init; } = [];

    /// <summary>Whether the abilities in hand changed in the last two seconds.</summary>
    public bool InHandChanged { get; init; }

    /// <summary>Everything carried, in hand and worn too, with the place of each.</summary>
    public IReadOnlyList<Carried> Carried { get; init; } = [];

    /// <summary>The tool on its way to the hand, or null.</summary>
    public Coming? Coming { get; init; }

    /// <summary>Whether the bag is open.</summary>
    public bool BagOpen { get; init; }

    /// <summary>The thing within reach to pick up, or null.</summary>
    public CrateRecipe? Thing { get; init; }

    /// <summary>The silo, when it is within reach, or null.</summary>
    public SiloHere? Silo { get; init; }

    /// <summary>The comrade within reach and what E gives them, or null.</summary>
    public ComradeHere? Comrade { get; init; }

    /// <summary>The countdown, or null.</summary>
    public Countdown? Countdown { get; init; }

    /// <summary>Who notices the player, or null.</summary>
    public Notice? Notice { get; init; }

    /// <summary>The marked target, or null.</summary>
    public Target? Target { get; init; }
}

/// <summary>An ability of what is in hand.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Does">What it does, in one sentence.</param>
/// <param name="ReadyInSeconds">The seconds until it is ready, 0 when it is.</param>
public sealed record AbilityNow(string Name, string Does, int ReadyInSeconds = 0);

/// <summary>A carried thing.</summary>
/// <param name="Recipe">The thing's recipe.</param>
/// <param name="Place">Where it is; none for in the bag.</param>
/// <param name="ChargeWh">Its charge in watt-hours.</param>
/// <param name="Chosen">Whether it is the one chosen in the open bag.</param>
public sealed record Carried(CrateRecipe Recipe, GearPlace Place, int ChargeWh = 0, bool Chosen = false);

/// <summary>A tool on its way to the hand.</summary>
/// <param name="Tool">The tool.</param>
/// <param name="SecondsLeft">The seconds left.</param>
public sealed record Coming(ThingKind Tool, int SecondsLeft);

/// <summary>The silo as one stands at it.</summary>
/// <param name="StepsDone">The step one is at, counted from 0; the number of steps when the silo is open.</param>
/// <param name="Way">The chosen way.</param>
/// <param name="Ore">The ore in it.</param>
public sealed record SiloHere(int StepsDone, WorkWay Way, int Ore)
{
    /// <summary>The seconds worked into the step.</summary>
    public int SecondsDone { get; init; }

    /// <summary>Whether the player is working it now.</summary>
    public bool Working { get; init; }

    /// <summary>What holds up the work; another hand on the silo is <see cref="JobPause.OtherHand"/>.</summary>
    public JobPause Pause { get; init; }

    /// <summary>Whether someone else left the step half done, so that it starts again.</summary>
    public bool BegunByOther { get; init; }

    /// <summary>Whether the way chosen breaks the lock.</summary>
    public bool BreaksLock { get; init; }

    /// <summary>Whether the step takes two and the second person is not at it yet. Both hold E.</summary>
    public bool NeedsTwo { get; init; }

    /// <summary>The tool that answers what can happen in the step in this way, or null when none is needed.</summary>
    public ThingKind? ToolNeeded { get; init; }
}

/// <summary>A comrade to give to.</summary>
/// <param name="Place">The comrade's place, as in "Player 2".</param>
/// <param name="Gives">What is given.</param>
public sealed record ComradeHere(byte Place, ThingKind Gives);

/// <summary>A countdown that must be answered.</summary>
/// <param name="Kind">What counts.</param>
/// <param name="SecondsLeft">The seconds left.</param>
public sealed record Countdown(DisturbanceKind Kind, int SecondsLeft);

/// <summary>Who can notice the player.</summary>
public enum NoticedBy
{
    /// <summary>A buoy.</summary>
    Buoy,

    /// <summary>Another player.</summary>
    Player,
}

/// <summary>The side something comes from, as the player looks.</summary>
public enum GuiSide
{
    /// <summary>The left.</summary>
    Left,

    /// <summary>The right.</summary>
    Right,

    /// <summary>Ahead.</summary>
    Ahead,

    /// <summary>Behind.</summary>
    Behind,
}

/// <summary>Someone notices the player.</summary>
/// <param name="Who">A buoy or a player.</param>
/// <param name="Id">The buoy's id or the player's place.</param>
/// <param name="By">By what; none is no notice.</param>
/// <param name="Side">From which side.</param>
public sealed record Notice(NoticedBy Who, byte Id, Channels By, GuiSide Side);

/// <summary>The marked target.</summary>
/// <param name="Place">The target's place, as in "Player 2".</param>
/// <param name="LockPercent">The lock's quality, 0 to 100.</param>
public sealed record Target(byte Place, int LockPercent);
