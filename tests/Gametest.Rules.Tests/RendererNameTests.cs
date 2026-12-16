namespace Gametest.Rules.Tests;

public class RendererNameTests
{
    [Theory]
    [InlineData("forward_plus", "Forward+")]
    [InlineData("mobile", "Mobile")]
    [InlineData("gl_compatibility", "Compatibility")]
    [InlineData("dummy", "dummy")]
    public void MethodsHaveTheirNames(string method, string name) => Assert.Equal(name, RendererName.Name(method));

    [Fact]
    public void WhenTheRequestedRendererRunsOnlyItIsNamed() =>
        Assert.Equal("Renderer: Forward+ (vulkan)", RendererName.Describe("forward_plus", "forward_plus", "vulkan"));

    [Fact]
    public void AFallbackNamesBothAndSaysSo() =>
        Assert.Equal(
            "Renderer: Compatibility (opengl3) — requested Forward+, Godot fell back",
            RendererName.Describe("forward_plus", "gl_compatibility", "opengl3"));

    [Fact]
    public void AnUnknownMethodIsShownRaw() =>
        Assert.Equal("Renderer: dummy (d3d12) — requested Mobile, Godot fell back", RendererName.Describe("mobile", "dummy", "d3d12"));

    [Fact]
    public void WithNothingRequestedOnlyTheActualIsNamed() =>
        Assert.Equal("Renderer: Mobile (d3d12)", RendererName.Describe(null, "mobile", "d3d12"));

    [Fact]
    public void TheShortFormForTheTitle()
    {
        Assert.Equal("Forward+", RendererName.ForTitle("forward_plus", "forward_plus"));
        Assert.Equal("Compatibility, fell back from Mobile", RendererName.ForTitle("mobile", "gl_compatibility"));
        Assert.Equal("Mobile", RendererName.ForTitle(null, "mobile"));
    }

    [Theory]
    [InlineData(new[] { "--measure-renderer", "--requested-renderer=mobile" }, "mobile")]
    [InlineData(new[] { "--requested-renderer=forward_plus", "--measure-renderer" }, "forward_plus")]
    [InlineData(new[] { "--measure-renderer" }, null)]
    [InlineData(new[] { "--requested-renderer=" }, null)]
    public void TheRequestedMethodIsReadFromTheUserArguments(string[] args, string? requested) =>
        Assert.Equal(requested, RendererName.Requested(args));

    [Fact]
    public void TheRequestArgumentNamesTheMethod() =>
        Assert.Equal("--requested-renderer=mobile", RendererName.RequestArgument("mobile"));

    [Fact]
    public void CarriedArgumentsLoseAnyRenderingMethodAndStopAtTheDoubleDash() =>
        Assert.Equal(
            ["--path", "client", "--verbose"],
            RendererName.WithoutRenderingMethod(
                ["--path", "client", "--rendering-method", "mobile", "--rendering-method=forward_plus", "--verbose", "--", "--smoke"]));
}
