namespace Gametest.Logic.Ledger;

/// <summary>Who holds a thing now, and where it lies when that is the ground.</summary>
/// <param name="Asset">The thing, <c>crate-&lt;id&gt;</c>.</param>
/// <param name="Owner">The holder's account text: <c>ground</c>, <c>player:&lt;id&gt;</c> <c>locker:&lt;player&gt;</c>, <c>vault</c>, <c>thing:&lt;id&gt;</c> for what lies in a backpack or the silo, or <see cref="LedgerAccount.ThrownAway"/> for what is gone for good.</param>
/// <param name="XCm">Where on the ground it lies, in centimetres; 0 unless the owner is the ground.</param>
/// <param name="ZCm">Where on the ground it lies, in centimetres; 0 unless the owner is the ground.</param>
/// <param name="ChargeWh">The cells balance of <c>thing:&lt;id&gt;</c>, in watt-hours; 0 for a thing never charged.</param>
/// <param name="Placed">For a backpack on the ground (<see cref="Outposts.Backpacks"/>), a number that grows with each one left: of two the higher was left last; 0 otherwise.</param>
public sealed record ThingHolding(string Asset, string Owner, int XCm, int ZCm, long ChargeWh = 0, long Placed = 0);
