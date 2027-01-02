using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Rules.Fights;
using Gametest.Rules.Gui;
using Gametest.Rules.Solids;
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

    private void PressBurst(long now)
    {
        if (fight?.Press(FightAbility.ControlledBurst, WhyNot(now), now) is { } press)
        {
            connection?.SendReliable(press);
            GD.Print($"match: presses {FightAbility.ControlledBurst}, number {press.Number}");
        }
    }

    // What the server would say, as far as it can be seen here, in the order that it asks. How fast one goes is measured, as there, and
    // not read off the keys: whoever carries much runs slower, and may fire. There it is
    // known a little later than here, and whoever has just stopped is waited for (Cell.StopsRunningTurns).
    private FightRefusal WhyNot(long now) =>
        !leaving.MayShoot(serverTurn) ? FightRefusal.Pause
        : downed ? FightRefusal.Down
        : HandsAreBusy ? FightRefusal.HandsBusy
        : Signature.MovementFromSpeed((int)Math.Round(OwnSpeed() * 100)) == Movement.Running ? FightRefusal.Runs
        : !markHeld.Holds(now) ? FightRefusal.NobodyMarked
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
            shotsShown += shown.Went ? 1 : 0;
            shots.Own(shown, OwnId, markHeld.FiredAt(now), now);
            says.Take(shown, now);
            screenAtMs = 0;
            GD.Print($"match: {shown.Ability}, number {shown.Number}: {(shown.Went ? "goes" : $"does not go ({(shown.Why == FightRefusal.None ? "no answer" : shown.Why)})")}");
        }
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

    // What did harm got there. Of all else nothing is told, and it is judged here as the server does: from where the one stands to where the other does.
    private double ShareOfWay(ShotSeenNow shot, Vector3 muzzle, Vector3 chest)
    {
        if (shot.Heft is not null || NodeOf(shot.Shooter) is not { } shooter || NodeOf(shot.Target) is not { } target)
        {
            return 1;
        }

        var (from, to) = (Cm(shooter.Position), Cm(target.Position));
        var stops = SolidWorld.Of(welcome!.Silo, welcome.Outpost, welcome.Car).StopsAt(Ground.SmallWorld, from.X, from.Z, to.X, to.Z);
        return ShotWay.Share(stops, from, to, Cm(muzzle), Cm(chest));

        (int X, int Z) Cm(Vector3 at) => (ground.WorldCm(at.X), ground.WorldCm(at.Z));
    }
}
