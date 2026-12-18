using Gametest.Rules.Services;
using Gametest.ServiceHost;

namespace Gametest.Rules.Tests.Services;

public class ModuleSelectionTests
{
    private static readonly IReadOnlyList<IServiceModule> All = ServiceModules.All;

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void NoModulesMeansEverything(string? text)
    {
        var selection = ModuleSelection.Parse(text, All, out var refusal);

        Assert.Null(refusal);
        Assert.NotNull(selection);
        Assert.True(selection.World);
        Assert.Equal(All, selection.Services);
    }

    [Fact]
    public void WorldAlone()
    {
        var selection = ModuleSelection.Parse("world", All, out var refusal);

        Assert.Null(refusal);
        Assert.NotNull(selection);
        Assert.True(selection.World);
        Assert.Empty(selection.Services);
    }

    [Fact]
    public void OneServiceAlone()
    {
        var module = All[1];

        var selection = ModuleSelection.Parse(module.Name, All, out var refusal);

        Assert.Null(refusal);
        Assert.NotNull(selection);
        Assert.False(selection.World);
        Assert.Same(module, Assert.Single(selection.Services));
    }

    [Fact]
    public void SpacesAreTrimmed()
    {
        var selection = ModuleSelection.Parse($" world , {All[0].Name} ", All, out var refusal);

        Assert.Null(refusal);
        Assert.NotNull(selection);
        Assert.True(selection.World);
        Assert.Same(All[0], Assert.Single(selection.Services));
    }

    [Fact]
    public void UnknownNameIsRefusedWithTheKnownNames()
    {
        var selection = ModuleSelection.Parse("world,nonesuch", All, out var refusal);

        Assert.Null(selection);
        Assert.NotNull(refusal);
        Assert.Contains("nonesuch", refusal, StringComparison.Ordinal);
        Assert.Contains("world", refusal, StringComparison.Ordinal);
        foreach (var module in All)
        {
            Assert.Contains(module.Name, refusal, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void NamesAreCaseSensitive()
    {
        Assert.Null(ModuleSelection.Parse("World", All, out var refusal));
        Assert.NotNull(refusal);
    }

    [Theory]
    [InlineData("world,,economy")]
    [InlineData("world,")]
    [InlineData(" ")]
    public void EmptyItemIsRefused(string text)
    {
        Assert.Null(ModuleSelection.Parse(text, All, out var refusal));
        Assert.NotNull(refusal);
        Assert.Contains("empty", refusal, StringComparison.Ordinal);
    }

    [Fact]
    public void DuplicateIsRefused()
    {
        var name = All[0].Name;

        Assert.Null(ModuleSelection.Parse($"{name}, {name}", All, out var refusal));
        Assert.NotNull(refusal);
        Assert.Contains(name, refusal, StringComparison.Ordinal);
        Assert.Contains("twice", refusal, StringComparison.Ordinal);
    }

    [Fact]
    public void TheRunLineNamesWhatRuns()
    {
        var selection = ModuleSelection.Parse($"world,{All[0].Name}", All, out _);

        Assert.NotNull(selection);
        Assert.Equal($"service host runs: world, {All[0].Name}", selection.RunLine());
    }
}
