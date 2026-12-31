namespace Gametest.Logic.Fights;

/// <summary>
/// One turn of a fight: everybody and all their presses at once, judged as it stood when the turn began, once its time had passed.
/// What one does to another, and to one's own heat, is held back until all are judged, so the order of people and presses
/// means nothing; only each one's own presses are taken in the order they came. A shot feels the heat it makes itself, never that
/// of another press in the same turn. A heavy whose turn was left out goes in the next one that is run, also when he has begun to
/// move by then: he has stood his time out. But the pause after it is counted from when it was to go: after a stall as long as the
/// pause, a quick shot pressed in that turn goes too. One for each cell, and for one thread: it keeps its working list from turn to turn.
/// </summary>
/// <param name="figures">The figures of the fight.</param>
/// <param name="seed">The server's secret seed: the throws of <see cref="FightChance"/> are reckoned from it.</param>
public sealed class FightTurn(FightFigures figures, ulong seed)
{
    private readonly List<Hit> _hits = [];

    /// <summary>Runs one turn. Turn numbers may skip or repeat: one that is no later than the last adds no time, but judges its presses.</summary>
    /// <param name="turn">The number of the turn.</param>
    /// <param name="people">Everybody in the cell, each by his number, and those on other servers whom somebody here has marked. How each moves this turn is set beforehand.</param>
    /// <param name="presses">What they press. A press by one who is not among them, or stands on another server, is passed over.</param>
    /// <param name="ground">What the ground says of two people.</param>
    /// <param name="events">What happened is added to it. It is the caller's, and is never cleared here.</param>
    /// <exception cref="ArgumentOutOfRangeException">The ground answers something that is no answer. The turn is then given up half done.</exception>
    public void Run(uint turn, Dictionary<int, Fighter> people, ReadOnlySpan<FightPress> presses, IFightGround ground, List<FightEvent> events)
    {
        ArgumentNullException.ThrowIfNull(people);
        ArgumentNullException.ThrowIfNull(ground);
        ArgumentNullException.ThrowIfNull(events);
        _hits.Clear();
        PassTime(turn, people, ground);
        SeeToAims(turn, people, ground, events);
        foreach (var press in presses)
        {
            if (people.TryGetValue(press.Who, out var he) && !he.IsElsewhere)
            {
                Press(turn, he, press.Ability, people, ground, events);
            }
        }

        Settle(turn, people, events);
    }

    /// <summary>
    /// Takes a hit told by the server of the one who fired, where the one hit stood elsewhere: the same is done to him as by a shot
    /// here. How hot he is only his own server knows, so what a heavy does more to one overheated is added here, by the heat he had
    /// before what he did himself in the turn. It is called after the turn is run, and once for each hit: whether one has come before is
    /// not known here.
    /// </summary>
    /// <param name="turn">The number of the turn that runs here.</param>
    /// <param name="target">The one hit. One who stands elsewhere is left alone.</param>
    /// <param name="shooter">The number of the one who fired.</param>
    /// <param name="harmTenths">What the shot was worth where it was fired, in tenths of a point, 0 or more.</param>
    /// <param name="ability">What was fired.</param>
    /// <param name="events">His fall is added to it, if he falls.</param>
    /// <returns>What the hit was worth here, in tenths of a point; 0 when he stands elsewhere.</returns>
    /// <exception cref="ArgumentOutOfRangeException">There is no such ability, or the harm is below 0.</exception>
    public int Take(uint turn, Fighter target, int shooter, int harmTenths, FightAbility ability, List<FightEvent> events)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(events);
        var fired = figures.Of(ability) ?? throw new ArgumentOutOfRangeException(nameof(ability), ability, "no such ability");
        if (target.IsElsewhere)
        {
            return 0;
        }

        ArgumentOutOfRangeException.ThrowIfNegative(harmTenths);
        var worth = FightHarm.WorthOn(target.Heat - target.HeatAdded, fired, figures).Of(harmTenths);
        Strike(turn, target, shooter, fired, worth, events);
        return worth;
    }

    // Step 1: heat and lock for the turns that have passed, and the lock for none from before the mark was made. For one who is down
    // they pass, and nothing comes of them. A mark on one who has left or is down goes. The mark on one who is hidden is kept, and the lock on
    // him for a while.
    private void PassTime(uint turn, Dictionary<int, Fighter> people, IFightGround ground)
    {
        foreach (var (_, he) in people)
        {
            he.HeatAdded = 0;
            var passed = turn > he.Reckoned ? turn - he.Reckoned : 0;
            he.Reckoned += passed;
            if (he.IsDown)
            {
                continue;
            }

            he.Heat = FightHeat.Cooled(he.Heat, passed, figures);
            if (he.Marked is not { } marked)
            {
                continue;
            }

            if (!people.TryGetValue(marked, out var target) || target.IsDown)
            {
                he.Mark(null);
                continue;
            }

            var held = turn > he.MarkedIn ? Math.Min(passed, turn - he.MarkedIn) : 0;
            var sight = ground.Sight(he.Id, marked);
            he.Lock = FightLock.Grown(he.Lock, sight, target.Shows(turn), held, figures);
            if (sight != FightSight.Still)
            {
                he.HiddenSince = 0;
                continue;
            }

            // The turns may have been begun anew since.
            he.HiddenSince = he.HiddenSince == 0 ? turn : Math.Min(he.HiddenSince, turn);
            he.Lock = FightLock.Hidden(he.Lock, turn - he.HiddenSince + 1, figures);
        }
    }

    // Step 2: a step breaks an aim, but neither the step he pressed it in nor one after the turn it was done in. Whoever has marked another
    // since it began begins it over, at that one, for nobody is fired at who has not been aimed at for the whole of its time: also in the
    // turn it was done in, and also at the same one when a turn was run while he had marked nobody. It is as if he had pressed now: the pause
    // and the recovery are counted anew, so that he does not get through them by marking one and another. It costs no heat. An aim that is
    // done goes off.
    private void SeeToAims(uint turn, Dictionary<int, Fighter> people, IFightGround ground, List<FightEvent> events)
    {
        foreach (var (_, he) in people)
        {
            if (he.Aims is not { } heavy)
            {
                continue;
            }

            if (he.Movement != Movement.Still && turn > he.AimsFrom && turn <= he.GoesAt)
            {
                he.ActsFrom = he.AimsFrom + (uint)figures.PauseTurns;
                he.EndAim();
                CostPart(turn, he, heavy);
                Tell(events, he, new(turn, he.Id, 0, FightEventKind.Broke, heavy));
            }
            else if (he.Marked is { } marked && marked != he.AimsAt)
            {
                he.TakeAim(heavy, turn, turn + (uint)figures.Of(heavy)!.AimTurns, marked);
                he.ActsFrom = he.GoesAt + (uint)figures.PauseTurns;
                he.SetReady(heavy, turn + (uint)figures.Of(heavy)!.RecoveryTurns);
                Tell(events, he, new(turn, he.Id, 0, FightEventKind.BeganOver, heavy, marked, Until: he.GoesAt));
            }
            else if (turn >= he.GoesAt)
            {
                he.EndAim();
                GoOff(turn, he, heavy, people, ground, events);
            }
            else if (he.Marked is null)
            {
                he.AimAtNobody();
            }
        }
    }

    // Step 3: his own clocks move at once, so that his next press in the same turn is judged by them.
    private void Press(uint turn, Fighter he, FightAbility ability, Dictionary<int, Fighter> people, IFightGround ground, List<FightEvent> events)
    {
        var why = he.MayPress(ability, turn, figures);
        if (why != FightRefusal.None || figures.Of(ability) is not { } pressed)
        {
            Tell(events, he, new(turn, he.Id, 0, FightEventKind.Refused, ability, Why: why));
            return;
        }

        he.SetReady(ability, turn + (uint)pressed.RecoveryTurns);
        if (pressed.Kind == FightKind.Reply)
        {
            he.RepliesFrom = turn + (uint)figures.BetweenRepliesTurns;
        }
        else
        {
            he.ActsFrom = turn + (uint)pressed.AimTurns + (uint)figures.PauseTurns; // only a heavy takes aim
        }

        if (pressed.Kind == FightKind.Heavy)
        {
            he.TakeAim(ability, turn, turn + (uint)pressed.AimTurns, he.Marked!.Value);
            Tell(events, he, new(turn, he.Id, 0, FightEventKind.Began, ability, Until: he.GoesAt));
        }
        else
        {
            GoOff(turn, he, ability, people, ground, events);
        }
    }

    // Step 4: what goes off is judged now, and what it does is held back. Whether anything gets there is the ground's to say, not chance's.
    private void GoOff(uint turn, Fighter he, FightAbility ability, Dictionary<int, Fighter> people, IFightGround ground, List<FightEvent> events)
    {
        var fired = figures.Of(ability)!;
        var isShot = fired.HarmTenths > 0;
        var target = isShot && he.Marked is { } marked ? people[marked] : null;
        var gets = target is null ? 0 : FightFigures.Within(ground.GetsThere(he.Id, target.Id), 0, 1000, nameof(ground));
        if (isShot)
        {
            he.ShowsUntil = turn + (uint)figures.ShowsTurns;
        }

        if (fired.Kind == FightKind.Heavy && (he.Marked is null || (isShot && gets == 0)))
        {
            CostPart(turn, he, ability);
            Tell(events, he, new(turn, he.Id, 0, FightEventKind.Stopped, ability));
            return;
        }

        he.HeatAdded += fired.Heat;
        var harm = 0;
        var heft = FightHeft.None;
        if (target is not null)
        {
            var thrown = FightChance.Of(seed, turn, he.Id, ability, figures);
            var share = FightShare.Whole.Times(gets).Times(thrown);
            harm = FightHarm.Of(fired, he.Lock, FightHeat.With(he.Heat, fired.Heat), target.Heat, share, figures);
            heft = harm > 0 ? FightChance.HeftOf(thrown, figures) : FightHeft.None;
            _hits.Add(new(he.Id, target, fired, harm));
        }

        Tell(events, he, new(turn, he.Id, 0, FightEventKind.Went, ability, target?.Id, harm, Heft: heft));
    }

    // Step 5: what was done to each, and then all the heat of the turn as one sum.
    private void Settle(uint turn, Dictionary<int, Fighter> people, List<FightEvent> events)
    {
        foreach (var (shooter, target, fired, harm) in _hits)
        {
            Strike(turn, target, shooter, fired, harm, events);
        }

        foreach (var (_, he) in people)
        {
            var before = he.Heat;
            he.Heat = FightHeat.With(before, he.HeatAdded);
            he.HeatAdded = he.Heat - before;
        }
    }

    // One hit on one. Whoever stands elsewhere is harmed by his own server, which is told of the hit.
    private void Strike(uint turn, Fighter target, int shooter, FightAbilityFigures fired, int harm, List<FightEvent> events)
    {
        if (target.IsElsewhere)
        {
            return;
        }

        var stood = !target.IsDown;
        (target.SuitTenths, target.BodyTenths) = FightHarm.Taken(target.SuitTenths, target.BodyTenths, harm);
        if (target.Marked == shooter)
        {
            target.Lock = FightLock.AfterHit(target.Lock, harm, figures);
        }

        if (!target.IsDown)
        {
            Slow(turn, target, fired, harm);
        }
        else if (stood)
        {
            target.EndAim();
            target.Mark(null);
            target.OnlyWalksUntil = 0;
            Tell(events, target, new(turn, target.Id, 0, FightEventKind.Fell));
        }
    }

    // It is the ability that slows, never its kind. Whoever only walks already, or did a short while ago, is let be, so that those who
    // fire in turns cannot hold him at a walk: his walk is neither begun anew nor made longer.
    private static void Slow(uint turn, Fighter target, FightAbilityFigures fired, int harm)
    {
        var isLetBe = target.OnlyWalksUntil > 0 && turn < target.OnlyWalksUntil + (uint)fired.OnlyWalksRestTurns;
        if (harm > 0 && fired.OnlyWalksTurns > 0 && !isLetBe)
        {
            target.OnlyWalksUntil = turn + (uint)fired.OnlyWalksTurns;
        }
    }

    // A heavy that came to nothing costs a part of its heat, and a part of its recovery counted from now.
    private void CostPart(uint turn, Fighter he, FightAbility heavy)
    {
        var cost = figures.Of(heavy)!;
        he.HeatAdded += FightShare.Whole.Times(figures.StoppedHeatPerMille).Of(cost.Heat);
        he.SetReady(heavy, turn + (uint)FightShare.Whole.Times(figures.StoppedRecoveryPerMille).Of(cost.RecoveryTurns));
    }

    // Each event is given its number here, and only here.
    private static void Tell(List<FightEvent> events, Fighter he, FightEvent told) => events.Add(told with { Number = ++he.Told });

    private readonly record struct Hit(int Shooter, Fighter Target, FightAbilityFigures Fired, int HarmTenths);
}
