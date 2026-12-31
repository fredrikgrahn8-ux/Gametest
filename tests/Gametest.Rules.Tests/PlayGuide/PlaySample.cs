using System.Text.Json.Nodes;
using Gametest.PlayGuide;

namespace Gametest.Rules.Tests.PlayGuide;

/// <summary>A small play test that breaks no rule, and the means to break one thing in it at a time.</summary>
internal static class PlaySample
{
    public static readonly PlayFiles Files = PlayFiles.Above(AppContext.BaseDirectory);

    private const string Shared = """
        {
          "way-in": [
            { "in": "powershell", "do": "klistra in raden och tryck [Enter].", "run": "$PLAY" },
            { "in": "first", "do": "tryck [Enter]." },
            { "in": "both", "do": "titta. Är det @Vänster: tryck [F1].", "to": "second" },
            { "in": "second", "do": "tryck [F1].", "to": "first" }
          ],
          "hand-over": [
            { "in": "first", "do": "håll kvar [F], tryck kort på [F1], släpp [F].", "holds": ["F"], "to": "second", "relies": ["hand-over"] }
          ],
          "close": [ { "in": "both", "do": "tryck [Esc] och klicka på krysset." } ],
          "cross": [ { "in": "both", "do": "klicka på krysset." } ]
        }
        """;

    private const string Json = """
        {
          "title": { "sv": "Ett prov", "en": "A trial" },
          "intro": "Hej.",
          "unlocks": "Sedan går det vidare.",
          "english": "This is played.",
          "system": "Windows",
          "machine": "Windows (a machine)",
          "who": "a trial (#$PR)",
          "sentenceFiles": [ "sentences/silo-work.feature" ],
          "feel": "10 s to answer",
          "untried": [ { "id": "hand-over", "what": { "sv": "att lämna över", "en": "handing over" } } ],
          "holdsOn": [ { "key": "F", "rule": "src/Gametest.Rules/WorkHold.cs" } ],
          "before": { "minutes": 1, "steps": [ { "in": "powershell", "do": "öppna ett fönster." } ] },
          "starts": [
            {
              "title": { "sv": "Två händer", "en": "Two hands" },
              "minutes": 5,
              "preset": "silo-two",
              "tried": [ { "system": "Linux", "date": "2026-12-22", "by": "AI" } ],
              "overview": [ { "what": "Höljet", "first": "arbetar", "second": "väntar", "you": "[2] vid 10 s" } ],
              "steps": [
                { "use": "way-in" },
                {
                  "in": "first", "do": "håll [F].", "until": "Håll tills det står {done}.", "holds": ["F"], "shows": [1],
                  "ready": { "in": 10, "sees": "answer: Cool the Cut", "press": "2", "missed": "steget görs om." }
                },
                { "ask": 1 },
                { "use": "hand-over" },
                { "in": "second", "do": "läs.", "shows": [2] },
                { "ask": 2 },
                { "use": "close" }
              ]
            },
            {
              "title": { "sv": "Läs", "en": "Read" },
              "minutes": 1,
              "steps": [ { "in": "github", "do": "läs {green}.", "shows": [3] }, { "ask": 3 } ]
            }
          ],
          "sentences": [
            {
              "title": { "sv": "Höljet", "en": "The casing" },
              "given": { "sv": "båda fönstren", "en": "both windows" },
              "when": { "sv": "jag håller [F] i 10 s", "en": "I hold [F] for 10 s" },
              "then": { "sv": "det står {done}", "en": "it says {done}" }
            },
            {
              "title": { "sv": "Över", "en": "Over" },
              "given": { "sv": "det", "en": "that" },
              "when": { "sv": "jag läser", "en": "I read" },
              "then": { "sv": "det arbetar", "en": "it works" }
            },
            {
              "title": { "sv": "Grönt", "en": "Green" },
              "given": { "sv": "körningen", "en": "the run" },
              "when": { "sv": "jag läser", "en": "I read" },
              "then": { "sv": "det står {green}", "en": "it says {green}" }
            }
          ],
          "ifStuck": "Börja om.",
          "whenAllHold": [ { "in": "github", "do": "tryck {Merge pull request}." } ],
          "whenOneDoesNot": [ { "in": "chat", "do": "skriv vad du såg." } ]
        }
        """;

    /// <summary>The play test, with something in it changed; its number is below the first that is asked about its look.</summary>
    public static PlayTest With(Action<JsonNode>? change = null, Action<JsonNode>? changeShared = null, int pull = 7)
    {
        var (json, shared) = (JsonNode.Parse(Json)!, JsonNode.Parse(Shared)!);
        change?.Invoke(json);
        changeShared?.Invoke(shared);
        return PlayFiles.Parse(pull, json.ToJsonString(), shared.ToJsonString());
    }

    /// <summary>The play test with a number that is asked, and this as its "newLooks"; null for no answer.</summary>
    public static PlayTest Asked(string? newLooks, int pull = PlayRules.LooksAskedFrom, Action<JsonNode>? change = null) => With(
        t =>
        {
            if (newLooks is not null)
            {
                t["newLooks"] = JsonNode.Parse(newLooks);
            }

            change?.Invoke(t);
        },
        pull: pull);

    /// <summary>The steps of the first start.</summary>
    public static JsonArray Steps(this JsonNode test) => test["starts"]![0]!["steps"]!.AsArray();
}
