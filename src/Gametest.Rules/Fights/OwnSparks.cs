using Gametest.Logic.Fights;

namespace Gametest.Rules.Fights;

/// <summary>
/// The sparks of what strikes the player's own body, as the player's own camera sees them. It stands behind, and the body hides its own
/// chest: so they come out beside the body, and are more, longer and wider the harder it was. Nobody else sees them so.
/// </summary>
/// <param name="Sparks">How many there are.</param>
/// <param name="FromMetres">How far out from the middle of the chest they begin.</param>
/// <param name="ReachMetres">How much farther out they come, at most, before they are out.</param>
/// <param name="WideDegrees">How far up and down from straight out they spread.</param>
/// <param name="Points">No spark is thinner than so many points of the picture.</param>
/// <param name="LastsMs">How long they are seen, in milliseconds: not longer than the shot is (<see cref="ShotsShown.Lasts"/>).</param>
/// <remarks>The figures are the AI's first, of 29 December 2026, and are for the play evening of part 5 to judge.</remarks>
public sealed record OwnSparks(int Sparks, float FromMetres, float ReachMetres, float WideDegrees, float Points, int LastsMs)
{
    // One that goes less than this much to either side comes from ahead or from behind, about ten degrees.
    private const float Aside = 0.17f;

    private static readonly OwnSparks Graze = new(2, 0.30f, 0.30f, 10, 1.2f, 110);
    private static readonly OwnSparks Hit = new(6, 0.30f, 0.55f, 32, 1.8f, ShotsShown.HitMs);
    private static readonly OwnSparks Bite = new(12, 0.30f, 0.90f, 60, 2.4f, 240);

    /// <summary>What a shot of this heft strikes from the own suit. The bite has its chips besides.</summary>
    /// <param name="heft">Whether it was a graze, a hit or a bite.</param>
    public static OwnSparks Of(FightHeft heft) => heft switch { FightHeft.Graze => Graze, FightHeft.Bite => Bite, _ => Hit };

    /// <summary>Beside which side of the body they come out: the one that the shot came from, where that can be told.</summary>
    /// <param name="goesRight">How much the shot goes to the camera's right, -1 to 1; null when nobody sees from where it came.</param>
    /// <param name="number">The shot's number: it decides when the shot came from ahead or from behind, about as often one way as the other.</param>
    /// <returns>1 for the right, -1 for the left.</returns>
    public static int SideOf(float? goesRight, long number) => goesRight is { } right && Math.Abs(right) > Aside ? -Math.Sign(right) : number * 0.6180339887 % 1 < 0.5 ? 1 : -1;
}
