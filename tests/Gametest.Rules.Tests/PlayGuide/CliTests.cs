using System.Text.Json.Nodes;
using Gametest.PlayGuide;

namespace Gametest.Rules.Tests.PlayGuide;

public class CliTests
{
    private static readonly string Number = PlaySample.Files.Numbers()[0].ToString(System.Globalization.CultureInfo.InvariantCulture);

    [Fact]
    public void ItWritesThePageAndTheSection()
    {
        Assert.StartsWith("<!DOCTYPE html>", Run(0, "page", Number), StringComparison.Ordinal);
        Assert.StartsWith(Section.Heading, Run(0, "section", Number), StringComparison.Ordinal);
    }

    [Fact]
    public void ItChecksOneAndAll()
    {
        Assert.Contains("1 play tests can be followed", Run(0, "check", Number), StringComparison.Ordinal);
        Assert.Contains($"{PlaySample.Files.Numbers().Count} play tests can be followed", Run(0, "check"), StringComparison.Ordinal);
    }

    [Fact]
    public void ItHoldsAFileAgainstTheSection()
    {
        var file = Path.GetTempFileName();
        try
        {
            File.WriteAllText(file, Run(0, "section", Number));
            Assert.Contains("holds what plays/", Run(0, "check-section", Number, file), StringComparison.Ordinal);
            File.WriteAllText(file, "Nothing.");
            Assert.Contains("no section", Run(1, "check-section", Number, file), StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void ItRefusesInWords()
    {
        Assert.Contains("usage:", Run(2), StringComparison.Ordinal);
        Assert.Contains("usage:", Run(2, "page", "x"), StringComparison.Ordinal);
        Assert.Contains("plays/999999.json is not there", Run(2, "page", "999999"), StringComparison.Ordinal);
    }

    [Fact]
    public void ItMakesNothingOfAPlayTestThatBreaksARule()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            Directory.CreateDirectory(Path.Combine(folder.FullName, "plays"));
            Directory.CreateDirectory(Path.Combine(folder.FullName, "client"));
            File.WriteAllText(Path.Combine(folder.FullName, "Gametest.slnx"), string.Empty);
            File.WriteAllText(Path.Combine(folder.FullName, "client", "project.godot"), PlaySample.Files.Text("client/project.godot"));
            File.WriteAllText(Path.Combine(folder.FullName, "plays", "shared.json"), PlaySample.Files.Text("plays/shared.json"));
            File.WriteAllText(
                Path.Combine(folder.FullName, "plays", "7.json"),
                PlaySample.Files.Text($"plays/{Number}.json").Replace("\"ask\": 1 ", "\"ask\": 99 ", StringComparison.Ordinal));

            Assert.Contains("sentence 99 is asked", RunIn(folder.FullName, 1, "page", "7"), StringComparison.Ordinal);
            Assert.Contains("sentence 99 is asked", RunIn(folder.FullName, 1, "section", "7"), StringComparison.Ordinal);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Fact]
    public void AFileThatIsNotInTheFormSaysWhere()
    {
        Assert.Contains("introo", Refused("""{ "introo": "" }""", "{}"), StringComparison.Ordinal);
        Assert.Contains("title", Refused("{}", "{}"), StringComparison.Ordinal);
        Assert.Contains("a step names one window", Changed(t => t.Steps()[1]!["in"] = new JsonArray("first", "second")), StringComparison.Ordinal);
        Assert.Contains("line 2 of the list $.starts[0].steps is null. Take it away", Changed(t => t.Steps()[1] = null), StringComparison.Ordinal);
        Assert.Contains("line 1 of the list $.sentences is null", Changed(t => t["sentences"]![0] = null), StringComparison.Ordinal);
        Assert.Contains("\"starts\" and \"sentences\" need at least one line each", Changed(t => t["starts"] = new JsonArray()), StringComparison.Ordinal);
        Assert.Contains("the shared steps \"no-such\" are not in plays/shared.json", Changed(
            t => t.Steps()[0]!["use"] = "no-such"), StringComparison.Ordinal);
    }

    private static string Changed(Action<JsonNode> change) => Assert.Throws<InvalidDataException>(() => PlaySample.With(change)).Message;

    private static string Refused(string json, string shared) =>
        Assert.Throws<InvalidDataException>(() => PlayFiles.Parse(7, json, shared)).Message;

    private static string Run(int expected, params string[] args) => RunIn(AppContext.BaseDirectory, expected, args);

    private static string RunIn(string folder, int expected, params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        Assert.Equal(expected, Cli.Run(args, folder, output, error));
        return expected == 2 ? error.ToString() : output.ToString();
    }
}
