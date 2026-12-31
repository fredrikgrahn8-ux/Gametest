using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Places;
using Gametest.Logic.Things;
using Gametest.Logic.Work;

namespace Gametest.Rules.Sounds;

/// <summary>What is under the feet, for the ear. The rules' ground is coarser (<see cref="GroundKind"/>).</summary>
public enum Underfoot
{
    /// <summary>Grass.</summary>
    Grass,

    /// <summary>Gravel.</summary>
    Gravel,

    /// <summary>Rock.</summary>
    Rock,

    /// <summary>Mud.</summary>
    Mud,

    /// <summary>Steel plate.</summary>
    Metal,

    /// <summary>Shallow water.</summary>
    Water,
}

/// <summary>What the land gives back of a loud sound.</summary>
public enum Terrain
{
    /// <summary>Open: little comes back.</summary>
    Open,

    /// <summary>A valley: it rolls between the sides.</summary>
    Valley,
}

/// <summary>Which weapon was fired.</summary>
public enum ShotWeapon
{
    /// <summary>The carbine.</summary>
    Carbine,

    /// <summary>The rifle.</summary>
    Rifle,
}

/// <summary>What sits on the barrel's end.</summary>
public enum ShotMuzzle
{
    /// <summary>Nothing that is heard.</summary>
    Plain,

    /// <summary>A brake: it throws the sound to the sides, and one's own shot is louder.</summary>
    Brake,

    /// <summary>A slim, closed one: the shot is duller.</summary>
    Slim,
}

/// <summary>A shot that this player is told of.</summary>
/// <param name="Id">Its number, counted from 1; a number is heard once.</param>
/// <param name="Weapon">Which weapon.</param>
/// <param name="BarrelMm">How long its barrel is.</param>
/// <param name="Muzzle">What sits on it.</param>
/// <param name="Place">Where; null for the own weapon.</param>
/// <param name="Rounds">How many rounds it is: one sound, with a quieter repeat for each round after the first.</param>
/// <param name="SinceMs">For how long it has been fired when it is first told of, in milliseconds: rounds that would have been heard before that are not heard.</param>
public readonly record struct ShotSeen(int Id, ShotWeapon Weapon, int BarrelMm, ShotMuzzle Muzzle, SoundPlace? Place = null, int Rounds = 1, double SinceMs = 0);

/// <summary>A shot that did harm, where it lands.</summary>
/// <param name="Id">Its number; a number is heard once.</param>
/// <param name="Heft">Whether it is a graze, a hit or a bite.</param>
/// <param name="OnBody">Whether it lands on the body, since the suit was spent before it.</param>
/// <param name="OnOwn">Whether it lands on this player.</param>
/// <param name="Place">Where the one it lands on is; null for this player.</param>
/// <param name="LateMs">In how long it lands, in milliseconds; below 0 when it already has.</param>
/// <param name="ByOwn">Whether this player fired it.</param>
public readonly record struct HitSeen(int Id, FightHeft Heft, bool OnBody, bool OnOwn, SoundPlace? Place = null, double LateMs = 0, bool ByOwn = false)
{
    /// <summary>A hit on the own suit in a world where nobody is told more of it than that.</summary>
    /// <param name="id">Its number.</param>
    /// <returns>The hit.</returns>
    public static HitSeen Own(int id) => new(id, FightHeft.Hit, OnBody: false, OnOwn: true);
}

/// <summary>A shot of which a thing takes a part, or all.</summary>
/// <param name="Id">The shot's number; it is heard once, however many rounds are taken.</param>
/// <param name="By">How the thing covers the one it was fired at: what is thin sounds of another matter than what is solid.</param>
/// <param name="Place">Where the thing is struck.</param>
/// <param name="LateMs">In how long the first round strikes it, in milliseconds; below 0 when it already has.</param>
/// <param name="IsOwn">Whether this player fired it, or it was fired at this player.</param>
public readonly record struct StruckSeen(int Id, Covered By, SoundPlace Place, double LateMs, bool IsOwn = false);

/// <summary>How somebody in a fight is, as this player is shown it.</summary>
/// <param name="Id">The player's id.</param>
/// <param name="Body">The body: it is damaged from when the suit is spent.</param>
/// <param name="Place">Where; null for this player.</param>
/// <param name="LateMs">When it has just changed, in how long what changed it lands, in milliseconds (<see cref="FightHeard"/>).</param>
public readonly record struct BodySeen(int Id, BodyState Body, SoundPlace? Place = null, double LateMs = 0);

/// <summary>Somebody who takes aim for a heavy shot now.</summary>
/// <param name="Id">The player's id.</param>
/// <param name="Place">Where; null for this player.</param>
/// <param name="Share">How much of the aim has gone, from 0 to 1: at 1 the shot is to go.</param>
/// <param name="AtYou">Whether it is at this player.</param>
public readonly record struct AimSeen(int Id, SoundPlace? Place, double Share, bool AtYou = false);

/// <summary>Another player as this one sees it.</summary>
/// <param name="Id">The player's id.</param>
/// <param name="Place">Where.</param>
/// <param name="SpeedMetresPerSecond">The speed shown.</param>
/// <param name="Ground">The rules' ground under it.</param>
/// <param name="Surface">What is under its feet.</param>
/// <param name="ClearLine">Whether the line to it is clear.</param>
/// <param name="Strolls">Whether it strolls when it goes slowly.</param>
public readonly record struct WalkerSeen(int Id, SoundPlace Place, double SpeedMetresPerSecond, GroundKind Ground, Underfoot Surface, bool ClearLine = true, bool Strolls = false);

/// <summary>A buoy as this player is told of it.</summary>
/// <param name="Id">The buoy's id.</param>
/// <param name="Place">Where.</param>
/// <param name="Hears">Whether it hears or feels this player now.</param>
public readonly record struct BuoySeen(int Id, SoundPlace Place, bool Hears);

/// <summary>Something at work that this player is told of.</summary>
/// <param name="Id">Which, so that its sound goes on.</param>
/// <param name="Place">Where, or roughly where.</param>
/// <param name="Strength">Its sound strength when it is known; 0 when the server only says that it is heard.</param>
public readonly record struct SiteSeen(int Id, SoundPlace Place, int Strength);

/// <summary>A thing the player carries.</summary>
/// <param name="Id">The thing's id.</param>
/// <param name="Kind">What it is.</param>
public readonly record struct ThingHeld(int Id, ThingKind Kind);

/// <summary>The job at the silo as this player is told of it.</summary>
public sealed record SiloHeard
{
    /// <summary>Where the silo is.</summary>
    public SoundPlace Place { get; init; }

    /// <summary>Which job.</summary>
    public JobKind Job { get; init; }

    /// <summary>The step the player is on.</summary>
    public int Step { get; init; }

    /// <summary>The way it is worked in.</summary>
    public WorkWay Way { get; init; }

    /// <summary>Whether the work goes on now.</summary>
    public bool Working { get; init; }

    /// <summary>The steps done, one bit for each.</summary>
    public int Done { get; init; }

    /// <summary>The steps that another hand is on, one bit for each.</summary>
    public int Others { get; init; }

    /// <summary>The seconds left while the lock counts; null when it does not.</summary>
    public double? LockSeconds { get; init; }

    /// <summary>Whether the casing binds on the cut now.</summary>
    public bool Binds { get; init; }

    /// <summary>Whether the disturbance was answered.</summary>
    public bool Answered { get; init; }

    /// <summary>Whether the player's alarm sounds.</summary>
    public bool Alarm { get; init; }
}

/// <summary>
/// What the client knows this moment, as far as the ear cares. It holds nothing that the server has not told this player
/// or that the player does not do itself, so nothing that is made of it can tell more than the rules allow.
/// </summary>
public sealed record SoundSeen
{
    /// <summary>The time, in seconds; it only goes forward.</summary>
    public double Seconds { get; init; }

    /// <summary>The weather.</summary>
    public Weather Weather { get; init; }

    /// <summary>The time of day, in milliseconds as <see cref="DayClock"/> has it.</summary>
    public uint DayMs { get; init; } = DayClock.NoonMs;

    /// <summary>How high over the sea the player stands, in metres.</summary>
    public double HeightMetres { get; init; }

    /// <summary>What the land gives back.</summary>
    public Terrain Terrain { get; init; }

    /// <summary>The rules' ground under the player.</summary>
    public GroundKind Ground { get; init; }

    /// <summary>What is under the player's feet.</summary>
    public Underfoot Surface { get; init; }

    /// <summary>The own speed.</summary>
    public double SpeedMetresPerSecond { get; init; }

    /// <summary>Whether the player strolls when it goes slowly.</summary>
    public bool Strolls { get; init; }

    /// <summary>Whether all are drawn as the plain figure, whose steps are other than the two people's.</summary>
    public bool ArePlain { get; init; }

    /// <summary>What the player carries, in whole kilograms as the rules count them.</summary>
    public int LoadKg { get; init; }

    /// <summary>The things carried.</summary>
    public IReadOnlyList<ThingHeld> Things { get; init; } = [];

    /// <summary>Whether the player's lamp is wanted on.</summary>
    public bool Lamp { get; init; }

    /// <summary>The job at the silo; null when there is none near.</summary>
    public SiloHeard? Work { get; init; }

    /// <summary>The other players that are shown.</summary>
    public IReadOnlyList<WalkerSeen> Walkers { get; init; } = [];

    /// <summary>The buoys within the distance where the player is told of them.</summary>
    public IReadOnlyList<BuoySeen> Buoys { get; init; } = [];

    /// <summary>What works in the distance.</summary>
    public IReadOnlyList<SiteSeen> Sites { get; init; } = [];

    /// <summary>The outpost, when one is near.</summary>
    public SoundPlace? Outpost { get; init; }

    /// <summary>The newest shot this player is told of; its number is 0 when there was none.</summary>
    public ShotSeen Shot { get; init; }

    /// <summary>
    /// The shots that this player sees fired in a fight, each for as long as it is shown: those of others, and an own heavy one, which goes
    /// first when the server says so. An own light one is <see cref="Shot"/>, there too.
    /// </summary>
    public IReadOnlyList<ShotSeen> Fires { get; init; } = [];

    /// <summary>The hits that land: on this player, and in a fight on whoever this player sees hit.</summary>
    public IReadOnlyList<HitSeen> Hits { get; init; } = [];

    /// <summary>The shots that a thing takes of, in a fight, each for as long as it is shown.</summary>
    public IReadOnlyList<StruckSeen> Struck { get; init; } = [];

    /// <summary>Those who take aim for a heavy shot in a fight, this player too.</summary>
    public IReadOnlyList<AimSeen> Aims { get; init; } = [];

    /// <summary>How those who stand in a fight are, this player too; none where there is no fight.</summary>
    public IReadOnlyList<BodySeen> Bodies { get; init; } = [];

    /// <summary>How many times something was refused.</summary>
    public int Refusals { get; init; }

    /// <summary>How many times an ability was heard.</summary>
    public int Uses { get; init; }

    /// <summary>How many times the player changed something small, as the way of working.</summary>
    public int Changes { get; init; }

    /// <summary>Whether the helmet warns.</summary>
    public bool Warned { get; init; }

    /// <summary>Whether another window of the same test match is on this machine, so that two would sound at once.</summary>
    public bool Shares { get; init; }

    /// <summary>Whether this window has the controls. One that shares the machine and has not plays only what is its own.</summary>
    public bool Controls { get; init; } = true;

    /// <summary>Whether the window without the controls is the one that is heard, as if it had them (<see cref="HeardWindow"/>). It says nothing where there is only one.</summary>
    public bool OtherHears { get; init; }

    /// <summary>Whether only the own sounds are played here: the other window plays the world.</summary>
    public bool OwnOnly => Shares && Controls == OtherHears;

    /// <summary>Whether nothing is played here, not even that: the other window plays all that is heard.</summary>
    public bool IsSilent => Shares && Controls && OtherHears;

    /// <summary>Whether this window is heard in place of the one with the controls, and as loud as that would be.</summary>
    public bool IsHeard => Shares && !Controls && OtherHears;

    /// <summary>Whether the other window plays what its own player does.</summary>
    public bool OtherPlaysItsOwn => Shares && !OtherHears;

    /// <summary>The night and the weather as the rules have them.</summary>
    public ChannelPercents Conditions => Logic.Conditions.Of(DayClock.IsNight(DayMs), Weather);
}
