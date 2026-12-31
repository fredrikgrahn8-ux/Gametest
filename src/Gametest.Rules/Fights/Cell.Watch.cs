using Gametest.Logic;
using Gametest.Logic.Fights;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

// Somebody in the cell whom no window steers: the one who keeps watch where one practises. He is a member, so that he is seen, heard,
// marked, hit, felled and stood up again by the rules that everybody goes by, and he goes over to a neighbour with the copies.
//
// What sets him apart is said here and asked by IsWatch: he is in no save, is handed over to nobody though he may stand on a neighbour's
// ground, is given nothing, does not let a town's clock go, and what a tick makes for him is kept here (WatchSees) and told to nobody.
// He has no client: no turn has been heard of him before he is steered for the first time.
public sealed partial class Cell
{
    // The turn he was born here in, while he is here.
    private uint watchBornIn;

    /// <summary>
    /// Somebody keeps watch in this world, where the cell server that owns his first post bears him (<see cref="KeepWatch"/>); null by
    /// default, and then there is nobody. He needs a <see cref="Fight"/> and a <see cref="Trial"/>.
    /// </summary>
    public WatchWorld? Watch { get; init; }

    /// <summary>
    /// What the last <see cref="Tick"/> made for the one who keeps watch, as it makes one for every member: all that he may know of
    /// others. Null while he is not here.
    /// </summary>
    public WorldState? WatchSees { get; private set; }

    /// <summary>The <see cref="Members"/> that a player steers: all but the one who keeps watch.</summary>
    public IReadOnlyList<(int PlayerId, State State)> Steered => [.. members.Where(m => !IsWatch(m.Key)).Select(m => (m.Key, m.Value.State))];

    /// <summary>
    /// Sees to it that the one who keeps watch is here when he is this server's, and else is not. It is asked in every turn, before
    /// <see cref="RunFight"/>. He is born at his first post, whole and with nobody marked, wherever he was seen until then, and let go
    /// as somebody who left: he takes nothing along from server to server. At his birth nobody here has him marked or remembers to have
    /// seen him, and whoever comes here later with a mark from before it has nobody marked. A server where he is not born keeps the
    /// marks on him that it has, and takes those that come to it, but for a hand-over that goes again (<see cref="Adopt"/>). Nothing
    /// without a <see cref="Watch"/>.
    /// </summary>
    /// <param name="turn">The turn.</param>
    /// <param name="isMine">Whether his first post is this server's.</param>
    /// <returns>The leave message for each player here, when he is let go, and when he is born who was seen in another place.</returns>
    /// <exception cref="InvalidOperationException">There is a <see cref="Watch"/> in a world without a fight or without a trial.</exception>
    public IReadOnlyList<(int PlayerId, PlayerLeft Message)> KeepWatch(uint turn, bool isMine)
    {
        if (Watch is not { } world)
        {
            return [];
        }

        if (Fight is null || Trial is null)
        {
            throw new InvalidOperationException($"Somebody keeps watch, and the world has no {(Fight is null ? nameof(Fight) : nameof(Trial))}.");
        }

        var isHere = members.ContainsKey(Fights.Watch.Id);
        if (isMine == isHere)
        {
            return [];
        }

        // A mark is by number, and would go on to the one who is born.
        foreach (var marker in locks.Where(l => l.Value.Target == Fights.Watch.Id).Select(l => l.Key).ToList())
        {
            Unmark(marker);
        }

        if (isHere)
        {
            WatchSees = null;
            return Leave(Fights.Watch.Id);
        }

        var wasSeen = Seen().Any(o => o.PlayerId == Fights.Watch.Id);
        foreach (var member in members.Values)
        {
            member.Forget(Fights.Watch.Id);
        }

        watchBornIn = turn;
        Add(Fights.Watch.Id, new Member(world.FirstPost, null, Fights.Watch.Place, HelmetKind.Simple, Condition.Fresh, 0, new TurnCredit(turn)));
        return wasSeen ? [.. Steered.Select(m => (m.PlayerId, new PlayerLeft(Fights.Watch.Id)))] : [];
    }

    // Whether this is he, and not a player: his number is his only where somebody keeps watch.
    private bool IsWatch(int playerId) => playerId == Fights.Watch.Id && Watch is not null;

    // The fighter of one who comes here, from a save or a hand-over. A mark is by number: one from before the one who keeps watch was
    // born here is on whoever kept it before him, somewhere else, and it is let go. That goes for the turn he was born in too, for nobody
    // had seen him then. Of a hand-over that goes again nobody knows which of them its sender still saw, so there it is always let go.
    // An aim at him from before that is at nobody: whoever marks the new one begins it over (Fighter.AimsAt).
    private FighterSaved WithoutAnOldMark(FighterSaved he, uint madeIn, bool again)
    {
        var isOld = again || (members.ContainsKey(Fights.Watch.Id) && madeIn <= watchBornIn);
        if (isOld && IsWatch(he.AimsAt))
        {
            he = he with { AimsAt = 0 };
        }

        return isOld && IsWatch(he.Marked) ? he with { Marked = 0, Lock = 0 } : he;
    }

    // What the tick has made goes to the players, and his to him.
    private IReadOnlyList<(int PlayerId, WorldState Message)> KeepsWhatHeSees(IReadOnlyList<(int PlayerId, WorldState Message)> states)
    {
        if (Watch is null)
        {
            return states;
        }

        WatchSees = states.Where(s => IsWatch(s.PlayerId)).Select(s => s.Message).SingleOrDefault();
        return [.. states.Where(s => !IsWatch(s.PlayerId))];
    }
}
