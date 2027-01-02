namespace Gametest.Rules.Tests.Fights;

/// <summary>A file in the form of cluster/fight.json with figures of the tests' own, all unlike those of the game's: a turned figure in the game breaks no test.</summary>
internal static class OurFight
{
    /// <summary>The file's text: a suit of 200, a body of 50 and a pause of a second. The opponent warns for so long that he only keeps watch, where a test does not say otherwise.</summary>
    public const string Json = """
        {
          "pauseSeconds": 1.0, // a comment may stand in the file
          "betweenRepliesSeconds": 0.8,
          "pressKeptSeconds": 0.4,
          "suitPoints": 200,
          "bodyPoints": 50,
          "harmVariesPercent": 20,
          "heat": {
            "coolsPerSecond": 3,
            "costsFrom": 40,
            "costsPercentAtFull": 40,
            "overheatedFrom": 60,
            "heavyHarmPercentWhenOverheated": 125
          },
          "lock": {
            "growsPercentPerSecond": 80,
            "growsPercentPerSecondOnOneStillAndSilent": 20,
            "showsSecondsAfterAShot": 4.0,
            "losesPercentPerPoint": 0.5,
            "keptSecondsWhileHidden": 2.0
          },
          "cover": { "thinLetsPercent": 70, "solidLetsPercent": 25, "nearMetres": 1.3, "cornerMetres": 0.6 },
          "stopped": {
            "costsPercentOfHeat": 30,
            "costsPercentOfRecovery": 60
          },
          "abilities": {
            "controlledBurst": { "kind": "action", "harm": 21, "heat": 9, "recoverySeconds": 0 },
            "coveringFire": { "kind": "heavy", "aimSeconds": 0.6, "harm": 100, "heat": 25, "recoverySeconds": 5.5, "onlyWalksSeconds": 1.5, "onlyWalksRestSeconds": 1.5 },
            "coolingPulse": { "kind": "reply", "harm": 0, "heat": -20, "recoverySeconds": 9, "goesWhenOverheated": true }
          },
          "opponent": {
            "post": { "standsSeconds": 5, "seesDegrees": 180, "looksSeconds": 3, "looksAgainSeconds": 10, "raisesWithinMetres": 30, "lowersBeyondMetres": 33, "keepsWithinMetres": 25 },
            "grades": { "first": { "seesLateSeconds": 0.9, "warnsSeconds": 45, "warnsAtLeastSeconds": 40, "warnsUntilMetres": 8, "waitsSeconds": 2, "standsBeforeAimSeconds": 0.6, "heavyEverySeconds": 13, "looksForSeconds": 2.5, "givesUpSeconds": 11, "quietSeconds": 12,
              "cover": { "hurtPercent": 17, "hurtOverSeconds": 3, "beyondMetres": 11, "withinMetres": 14, "looksBeforeSeconds": 0.4, "staysSeconds": 7, "drivenOutSeconds": 2, "restsSeconds": 12, "sitsSeconds": 13 } } }
          }
        }
        """;
}
