namespace Gametest.Rules.Saving;

/// <summary>One player as kept: the cell server that saved it, its fence, the turn, the cell, and the encoded hand-over, which the store never reads.</summary>
public sealed record SavedRow(int PlayerId, int Server, long Fence, uint Turn, int CellLevel, int CellX, int CellZ, byte[] State);

/// <summary>How many rows a save wrote and how many it kept because the stored one was newer.</summary>
public readonly record struct SaveCounts(int Saved, int Kept);

/// <summary>Where the saved players are kept.</summary>
public interface ISaveStore
{
    Task<SaveCounts> SaveAsync(IReadOnlyList<SavedRow> rows, CancellationToken cancellationToken);

    Task<IReadOnlyList<SavedRow>> LoadAsync(int server, CancellationToken cancellationToken);
}

/// <summary>A module of the service host that answers the saving subjects; null when it does not own the subject.</summary>
public interface ISavingModule
{
    Task<byte[]?> AnswerSavingAsync(string subject, byte[] payload, CancellationToken cancellationToken);
}
