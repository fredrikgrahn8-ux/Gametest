using System.Reflection;
using System.Text.RegularExpressions;
using Gametest.Logic;
using Gametest.Logic.Places;
using Gametest.Rules.Fights;
using Gametest.Rules.Gui;

namespace Gametest.Rules.Tests.Gui;

/// <summary>
/// What is counted as learned, and so goes after three times. counted.txt has every such sentence that the game can say, a line
/// each, with what somebody judged of it:
/// <list type="bullet">
/// <item><description><c>how | …</c>: what a key does or how something works. It may go.</description></item>
/// <item><description><c>still "these words" | …</c>: it tells the state now, a way, a price, a cost or a danger, and the screen
/// goes on telling it in these words to one who knows the sentence.</description></item>
/// <item><description><c>gone "the reason" | …</c>: such a thing that goes all the same, and why. It can stand after <c>still</c> too:
/// <c>still "these words", gone "the reason" | …</c>, when a part of the sentence stays and another part goes.</description></item>
/// </list>
/// A sentence that nobody has judged makes the test red, and stands with a question mark in the file that it writes.
/// </summary>
public partial class CountedTests
{
    private static readonly Dictionary<string, (string Is, string Words, string Gone)> Judged = Read();

    private static Dictionary<string, (string Is, string Words, string Gone)> Read() => ClientProject.RepoFile("tests", "Gametest.Rules.Tests", "Gui", "counted.txt")
        .ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => Line().Match(l))
        .ToDictionary(m => m.Groups["said"].Value, m => (m.Groups["is"].Value, m.Groups["words"].Value, m.Groups["gone"].Value), StringComparer.Ordinal);

    [Fact]
    public void EverySentenceThatIsCountedIsJudged()
    {
        var counted = States().SelectMany(s => New(s.State)).Select(i => i.Learns).Where(l => l.Length > 0).Distinct().Order(StringComparer.Ordinal).ToList();
        var written = Judged.Keys.Where(k => k.Length > 0);
        if (counted.Exists(c => !Judged.ContainsKey(c)) || written.Except(counted).Any())
        {
            var path = Path.Combine(AppContext.BaseDirectory, "counted-now.txt");
            File.WriteAllLines(path, counted.Select(c => (Judged.TryGetValue(c, out var j) ? j.Is + Quoted(" ", j.Words) + Quoted(", gone ", j.Gone) : "?") + " | " + c));
            Assert.Fail($"Not judged:\n{string.Join('\n', counted.Except(written))}\nNever said:\n{string.Join('\n', written.Except(counted))}\nAll of it is in {path}");
        }

        Assert.All(Judged, j => Assert.True(j.Value is ("how", "", "") or ("still", { Length: > 3 }, _) or ("gone", { Length: > 3 }, ""), $"not judged: {j.Key}"));
    }

    private static string Quoted(string before, string words) => words.Length > 0 ? $"{before}\"{words}\"" : string.Empty;

    // A tool that is not there goes with the sentence that tells of it, or the known card has it still: somebody has said which.
    [Fact]
    public void ThatAToolIsNotThereIsJudgedWhereverItIsSaid() => Assert.All(
        Judged.Where(j => j.Key.Contains("No breaching tool", StringComparison.Ordinal) || j.Key.Contains("No cutting torch", StringComparison.Ordinal)),
        j => Assert.True(j.Value.Is == "gone" || j.Value.Gone.Length > 0, $"nobody has said why it goes that a tool is missing: {j.Key}"));

    // The explanations stand in GuiWords, and each is said in one of the states here: else nobody would have been asked of it.
    [Fact]
    public void NoExplanationIsLeftOut()
    {
        var said = States().SelectMany(s => GuiNow.Of(s.State, Learned.Nothing, false).Concat(GuiNow.Of(s.State, Learned.Nothing, true))).Select(i => i.Why).OfType<string>().ToHashSet();
        var written = typeof(GuiWords).GetFields(BindingFlags.Public | BindingFlags.Static).Select(f => (f.Name, Text: f.GetValue(null) as string))
            .Concat(typeof(GuiWords).GetProperties(BindingFlags.Public | BindingFlags.Static).Select(p => (p.Name, Text: p.GetValue(null) as string)))
            .Where(w => w.Text is not null && w.Name.EndsWith("Why", StringComparison.Ordinal)).ToList();
        Assert.NotEmpty(written);
        Assert.All(written, w => Assert.True(said.Any(s => s.Contains(w.Text!, StringComparison.Ordinal)), $"{w.Name} is said in no state: \"{w.Text}\""));
    }

    // Only the words over the dots and the whole list of steps go; of the steps who does what is still said beside the card.
    [Fact]
    public void WhatIsKnownTakesNeitherTheStateNorTheWayWithIt()
    {
        foreach (var (name, state) in States())
        {
            var (shown, known) = (New(state), GuiNow.Of(state, GuiNow.LearnedOf(state), false));
            var isList = shown.Any(i => i.Kind == GuiKind.Steps && i.Learns.Length > 0);
            foreach (var item in shown.Where(i => i.Kind != GuiKind.Steps || !isList))
            {
                Assert.True(known.Any(k => k.Kind == item.Kind && (k.Title == item.Title || item.Kind is GuiKind.Ability or GuiKind.Card)), $"{name}: \"{item.Title}\" is gone once it is known");
            }

            foreach (var learns in shown.Select(i => i.Learns).Where(l => Judged.GetValueOrDefault(l).Is == "still"))
            {
                Assert.True(known.Any(k => string.Join(", ", (string[])[k.Title, .. k.Facts, k.Aside]).Contains(Judged[learns].Words, StringComparison.Ordinal)), $"{name}: \"{Judged[learns].Words}\" is not told once \"{learns}\" is known");
            }
        }
    }

    private static IEnumerable<(string Name, GuiState State)> States() => GuiTableTests.Cases()
        .Concat(GuiHoldTests.States().Select(s => ("a step", s)))
        .Concat(Enum.GetValues<BodyState>().Select(b => ("the suit", new GuiState { Suit = new(b == BodyState.Healthy ? 74 : 0, b) })))
        .Append(("the suit in a fight", new GuiState { Suit = new(74, BodyState.Healthy), InFight = true }))
        .Append(("a spent suit", new GuiState { Suit = new(0, BodyState.Healthy) }))
        .Concat(Enum.GetValues<Covered>().SelectMany(c => new[] { InCover(c, 2, 74), InCover(c, Watch.Place, 0) }).Select(s => ("cover", s)));

    private static GuiState InCover(Covered cover, byte target, int suit) =>
        new() { InFight = true, Target = new(target, 72) { Cover = cover }, Suit = new(suit, suit > 0 ? BodyState.Healthy : BodyState.Damaged) { Cover = cover } };

    private static IReadOnlyList<GuiItem> New(GuiState state) => GuiNow.Of(state, Learned.Nothing, false);

    [GeneratedRegex("^(?<is>how|still|gone|\\?)( \"(?<words>[^\"]+)\")?(, gone \"(?<gone>[^\"]+)\")? \\| (?<said>.+)$")]
    private static partial Regex Line();
}
