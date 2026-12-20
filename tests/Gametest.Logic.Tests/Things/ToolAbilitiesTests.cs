using Gametest.Logic.Things;
using Xunit;

namespace Gametest.Logic.Tests.Things;

public class ToolAbilitiesTests
{
    [Fact]
    public void TheBreachingToolFreezesTheCounterAndReadsTheLock() =>
        Assert.Equal([ToolAbility.FreezeTheCounter, ToolAbility.ReadTheLock], ToolAbilities.Of(ThingKind.Tool));

    [Fact]
    public void TheTorchCoolsTheCutAndBraces() =>
        Assert.Equal([ToolAbility.CoolTheCut, ToolAbility.Brace], ToolAbilities.Of(ThingKind.Torch));

    [Fact]
    public void NothingElseHasAbilities()
    {
        foreach (var kind in new[] { ThingKind.Crate, ThingKind.Pack, ThingKind.Cassette, ThingKind.Suit })
        {
            Assert.Empty(ToolAbilities.Of(kind));
            Assert.False(ToolAbilities.HasAbilities(kind));
        }

        Assert.True(ToolAbilities.HasAbilities(ThingKind.Tool));
        Assert.True(ToolAbilities.HasAbilities(ThingKind.Torch));
    }

    [Fact]
    public void TheSlotsAreOneAndTwo()
    {
        Assert.Equal(ToolAbility.FreezeTheCounter, ToolAbilities.InSlot(ThingKind.Tool, 1));
        Assert.Equal(ToolAbility.ReadTheLock, ToolAbilities.InSlot(ThingKind.Tool, 2));
        Assert.Equal(ToolAbility.CoolTheCut, ToolAbilities.InSlot(ThingKind.Torch, 1));
        Assert.Equal(ToolAbility.Brace, ToolAbilities.InSlot(ThingKind.Torch, 2));
    }

    [Fact]
    public void AnyOtherSlotIsNone()
    {
        foreach (var slot in new byte[] { 0, 3, 255 })
        {
            Assert.Equal(ToolAbility.None, ToolAbilities.InSlot(ThingKind.Tool, slot));
            Assert.Equal(ToolAbility.None, ToolAbilities.InSlot(ThingKind.Torch, slot));
        }

        foreach (var slot in new byte[] { 0, 1, 2, 3, 255 })
        {
            Assert.Equal(ToolAbility.None, ToolAbilities.InSlot(ThingKind.Crate, slot));
        }
    }

    [Fact]
    public void EveryToolHasExactlyTwo()
    {
        Assert.Equal(2, ToolAbilities.PerTool);
        Assert.Equal(ToolAbilities.PerTool, ToolAbilities.Of(ThingKind.Tool).Count);
        Assert.Equal(ToolAbilities.PerTool, ToolAbilities.Of(ThingKind.Torch).Count);
        var all = ToolAbilities.Of(ThingKind.Tool).Concat(ToolAbilities.Of(ThingKind.Torch)).ToArray();
        Assert.Equal(4, all.Distinct().Count());
        Assert.DoesNotContain(ToolAbility.None, all);
    }

    [Fact]
    public void EachAbilityKnowsItsTool()
    {
        foreach (var a in ToolAbilities.Of(ThingKind.Tool))
        {
            Assert.Equal(ThingKind.Tool, ToolAbilities.ToolOf(a));
        }

        foreach (var a in ToolAbilities.Of(ThingKind.Torch))
        {
            Assert.Equal(ThingKind.Torch, ToolAbilities.ToolOf(a));
        }

        Assert.Throws<ArgumentOutOfRangeException>(() => ToolAbilities.ToolOf(ToolAbility.None));
        Assert.Throws<ArgumentOutOfRangeException>(() => ToolAbilities.ToolOf((ToolAbility)9));
    }
}
