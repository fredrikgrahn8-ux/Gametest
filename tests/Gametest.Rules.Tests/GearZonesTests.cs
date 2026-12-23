using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>Where the seventeen slots lie on a body: no two in the same room, and nobody with a hole.</summary>
public class GearZonesTests
{
    private static readonly GearSlot[] Slots = Enum.GetValues<GearSlot>();
    private static readonly BodyZone[] Zones = [.. Enum.GetValues<BodyZone>().Where(z => z != BodyZone.None)];

    [Fact]
    public void ThereAreSeventeenSlotsAndEachHasAPlace()
    {
        Assert.Equal(17, Slots.Length);
        Assert.All(Slots, slot => Assert.Contains(GearZones.All, layer => layer.Slot == slot));
    }

    [Fact]
    public void NoTwoPartsShareRoom()
    {
        foreach (var zone in Zones)
        {
            foreach (var side in new[] { GearSide.Left, GearSide.Right })
            {
                var layers = GearZones.On(zone, side);
                Assert.All(layers, layer => Assert.True(layer.ToMm > layer.FromMm));
                Assert.All(layers.Zip(layers.Skip(1)), pair => Assert.True(pair.First.ToMm <= pair.Second.FromMm, $"{pair.First.Slot} and {pair.Second.Slot} on {zone}, {side}"));
            }
        }
    }

    [Fact]
    public void TheUndersuitIsInnermostAndLeavesHeadAndHandsBare()
    {
        var bare = BodyZone.Crown | BodyZone.Face | BodyZone.Hands;

        Assert.All(Zones.Where(z => !bare.HasFlag(z)), zone => Assert.Equal(GearSlot.Undersuit, GearZones.On(zone, GearSide.Left)[0].Slot));
        Assert.All(Zones.Where(z => bare.HasFlag(z)), zone => Assert.DoesNotContain(GearZones.On(zone, GearSide.Left), layer => layer.Slot == GearSlot.Undersuit));
    }

    [Fact]
    public void WhateverIsWornLeavesNobodyWithAHole()
    {
        // All choices of what one can have on, some 131,000.
        for (var choice = 0; choice < 1 << Slots.Length; choice++)
        {
            var worn = new HashSet<GearSlot>(Slots.Where((_, i) => (choice >> i & 1) == 1));
            var hidden = GearZones.HiddenUnder(worn);
            var cover = GearZones.All.Where(l => l.Closed && l.Slot != GearSlot.Undersuit && worn.Contains(l.Slot)).Aggregate(BodyZone.None, (all, l) => all | l.Zones);
            if (hidden != cover)
            {
                Assert.Fail($"with {string.Join(", ", worn)} is hidden {hidden}, and covered {cover}");
            }
        }
    }

    [Fact]
    public void WhatIsHiddenSaysByWhat()
    {
        HashSet<GearSlot> worn = [GearSlot.Undersuit, GearSlot.ChestPlate, GearSlot.Boots, GearSlot.Cloak];

        Assert.Equal(GearSlot.ChestPlate, GearZones.HiddenBy(BodyZone.Chest, worn));
        Assert.Equal(GearSlot.Boots, GearZones.HiddenBy(BodyZone.Feet, worn));
        // A cape covers the shoulders and is open below: what is under it is still drawn.
        Assert.Null(GearZones.HiddenBy(BodyZone.UpperArms, worn));
        Assert.Null(GearZones.HiddenBy(BodyZone.Hands, worn));
    }

    [Fact]
    public void AFaceIsNeverHiddenByAnOpenHelmet() => Assert.Null(GearZones.HiddenBy(BodyZone.Face, new HashSet<GearSlot>(Slots)));

    [Fact]
    public void AModuleHasAHipOfItsOwn()
    {
        Assert.Contains(GearZones.On(BodyZone.Hips, GearSide.Left), layer => layer.Slot == GearSlot.ModuleOne);
        Assert.DoesNotContain(GearZones.On(BodyZone.Hips, GearSide.Right), layer => layer.Slot == GearSlot.ModuleOne);
        Assert.Contains(GearZones.On(BodyZone.Hips, GearSide.Right), layer => layer.Slot == GearSlot.ModuleTwo);
    }
}
