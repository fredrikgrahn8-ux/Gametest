using Gametest.Logic.Work;
using Gametest.Rules;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using Gametest.Rules.Services;

namespace Gametest.Services.Saving;

/// <summary>
/// The saving service of concept 16.2: answers hello, keeps the players a cell server sends on
/// <see cref="Subjects.SavingSave"/> (the newer turn wins) and gives them back on <see cref="Subjects.SavingLoad"/>.
/// The rows are in the store; a player's state is kept as its encoded hand-over, and the silo as one row of things
/// (its thing id) holding the encoded <see cref="SavedSilo"/>, which only this module reads. A save
/// from a cell server whose fencing number is old is not written and is answered <see cref="SaveReply.Fenced"/>.
/// In a world that is kept it also knows who each window is (<see cref="Subjects.SavingRemember"/> and
/// <see cref="Subjects.SavingPersons"/>), and gives back players by number (<see cref="Subjects.SavingLoadPlayers"/>).
/// </summary>
public sealed class SavingModule(ISaveStore saves, TextWriter? log = null) : ServiceModule("saving", "The only one that writes state and condition to storage"), ISavingModule, IFenceKeeper
{
    private readonly FenceGuard guard = new("saving", log);

    public FenceBook Fences => guard.Fences;

    public string FenceName => guard.Name;

    public async Task<byte[]?> AnswerSavingAsync(string subject, byte[] payload, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(payload);
        if (subject == Subjects.SavingSave && Codec.TryDecodeInternal<SaveRequest>(payload) is { } save)
        {
            if (!guard.Admits(save.Server, save.Fence, "a save"))
            {
                return Codec.EncodeInternal(new SaveReply(save.Turn, 0, 0, Fenced: true));
            }

            var rows = save.Players
                .Select(p => new SavedRow(p.Player.PlayerId, save.Server, save.Fence, save.Turn, p.CellLevel, p.CellX, p.CellZ, Codec.EncodeInternal(p.Player)))
                .ToArray();
            SavedThing? thing = null;
            if (save.Silo is { } silo)
            {
                if (silo.IsValid())
                {
                    thing = new SavedThing(Silo.ThingId, save.Server, save.Fence, save.Turn, Codec.EncodeInternal(silo));
                }
                else
                {
                    guard.Say($"{guard.Name}: a silo from cell server {save.Server} does not fit; not kept");
                }
            }

            var (counts, _) = await saves.SaveAsync(rows, thing, cancellationToken).ConfigureAwait(false);
            return Codec.EncodeInternal(new SaveReply(save.Turn, counts.Saved, counts.Kept));
        }

        if (subject == Subjects.SavingLoad && Codec.TryDecodeInternal<LoadRequest>(payload) is { } load)
        {
            var rows = await saves.LoadAsync(load.Server, cancellationToken).ConfigureAwait(false);
            var players = rows.Select(Read).OfType<SavedPlayer>().ToArray();
            var things = await saves.LoadThingsAsync(load.Server, cancellationToken).ConfigureAwait(false);
            var silo = things.Where(t => t.ThingId == Silo.ThingId).Select(ReadSilo).FirstOrDefault(r => r is not null);
            return Codec.EncodeInternal(new LoadReply(load.Server, players, silo));
        }

        // The silo is the only saved thing so far, so the row is read as a SavedSilo.
        if (subject == Subjects.SavingLoadThing && Codec.TryDecodeInternal<LoadThingRequest>(payload) is { } loadThing)
        {
            var row = await saves.LoadThingAsync(loadThing.ThingId, cancellationToken).ConfigureAwait(false);
            return Codec.EncodeInternal(row is null
                ? new LoadThingReply(loadThing.ThingId, 0)
                : new LoadThingReply(loadThing.ThingId, row.Server, ReadSilo(row)));
        }

        if (subject == Subjects.SavingPersons && Codec.TryDecodeInternal<PersonsRequest>(payload) is not null)
        {
            return Codec.EncodeInternal(await saves.LoadPersonsAsync(cancellationToken).ConfigureAwait(false));
        }

        if (subject == Subjects.SavingRemember && Codec.TryDecodeInternal<KnownPerson>(payload) is { } person)
        {
            return Codec.EncodeInternal(new RememberReply(person.PlayerId, await saves.RememberAsync(person, cancellationToken).ConfigureAwait(false)));
        }

        if (subject == Subjects.SavingLoadPlayers && Codec.TryDecodeInternal<LoadPlayersRequest>(payload) is { } loadPlayers)
        {
            var rows = await saves.LoadPlayersAsync(loadPlayers.PlayerIds, cancellationToken).ConfigureAwait(false);
            return Codec.EncodeInternal(new LoadPlayersReply(loadPlayers.PlayerIds, [.. rows.Select(Read).OfType<SavedPlayer>()]));
        }

        return null;
    }

    // A silo row whose state does not decode, or decodes invalid, is left out.
    private static SavedSilo? ReadSilo(SavedThing row) =>
        Codec.TryDecodeInternal<SavedSilo>(row.State) is { } silo && silo.IsValid() ? silo : null;

    // A row whose state does not decode, or decodes invalid, is left out.
    private static SavedPlayer? Read(SavedRow row) =>
        Codec.TryDecodeInternal<HandOver>(row.State) is { } hand
        && new SavedPlayer(hand, row.CellLevel, row.CellX, row.CellZ, row.Turn, row.Fence) is { } player
        && player.IsValid()
            ? player
            : null;
}
