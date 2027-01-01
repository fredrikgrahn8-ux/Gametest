using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace Gametest.Rules.Tests;

/// <summary>
/// What the client asks the engine for in every picture it asks for by a name that it keeps: a text given instead makes a StringName or a NodePath each time, which the finalizer has to let go of (godotengine/godot#125385).
/// The files are read as text, so this does not prove that there are none. Not seen: a file that is not in the list below, where only every <c>Land*.cs</c> has to be; a node's <c>.Name</c> that is read, but in <c>PersonLook.IsClad</c>; a text that is
/// chosen or put together on the spot, comes out of a list or is declared in another file; and any call of the engine that <see cref="Told"/> does not name. A measurement of what the finalizer lets go of does see those.
/// </summary>
public class KeptNamesTests
{
    // Where the engine takes a name, or what hands one on to it.
    private const string Told = @"((Set|Get)(Instance)?ShaderParameter|Tell|TellAll|Give|reader|GetNode(OrNull)?(<\w+>)?|(Set|Get)Meta|GetBusIndex|\.Call|\.Set|\.Get)\(";

    // With a text there, or with one made on the spot.
    private const string MadeAnew = Told + @"\$?""|(GetNode(OrNull)?(<\w+>)?|GetBusIndex)\(nameof|new (StringName|NodePath)\(";

    // What hands a name on, and takes it as a text: the engine turns that into a name of its own each time, though all who call give a kept one.
    private const string TakesText = @"(Action|Func)<string\b";

    [Fact]
    public void TheDrawnGroundIsAskedForWithoutATextOfItsOwn() =>
        Assert.DoesNotContain("\"", Member(Read("GroundView.cs"), "DrawnSurface(float xMetres, float zMetres)"), StringComparison.Ordinal);

    [Fact]
    public void TheDrawnGroundIsToldByAKeptName() =>
        Assert.DoesNotContain(".Call(\"set_shader_param\"", Read("GroundView.cs"), StringComparison.Ordinal);

    [Fact]
    public void AnActionThatIsLookedUpIsAskedForByItsKeptName() =>
        Assert.DoesNotMatch(@"(IsAction\w*Pressed|GetActionStrength)\((?!actionNames\[)", Read("Match.cs"));

    [Fact]
    public void TheBonesOfABodyAreNamedOnceAndNotForEachPoint() =>
        Assert.DoesNotContain("GetBindName(bones[", Read("PlainDress.cs"), StringComparison.Ordinal);

    /// <summary>All of a file but what is found once and kept, and what is done once or when something is chosen: the members that begin so.</summary>
    [Theory]
    [InlineData("LandLight.cs")]
    [InlineData("LandSurface.cs", "public LandSurface(", "public void Show(bool on)")]
    [InlineData("LandPlants.cs", "public LandPlants(", "private static ShaderMaterial NewRock(", "private ShaderMaterial NewGrass(")]
    [InlineData("LandAir.cs", "public LandAir(", "public void Shelter(")]
    [InlineData("LandFeet.cs")]
    [InlineData("LandThings.cs", "public void Dispose()", "private static ShaderMaterial NewGlass(")]
    [InlineData("LandView.cs", "private async Task Prepare()")]
    [InlineData("LandOutpost.cs")]
    [InlineData("LandPeople.cs")]
    [InlineData("LandAlbum.cs", "private void Stand(string[] words)")]
    [InlineData("LandAlbum.Sidearm.cs")]
    [InlineData("LandFilm.cs", "public override void _Ready()", "private void Put(int which")]
    [InlineData("LandQuality.cs")]
    [InlineData("LandStart.cs")]
    [InlineData("LandSteps.cs")]
    [InlineData("LandWork.cs")]
    [InlineData("LandWreckage.cs")]
    [InlineData("HighlandSky.cs", "public HighlandSky(")]
    [InlineData("PlaceMaps.cs", "public void Take(", "public void TakeScars(", "public void TakePlace(", "public void TellAgain(", "public void ShowMarks(")]
    [InlineData("OutpostAir.cs", "public OutpostAir(")]
    [InlineData("OutpostLights.cs", "public void Bright(")]
    [InlineData("OutpostTown.cs", "private void Dress()", "internal void GiveAround(")]
    [InlineData("BuoyView.cs")]
    [InlineData("ThingSurfaces.cs", "public void Show(", "private ShaderMaterial NewMaterial(")]
    [InlineData("PersonAir.cs", "public PersonAir(Node3D parent")]
    [InlineData("PersonFace.cs", "internal static PersonFace")]
    [InlineData("PersonFigure.cs")]
    [InlineData("PersonReach.cs")]
    [InlineData("PersonTools.cs")]
    [InlineData("TraceView.cs")]
    [InlineData("WornSuit.cs", "private ShaderMaterial Of(")]
    [InlineData("Player.cs", "internal bool IsPlain")]
    [InlineData("Audio/SoundPlayer.cs", "private static void AddBuses()")]
    [InlineData("Gui/GuiStyle.cs")]
    public void WhatIsToldInEveryPictureIsToldByAKeptName(string file, params string[] once)
    {
        ArgumentNullException.ThrowIfNull(once);
        var text = Read(file);
        foreach (var member in once)
        {
            text = text.Replace(Member(text, member), string.Empty, StringComparison.Ordinal);
        }

        // A call that goes on in the next line is read as one line.
        text = Regex.Replace(text, @"\(\s+", "(");
        Assert.Empty(text.Split('\n').Where(l => Regex.IsMatch(l, MadeAnew) && !l.Contains("??=", StringComparison.Ordinal) && !l.Contains("static readonly", StringComparison.Ordinal)).Select(l => l.Trim()));
        Assert.DoesNotMatch(TakesText, text);
        // What this file declares as a string, a const or what a method is given, must not be what the engine is told by.
        var texts = Regex.Matches(text, @"\bstring\?? (\w+)").Select(m => m.Groups[1].Value).ToHashSet();
        Assert.Empty(Regex.Matches(text, Told + @"(\w+\.)*(?<given>\w+)\s*[,)]").Where(m => texts.Contains(m.Groups["given"].Value)).Select(m => m.Value));
    }

    /// <summary>A new file of the land's is read as well: it has to be put in the list above.</summary>
    [Fact]
    public void EveryFileOfTheLandIsInTheList()
    {
        var list = typeof(KeptNamesTests).GetMethod(nameof(WhatIsToldInEveryPictureIsToldByAKeptName))!.GetCustomAttributesData()
            .Where(a => a.AttributeType == typeof(InlineDataAttribute))
            .Select(a => (string)((IReadOnlyList<CustomAttributeTypedArgument>)a.ConstructorArguments[0].Value!)[0].Value!);
        var files = Directory.GetFiles(Client(), "Land*.cs").Select(f => Path.GetFileName(f)).ToArray();
        Assert.NotEmpty(files);
        Assert.Empty(files.Except(list));
    }

    /// <summary>Whether somebody has nothing on is asked of every person in every picture, and a node's name is made anew when it is read.</summary>
    [Fact]
    public void ThePartsOfAPersonAreNotAskedTheirNamesInEveryPicture() =>
        Assert.DoesNotContain(".Name", Member(Read("PersonLook.cs"), "public static bool IsClad(Node body)"), StringComparison.Ordinal);

    [Fact]
    public void TheNameOverAHeadIsWrittenOnlyWhenItChanges()
    {
        var text = Read("Player.cs");
        Assert.Single(Regex.Matches(text, @"\.Text = "));
        Assert.Matches(@"(?s)if \(said == .*return;.*said = .*\.Text = ", Member(text, "private void SayName()"));
    }

    private static string Read(string file) => File.ReadAllText(Path.Combine(Client(), file));

    /// <summary>A member of a class, from where it begins to its last brace.</summary>
    private static string Member(string text, string begins)
    {
        var from = text.IndexOf(begins, StringComparison.Ordinal);
        Assert.True(from > 0, $"there is no {begins}");
        return text[from..text.IndexOf("\n    }", from, StringComparison.Ordinal)];
    }

    private static string Client([CallerFilePath] string here = "") => Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "client");
}
