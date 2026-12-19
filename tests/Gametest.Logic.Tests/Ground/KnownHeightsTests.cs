using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using Xunit.Abstractions;

namespace Gametest.Logic.Tests;

/// <summary>
/// The small world's ground at 1,000 fixed points, against the answers written on Linux in
/// tests/ground/known-heights.tsv. CI runs it on Windows and on Linux: the ground must be the same to the centimetre.
/// </summary>
public class KnownHeightsTests(ITestOutputHelper output)
{
    private const int Count = 1_000;
    private const string Header = "x_cm\tz_cm\theight_cm\tpassable";
    private const string WriteVariable = "GROUND_WRITE_KNOWN";

    [Fact]
    public void TheSmallWorldIsTheSameAsTheFile()
    {
        // Baked here, not taken from Ground.SmallWorld: a shared ground would hide every mutant after the first.
        var ground = new Ground(CoarseMap.Bake(PlanetBase.SmallWorld), PlanetBase.SmallWorld.Seed);

        var writeTo = Environment.GetEnvironmentVariable(WriteVariable);
        if (!string.IsNullOrEmpty(writeTo))
        {
            Write(ground, writeTo);
            output.WriteLine($"ground: {Count} known answers written to {writeTo}, not compared");
            return;
        }

        var rows = File.ReadAllLines(FindFile()).Select(line => line.TrimEnd('\r')).Where(line => line.Length > 0)
            .ToList();
        Assert.Equal(Header, rows[0]);
        Assert.Equal(Count, rows.Count - 1);

        var differ = 0;
        string? first = null;
        foreach (var row in rows.Skip(1))
        {
            var cells = row.Split('\t');
            var x = int.Parse(cells[0], CultureInfo.InvariantCulture);
            var z = int.Parse(cells[1], CultureInfo.InvariantCulture);
            var fileHeight = int.Parse(cells[2], CultureInfo.InvariantCulture);
            var filePassable = cells[3] == "1";
            var height = ground.HeightCm(x, z);
            var passable = ground.Passable(x, z);
            if (height == fileHeight && passable == filePassable)
            {
                continue;
            }

            differ++;
            first ??= height == fileHeight
                ? string.Create(CultureInfo.InvariantCulture,
                    $"x={x} z={z}: {height} passable={Bit(passable)} here, {fileHeight} passable={Bit(filePassable)} in the file")
                : string.Create(CultureInfo.InvariantCulture, $"x={x} z={z}: {height} here, {fileHeight} in the file");
        }

        Assert.True(differ == 0, $"ground: {differ} of {Count} points differ, first at {first}");
        output.WriteLine($"ground: {Count} of {Count} points the same on {OsWord()}");
    }

    /// <summary>
    /// The 1,000 points: the four corners of the small world, then 96 on the coarse map's grid lines (x on a line,
    /// z on a line, or both in turn), then 900 anywhere. All from SplitMix64 with seed 2026.
    /// </summary>
    internal static IEnumerable<(int X, int Z)> Points()
    {
        const int edge = CoarseMap.HalfSizeCm;
        yield return (-edge, -edge);
        yield return (edge, -edge);
        yield return (-edge, edge);
        yield return (edge, edge);

        var sequence = new SplitMix64(2026);
        for (var n = 4; n < 100; n++)
        {
            yield return (n % 3) switch
            {
                0 => (sequence.NextGridLineCm(), sequence.NextCoordinateCm()),
                1 => (sequence.NextCoordinateCm(), sequence.NextGridLineCm()),
                _ => (sequence.NextGridLineCm(), sequence.NextGridLineCm()),
            };
        }

        for (var n = 100; n < Count; n++)
        {
            yield return (sequence.NextCoordinateCm(), sequence.NextCoordinateCm());
        }
    }

    private static void Write(Ground ground, string path)
    {
        var text = new StringBuilder();
        text.Append(Header).Append('\n');
        foreach (var (x, z) in Points())
        {
            text.Append(CultureInfo.InvariantCulture, $"{x}\t{z}\t{ground.HeightCm(x, z)}\t{Bit(ground.Passable(x, z))}")
                .Append('\n');
        }

        File.WriteAllText(path, text.ToString());
    }

    private static string Bit(bool value) => value ? "1" : "0";

    private static string OsWord() => OsWord(RuntimeInformation.OSDescription);

    internal static string OsWord(string description)
    {
        if (OperatingSystem.IsWindows())
        {
            return "Windows";
        }

        if (OperatingSystem.IsLinux())
        {
            return "Linux";
        }

        if (OperatingSystem.IsMacOS())
        {
            return "macOS";
        }

        return description.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
    }

    [Fact]
    public void TheOsWordOnLinuxIsLinuxNotTheDistribution()
    {
        if (OperatingSystem.IsLinux())
        {
            Assert.Equal("Linux", OsWord("Ubuntu 24.04 LTS"));
        }
    }

    private static string FindFile()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, "tests", "ground", "known-heights.tsv");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException("tests/ground/known-heights.tsv not found above " + AppContext.BaseDirectory);
    }
}
