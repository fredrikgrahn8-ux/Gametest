namespace Gametest.Rules;

/// <summary>What came of a cell taking a saved silo up (<see cref="Cell.TryTakeSiloSave"/>).</summary>
public enum SiloTake
{
    /// <summary>The silo was taken; nothing had been done in it here before.</summary>
    Taken,

    /// <summary>Refused: a step of the silo or of the repair is finished here, beyond those the silo began with (<see cref="Cell.BeginSiloAt"/>).</summary>
    WorkedHere,

    /// <summary>Refused: no silo here, the save is not valid or its step order does not fit this cell.</summary>
    DoesNotFit,
}
