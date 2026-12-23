using System.Runtime.CompilerServices;

namespace Gametest.Rules.Tests;

public class ShaderTextTests
{
    private static string Of(params (string Name, string Text)[] files) => ShaderText.Whole(files[0].Name, name => files.Single(f => f.Name == name).Text);

    [Fact]
    public void WhatIsIncludedIsSetInWhereItWasAskedFor() =>
        Assert.Equal("a;\nb;\n\nc;\n", Of(("one", "a;\n#include \"two\"\nc;"), ("two", "b;\n")));

    [Fact]
    public void OnlyWhatTheNamesAskForIsThere()
    {
        const string body = "#ifdef LAND\nland;\n#ifdef DEEP\ndeep;\n#endif\n#else\nbench;\n#endif\n#ifndef LAND\nbench too;\n#endif";
        Assert.Equal("land;\n", Of(("one", "#define LAND\n#include \"two\""), ("two", body)));
        Assert.Equal("bench;\nbench too;\n", Of(("one", body)));
    }

    [Fact]
    public void ANameThatIsGivenInAPartThatIsLeftOutIsNotThere() =>
        Assert.Equal("", Of(("one", "#ifdef A\n#define B\n#include \"nowhere\"\n#endif\n#ifdef B\nb;\n#endif")));

    [Theory]
    [InlineData("#pragma once")]
    [InlineData("#define TWICE(x) x x")]
    [InlineData("#ifdef A")]
    [InlineData("#endif")]
    public void WhatItDoesNotKnowIsRefused(string text) => Assert.Throws<FormatException>(() => Of(("one", text)));

    [Fact]
    public void TheGroundsOwnShaderComesOutWhole()
    {
        var text = ShaderText.Whole("land_ground.gdshader", name => File.ReadAllText(Path.Combine(Folder(), name)));
        Assert.DoesNotContain("\n#", text, StringComparison.Ordinal);
        Assert.StartsWith("shader_type spatial;", text, StringComparison.Ordinal);
        Assert.Contains("uniform int _region_map[1024];", text, StringComparison.Ordinal);
        Assert.Equal(1, text.Split("void vertex()").Length - 1);
        Assert.Equal(1, text.Split("void fragment()").Length - 1);
    }

    private static string Folder([CallerFilePath] string here = "") => Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "client", "materials");
}
