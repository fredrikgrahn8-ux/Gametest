using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>How it is with one who is down where one practises (<see cref="TrialFacts"/>).</summary>
/// <param name="SecondsLeft">The seconds until one stands up; 0 when it is due, and before the server has said when.</param>
/// <param name="What">What one fell by.</param>
/// <param name="By">The place of who shot, as in "Player 1"; 0 when one was not aware of them.</param>
public sealed record TrialHere(int SecondsLeft, TrialHit What, byte By);
