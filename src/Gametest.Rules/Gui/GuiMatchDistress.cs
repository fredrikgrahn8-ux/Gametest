using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>What the client knows of the call for help and of the backpacks that somebody left, made into what the screen needs; and how it is with one who fell where one practises.</summary>
public static partial class GuiMatch
{
    // Nearer than this one sees it, as the old line has it.
    private const int BackpackIsSeenCm = DistressText.ThereMetres * 100;

    /// <summary>
    /// The backpack that a press of E empties: the one that the server says is within reach, unless a thing that can be picked
    /// up lies nearer and it is not the marked one, or neither can be taken; null for none. Whether any of it can be carried is asked of the same rules as
    /// the server asks.
    /// </summary>
    /// <param name="sees">What the client knows.</param>
    public static BackpackHere? BackpackOf(ClientSees sees)
    {
        ArgumentNullException.ThrowIfNull(sees);
        if (sees.Distress?.Near is not { } near)
        {
            return null;
        }

        var fits = WhatFits(sees, near.Things, near.Ore);
        if (sees.Marked != new Pointed(PointedKind.Thing, near.Backpack) && ThingNear(sees) is { } nearer && (!fits.IsAny || GuiWords.TooMuch([.. InBag(sees).Select(c => Packed.Of(c.Recipe))], Packed.Of(nearer.Recipe), sees.Ore) is null))
        {
            return null;
        }

        return new(near.Backpack, near.Ore, near.Things.Length)
        {
            IsYours = near.Owner == sees.PlayerId,
            Place = PlaceOf(sees, near.Owner),
            Fits = fits.IsAny,
            Stays = fits.Stays,
        };
    }

    /// <summary>Whether the player lies there.</summary>
    /// <param name="sees">What the client knows.</param>
    public static bool Lies(ClientSees sees)
    {
        ArgumentNullException.ThrowIfNull(sees);
        return LiesDown(sees) ?? sees.Suit?.Body == BodyState.Downed;
    }

    // The signal's own word is trusted for whether one lies there, since the condition comes in another message; and so is what is told
    // of a fall where one practises. Null where the world has neither, or none has been told of.
    private static bool? LiesDown(ClientSees sees) => sees.Distress is { IsTold: true } facts ? facts.IsDown || sees.WakesFrom is not null
        : sees.Trial is { IsTold: true } trial ? trial.Lies(sees.Suit?.Body == BodyState.Downed)
        : null;

    // One who is down can do nothing here but call; what lasts, such as a silent server, is said before that. In a fight it is so also before
    // more is told of the fall: why the last shot did not go would hide it else.
    private static GuiState Lying(ClientSees sees, GuiState own) => LiesDown(sees) is not true
        ? own with { Word = WordOf(sees) is { } word && (sees.Fight is null || word.Kind > WordKind.Down) ? word : new Word(WordKind.Down) }
        : own with
        {
            BagOpen = false,
            AlarmSounds = false,
            Word = sees.Word is { Kind: > WordKind.Down } ? sees.Word : new Word(WordKind.Down),
            Distress = sees.Distress is { IsTold: true } facts ? DistressOf(sees, facts) : null,
            Trial = sees.Trial is { IsTold: true } trial ? TrialOf(sees, trial) : null,
        };

    // The condition can come a moment before the word of the fall, and then nothing is known yet but that one lies there.
    private static TrialHere TrialOf(ClientSees sees, TrialFacts facts) =>
        facts.State == TrialState.Down ? new(facts.SecondsLeft(sees.NowMs), facts.What, facts.By) : new(0, TrialHit.Unknown, 0);

    // The words of the waking come with the place, and the condition can come after it: it is the one that the player lay there with.
    // So it is with one who is told that it stands up where one practises.
    private static GuiState JustUp(ClientSees sees, GuiState own) => sees.Word?.Kind == WordKind.Woke || sees.Trial is { IsTold: true } ? own with { Suit = null } : own;

    private static DistressHere DistressOf(ClientSees sees, DistressFacts facts)
    {
        var share = facts.HoldShare(sees.NowMs);
        return new((int)Math.Ceiling(facts.TurnsLeft(sees.NowMs) * TurnClock.TurnMilliseconds / 1_000.0))
        {
            Called = (sees.WakesFrom ?? facts.State) == DistressState.Called,
            Calling = facts.IsCalling(sees.NowMs),
            WasLost = facts.WasLost(sees.NowMs),
            HoldShare = (float)share,
            HoldSeconds = (int)Math.Ceiling((1 - share) * DistressSignal.HoldSeconds),
            LeavesBackpack = sees.Ore > 0 || sees.Carried.Any(c => c.Place == GearPlace.None || GearPlaces.GroupOf(c.Place) == GearGroup.Hands),
        };
    }

    private static BackpackLies? OwnBackpackOf(ClientSees sees) =>
        sees.Distress is { IsDown: false, Own: { } own } && !Within(sees, own.XCm, own.ZCm, BackpackIsSeenCm)
            ? new(SideOf(sees, own.XCm, own.ZCm), (int)Math.Round(Math.Sqrt(Squared(sees, own.XCm, own.ZCm)) / 100))
            : null;

    // As the cell server reckons it (Cell.TryEmpty), for a backpack that lies there and for all of what stands beside the bag: the things first, in
    // their order, and then the ore that there is room for.
    private static Fitting WhatFits(ClientSees sees, IReadOnlyList<ThingSeen> things, int ore)
    {
        List<Packed> packed = [.. InBag(sees).Select(c => Packed.Of(c.Recipe))];
        var along = sees.Carried.Count(c => CountsAlong(sees, c.Id));
        List<int> fits = [];
        var stays = RestStays.None;
        foreach (var thing in things)
        {
            var counts = CountsAlong(sees, thing.Id);
            var recipe = RecipeOf(thing.Recipe);
            var room = recipe is null ? BackpackFit.NoSlot : Backpack.Fits(packed, Packed.Of(recipe), sees.Ore);
            if (counts && along >= Locker.MostAlong)
            {
                stays |= RestStays.Along;
            }
            else if (recipe is not null && room == BackpackFit.Fits)
            {
                packed.Add(Packed.Of(recipe));
                along += counts ? 1 : 0;
                fits.Add(thing.Id);
            }
            else
            {
                stays |= OfRoom(room);
            }
        }

        var takes = Math.Clamp(Backpack.RoomForOre(packed, sees.Ore), 0, Math.Max(0, ore));
        return new(fits, takes, ore > takes ? stays | OfRoom(Backpack.WhyNoMoreOre(packed, sees.Ore + takes)) : stays);
    }

    // What came of a press at a backpack or at the silo has its reason from when it was said.
    private static Word? WordOf(ClientSees sees) => sees is { Word: { Kind: WordKind.Emptied } word, Distress.NoMore: { } kept } ? word with { NoMore = kept } : sees.Word;

    /// <summary>Why no more ore goes into the bag, by the server's count: what is on its way counts as in it, so that it is the same when it has landed.</summary>
    /// <param name="carried">What the player carries.</param>
    /// <param name="comesOver">The things on their way into the bag.</param>
    /// <param name="ore">The ore in it.</param>
    public static BackpackFit WhyNoMoreOre(IReadOnlyList<ThingCarried> carried, IReadOnlyList<CrateRecipe> comesOver, int ore) =>
        Backpack.WhyNoMoreOre([.. carried.Where(c => c.Place == GearPlace.None).Select(c => c.Recipe).Concat(comesOver).Select(Packed.Of)], ore);

    private static RestStays OfRoom(BackpackFit why) => why == BackpackFit.TooHeavy ? RestStays.TooHeavy : RestStays.NoSlot;

    private static bool CountsAlong(ClientSees sees, int thingId) =>
        Outpost.ZoneAt(sees.XCm, sees.ZCm) == Zone.Town ? Bank.RecipeOf(thingId) is null : Locker.PlayerOf(thingId) == sees.PlayerId;

    // Which things go with the player and how much ore, and why the rest does not.
    private sealed record Fitting(IReadOnlyList<int> Things, int Ore, RestStays Stays)
    {
        public bool IsAny => Things.Count > 0 || Ore > 0;
    }
}
