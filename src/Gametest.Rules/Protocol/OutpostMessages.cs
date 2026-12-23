using MessagePack;

namespace Gametest.Rules.Protocol;

/// <summary>
/// Server to client, reliable, to the presser only: what came of a press that the outpost has a rule for.
/// <paramref name="What"/> is a <see cref="ToldWhat"/> as a byte; <c>Gametest.Rules.OutpostText</c> has the words.
/// </summary>
[MessagePackObject]
public sealed record Told([property: Key(0)] byte What) : IMessage;

/// <summary>What a <see cref="Told"/> tells. The values are fixed.</summary>
public enum ToldWhat : byte
{
    /// <summary>Nothing.</summary>
    None = 0,

    /// <summary>A shot was not fired: the shooter or the target stands in town.</summary>
    NoShotsInTown = 1,
}
