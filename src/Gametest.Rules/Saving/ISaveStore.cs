using Gametest.Rules.Protocol;

namespace Gametest.Rules.Saving;

/// <summary>One player as kept: the cell server that saved it, its fence, the turn, the cell, and the encoded hand-over, which the store never reads.</summary>
public sealed record SavedRow(int PlayerId, int Server, long Fence, uint Turn, int CellLevel, int CellX, int CellZ, byte[] State);

/// <summary>One thing as kept: the cell server that saved it, its fence, the turn, and the encoded state, which the store never reads.</summary>
public sealed record SavedThing(int ThingId, int Server, long Fence, uint Turn, byte[] State);

/// <summary>How many rows a save wrote and how many it kept because the stored one was newer.</summary>
public readonly record struct SaveCounts(int Saved, int Kept);

/// <summary>Where the saved players, things and persons are kept.</summary>
public interface ISaveStore
{
    Task<SaveCounts> SaveAsync(IReadOnlyList<SavedRow> rows, CancellationToken cancellationToken);

    Task<IReadOnlyList<SavedRow>> LoadAsync(int server, CancellationToken cancellationToken);

    /// <summary>Saves the players and, in the same transaction, a thing's row (when given).</summary>
    /// <returns>The players' counts, and whether the thing was written (false when kept as older or not given).</returns>
    Task<(SaveCounts Counts, bool ThingWritten)> SaveAsync(IReadOnlyList<SavedRow> rows, SavedThing? thing, CancellationToken cancellationToken);

    /// <summary>Keeps a thing's row when its turn is at least the stored one's.</summary>
    /// <returns>True when written, false when kept as older.</returns>
    Task<bool> SaveThingAsync(SavedThing row, CancellationToken cancellationToken);

    /// <summary>The rows of the things a server saved, by thing id.</summary>
    Task<IReadOnlyList<SavedThing>> LoadThingsAsync(int server, CancellationToken cancellationToken);

    /// <summary>The row of a thing whichever server wrote it, or null when there is none.</summary>
    Task<SavedThing?> LoadThingAsync(int thingId, CancellationToken cancellationToken);

    /// <summary>Everyone who has been remembered, by number, and the highest number of any of them or of any saved player (0 for none).</summary>
    Task<PersonsReply> LoadPersonsAsync(CancellationToken cancellationToken);

    /// <summary>Keeps who a window is. A number and a key each belong to one person for ever.</summary>
    /// <returns>True when it is kept, also when just that was kept before; false when the number or the key is another's.</returns>
    Task<bool> RememberAsync(KnownPerson person, CancellationToken cancellationToken);

    /// <summary>The rows of these players whichever server wrote them, by number; of all players when none is given.</summary>
    Task<IReadOnlyList<SavedRow>> LoadPlayersAsync(IReadOnlyList<int> playerIds, CancellationToken cancellationToken);
}

/// <summary>A module of the service host that answers the saving subjects; null when it does not own the subject.</summary>
public interface ISavingModule
{
    Task<byte[]?> AnswerSavingAsync(string subject, byte[] payload, CancellationToken cancellationToken);
}
