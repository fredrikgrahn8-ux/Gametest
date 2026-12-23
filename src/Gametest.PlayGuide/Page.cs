using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Gametest.PlayGuide;

/// <summary>
/// The owner's page of a play test: every step in order, the sentences where they are answered, and one reply to paste.
/// All of it is written here; the page's script only keeps the ticks and fills in the reply, so a fault in it leaves a
/// page that can still be read and answered.
/// </summary>
public static class Page
{
    private const string Repository = "https://github.com/fredrikgrahn8-ux/Gametest/";

    private static readonly Dictionary<string, string> Systems = new(StringComparer.Ordinal) { ["telephone"] = "en telefon" };

    /// <summary>Writes the page.</summary>
    /// <param name="test">The play test.</param>
    /// <returns>A whole HTML document, that also reads as XML.</returns>
    public static string Html(PlayTest test)
    {
        ArgumentNullException.ThrowIfNull(test);
        using var stream = typeof(Page).Assembly.GetManifestResourceStream("page.html")
            ?? throw new InvalidOperationException("page.html is not in the program");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().ReplaceLineEndings("\n")
            .Replace("@@TITLE@@", Markup.Escape($"Speltest #{test.Pull}: {test.Title.Sv}"), StringComparison.Ordinal)
            .Replace("@@SEARCH@@", Markup.Escape(
                $"Speltest steg för steg till #{test.Pull}: {test.Title.Sv}. Varje knapptryckning i ordning, frågan där den besvaras, och svaret färdigt att klistra in."),
                StringComparison.Ordinal)
            .Replace("@@KEY@@", $"speltest-{test.Pull}", StringComparison.Ordinal)
            .Replace("@@HEADER@@", Header(test), StringComparison.Ordinal)
            .Replace("@@MAIN@@", Body(test), StringComparison.Ordinal);
    }

    private static string Header(PlayTest test)
    {
        var played = test.Answered is { } a ? $"\n<p><b>Spelad och besvarad den {Dates.Swedish(a.Date)}: {Markup.Html(a.Says)}</b> Sidan står kvar som den var då.</p>" : string.Empty;
        return $"""
            <h1>{Markup.Escape(test.Title.Sv)}</h1>{played}
            <p>{Markup.Html(test.Intro)}</p>
            <p id="keeps">Bockarna och svaren sparas i den här webbläsaren, så håll dig till samma enhet. Du kan sluta mellan två starter och fortsätta en annan dag.</p>
            <p>{Markup.Html(test.Unlocks)}</p>
            """;
    }

    private static string Body(PlayTest test)
    {
        var page = new StringBuilder();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        page.Append(CultureInfo.InvariantCulture, $"<section><h2>Innan du börjar</h2><p>{Minutes(test.Before.Minutes)}</p>");
        page.Append(test.Before.Note is { } note ? $"<p>{Markup.Html(note)}</p>" : string.Empty);
        page.Append(CultureInfo.InvariantCulture, $"<div class=\"st\"><h3>Förberedelser</h3>{List(test, "before", test.Before.Steps, ids)}</div>");
        page.Append(CultureInfo.InvariantCulture, $"<div class=\"st\"><h3>Går något fel på vägen</h3><p>{Markup.Html(test.IfStuck)}</p></div></section>\n");
        page.Append("<section><h2>Speltestet</h2>");
        for (var i = 0; i < test.Starts.Count; i++)
        {
            page.Append(OneStart(test, i, ids));
        }

        return page.Append("</section>\n").Append(Answer(test, ids)).ToString();
    }

    private static string OneStart(PlayTest test, int index, HashSet<string> ids)
    {
        var start = test.Starts[index];
        var untried = index == 0 && test.Untried is { Count: > 0 } u
            ? $"<p><b>Det här har ingen provat på {SystemName(test.System)} än, och därför kommer det först: {string.Join(", ", u.Select(x => Markup.Html(x.What.Sv)))}.</b> Fungerar det inte är det ett viktigt svar: skriv vad du såg och sluta där.</p>"
            : string.Empty;
        return $"<div class=\"st\"><h3>Start {index + 1}: {Markup.Escape(start.Title.Sv)}, {start.Minutes} min</h3>"
            + $"<p class=\"note\">{TriedWords(test, start)}</p>{untried}{Table(start)}"
            + $"{List(test, $"start-{index + 1}", start.Steps, ids)}</div>\n";
    }

    private static string TriedWords(PlayTest test, Start start)
    {
        var tried = start.Tried is { Count: > 0 } trials
            ? "Provad på " + string.Join(", och på ", trials.Select(t =>
                $"{SystemName(t.System)} den {Dates.Swedish(t.Date)} av {(t.By == "owner" ? "dig" : "AI:n")}")) + "."
            : "Ingen har provat den här starten.";
        return tried + (PlayRules.IsTried(test, start) ? string.Empty : $" Inte provad på {SystemName(test.System)}: där är du först.");
    }

    private static string Table(Start start)
    {
        if (start.Overview is not { Count: > 0 } rows)
        {
            return string.Empty;
        }

        var windows = rows.Any(r => r.First is not null || r.Second is not null);
        var head = windows ? $"<th>{Markup.Side(true)}</th><th>{Markup.Side(false)}</th>" : string.Empty;
        var body = string.Concat(rows.Select(r => $"<tr><td>{Markup.Html(r.What)}</td>"
            + (windows ? $"<td>{Markup.Html(r.First ?? "inget")}</td><td>{Markup.Html(r.Second ?? "inget")}</td>" : string.Empty)
            + $"<td>{Markup.Html(r.You)}</td></tr>"));
        return $"<div class=\"scroll\"><table><tr><th>Vad som händer</th>{head}<th>Du trycker</th></tr>{body}</table></div>";
    }

    private static string List(PlayTest test, string part, IReadOnlyList<PlayStep> steps, HashSet<string> ids)
    {
        // What is untried is told once, where it is met first: in the first start, by the rules.
        var said = part == "start-1" ? [] : (test.Untried ?? []).Select(u => u.Id).ToHashSet(StringComparer.Ordinal);
        return $"<ol>{string.Concat(steps.Select(s => s.Ask is { } n ? Question(test.Sentences[n - 1], n) : Line(test, part, s, ids, said)))}</ol>";
    }

    private static string Line(PlayTest test, string part, PlayStep step, HashSet<string> ids, HashSet<string> said)
    {
        // The warning stands before what is done: who has begun has no time to read it.
        var text = new StringBuilder($"{WindowName(step.In)}: ");
        text.Append(step.Ready is { } ready ? Warning(ready) : string.Empty);
        text.Append(step.Click ? "klicka i fönstret. " : string.Empty);
        var words = step.Do ?? string.Empty;
        text.Append(step.File is { } file ? FileWords(file) : Markup.Html(step.Click || step.Ready is not null ? Capital(words) : words));
        text.Append(step.Until is { } until ? " " + Markup.Html(until) : string.Empty);
        foreach (var untried in (test.Untried ?? []).Where(u => step.Relies.Contains(u.Id) && said.Add(u.Id)))
        {
            text.Append(CultureInfo.InvariantCulture, $"<span class=\"aside\">Här provas det första gången på {SystemName(test.System)}: {Markup.Html(untried.What.Sv)}.</span>");
        }

        text.Append(step.LooksWrong is { } odd ? $"<span class=\"aside\">Ser konstigt ut men är rätt: {Markup.Html(odd)}</span>" : string.Empty);
        var id = Id(part, text.ToString(), ids);
        return $"<li><label for=\"{id}\"><input type=\"checkbox\" id=\"{id}\" /><span>{text}</span></label>{Copy(step)}</li>";
    }

    private static string Warning(Ready ready) =>
        $"läs det här först.<span class=\"ready\"><b>Var beredd: ungefär {ready.In} sekunder in i steget{(ready.At is { } at ? $", {Markup.Html(at)}," : string.Empty)} kommer en orange rad nere till höger: <q>{Markup.Escape(ready.Sees)}</q>. Tryck <kbd>{Markup.Escape(ready.Press)}</kbd> direkt.</b> Hann du inte: {Markup.Html(ready.Missed)}</span>";

    private static string FileWords(NewFile file)
    {
        var name = file.Name[(file.Name.LastIndexOf('/') + 1)..];
        var link = $"{Repository}new/main/sentences?filename={Uri.EscapeDataString(name)}&value={Uri.EscapeDataString(file.Text)}";
        return $"öppna <a href=\"{Markup.Escape(link)}\">en ny fil, {Markup.Escape(name)}</a>. Filen finns inte än, fast det ser så ut: GitHub har bara fyllt i namnet och texten åt dig. "
            + $"Den sparas först när du har tryckt <q>Commit changes</q> <b>två gånger</b>: knappen ovanför texten, och sedan knappen i rutan som kommer upp. Efteråt heter den <b>{Markup.Escape(file.Name)}</b>. "
            + "Är textrutan tom: kopiera texten här och klistra in den.";
    }

    private static string Copy(PlayStep step)
    {
        var (shown, copied) = step.File is { } file ? (file.Text.Split('\n')[0] + " …", file.Text) : (step.Run, step.Run);
        return copied is null || shown is null ? string.Empty
            : $"<div class=\"cmd\"><code>{Markup.Escape(shown)}</code><button type=\"button\" data-c=\"{Markup.Escape(copied)}\">Kopiera</button></div>";
    }

    private static string Question(Sentence sentence, int n) =>
        $"<li><fieldset><legend>Mening {n}: {Markup.Html(sentence.Title.Sv)}</legend><p>{Sentenced(sentence.Then.Sv)}</p>"
        + $"<details><summary>Hela meningen</summary><p>Givet {Markup.Html(sentence.Given.Sv)}</p><p>När {Markup.Html(sentence.When.Sv)}</p></details><div class=\"r\">"
        + Radio('y', n, "Håller") + Radio('x', n, "Håller inte") + Radio('n', n, "Inte spelad")
        + $"</div><input type=\"text\" id=\"t-{n}\" aria-label=\"Anteckning till mening {n}\" placeholder=\"Anteckning, om du vill\" /></fieldset></li>";

    private static string Radio(char kind, int n, string words) =>
        $"<label for=\"{kind}-{n}\"><input type=\"radio\" name=\"r-{n}\" id=\"{kind}-{n}\" />{words}</label>";

    private static string Answer(PlayTest test, HashSet<string> ids)
    {
        var feel = test.Feel is { } f
            ? "<label for=\"feel\">Hur känns tiderna och siffrorna? Frivilligt.</label><input type=\"text\" id=\"feel\" />"
            : string.Empty;
        var data = $"data-machine=\"{Markup.Escape(test.Machine)}\" data-who=\"{Markup.Escape(test.Who)}\" data-feel=\"{Markup.Escape(test.Feel ?? string.Empty)}\"";
        return $"<section id=\"answer\"><h2>Svaret till #{test.Pull}</h2><div class=\"st\"><h3>Ett svar, i en kommentar</h3>{feel}"
            + $"<p id=\"left\">Allt du har svarat ovan hamnar här.</p><label for=\"reply\">Svaret, färdigt att klistra in</label>"
            + $"<textarea id=\"reply\" readonly=\"readonly\" {data}>{Markup.Escape(Section.ReplyForm(test, test.Machine))}</textarea>"
            + $"<button type=\"button\" data-from=\"reply\">Kopiera svaret</button><p>Klistra in det som en kommentar i <a href=\"{Repository}pull/{test.Pull}\">#{test.Pull}</a>.</p></div>"
            + $"<div class=\"st\"><h3>Om alla håller</h3>{List(test, "holds", test.WhenAllHold, ids)}</div>"
            + $"<div class=\"st\"><h3>Om någon inte håller, eller inte är spelad</h3>{List(test, "fails", test.WhenOneDoesNot, ids)}</div></section>";
    }

    private static string WindowName(Window? window) => window switch
    {
        Window.First => Markup.Side(true),
        Window.Second => Markup.Side(false),
        Window.Both => "<b>Båda fönstren</b>",
        Window.Server => "<b>Servern</b>",
        Window.PowerShell => "<b>PowerShell</b>",
        Window.Page => "<b>Den här sidan</b>",
        Window.GitHub => "<b>GitHub</b>",
        _ => "<b>Chatten</b>",
    };

    private static string SystemName(string system) => Systems.GetValueOrDefault(system, system);

    private static string Minutes(int minutes) => minutes == 1 ? "En minut." : $"{minutes} minuter.";

    private static string Capital(string text) => text.Length == 0 ? text : char.ToUpper(text[0], CultureInfo.InvariantCulture) + text[1..];

    private static string Sentenced(string text) => Markup.Html(Capital(text)) + (text.EndsWith('.') ? string.Empty : ".");

    // A step's id is made of its own words: when another step is added or mended, the ticks already made stay right.
    private static string Id(string part, string text, HashSet<string> ids)
    {
        var id = $"c-{part}-{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..8]}";
        var free = id;
        for (var i = 2; !ids.Add(free); i++)
        {
            free = $"{id}-{i}";
        }

        return free;
    }
}
