using System.Reflection;
using Gametest.Logic;
using Gametest.Rules.Fights;
using Gametest.Rules.Gui;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Gui;

/// <summary>Who is called what: a player by the number of the place, and he who keeps watch where one practises by what he is.</summary>
public class GuiWordsTests
{
    private const string Salvager = "the salvager";
    private static readonly OtherSeen He = new(Watch.Id, Watch.Place, 0, -3_000);
    private static readonly ClientSees Alone = new() { WorldAtMs = null, E = EHeld.No, Others = [He] };

    [Fact]
    public void HeIsCalledTheSalvager()
    {
        Assert.Equal(Salvager, GuiWords.NameOf(Watch.Place));
        Assert.Equal("The salvager sees you", Assert.Single(Shown(Alone with { Others = [He with { Notices = Perception.Seen }] })).Title);
        Assert.Equal("The salvager hears you", Assert.Single(Shown(Alone with { Others = [He with { Notices = Perception.Heard }] })).Title);
        Assert.Equal("The salvager takes aim", Assert.Single(Shown(Alone with { Others = [He with { TakesAimSeconds = 1 }] })).Title);
        Assert.Equal("covering fire from the salvager", GuiWords.HitBy(TrialHit.CoveringFire, Watch.Place));
        Assert.Equal("Your aim at the salvager. This is the share of full damage your shot does, not the chance to hit.", GuiWords.TargetWhy(Watch.Place));
    }

    // A line over the head begins with a capital, but the old screen writes "player 2" there, and him in the same way.
    [Fact]
    public void HeIsNamedOverHisHeadInBothScreens()
    {
        Assert.Equal("The salvager", NamesOver.Of(Alone, Watch.Id, Watch.Place));
        Assert.Equal("The salvager\nis leaving", NamesOver.Of(Alone with { Others = [He with { Leaves = true }] }, Watch.Id, Watch.Place));
        Assert.Equal(Salvager, NamesOver.OnTheOldScreen(Watch.Id));
        Assert.Contains("Label.Text = named ?? NamesOver.OnTheOldScreen(Number) + (doing.Length == 0 ? string.Empty : $\"\\n{doing}\");", ClientProject.RepoFile("client", "Player.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void TheOldScreensLinesNameHimToo()
    {
        Assert.Equal("The salvager sees you", PerceptionText.PerceptionLine((byte)Perception.Seen, Watch.Place));
        Assert.Equal("The salvager does not notice you", PerceptionText.PerceptionLine((byte)Perception.NotNoticed, Watch.Place));
        Assert.Equal("Lock on the salvager: 37 % · suit 60", PerceptionText.LockLine(37, Watch.Place, 60));
    }

    // Found by what they take and give, so that one that is written later is asked too, if it calls the place "place" or "by" (IsPlace): one
    // that calls it something else is not found here. Two of them are words within a line.
    [Fact]
    public void EveryTextThatNamesAPlayerNamesHimSo()
    {
        var asked = typeof(GuiWords).Assembly.GetExportedTypes()
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .Where(m => m.ReturnType == typeof(string) && m.GetParameters().Any(IsPlace))
            .ToDictionary(m => m.DeclaringType!.Name + "." + m.Name, Says);
        string[] known =
        [
            "GuiWords.AnotherHasOrder", "GuiWords.DeliverForWhy", "GuiWords.Give", "GuiWords.HitBy", "GuiWords.NameOf", "GuiWords.TakesAim", "GuiWords.TargetWhy", "GuiWords.ToTheOrderOf",
            "NamesOver.Of", "PerceptionText.LockLine", "PerceptionText.PerceptionLine",
        ];
        Assert.Equal(known, asked.Keys.Order(StringComparer.Ordinal));

        // And those that are told of him inside of something else.
        BackpackHere his = new(1, 100, 0) { Place = Watch.Place };
        asked["Whose"] = [GuiWords.Whose(his)];
        asked["WhoseTitle"] = [GuiWords.WhoseTitle(his)];
        asked["Notices"] = [.. new[] { Channels.Heat, Channels.Light, Channels.Sound }.Select(by => GuiWords.Notices(new(NoticedBy.Player, Watch.Place, by, GuiSide.Ahead)))];
        ToldWhat[] deals = [ToldWhat.DeliveredFor, ToldWhat.DeliveredForYou, ToldWhat.OrderIsNow];
        var titles = from what in deals
                     from isShort in Enumerable.Range(0, 2)
                     select GuiWords.Said(new Word(WordKind.Deal) { Told = new((byte)what, 50, 4_000, isShort), Place = Watch.Place })!.Value.Title;
        asked["Deal"] = [.. titles];
        Assert.All(asked, a =>
        {
            Assert.NotEmpty(a.Value);
            Assert.All(a.Value, says =>
            {
                Assert.Contains(Salvager, says, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("player", says, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("255", says, StringComparison.Ordinal);
                Assert.True(!says.StartsWith(Salvager, StringComparison.Ordinal) || a.Key is "GuiWords.NameOf" or "Whose", $"{a.Key} begins a line with a small letter: {says}");
            });
        });
        Assert.Equal(("The salvager's backpack", "You filled the salvager's order"), (GuiWords.WhoseTitle(his), titles.First()));
    }

    // Written out and not reckoned, so that nobody's name is changed with his.
    [Fact]
    public void PlayersAreNamedAsBefore()
    {
        for (var place = 1; place < Watch.Place; place++)
        {
            var (at, name) = ((byte)place, $"Player {place}");
            Assert.Equal<string?[]>(
                [name, $"{name} takes aim", $"{name} sees you", $"{name} hears you", $"covering fire from {name}", $"Lock on {name}: 37 % · suit 60", $"to {name}'s order", $"{name} has the order", $"{name} took the order, and is paid. The counter pays you."],
                [
                    GuiWords.NameOf(at), GuiWords.TakesAim(at), GuiWords.Notices(new(NoticedBy.Player, at, Channels.Light, GuiSide.Ahead)), PerceptionText.PerceptionLine((byte)Perception.Heard, at),
                    GuiWords.HitBy(TrialHit.CoveringFire, at), PerceptionText.LockLine(37, at, 60), GuiWords.ToTheOrderOf(at), GuiWords.AnotherHasOrder(at), GuiWords.DeliverForWhy(at),
                ]);
            Assert.Equal((name, $"Give the cell pack to {name}"), (NamesOver.Of(Alone, place, at), GuiWords.Give(Logic.Things.ThingKind.Pack, at)));
        }

        Assert.Equal(("another player", "another player"), (GuiWords.NameOf(0), NamesOver.Of(Alone, 7, 0)));
        Assert.Equal("player 255", NamesOver.OnTheOldScreen(Watch.Place));
    }

    private static IReadOnlyList<GuiItem> Shown(ClientSees sees) => GuiNow.Of(GuiMatch.StateOf(sees), Learned.Nothing, false);

    private static bool IsPlace(ParameterInfo p) => p.ParameterType == typeof(byte) && p.Name is "place" or "by";

    // All that a text can say of him: with each of the few things that the rest of what it takes can be.
    private static string[] Says(MethodInfo text)
    {
        IEnumerable<object?[]> all = [[]];
        foreach (var p in text.GetParameters())
        {
            all = [.. from given in all from value in Values(p) select (object?[])[.. given, value]];
        }

        return [.. all.Select(given => text.Invoke(null, given) as string).Where(said => !string.IsNullOrEmpty(said)).Select(said => said!)];
    }

    private static object?[] Values(ParameterInfo p) =>
        IsPlace(p) ? [Watch.Place]
        : p.ParameterType.IsEnum ? [.. Enum.GetValues(p.ParameterType).Cast<object?>()]
        : p.ParameterType == typeof(byte) ? [(byte)0, (byte)1, (byte)2]
        : p.ParameterType == typeof(ClientSees) ? [Alone]
        : p.ParameterType == typeof(int) ? [Watch.Id]
        : throw new NotSupportedException($"{p.Member.Name} takes {p.ParameterType}: say here what it can be");
}
