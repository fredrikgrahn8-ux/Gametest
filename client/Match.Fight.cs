using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Logic.Places;
using Gametest.Rules.Bodies;
using Gametest.Rules.Fights;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;
using Gametest.Rules.Solids;
using Gametest.Rules.Sounds;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The own presses in a world with a fight, in the match. What is shown and taken back is <see cref="FightKeys"/>', and what is said of it
/// is <see cref="GameSays"/>'; here are only what the client can see for itself, the message and the sound's count. In every other world
/// there is none of it, and 1 fires as before. And everybody's shots: what of them is shown is <see cref="ShotsShown"/>', and how it looks
/// <see cref="ShotView"/>'; here is where those stand that they are about.
/// </summary>
public partial class Match
{
    private FightKeys? fight;

    // How many of the own shots have been shown. The sound follows it (SoundTally.TakeShot).
    private int shotsShown;

    // The own aim as the last picture had it, for the screen and the log.
    private OwnAim? aimShown;

    // What was told of the aim of each who takes one: the turn its shot goes in, and when that was said, in turns and by this window's clock.
    private readonly Dictionary<int, (uint GoesAt, uint ToldIn, long AtMs)> othersAim = [];

    // The own shots and those that the server tells of, for the eye and for whoever else is to know of them.
    private readonly ShotsShown shots = new();
    private ShotView? shotView;
    private ShotStage? shotStage;

    // The figures come with the Welcome. Without them nobody can tell what kind of world it is, so the match does not begin.
    private bool TakesFight(string? json)
    {
        try
        {
            fight = json is null ? null : new FightKeys(FightFile.Parse(json));
            heardSounds.IsFight = fight is not null;
            if (fight is not null)
            {
                AddChild(shotView = new ShotView { Name = "Shots" });
                shotStage = new ShotStage(id => NodeOf(id)?.MuzzleNow, id => NodeOf(id)?.ChestNow, ShareOfWay, IsSpent) { Barrel = id => NodeOf(id)?.BarrelNow };
                fightHeard.Things = new StruckThings(fight.Figures, StruckNow);
            }

            return true;
        }
        catch (InvalidDataException e)
        {
            GD.PrintErr($"match: the fight's figures could not be read: {e.Message}");
            start?.GiveUp();
            SayFault($"The fight's figures could not be read: {e.Message}");

            // It goes no further with this server, and does not stand there as a body that nobody has.
            connection?.Dispose();
            connection = null;
            QuitTimeline("the fight's figures could not be read");
            return false;
        }
    }

    private void PressBurst(long now) => PressInFight(FightAbility.ControlledBurst, WhyNot(now), now);

    private void PressCover(long now) => PressInFight(FightAbility.CoveringFire, WhyNotAim(now), now);

    private void PressInFight(FightAbility ability, FightRefusal known, long now)
    {
        if (fight?.Press(ability, known, now) is { } press)
        {
            connection?.SendReliable(press);
            GD.Print($"match: presses {ability}, number {press.Number}");
        }
    }

    // What the server would say, as far as it can be seen here, in the order that it asks. How fast one goes is measured, as there, and
    // not read off the keys: whoever carries much runs slower, and may fire. There it is
    // known a little later than here, and whoever has just stopped is waited for (Cell.StopsTurns).
    private FightRefusal WhyNot(long now) =>
        !leaving.MayShoot(serverTurn) ? FightRefusal.Pause
        : downed ? FightRefusal.Down
        : HandsAreBusy ? FightRefusal.HandsBusy
        : Signature.MovementFromSpeed((int)Math.Round(OwnSpeed() * 100)) == Movement.Running ? FightRefusal.Runs
        : !markHeld.Holds(now) ? FightRefusal.NobodyMarked
        : FightRefusal.None;

    // For a heavy shot one stands still. That is asked of the keys and not of how fast one goes, for the speed is the last step's: whoever
    // lets go and presses in the same movement is sent on, and the server waits for him to stand.
    private FightRefusal WhyNotAim(long now) =>
        !leaving.MayShoot(serverTurn) ? FightRefusal.Pause
        : downed ? FightRefusal.Down
        : HandsAreBusy ? FightRefusal.HandsBusy
        : !markHeld.Holds(now) ? FightRefusal.NobodyMarked
        : Asked() != Vector2.Zero ? FightRefusal.Moves
        : FightRefusal.None;

    // Once a picture, after the keys.
    private void LookAtFight(long now)
    {
        if (fight is null)
        {
            return;
        }

        says.LookAtMark(markHeld.Target is not null, now);
        foreach (var shown in fight.Take(now))
        {
            // An aim is no shot: the long burst is shown when it is told.
            if (!fight.IsHeavy(shown.Ability))
            {
                shotsShown += shown.Went ? 1 : 0;
                shots.Own(shown, OwnId, markHeld.FiredAt(now), now);
            }

            says.Take(shown, now);
            screenAtMs = 0;
            GD.Print($"match: {shown.Ability}, number {shown.Number}: {(shown.Went ? "goes" : $"does not go ({(shown.Why == FightRefusal.None ? "no answer" : shown.Why)})")}");
        }

        if (downed)
        {
            fight.Falls();
        }

        fight.Feet(Signature.MovementFromSpeed((int)Math.Round(OwnSpeed() * 100)) == Movement.Still, now);
        if (fight.Aim != aimShown)
        {
            aimShown = fight.Aim;
            screenAtMs = 0;
            GD.Print(aimShown is { } aim ? $"match: takes aim, {aim.For}" : "match: takes aim no more");
        }
    }

    // The own heavy shot went. What is shown of it is the shots' (ShotsShown).
    private void TakeOwnBurst(ShotsTold told)
    {
        if (fight is not null && told.Shots.Any(s => s.Shooter == OwnId && fight.IsHeavy((FightAbility)s.Ability)))
        {
            fight.Fired();
        }
    }

    // The clock goes from when it is told. That may have come late: said again, it is counted from the time that leaves less.
    private void TakeAim(Other told, long now)
    {
        var before = othersAim.GetValueOrDefault(told.PlayerId);
        if (told.AimGoesAt == 0)
        {
            othersAim.Remove(told.PlayerId);
        }
        else if (!othersAim.TryGetValue(told.PlayerId, out var aim) || aim.GoesAt != told.AimGoesAt || AimTold.LeavesLess(aim.GoesAt, aim.ToldIn, now - aim.AtMs, serverTurn))
        {
            othersAim[told.PlayerId] = (told.AimGoesAt, serverTurn, now);
        }

        // It is said at once: there is a second to do something in.
        if (othersAim.GetValueOrDefault(told.PlayerId) != before)
        {
            screenAtMs = 0;
        }
    }

    // In how many seconds the shot goes that another takes aim for, for the screen; null while he takes none, and when no server tells of
    // him any more.
    private double? AimSecondsOf(int playerId, long now)
    {
        return connection?.IsUp == true && othersAim.TryGetValue(playerId, out var aim) && AimTold.SecondsLeft(aim.GoesAt, aim.ToldIn, now - aim.AtMs) is > 0 and var left ? left : null;
    }

    // Another as the window knows him. Whoever fires a long burst stands as he aimed until it is out, at whom he fires it.
    private OtherKnown OtherKnownNow(Other? told, double speed, long now)
    {
        var playerId = told?.PlayerId ?? 0;
        var known = OtherKnown.Of(told, speed, othersAim.TryGetValue(playerId, out var aim) && AimTold.IsOn(aim.GoesAt, aim.ToldIn, now - aim.AtMs));
        return shots.FiresLongAt(playerId, now) is { } at ? known with { TakesAim = true, TakesAimAtYou = at == OwnId } : known;
    }

    // Once a picture, when all stand where they are to be drawn. Where the one who fires is not at hand, nothing of it is.
    private void ShowShots(long now)
    {
        if (shotView is not null)
        {
            shotView.Show([.. shots.Now(now).Where(s => !s.Fires || NodeOf(s.Shooter) is not null)], now, shotStage!, OwnId);
        }
    }

    private Player? NodeOf(int playerId) => playerId == OwnId ? own : others.TryGetValue(playerId, out var other) ? other.Node : null;

    private bool IsSpent(int playerId) => (playerId == OwnId ? lastYou?.Suit : othersTold.GetValueOrDefault(playerId)?.Suit) == 0;

    // Where a round ends that does not get to him: in what the server told took of the shot, or, of an own light one until it is told, in what the window finds by the same rule.
    // What nobody has said anything of, and did harm, got there.
    private RoundEnds? ShareOfWay(ShotSeenNow shot, int round, Vector3 muzzle, Vector3 chest) =>
        TakesOf(shot) is { } taken && Struck.Takes(round, ShotsShown.RoundsOf(shot.Ability), taken.Stood.By, fight!.Figures) ? EndsNow(taken, muzzle, chest) : null;

    // What takes of a shot now, by where the two are shown; null when nothing does, or while they are not at hand.
    private (Stood Stood, (int XCm, int ZCm) From, (int XCm, int ZCm) To)? TakesOf(ShotSeenNow shot)
    {
        if ((shot.Heft is not null && shot.By is null) || NodeOf(shot.Shooter) is not { } shooter || NodeOf(shot.Target) is not { } target)
        {
            return null;
        }

        var (from, to) = (WorldCmOf(shooter.Position), WorldCmOf(target.Position));
        var stood = Struck.By(SolidsHere, Ground.SmallWorld, from, to, shot.By, ShotsShown.IsOwnPress(shot, OwnId), fight!.Figures.Reach);
        return stood.By == Covered.Open ? null : (stood, from, to);
    }

    private RoundEnds EndsNow((Stood Stood, (int XCm, int ZCm) From, (int XCm, int ZCm) To) taken, Vector3 muzzle, Vector3 chest) =>
        CoverSeen.Ends(taken.Stood, SolidsHere, ground, taken.From, taken.To, muzzle, chest);

    private SolidWorld SolidsHere => SolidWorld.Of(welcome!.Silo, welcome.Outpost, welcome.Car);

    private (int XCm, int ZCm) WorldCmOf(Vector3 at) => (ground.WorldCm(at.X), ground.WorldCm(at.Z));
}
