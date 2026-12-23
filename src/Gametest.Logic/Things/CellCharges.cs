namespace Gametest.Logic.Things;

/// <summary>
/// The cell server's own copy of each cell's charge: what is booked, less what is drawn and not yet sent, less what
/// is in flight to the ledger.
/// </summary>
public sealed class CellCharges
{
    private readonly SortedDictionary<int, Entry> _cells = [];

    /// <summary>Replaces the booked charge of a thing; what is drawn and in flight stays.</summary>
    public void Set(int thing, int bookedWh)
    {
        CheckThing(thing);
        ArgumentOutOfRangeException.ThrowIfNegative(bookedWh);
        var e = Get(thing);
        _cells[thing] = e with { Booked = bookedWh };
    }

    /// <summary>The charge of a thing: booked less drawn less in flight; 0 for an unknown thing.</summary>
    public int ChargeOf(int thing)
    {
        CheckThing(thing);
        var e = Get(thing);
        return e.Booked - e.Drawn - e.InFlight;
    }

    /// <summary>The watt-hours drawn and not yet taken as a lump.</summary>
    public int DrawnOf(int thing)
    {
        CheckThing(thing);
        return Get(thing).Drawn;
    }

    /// <summary>The watt-hours sent as a lump and not yet settled.</summary>
    public int InFlightOf(int thing)
    {
        CheckThing(thing);
        return Get(thing).InFlight;
    }

    /// <summary>Whether the thing has watt-hours drawn or in flight.</summary>
    public bool IsBusy(int thing)
    {
        CheckThing(thing);
        var e = Get(thing);
        return e.Drawn > 0 || e.InFlight > 0;
    }

    /// <summary>Takes up to <paramref name="wh"/> from the charge into drawn; returns what was taken.</summary>
    public int Draw(int thing, int wh)
    {
        CheckThing(thing);
        ArgumentOutOfRangeException.ThrowIfLessThan(wh, 1);
        var e = Get(thing);
        var taken = Math.Min(wh, e.Booked - e.Drawn - e.InFlight);
        if (taken <= 0)
        {
            return 0;
        }

        _cells[thing] = e with { Drawn = e.Drawn + taken };
        return taken;
    }

    /// <summary>
    /// Moves every drawn amount of 1 Wh or more into flight, lowest thing first, at most <paramref name="max"/>
    /// things; returns them.
    /// </summary>
    public IReadOnlyList<(int Thing, int Wh)> TakeLumps(int max)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(max);
        List<(int Thing, int Wh)> lumps = [];
        foreach (var (thing, e) in _cells)
        {
            if (lumps.Count >= max)
            {
                break;
            }

            if (e.Drawn >= 1)
            {
                lumps.Add((thing, e.Drawn));
            }
        }

        foreach (var (thing, wh) in lumps)
        {
            var e = _cells[thing];
            _cells[thing] = e with { Drawn = 0, InFlight = e.InFlight + wh };
        }

        return lumps;
    }

    /// <summary>A lump has been booked or refused: it leaves flight and booked alike, and the charge does not move.</summary>
    public void Settle(int thing, int wh)
    {
        CheckThing(thing);
        ArgumentOutOfRangeException.ThrowIfLessThan(wh, 1);
        var e = Get(thing);
        if (wh > e.InFlight)
        {
            throw new InvalidOperationException($"thing {thing} has {e.InFlight} Wh in flight, not {wh}.");
        }

        _cells[thing] = e with { Booked = e.Booked - wh, InFlight = e.InFlight - wh };
    }

    /// <summary>Hands the drawn out of this copy; returns the charge and the drawn it had.</summary>
    public (int ChargeWh, int DrawnWh) Release(int thing)
    {
        CheckThing(thing);
        var e = Get(thing);
        var charge = e.Booked - e.Drawn - e.InFlight;
        _cells[thing] = e with { Booked = e.Booked - e.Drawn, Drawn = 0 };
        return (charge, e.Drawn);
    }

    /// <summary>Takes a cell over with the charge and the drawn handed over; what is in flight here stays.</summary>
    public void Adopt(int thing, int chargeWh, int drawnWh)
    {
        CheckThing(thing);
        ArgumentOutOfRangeException.ThrowIfNegative(chargeWh);
        ArgumentOutOfRangeException.ThrowIfNegative(drawnWh);
        var e = Get(thing);
        _cells[thing] = new Entry(chargeWh + drawnWh + e.InFlight, drawnWh, e.InFlight);
    }

    private static void CheckThing(int thing) => ArgumentOutOfRangeException.ThrowIfLessThan(thing, 1);

    private Entry Get(int thing) => _cells.TryGetValue(thing, out var e) ? e : default;

    private readonly record struct Entry(int Booked, int Drawn, int InFlight);
}
