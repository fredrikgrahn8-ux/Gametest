namespace Gametest.Logic.Work;

/// <summary>The kind of a job. The values are fixed; they go on the wire.</summary>
public enum JobKind : byte
{
    /// <summary>Breaching the silo.</summary>
    Breaching = 0,

    /// <summary>Repairing the lock.</summary>
    Repair = 1,
}
