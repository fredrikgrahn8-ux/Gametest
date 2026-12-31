using System.Text.Json.Serialization;

namespace Gametest.PlayGuide;

/// <summary>A text in the owner's language and in the documents' language.</summary>
/// <param name="Sv">Swedish, for the page.</param>
/// <param name="En">English, for the pull request.</param>
public sealed record Both(string Sv, string En);

/// <summary>Where a step is done. Every step names one.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<Window>))]
public enum Window
{
    /// <summary>The first window of the test match: "Vänster" on the page.</summary>
    [JsonStringEnumMemberName("first")] First,

    /// <summary>The second window of the test match: "Höger" on the page.</summary>
    [JsonStringEnumMemberName("second")] Second,

    /// <summary>The only window of "Start alone", which has the controls all the time.</summary>
    [JsonStringEnumMemberName("alone")] Alone,

    /// <summary>Both windows of the test match, where it is not known which has the controls: to look, to close.</summary>
    [JsonStringEnumMemberName("both")] Both,

    /// <summary>The window logged in on the development machine.</summary>
    [JsonStringEnumMemberName("server")] Server,

    /// <summary>PowerShell on the target machine, where "play" is run.</summary>
    [JsonStringEnumMemberName("powershell")] PowerShell,

    /// <summary>The guide itself.</summary>
    [JsonStringEnumMemberName("page")] Page,

    /// <summary>GitHub, in a browser.</summary>
    [JsonStringEnumMemberName("github")] GitHub,

    /// <summary>The conversation with the AI.</summary>
    [JsonStringEnumMemberName("chat")] Chat,
}

/// <summary>What the number keys are in a step where they answer no countdown.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<Numbers>))]
public enum Numbers
{
    /// <summary>The rows of an open locker or bank.</summary>
    [JsonStringEnumMemberName("rows")] Rows,

    /// <summary>A shot at the one who is marked.</summary>
    [JsonStringEnumMemberName("shots")] Shots,
}

/// <summary>A countdown that comes in a step: the page warns of it before it comes.</summary>
/// <param name="In">About how many seconds after the step is begun it comes.</param>
/// <param name="Sees">The words on the screen when it comes.</param>
/// <param name="Press">The key that answers it.</param>
/// <param name="Missed">Swedish: what happens, and what to do, when it was not answered in time.</param>
/// <param name="At">Swedish: what the screen shows at that moment, such as "när Vänster visar 15 s"; null for nothing.</param>
/// <param name="As">Swedish: what it looks like and where, such as "ett kort nere i mitten"; null for the old screen's orange line.</param>
public sealed record Ready(int In, string Sees, string Press, string Missed, string? At = null, string? As = null);

/// <summary>A new sentence file, handed to the owner to put on main: GitHub's page opens with it filled in.</summary>
/// <param name="Name">sentences/&lt;name&gt;.feature.</param>
/// <param name="Text">The whole text.</param>
public sealed record NewFile(string Name, string Text);

/// <summary>
/// One line of a start: a step, a sentence that is asked there (<see cref="Ask"/>), or a shared step or steps used by
/// name (<see cref="Use"/>, in plays/shared.json). The texts are Swedish, in the markup of <see cref="Markup"/>.
/// </summary>
public sealed record PlayStep
{
    /// <summary>The number of the sentence that is answered here. Such a line has nothing else.</summary>
    public int? Ask { get; init; }

    /// <summary>The name of the shared steps that stand here. Such a line has nothing else.</summary>
    public string? Use { get; init; }

    /// <summary>The one window the step is done in.</summary>
    public Window? In { get; init; }

    /// <summary>What is done, with the keys in [ ].</summary>
    public string? Do { get; init; }

    /// <summary>What to wait for.</summary>
    public string? Until { get; init; }

    /// <summary>The countdown that comes in this step.</summary>
    public Ready? Ready { get; init; }

    /// <summary>What the number keys are in this step, where they answer no countdown; null where they do, or are not pressed.</summary>
    public Numbers? Numbers { get; init; }

    /// <summary>What may look wrong here, and is right.</summary>
    public string? LooksWrong { get; init; }

    /// <summary>A line to copy and run. "$PLAY" is the start's own play line.</summary>
    public string? Run { get; init; }

    /// <summary>A sentence file to put on main.</summary>
    public NewFile? File { get; init; }

    /// <summary>A drawing that stands under the step, "plays/&lt;name&gt;.svg".</summary>
    public string? Picture { get; init; }

    /// <summary>The drawing itself; set when the file is read from the repository, never written in it.</summary>
    [JsonIgnore]
    public string? Drawn { get; init; }

    /// <summary>The window is clicked first, and so gets the controls.</summary>
    public bool Click { get; init; }

    /// <summary>The window that has the controls when the step is done; null when they stay.</summary>
    public Window? To { get; init; }

    /// <summary>The keys still down when the step is done, such as "F".</summary>
    public IReadOnlyList<string> Holds { get; init; } = [];

    /// <summary>
    /// The keys the step names, or found down, that are up when it is done. A step says of every key that can be held
    /// whether it ends down or up, here or in <see cref="Holds"/>: its words are for the owner, and are not read for it.
    /// </summary>
    public IReadOnlyList<string> Up { get; init; } = [];

    /// <summary>
    /// In the conversation: the owner writes that it is done, and waits for the AI to bring the pull request up to date.
    /// It follows a new file: the pull request is then behind main, and cannot be merged.
    /// </summary>
    public bool Waits { get; init; }

    /// <summary>The sentences this step shows something of. A sentence is asked after the last of them.</summary>
    public IReadOnlyList<int> Shows { get; init; } = [];

    /// <summary>What the step relies on, by the ids of <see cref="PlayTest.Untried"/>.</summary>
    public IReadOnlyList<string> Relies { get; init; } = [];

    /// <summary>The shared step this one came from; set when the file is read, never written in it.</summary>
    [JsonIgnore]
    public string? Shared { get; init; }
}

/// <summary>A row of the table a start begins with. Swedish.</summary>
/// <param name="What">What happens.</param>
/// <param name="You">What the player presses, and when.</param>
/// <param name="First">What the first window does; null where there are no two windows.</param>
/// <param name="Second">What the second window does.</param>
public sealed record Row(string What, string You, string? First = null, string? Second = null);

/// <summary>Where a start has been tried.</summary>
/// <param name="System">"Windows", "Linux" or "telephone".</param>
/// <param name="Date">The day.</param>
/// <param name="By">"AI" or "owner".</param>
public sealed record Trial(string System, DateOnly Date, string By);

/// <summary>A world that is kept from one start to the next, on the development machine.</summary>
/// <param name="Name">Its name, as it is typed after -World.</param>
/// <param name="New">Whether the start begins it anew, and puts one of that name aside.</param>
public sealed record KeptWorld(string Name, bool New = false);

/// <summary>A start: what is played from one play line to closed windows, or a thing that is read.</summary>
/// <param name="Title">What it is about.</param>
/// <param name="Minutes">About how long it takes.</param>
/// <param name="Steps">Its lines, in order.</param>
/// <param name="Preset">The preset in cluster/presets; null for a start without the game.</param>
/// <param name="Overview">What happens, in which window, and when to press.</param>
/// <param name="Tried">Where it has been tried. A start that is only read on GitHub needs none.</param>
/// <param name="World">The kept world it is played in; null for one that is thrown away afterwards.</param>
public sealed record Start(
    Both Title, int Minutes, IReadOnlyList<PlayStep> Steps, string? Preset = null, IReadOnlyList<Row>? Overview = null,
    IReadOnlyList<Trial>? Tried = null, KeptWorld? World = null);

/// <summary>A sentence, in both languages. Its number is its place in the list, from 1.</summary>
/// <param name="Title">The sentence in one line.</param>
/// <param name="Given">Where it begins.</param>
/// <param name="When">What is done.</param>
/// <param name="Then">What is seen when it holds. The page asks this.</param>
public sealed record Sentence(Both Title, Both Given, Both When, Both Then);

/// <summary>What nobody has tried on the machine the test is played on.</summary>
/// <param name="Id">The word steps point at it with.</param>
/// <param name="What">What it is, as the page says it: "att lämna ett fönster med F nere".</param>
public sealed record Untried(string Id, Both What);

/// <summary>A key that goes on being held in a window without the controls, and the rule in the game that allows it.</summary>
/// <param name="Key">The key.</param>
/// <param name="Rule">The file that holds the rule, from the repository's root.</param>
public sealed record HoldsOn(string Key, string Rule);

/// <summary>What is done before the first start.</summary>
/// <param name="Steps">The lines.</param>
/// <param name="Minutes">About how long it takes.</param>
/// <param name="Note">Swedish: what holds for every start; null for nothing.</param>
public sealed record Before(IReadOnlyList<PlayStep> Steps, int Minutes, string? Note = null);

/// <summary>
/// That the play test has been played and answered: it then stands as a record, and is no longer held to today's keys,
/// presets and rules in the game. A copy of it for a new play test has this taken out.
/// </summary>
/// <param name="Date">The day of the reply.</param>
/// <param name="Says">Swedish: how it went.</param>
public sealed record Played(DateOnly Date, string Says);

/// <summary>
/// Something in the play test that looks new, and what holds its look: a locked file, or a step where it is asked again.
/// Just one of the two is said.
/// </summary>
/// <param name="What">English: what is new. A sentence is made of it, so it is one line and has no full stop.</param>
/// <param name="LockedBy">The locked file that holds it, below baselines/ or measures/.</param>
/// <param name="AskedAgainAt">The step in docs/steps.md where its lock is asked about again, such as "G9".</param>
public sealed record NewLook(string What, string? LockedBy = null, string? AskedAgainAt = null);

/// <summary>
/// A play test: a pull request's file in plays/, the only source of the owner's page and of the pull request's section
/// "What the owner plays, and answers". It is for a person: nothing presses keys from it. The pull request's number is
/// the file's name and stands nowhere in it; "$PR" in a text is that number.
/// </summary>
/// <param name="Title">What is played.</param>
/// <param name="Intro">Swedish: the page's first lines.</param>
/// <param name="Unlocks">Swedish: what can go on when it is done.</param>
/// <param name="English">English: the section's first lines.</param>
/// <param name="System">Where it is played: "Windows" or "telephone".</param>
/// <param name="Machine">The machine, as the reply names it.</param>
/// <param name="Who">What is played, as the reply names it: "group 7 (#119, #$PR)".</param>
/// <param name="SentenceFiles">The owner's sentence files.</param>
/// <param name="Starts">The starts, in order.</param>
/// <param name="Sentences">The sentences, numbered from 1 in this order.</param>
/// <param name="IfStuck">Swedish: what to do when something goes wrong in the middle.</param>
/// <param name="WhenAllHold">What to do then.</param>
/// <param name="WhenOneDoesNot">What to do then.</param>
/// <param name="Before">What is done first; null for nothing.</param>
/// <param name="Feel">English: the figures the reply's last line asks about; null for no such line.</param>
/// <param name="Link">Where the page is; null until it is published.</param>
/// <param name="Untried">What nobody has tried on the system it is played on.</param>
/// <param name="HoldsOn">The keys a window goes on holding without the controls.</param>
/// <param name="Played">Set when it has been played.</param>
/// <param name="Also">One thing more the reply says in a line of its own: Swedish asks it, English begins the line; null for no such line.</param>
/// <param name="Draft">Whether it is a draft: a start that nobody has rehearsed is let through, and the page and the section say so.</param>
/// <param name="NewLooks">What is new in its look; empty for nothing, and null where it is not said, which is refused from <see cref="PlayRules.LooksAskedFrom"/> on.</param>
public sealed record PlayTest(
    Both Title, string Intro, string Unlocks, string English, string System, string Machine, string Who,
    IReadOnlyList<string> SentenceFiles, IReadOnlyList<Start> Starts, IReadOnlyList<Sentence> Sentences, string IfStuck,
    IReadOnlyList<PlayStep> WhenAllHold, IReadOnlyList<PlayStep> WhenOneDoesNot, Before? Before = null, string? Feel = null,
    string? Link = null, IReadOnlyList<Untried>? Untried = null, IReadOnlyList<HoldsOn>? HoldsOn = null,
    Played? Played = null, Both? Also = null, bool Draft = false,
    IReadOnlyList<NewLook>? NewLooks = null)
{
    /// <summary>The pull request's number; the file's name.</summary>
    [JsonIgnore]
    public int Pull { get; init; }

    /// <summary>The steps before the first start.</summary>
    [JsonIgnore]
    public IReadOnlyList<PlayStep> First => Before?.Steps ?? [];

    /// <summary>Every step of the play test, in order, with the lines that ask.</summary>
    [JsonIgnore]
    public IEnumerable<PlayStep> AllSteps => First.Concat(Starts.SelectMany(s => s.Steps)).Concat(WhenAllHold).Concat(WhenOneDoesNot);
}
