using Gametest.Rules.Gui;

namespace Gametest.Rules.Tests.Gui;

/// <summary>
/// What is counted as learned, and so goes after three times: counted.txt has all of it, a sentence a line. In it stands
/// only what a key does or how something works. What tells the state now, the way, or the way out may stand there only when
/// the screen still tells it, in fewer words, to one who knows the sentence. A new sentence makes the test red: read it with
/// that question before it is copied over.
/// </summary>
public class CountedTests
{
    // What some of them tell of the state or the way, and how that is still told once they are known.
    private static readonly (string Sentence, string Still)[] StillTold =
    [
        ("Open the silo", "m to the north-east"),
        ("Pack at your locker. The silo is", "m to the north-east"),
        ("has been emptied", "the silo is emptied"),
        ("sold at the counter", "sell ore at the counter"),
        ("Anyone can deliver", "anyone"),
        ("start the game again", "start the game again"),
        ("Start the game again", "start the game again"),
        ("start it again", "start the game again"),
        ("or start again", "or start again"),
        ("Stay: another takes over", "stay: another takes over"),
        ("nobody here takes more", "you keep your"),
        ("The order there still wants", "the board takes your ore"),
        ("You cannot reach it from here", "step closer"),
    ];

    [Fact]
    public void AllThatIsCountedIsInTheFile()
    {
        var counted = string.Join('\n', GuiTableTests.Cases().SelectMany(c => New(c.State)).Select(i => i.Learns).Where(l => l.Length > 0).Distinct().Order(StringComparer.Ordinal)) + '\n';
        var written = ClientProject.RepoFile("tests", "Gametest.Rules.Tests", "Gui", "counted.txt").ReplaceLineEndings("\n");
        if (counted != written)
        {
            var path = Path.Combine(AppContext.BaseDirectory, "counted-now.txt");
            File.WriteAllText(path, counted);
            var differ = counted.Split('\n').Except(written.Split('\n')).Concat(written.Split('\n').Except(counted.Split('\n')));
            Assert.Fail($"What is counted is not what counted.txt has:\n{string.Join('\n', differ)}\nAll of it is in {path}");
        }
    }

    // Only the words over the dots and the whole list of steps go; of the steps who does what is still said beside the card.
    [Fact]
    public void WhatIsKnownTakesNeitherTheStateNorTheWayWithIt()
    {
        var steps = GuiTableTests.Cases().SelectMany(c => New(c.State)).Where(i => i.Kind == GuiKind.Steps && i.Learns.Length > 0).Select(i => i.Learns).ToHashSet();
        Assert.All(steps, s => Assert.StartsWith("One person mends it", s.Replace("The ore tank can be freed while the lock is opened: one person each.", "One person mends it", StringComparison.Ordinal), StringComparison.Ordinal));
        foreach (var (name, state) in GuiTableTests.Cases())
        {
            var known = GuiNow.Of(state, GuiNow.LearnedOf(state), false);
            foreach (var item in New(state).Where(i => i.Kind != GuiKind.Steps || !steps.Overlaps(New(state).Select(s => s.Learns))))
            {
                Assert.True(known.Any(k => k.Kind == item.Kind && (k.Title == item.Title || item.Kind is GuiKind.Ability or GuiKind.Card)), $"{name}: \"{item.Title}\" is gone once it is known");
            }

            foreach (var (sentence, still) in StillTold.Where(t => New(state).Any(i => i.Why?.Contains(t.Sentence, StringComparison.Ordinal) ?? false)))
            {
                Assert.True(known.Any(k => string.Join(", ", (string[])[k.Title, .. k.Facts]).Contains(still, StringComparison.Ordinal)), $"{name}: \"{still}\" is not told once \"{sentence}\" is known");
            }
        }
    }

    private static IReadOnlyList<GuiItem> New(GuiState state) => GuiNow.Of(state, Learned.Nothing, false);
}
