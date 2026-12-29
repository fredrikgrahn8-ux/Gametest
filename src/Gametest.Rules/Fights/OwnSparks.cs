using Gametest.Logic.Fights;

namespace Gametest.Rules.Fights;

/// <summary>
/// The sparks of what strikes the player's own body, as the player's own camera sees them. It stands behind, and the body hides its own
/// chest: so they come out from behind its outline, and are more, longer and wider the harder it was. Nobody else sees them so.
/// </summary>
/// <param name="Sparks">How many there are.</param>
/// <param name="ReachMetres">How far past the arm they come, at most, before they are out.</param>
/// <param name="WideDegrees">How far up and down from straight out they spread.</param>
/// <param name="Points">No spark is thinner than so many points of the picture.</param>
/// <param name="LastsMs">How long they are seen, in milliseconds: not longer than the shot is (<see cref="ShotsShown.Lasts"/>).</param>
/// <remarks>The figures are the AI's first, of 29 December 2026, and are for the play evening of part 5 to judge.</remarks>
public sealed record OwnSparks(int Sparks, float ReachMetres, float WideDegrees, float Points, int LastsMs)
{
    // One that goes less than this much to either side comes from ahead or from behind, about ten degrees.
    private const float Aside = 0.17f;

    // How far the arm is from the middle of the chest, on the side where it is seen the farthest out.
    private const float ArmMetres = 0.23f;

    // For so long their near end stays where they begin: one picture at twelve a second.
    private const float HeldMs = 84;

    private static readonly OwnSparks Graze = new(2, 0.20f, 10, 1.2f, 110);
    private static readonly OwnSparks Hit = new(6, 0.37f, 32, 1.8f, ShotsShown.HitMs);
    private static readonly OwnSparks Bite = new(12, 0.60f, 60, 2.4f, 240);

    /// <summary>How far from the middle of the chest they begin: inside the outline on both sides, where the body hides them, so that they are never seen to begin in the air.</summary>
    public const float RootMetres = 0.10f;

    /// <summary>What a shot of this heft strikes from the own suit. The bite has its chips besides.</summary>
    /// <param name="heft">Whether it was a graze, a hit or a bite.</param>
    public static OwnSparks Of(FightHeft heft) => heft switch { FightHeft.Graze => Graze, FightHeft.Bite => Bite, _ => Hit };

    /// <summary>Beside which side of the body they come out: the one that the shot came from, and the left when it came from ahead, from behind or from nobody knows where: the words of one's own aim are on the right.</summary>
    /// <param name="goesRight">How much the shot goes to the camera's right, -1 to 1; null when nobody sees from where it came.</param>
    /// <returns>1 for the right, -1 for the left.</returns>
    public static int SideOf(float? goesRight) => goesRight is { } right && Math.Abs(right) > Aside ? -Math.Sign(right) : -1;

    /// <summary>From where to where one of them is drawn, along its own way from where it begins.</summary>
    /// <param name="share">How much of the reach is its own, for no two are as long.</param>
    /// <param name="ageMs">How long ago it was struck, in milliseconds.</param>
    /// <returns>Its near and its far end, in metres.</returns>
    public (float From, float To) Line(float share, float ageMs)
    {
        var part = Math.Clamp(ageMs / LastsMs, 0, 1);
        var to = ArmMetres - RootMetres + (ReachMetres * share * (0.5f + (0.5f * part)));
        return (0.75f * to * Math.Clamp((ageMs - HeldMs) / (LastsMs - HeldMs), 0, 1), to);
    }
}
