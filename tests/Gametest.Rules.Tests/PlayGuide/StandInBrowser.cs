using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Jint;

namespace Gametest.Rules.Tests.PlayGuide;

/// <summary>
/// A small stand-in for a browser: the page's elements read as XML, its script run by Jint. It knows what the script
/// uses and nothing more; anything else the script asked for is an error, and the test is red. It draws nothing.
/// </summary>
internal sealed partial class StandInBrowser : IDisposable
{
    private const string Dom = """
        const copied = [], byId = {}, heard = {};
        class Element {
          constructor(e) { Object.assign(this, { id: '', value: '', checked: false }, e); this.heard = {}; }
          addEventListener(name, f) { this.heard[name] = f; }
          closest(tag) { return { scrollIntoView: () => { scrolledTo = this.id; } }; }
          focus() {}
          select() { selected = this.id; }
        }
        let scrolledTo = '', selected = '';
        const elements = JSON.parse(page).map(e => new Element(e));
        for (const e of elements) if (e.id) byId[e.id] = e;
        const document = {
          getElementById(id) { if (!byId[id]) throw new Error('no element ' + id); return byId[id]; },
          querySelectorAll(tag) { if (!/^[a-z]+$/.test(tag)) throw new Error('not known here: ' + tag); return elements.filter(e => e.tag === tag); },
          addEventListener(name, f) { heard[name] = f; }
        };
        const localStorage = {
          getItem(k) { if (refuses) throw new Error('refused'); return k in store ? store[k] : null; },
          setItem(k, v) { if (refuses) throw new Error('refused'); store[k] = v; }
        };
        const navigator = { clipboard: { writeText(t) { if (refuses) throw new Error('refused'); copied.push(t); return Promise.resolve(); } } };
        const setTimeout = () => {};
        """;

    private readonly Engine engine = new();

    /// <summary>Opens a page and runs its script.</summary>
    /// <param name="html">The page.</param>
    /// <param name="store">What the browser has kept from before, as JSON; "{}" for nothing.</param>
    /// <param name="refuses">Whether the browser refuses to keep and to copy.</param>
    public StandInBrowser(string html, string store = "{}", bool refuses = false)
    {
        Document = Read(html);
        var elements = Document.Descendants().Where(e => e.Name.LocalName is "input" or "button" or "textarea" or "fieldset" || e.Attribute("id") is not null)
            .Select(e => new Dictionary<string, object>
            {
                ["tag"] = e.Name.LocalName,
                ["id"] = e.Attribute("id")?.Value ?? string.Empty,
                ["type"] = e.Attribute("type")?.Value ?? string.Empty,
                ["textContent"] = e.Value,
                ["hidden"] = e.Attribute("hidden") is not null,
                ["previousElementSibling"] = new Dictionary<string, string> { ["textContent"] = string.Empty },
                ["value"] = e.Name.LocalName == "textarea" ? e.Value : string.Empty,
                ["dataset"] = e.Attributes().Where(a => a.Name.LocalName.StartsWith("data-", StringComparison.Ordinal))
                    .ToDictionary(a => a.Name.LocalName["data-".Length..], a => a.Value),
            });
        engine.SetValue("page", JsonSerializer.Serialize(elements)).SetValue("refuses", refuses);
        engine.Execute($"const store = {store};").Execute(Dom).Execute(Script().Match(html).Groups[1].Value);
    }

    /// <summary>The page's elements, without its script.</summary>
    public XDocument Document { get; }

    /// <summary>What the browser has kept, as JSON.</summary>
    public string Store => Text("JSON.stringify(store)");

    /// <summary>The reply as it stands.</summary>
    public string Reply => Text("byId.reply.value");

    /// <summary>Answers a sentence.</summary>
    /// <param name="n">Its number.</param>
    /// <param name="kind">'y' holds, 'x' does not hold, 'n' not played.</param>
    public void Answer(int n, char kind) => Choose($"{kind}-{Key(n)}");

    /// <summary>Writes a note to a sentence.</summary>
    /// <param name="n">Its number.</param>
    /// <param name="text">The note.</param>
    public void Note(int n, string text) => Write($"t-{Key(n)}", text);

    /// <summary>Chooses a box or an answer.</summary>
    /// <param name="id">The element.</param>
    public void Choose(string id) => engine.Execute(
        $"if (byId['{id}'].type === 'radio') elements.filter(e => e.id.slice(2) === '{id[2..]}' && e.type === 'radio').forEach(e => e.checked = false); byId['{id}'].checked = true; heard.input();");

    /// <summary>Writes in a field.</summary>
    /// <param name="id">The element.</param>
    /// <param name="text">The text.</param>
    public void Write(string id, string text) => engine.Execute($"byId['{id}'].value = {JsonSerializer.Serialize(text)}; heard.input();");

    /// <summary>Presses a button, by the words on it.</summary>
    /// <param name="words">The words.</param>
    public void Press(string words)
    {
        engine.Execute($"elements.find(e => e.tag === 'button' && e.textContent === '{words}').heard.click();");
        engine.Advanced.ProcessTasks();
    }

    public void Dispose() => engine.Dispose();

    /// <summary>The value of an expression.</summary>
    /// <param name="expression">JavaScript.</param>
    /// <returns>It as text.</returns>
    public string Text(string expression) => engine.Evaluate(expression).ToString();

    private string Key(int n) => Text($"elements.find(e => e.tag === 'fieldset' && e.dataset.n === '{n}').dataset.sentence");

    private static XDocument Read(string html)
    {
        using var reader = XmlReader.Create(
            new StringReader(Script().Replace(html, string.Empty)), new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore });
        return XDocument.Load(reader, LoadOptions.PreserveWhitespace);
    }

    [GeneratedRegex("<script>(.*)</script>", RegexOptions.Singleline)]
    private static partial Regex Script();
}
