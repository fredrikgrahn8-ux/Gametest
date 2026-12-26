namespace Gametest.Rules;

/// <summary>What is done behind the screen that a match begins with, in this order.</summary>
public enum StartStep
{
    /// <summary>The shaders' text is read and worked through.</summary>
    Reads,

    /// <summary>The highland is put there, a part at a time.</summary>
    Works,

    /// <summary>All of it is there, and is made ready to be drawn.</summary>
    Compiles,

    /// <summary>It is drawn, without its sun.</summary>
    Draws,

    /// <summary>And with it.</summary>
    Lights,

    /// <summary>And as fast as it goes.</summary>
    Settles,

    /// <summary>The screen is gone.</summary>
    Over,
}

/// <summary>What the start is to do in a frame.</summary>
public enum StartTurn
{
    /// <summary>To wait.</summary>
    None,

    /// <summary>To let what is to be drawn be made: the shaders are ready for it.</summary>
    Makes,

    /// <summary>To let the highland's next part come.</summary>
    NextPart,

    /// <summary>To give back the memory that all of the work took and nobody needs any more: all of it is there, and nobody sees that the program stands still for it.</summary>
    GivesBack,

    /// <summary>To let the camera see it.</summary>
    Draws,

    /// <summary>To light the sun.</summary>
    Lights,

    /// <summary>To let the frames go as fast as they do in a match.</summary>
    Settles,

    /// <summary>To note what is ready, and take the screen away.</summary>
    Ends,

    /// <summary>To take the screen away at once, and to show what is written over the picture without the picture, which may take seconds to be drawn the first time.</summary>
    ShowsHit,

    /// <summary>To take the screen away as it is, and show what there is of the highland.</summary>
    GivesUp,
}

/// <summary>What is seen in a frame behind the screen.</summary>
/// <param name="Seconds">The time since the start.</param>
/// <param name="FrameSeconds">How long the last frame took.</param>
/// <param name="IsDrawn">Whether anything has been drawn since the last frame; nothing is while the window is minimised.</param>
/// <param name="ProcessorSeconds">What all of the program has taken of the processor since it began.</param>
/// <param name="IsRead">Whether all of the shaders' text has been asked for.</param>
/// <param name="IsMet">Whether the server has answered.</param>
/// <param name="Parts">How many of the highland's parts are there, of <see cref="StartSteps.AllParts"/>.</param>
/// <param name="IsReady">Whether all that the parts asked for is there too.</param>
/// <param name="IsStruck">Whether somebody has struck the player, or the player is down: that is to be seen at once, with as much of the highland as there is.</param>
public readonly record struct StartSeen(double Seconds, double FrameSeconds, bool IsDrawn, double ProcessorSeconds, bool IsRead, bool IsMet, int Parts, bool IsReady, bool IsStruck);

/// <summary>
/// When each step of the start is over. It is so when what it waits for has come; and when that does not come, after a time that each step has of its own, so that a machine that is slow, or something that is missing, costs some seconds and
/// not the whole of what a player can be asked to wait. A step that went on without is noted (<see cref="GaveUp"/>), and is given less time at the next start.
/// </summary>
public sealed class StartSteps
{
    /// <summary>The ground with its light and what grows, the things, and the people.</summary>
    public const int AllParts = 3;

    /// <summary>Nobody is held behind the screen for longer than this, whatever is not done.</summary>
    public const double MostSeconds = 150;

    /// <summary>And nobody waits so long for a server that does not answer.</summary>
    public const double AnswerSeconds = 20;

    /// <summary>So long at the most the processor is waited for, for the shaders, for each part and for all of them; and so long when that was in vain at the last start.</summary>
    public const double WorkSeconds = 40;

    /// <inheritdoc cref="WorkSeconds"/>
    public const double WorkAgainSeconds = 10;

    /// <summary>So long at the most frames without a stop are waited for, in each of the last three steps; and so long when that was in vain at the last start.</summary>
    public const double FramesSeconds = 10;

    /// <inheritdoc cref="FramesSeconds"/>
    public const double FramesAgainSeconds = 2;

    // The processor is at rest when all of the program takes less than so much of one of its cores, so many times in a row. The engine does not say how much it has left to make ready; what it takes does.
    private const double RestsUnder = 0.5;
    private const double AskedEverySeconds = 0.15;
    private const int RestsAsked = 3;

    // A frame that takes so long is a stop; and so many in a row without one are wanted when something new is drawn, and at the end.
    private const double StopSeconds = 0.4;
    private const int FramesOfEach = 2;
    private const int FramesAtTheEnd = 6;

    // What is written of a hit is on the glass when so many frames have been drawn, which take next to nothing without the picture; and longer than this nobody waits for them, for a window that is minimised is drawn none.
    private const int FramesOfTheHit = 2;
    private const double MostOfTheHitSeconds = 0.5;

    // When the screen went before all was ready the picture may stand still for a while; so many frames without a stop show that it moves, and longer than this nobody waits for that.
    private const int FramesToSee = 3;
    private const double MostToSeeSeconds = 20;

    private readonly HashSet<StartStep> gaveUp = [];
    private IReadOnlyCollection<StartStep> gaveUpBefore = [];
    private bool isKnown;
    private double began;
    private double since;
    private double drawnFor;
    private double askedAt;
    private double used;
    private int parts;
    private int inARow;
    private double? struckAt;
    private int struckFrames;

    /// <summary>The step that is under way.</summary>
    public StartStep Step { get; private set; }

    /// <summary>The steps that went on without what they waited for, so far.</summary>
    public IReadOnlyCollection<StartStep> GaveUp => gaveUp;

    /// <summary>Whether all of the highland has been put there and drawn, now or at a start before: only then may the next one put all of it there at once. When the screen was taken away on the way there is no telling what was not made ready.</summary>
    public bool IsAllReady { get; private set; }

    /// <summary>How long the step that is under way has taken, at the last frame.</summary>
    public double StepSeconds { get; private set; }

    /// <summary>How much of it all is done, from 0 to 1, for whoever looks at the screen.</summary>
    public double Share { get; private set; }

    /// <summary>Whether the screen is gone and the picture moves: what is written on it can be read from now on.</summary>
    public bool IsSeen { get; private set; }

    /// <summary>
    /// Whether the ground, when it is made now, has the highland's surfaces from the first. Not before they have been worked through, for they may be missing; nor when the screen is going or gone, for then what is ready is the plain ground.
    /// </summary>
    public bool IsDressed => struckAt is null && Step is > StartStep.Reads and < StartStep.Over;

    /// <summary>What is to be noted for the next start.</summary>
    /// <param name="made">What was to be made ready, in one word: the next start asks whether it is the same.</param>
    public StartNote Note(string made) => new(made, IsAllReady, [.. gaveUp.Order()]);

    /// <summary>The screen was taken away from without.</summary>
    /// <param name="seconds">The time since the start.</param>
    public void Leave(double seconds) => (Step, since, inARow) = (StartStep.Over, seconds, 0);

    /// <summary>What was noted at the last start, which is known when the shaders have been read; without it, or when it was of something else, this is the first.</summary>
    /// <param name="noted">The note, or null.</param>
    /// <param name="made">What is to be made ready now.</param>
    public void Remember(StartNote? noted, string made)
    {
        if (noted?.Made == made)
        {
            Remember(noted.IsAll, noted.Without);
        }
    }

    /// <summary>The same, by its parts.</summary>
    /// <param name="known">Whether all of it was made ready on this machine before: then nothing is waited for between the parts.</param>
    /// <param name="gaveUpThen">The steps that went on without at the last start.</param>
    public void Remember(bool known, IReadOnlyCollection<StartStep> gaveUpThen) => (isKnown, IsAllReady, gaveUpBefore) = (known, known, gaveUpThen);

    /// <summary>One frame more.</summary>
    /// <returns>What is to be done now.</returns>
    public StartTurn Look(in StartSeen seen)
    {
        StepSeconds = seen.Seconds - began;
        if (Step == StartStep.Over)
        {
            inARow = seen.IsDrawn && seen.FrameSeconds < StopSeconds ? inARow + 1 : 0;
            IsSeen |= inARow >= FramesToSee || seen.Seconds - since > MostToSeeSeconds;
            return StartTurn.None;
        }

        if (seen.IsStruck || struckAt is not null)
        {
            return Struck(seen);
        }

        if (seen.Seconds > MostSeconds || (seen.Seconds > AnswerSeconds && !seen.IsMet && Step <= StartStep.Works))
        {
            Leave(seen.Seconds);
            return StartTurn.GivesUp;
        }

        return Step switch
        {
            StartStep.Reads => Reads(seen),
            StartStep.Works => Works(seen),
            StartStep.Compiles => Compiles(seen),
            StartStep.Draws => Frames(seen, FramesOfEach, StartTurn.Lights),
            StartStep.Lights => Frames(seen, FramesOfEach, StartTurn.Settles),
            _ => Frames(seen, FramesAtTheEnd, StartTurn.Ends),
        };
    }

    /// <summary>First what is written of the hit, on frames that cost nothing; and then the picture, whatever it costs.</summary>
    private StartTurn Struck(in StartSeen seen)
    {
        if (struckAt is not { } at)
        {
            struckAt = seen.Seconds;
            return StartTurn.ShowsHit;
        }

        struckFrames += seen.IsDrawn ? 1 : 0;
        if (struckFrames < FramesOfTheHit && seen.Seconds - at < MostOfTheHitSeconds)
        {
            return StartTurn.None;
        }

        Leave(seen.Seconds);
        return StartTurn.GivesUp;
    }

    private StartTurn Reads(in StartSeen seen)
    {
        Share = 0.1 * (1 - Math.Exp(-seen.Seconds / 5));
        if (!seen.IsRead)
        {
            Ask(seen);
            return StartTurn.None;
        }

        return isKnown || Rests(seen) || IsTooLong(seen) ? Next(seen, StartTurn.Makes) : StartTurn.None;
    }

    private StartTurn Works(in StartSeen seen)
    {
        if (seen.Parts > parts)
        {
            // Each has its own time.
            (parts, since) = (seen.Parts, seen.Seconds);
        }

        Share = seen.IsReady ? 0.35 : parts > 0 ? 0.25 : 0.12;
        if (parts >= AllParts && (seen.IsReady || IsTooLong(seen)))
        {
            Ask(seen);
            return Next(seen, StartTurn.GivesBack);
        }

        // The highland comes in parts, each when what the last one brought is done: together they would be one long stop. Where all of it has been made ready before there is nothing to wait for.
        if (!isKnown && !Rests(seen) && !(parts < AllParts && IsTooLong(seen)))
        {
            return StartTurn.None;
        }

        inARow = 0;
        return StartTurn.NextPart;
    }

    private StartTurn Compiles(in StartSeen seen)
    {
        Share = 0.35 + (0.5 * (1 - Math.Exp(-(seen.Seconds - since) / 15)));
        return Rests(seen) || IsTooLong(seen) ? Next(seen, StartTurn.Draws) : StartTurn.None;
    }

    /// <summary>Whether so many frames have now gone without a stop, the one that something was changed in not counted, nor any while nothing is drawn.</summary>
    private StartTurn Frames(in StartSeen seen, int many, StartTurn then)
    {
        Share = Step switch { StartStep.Draws => 0.9, StartStep.Lights => 0.95, _ => 1 };
        if (!seen.IsDrawn)
        {
            return StartTurn.None;
        }

        drawnFor += inARow < 0 ? 0 : seen.FrameSeconds;
        inARow = inARow < 0 || seen.FrameSeconds < StopSeconds ? inARow + 1 : 0;
        return inARow > many || Passes(drawnFor, FramesSeconds, FramesAgainSeconds) ? Next(seen, then) : StartTurn.None;
    }

    private bool IsTooLong(in StartSeen seen) => Passes(seen.Seconds - since, WorkSeconds, WorkAgainSeconds);

    private bool Passes(double seconds, double most, double again)
    {
        // What the processor is waited for in one step it is in the others too, and so with the frames.
        var passes = seconds > (gaveUpBefore.Any(s => s <= StartStep.Compiles == Step <= StartStep.Compiles) ? again : most);
        if (passes)
        {
            gaveUp.Add(Step);
        }

        return passes;
    }

    private StartTurn Next(in StartSeen seen, StartTurn turn)
    {
        Step++;
        IsAllReady |= turn == StartTurn.Ends;
        (began, since, drawnFor, inARow) = (seen.Seconds, seen.Seconds, 0, -1);
        return turn;
    }

    private void Ask(in StartSeen seen) => (askedAt, used) = (seen.Seconds, seen.ProcessorSeconds);

    /// <summary>Whether nothing more is made ready beside the frames.</summary>
    private bool Rests(in StartSeen seen)
    {
        if (seen.Seconds - askedAt < AskedEverySeconds)
        {
            return false;
        }

        var share = (seen.ProcessorSeconds - used) / (seen.Seconds - askedAt);
        Ask(seen);
        inARow = share < RestsUnder ? Math.Max(inARow, 0) + 1 : 0;
        return inARow >= RestsAsked;
    }
}
