namespace Gametest.Rules.BotCheck.Money;

/// <summary>What there is to say of an evening beside the rounds and the diary's lines; nothing, when nothing is said.</summary>
public sealed record MoneyNotes
{
    /// <summary>The numbers of the diary's lines that could not be read.</summary>
    public IReadOnlyList<int> Unreadable { get; init; } = [];

    /// <summary>The evenings that are in the diary more than once.</summary>
    public IReadOnlyList<int> Twice { get; init; } = [];

    /// <summary>What went wrong around the evening.</summary>
    public IReadOnlyList<MoneyFault> Faults { get; init; } = [];

    /// <summary>How many orders' papers are in two hands or nowhere.</summary>
    public int PapersAstray { get; init; }

    /// <summary>How many bookings of things and papers do not have both their sides.</summary>
    public int ThingBookingsOff { get; init; }

    /// <summary>Whether a stored figure of a thing or a paper is not what was booked, or is below 0. How many is not told: one place can be both.</summary>
    public bool ThingsOffTheirPlaces { get; init; }
}
