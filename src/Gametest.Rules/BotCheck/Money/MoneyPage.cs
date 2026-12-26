using System.Security;
using Gametest.Rules.BotCheck.Trades;

namespace Gametest.Rules.BotCheck.Money;

/// <summary>What the page is of.</summary>
/// <param name="PullRequest">The pull request the servers were built from; 0 for a local build.</param>
/// <param name="Commit">The commit; empty for a local build.</param>
/// <param name="At">When the page was made, in the time it is to be shown in.</param>
/// <param name="Took">How long it took, from the world's start.</param>
/// <param name="Evenings">How many evenings are in the diary.</param>
public sealed record PageStamp(int PullRequest, string Commit, DateTimeOffset At, TimeSpan Took, int Evenings)
{
    /// <summary>Whether <see cref="At"/> is in UTC, for want of the owner's time zone.</summary>
    public bool IsUtc { get; init; }

    /// <summary>Whether one bot was sent alone.</summary>
    public bool IsAlone { get; init; }

    /// <summary>Whether a cell was taken from the ledger as a trial before the page was made.</summary>
    public bool IsTampered { get; init; }
}

/// <summary>
/// The page of figures: where the cells and the ore came from, where they are, what the cells paid for and how each expedition
/// ended, with the verdict first. It is a page for the owner in Swedish, and a text for CI and the pull request in English.
/// </summary>
public static class MoneyPage
{
    // The left column of the text, and the amounts' place in both.
    private const int Column = 56;
    private const int LabelWidth = 44;
    private const int AmountWidth = 8;

    private const string Style = """
        :root{color-scheme:light dark;--bg:light-dark(#f3ddc0,#1d130c);--ink:light-dark(#1d120a,#f8e9d5);--card:light-dark(#fffaf2,#2b1d13);--line:light-dark(#c9a67c,#5a402b);--dim:light-dark(#6a4a30,#cfae8d);--bad:light-dark(#a3200d,#ff9b85)}
        *{box-sizing:border-box;min-width:0}
        body{margin:0;background:var(--bg);color:var(--ink);font:17px/1.5 system-ui,"Segoe UI",sans-serif}
        h1,h2,h3,p,ul{margin:0}h1,h2,h3{line-height:1.15;text-wrap:balance}
        h1{font-size:clamp(34px,7vw,52px)}h2{font-size:26px}h3{font-size:19px}
        header{background:#1d120a;color:#ffe9cf;border-top:10px solid #4f9a5b}header.bad{border-top-color:#e5482d}
        header>div,main{max-width:1000px;margin:auto;padding:clamp(20px,4vw,40px) max(4vw,16px);display:grid;gap:12px}
        header p{color:#cfae8d}header p.count{color:#ffe9cf;font-size:21px}
        .trial{background:#ffd25e;color:#1d120a;font-weight:600;padding:14px max(4vw,16px);text-align:center;max-width:none}
        main{gap:36px;padding-bottom:70px}section{display:grid;gap:14px}
        .reasons{list-style:none;padding:16px 20px;background:var(--card);border-left:6px solid var(--bad);border-radius:6px;display:grid;gap:8px;font-weight:600}
        .two{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,340px),1fr));gap:20px;align-items:start}
        .card{background:var(--card);border-radius:7px;padding:18px clamp(14px,3vw,22px);display:grid;gap:10px}
        table{border-collapse:collapse;width:100%}td,th{text-align:left;vertical-align:top;padding:7px 0;border-top:1px solid var(--line);font-weight:400;overflow-wrap:anywhere;text-wrap:balance}
        td+td,th+th{padding-left:14px}td:last-child,.pay th:last-child{text-align:right;white-space:nowrap;font-variant-numeric:tabular-nums}
        .sub th,thead th{color:var(--dim)}thead th{border:0}tfoot td{font-weight:700;border-top:2px solid var(--ink)}
        .off td{color:var(--bad);border-top:1px solid var(--line)}.dim{color:var(--dim);font-size:15px;overflow-wrap:anywhere}p{max-width:72ch}
        """;

    /// <summary>The owner's page, in Swedish: one file that asks nobody for anything.</summary>
    /// <param name="cells">The round of the cells.</param>
    /// <param name="ore">The round of the ore.</param>
    /// <param name="diary">The bots' diary.</param>
    /// <param name="reasons">What is wrong, in Swedish (<see cref="MoneyVerdict.Reasons"/>).</param>
    /// <param name="stamp">What it is of.</param>
    /// <param name="isTrial">Whether it only shows what the page says when a cell is missing.</param>
    /// <returns>A whole HTML document, that also reads as XML.</returns>
    public static string Html(MoneyRound cells, MoneyRound ore, IReadOnlyList<DiaryLine> diary, IReadOnlyList<string> reasons, PageStamp stamp, bool isTrial = false)
    {
        var sheet = SheetOf(cells, ore, diary, reasons, stamp, MoneyWords.Swedish);
        List<string> html = [];
        html.Add("<!DOCTYPE html>\n<html lang=\"sv\"><head><meta charset=\"utf-8\" /><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\" />\n");
        html.Add($"<title>Bottarnas kväll: {Escape(sheet.Verdict)}</title>\n<style>\n{Style.ReplaceLineEndings("\n")}\n</style></head><body>\n");
        html.Add(isTrial ? "<p class=\"trial\">Så här ser sidan ut när en cell saknas. Det här är ett prov.</p>\n" : string.Empty);
        html.Add(sheet.Tampered is { } tampered ? $"<p class=\"trial\">{Escape(tampered)}</p>\n" : string.Empty);
        html.Add($"<header{(reasons.Count == 0 ? string.Empty : " class=\"bad\"")}><div><h1>{Escape(sheet.Verdict)}</h1><p class=\"count\">{Escape(sheet.Evenings)}</p><p>{Escape(sheet.Stamp)}</p></div></header>\n<main>\n");
        if (reasons.Count > 0)
        {
            html.Add($"<ul class=\"reasons\">{string.Concat(sheet.Reasons.Select(r => $"<li>{Escape(r)}</li>"))}</ul>\n");
        }

        html.Add($"<p>{Escape(sheet.Sent)} Siffrorna för celler och malm är lästa ur spelets kassabok, inte ur vad bottarna säger. Cellerna står med tre decimaler, så att raderna går att lägga ihop.</p>\n");
        html.Add("<section><h2>Cellerna</h2><div class=\"two\">\n");
        html.Add($"<div class=\"card\"><h3>Var de kom ifrån</h3><table><tbody>{Rows(sheet.CameIn.Rows)}</tbody><tfoot>{Row(new("Kom in", sheet.CameIn.Sum))}</tfoot></table></div>\n");
        html.Add($"<div class=\"card\"><h3>Var de är nu</h3><table><tbody>{Rows(sheet.Now.Left)}</tbody>");
        html.Add($"<tbody><tr class=\"sub\"><th colspan=\"2\">Förbrukat</th></tr>{Rows(sheet.Now.UsedUp)}</tbody><tfoot>{Row(new("Kvar och förbrukat", sheet.Now.Sum))}");
        html.Add(sheet.Off is { } off ? $"<tr class=\"off\"><td>{off.Label}</td><td>{off.Amount}</td></tr>" : string.Empty);
        html.Add("</tfoot></table></div>\n</div>\n");
        html.Add("<p class=\"dim\">Det som kom in och det som förbrukades är räknat ur varje bokning. Det som är kvar är läst direkt ur kontona. Därför visar summorna om något försvann på vägen.</p></section>\n");
        if (sheet.WithoutName.Count > 0)
        {
            html.Add($"<section class=\"card\"><h2>Vägar som sidan inte har ord för</h2><table><tbody>{Rows(sheet.WithoutName)}</tbody></table></section>\n");
        }

        html.Add("<section class=\"card\"><h2>Vad cellerna betalade för</h2>");
        html.Add(sheet.Paid.Count == 0
            ? "<p>Ingenting. Ingen malm lämnades eller såldes.</p></section>\n"
            : "<table class=\"pay\"><thead><tr><th>Vad</th><th>Vem som fick betalt</th><th>Celler</th></tr></thead><tbody>"
                + string.Concat(sheet.Paid.Select(p => $"<tr><td>{Escape(p.What)}</td><td>{Escape(p.Whom)}</td><td>{p.Amount}</td></tr>")) + "</tbody></table></section>\n");
        html.Add($"<section class=\"card\"><h2>Malmen</h2><p>{Escape(sheet.Ore)}</p></section>\n");
        html.Add($"<section class=\"card\"><h2>Expeditionerna: {Escape(sheet.Home)}</h2>\n<p class=\"dim\">{Escape(sheet.Told)}</p>\n");
        foreach (var (line, ownWords) in sheet.Each)
        {
            html.Add($"<p>{Escape(line)}</p>{string.Concat(ownWords.Select(w => $"<p class=\"dim\">{Escape(w)}</p>"))}\n");
        }

        html.Add("</section>\n</main></body></html>\n");
        return string.Concat(html);
    }

    /// <summary>The same in English, as text of two columns.</summary>
    /// <param name="cells">The round of the cells.</param>
    /// <param name="ore">The round of the ore.</param>
    /// <param name="diary">The bots' diary.</param>
    /// <param name="reasons">What is wrong, in English.</param>
    /// <param name="stamp">What it is of.</param>
    /// <returns>The text, its lines parted by a line feed.</returns>
    public static string Text(MoneyRound cells, MoneyRound ore, IReadOnlyList<DiaryLine> diary, IReadOnlyList<string> reasons, PageStamp stamp)
    {
        var sheet = SheetOf(cells, ore, diary, reasons, stamp, MoneyWords.English);
        List<string> left = ["WHERE THE CELLS CAME FROM", .. sheet.CameIn.Rows.Select(Line)];
        List<string> right = ["WHERE THEY ARE NOW", .. sheet.Now.Left.Select(Line), "USED UP", .. sheet.Now.UsedUp.Count == 0 ? [Line(new("Nothing", MoneyWords.Cells(0, MoneyWords.English)))] : sheet.Now.UsedUp.Select(Line)];
        var rows = Math.Max(left.Count, right.Count);
        List<string> lines =
        [
            $"{sheet.Verdict.PadRight(Column)}{sheet.Evenings}", .. sheet.Tampered is { } tampered ? [tampered] : Array.Empty<string>(), sheet.Stamp, sheet.Sent, .. sheet.Reasons.Select(r => $"- {r}"), string.Empty,
            .. Enumerable.Range(0, rows).Select(i => $"{(i < left.Count ? left[i] : string.Empty).PadRight(Column)}{(i < right.Count ? right[i] : string.Empty)}"),
            $"{Line(new("Came in", sheet.CameIn.Sum)).PadRight(Column)}{Line(new("Left and used up", sheet.Now.Sum))}",
        ];
        if (sheet.Off is { } off)
        {
            lines.Add($"{string.Empty.PadRight(Column)}{Line(off)}");
        }

        lines.AddRange(sheet.WithoutName.Count == 0 ? [] : [string.Empty, "WAYS THIS PAGE HAS NO WORDS FOR", .. sheet.WithoutName.Select(r => $"{r.Label}  {r.Amount}")]);
        lines.AddRange([string.Empty, "WHAT THE CELLS PAID FOR", .. sheet.Paid.Count == 0 ? ["Nothing: no ore was delivered or sold."] : sheet.Paid.Select(p => $"{p.What.PadRight(LabelWidth)}{p.Amount,AmountWidth}   to {p.Whom}")]);
        lines.AddRange([string.Empty, "THE ORE", sheet.Ore, string.Empty, $"THE EXPEDITIONS: {sheet.Home}", sheet.Told]);
        lines.AddRange(sheet.Each.SelectMany(e => e.OwnWords.Select(w => $"  {w}").Prepend(e.Line)));
        return string.Join('\n', lines.Select(l => l.TrimEnd())) + "\n";
    }

    /// <summary>The verdict in English, its first line that of the page, and each reason on a line of its own.</summary>
    internal static string VerdictOf(MoneyRound cells, MoneyRound ore, IReadOnlyList<DiaryLine> diary, IReadOnlyList<string> reasons, PageStamp stamp) =>
        string.Concat(reasons.Prepend(SheetOf(cells, ore, diary, reasons, stamp, MoneyWords.English).Verdict).Select(l => l + "\n"));

    private static MoneySheet SheetOf(MoneyRound cells, MoneyRound ore, IReadOnlyList<DiaryLine> diary, IReadOnlyList<string> reasons, PageStamp stamp, string language)
    {
        ArgumentNullException.ThrowIfNull(cells);
        ArgumentNullException.ThrowIfNull(ore);
        ArgumentNullException.ThrowIfNull(diary);
        ArgumentNullException.ThrowIfNull(reasons);
        ArgumentNullException.ThrowIfNull(stamp);
        return MoneySheet.Of(cells, ore, diary, reasons, stamp, language);
    }

    private static string Line(SheetRow row) => $"{row.Label.PadRight(LabelWidth)}{row.Amount,AmountWidth}";

    private static string Rows(IReadOnlyList<SheetRow> rows) => rows.Count == 0 ? Row(new("Ingenting", MoneyWords.Cells(0, MoneyWords.Swedish))) : string.Concat(rows.Select(Row));

    private static string Row(SheetRow row) => $"<tr><td>{Escape(row.Label)}</td><td>{Escape(row.Amount)}</td></tr>";

    private static string Escape(string text) => SecurityElement.Escape(text);
}
