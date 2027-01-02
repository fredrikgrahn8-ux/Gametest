using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// Whether somebody's hands are free to fire. Both ways of firing ask it, a press in a fight and today's shot.
public sealed partial class Cell
{
    /// <summary>
    /// Whether a member works at something or has its hands in it, so that it fires nothing, in any world: it holds the work within
    /// the silo's reach (<see cref="Gametest.Logic.Work.Silo.InReach"/>), counted or not, and is heard as <see cref="Work"/> hears it;
    /// it runs the silo by itself (<see cref="SafelyHand"/>); or it has the open silo beside its bag (<see cref="TryBeside"/>). It is
    /// asked of what is known now, and nothing is remembered. The locker, the bank, the buyer and the board stand in town, where
    /// nothing is fired anyway (<see cref="BarredFromShooting"/>); that a list is open there, no server knows.
    /// </summary>
    /// <param name="playerId">The player.</param>
    /// <returns>True when nothing is fired from its hands; false for a player that is not a member.</returns>
    public bool HandsAreBusy(int playerId) =>
        members.TryGetValue(playerId, out var member) && HandsAreBusy(playerId, member);

    // The same of one who is just being handed on and is a member no more.
    private bool HandsAreBusy(int playerId, Member member) =>
        HoldsTheWork(member) || safelyHand == playerId || member.Beside != BesideKind.None;

    // Also at a silo that is finished: it is the work that must be let go, so whoever still holds it as the last step ends fires nothing yet.
    private bool HoldsTheWork(Member member) => IsHeard(member) && WorksAt(member.Working, member.State);

    private bool WorksAt(bool works, State at) => Silo && works && Gametest.Logic.Work.Silo.InReach(at.XCm, at.ZCm);

    // A state says that it works, or it has opened the silo or takes ore out of it. That is remembered until the fight is run (LetAimsGoAtWork), for two or three
    // states come in a turn. Whoever begins it with a press on a heavy waiting has let go of the press too (LetsGoOfAHeavy).
    private void HasPutItsHandsTo(int playerId, Member member, bool anew)
    {
        member.HasWorked = true;
        if (anew)
        {
            LetsGoOfAHeavy(playerId);
        }
    }

    // Whether a member's last state is new enough for its hold to count: a frozen or lost client does not keep working.
    private bool IsHeard(Member member) => !(Turn > member.HeardAt && Turn - member.HeardAt > WorkHeardTurns);

    private sealed partial class Member
    {
        /// <summary>Whether its hands have been at work or in something at any time since the last run of the fight, as <see cref="MostMoved"/> has its steps.</summary>
        public bool HasWorked { get; set; }
    }
}
