using Gametest.Logic.Things;

namespace Gametest.Rules.Tests;

// The words for the tools' abilities.
public class AbilityTextTests
{
    [Theory]
    [InlineData(ToolAbility.FreezeTheCounter, "Freeze the Counter")]
    [InlineData(ToolAbility.ReadTheLock, "Read the Lock")]
    [InlineData(ToolAbility.CoolTheCut, "Cool the Cut")]
    [InlineData(ToolAbility.Brace, "Brace")]
    public void TheFourNames(ToolAbility ability, string expected) =>
        Assert.Equal(expected, AbilityText.Name(ability));

    [Fact]
    public void NoneHasNoName()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => AbilityText.Name(ToolAbility.None));
        Assert.Throws<ArgumentOutOfRangeException>(() => AbilityText.Name((ToolAbility)200));
    }

    [Fact]
    public void TheBreachingToolsBar() =>
        Assert.Equal("breaching tool · 2: Freeze the Counter · 3: Read the Lock", AbilityText.Bar(ThingKind.Tool, 0));

    [Fact]
    public void TheTorchsBar() =>
        Assert.Equal("cutting torch · 2: Cool the Cut · 3: Brace", AbilityText.Bar(ThingKind.Torch, 0));

    [Fact]
    public void AUsedAbilitySaysSo()
    {
        Assert.Equal("breaching tool · 2: Freeze the Counter, used · 3: Read the Lock", AbilityText.Bar(ThingKind.Tool, 1));
        Assert.Equal("cutting torch · 2: Cool the Cut · 3: Brace, used", AbilityText.Bar(ThingKind.Torch, 2));
        Assert.Equal(AbilityText.Bar(ThingKind.Tool, 0), AbilityText.Bar(ThingKind.Tool, 3));
    }

    [Fact]
    public void NoToolNoBar()
    {
        Assert.Equal(string.Empty, AbilityText.Bar(null, 0));
        Assert.Equal(string.Empty, AbilityText.Bar(ThingKind.Crate, 0));
        Assert.Equal(string.Empty, AbilityText.Bar(ThingKind.Suit, 1));
    }

    [Fact]
    public void AbilitiesArePressedByKeyOrByThePadWhileWorking()
    {
        Assert.True(AbilityText.Pressed(true, false, false));
        Assert.True(AbilityText.Pressed(true, true, true));
        Assert.False(AbilityText.Pressed(false, false, true));
        Assert.True(AbilityText.Pressed(false, true, true));
        Assert.False(AbilityText.Pressed(false, true, false));
        Assert.False(AbilityText.Pressed(false, false, false));
    }

    [Fact]
    public void TheBackpackKeysRestWhileWorking()
    {
        Assert.True(AbilityText.BackpackKeysAct(false));
        Assert.False(AbilityText.BackpackKeysAct(true));
    }

    [Fact]
    public void TheUsedFlashLastsTwoSeconds() => Assert.Equal(2000, AbilityText.UsedMs);
}
