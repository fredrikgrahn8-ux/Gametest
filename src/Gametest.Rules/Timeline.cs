using System.Text.Json;

namespace Gametest.Rules;

/// <summary>An input action pressed (<paramref name="Down"/>) or released at a movie frame.</summary>
public sealed record TimelineStep(int Frame, string Action, bool Down);

/// <summary>A named movie frame whose image is kept.</summary>
public sealed record Checkpoint(int Frame, string Name);

/// <summary>
/// A preset's scripted input and checkpoints: named actions at named frames. Frames count from the Welcome,
/// not from process start. Nothing here waits on the server.
/// </summary>
public sealed record Timeline(int Seed, IReadOnlyList<TimelineStep> Steps, IReadOnlyList<Checkpoint> Checkpoints)
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    /// <summary>The largest frame named by a step or a checkpoint; 0 when there are none.</summary>
    public int LastFrame { get; } = Math.Max(
        Steps.Select(s => s.Frame).DefaultIfEmpty(0).Max(),
        Checkpoints.Select(c => c.Frame).DefaultIfEmpty(0).Max());

    public static Timeline Parse(string presetJson)
    {
        TimelineFile? file;
        try
        {
            file = JsonSerializer.Deserialize<TimelineFile>(presetJson, Options);
        }
        catch (JsonException e)
        {
            throw new InvalidDataException("The preset is not valid JSON.", e);
        }

        var steps = (file?.Timeline ?? []).ConvertAll(s => new TimelineStep(s.Frame, s.Action ?? string.Empty, s.Down));
        var checkpoints = (file?.Checkpoints ?? []).ConvertAll(c => new Checkpoint(c.Frame, c.Name ?? string.Empty));

        foreach (var step in steps)
        {
            if (step.Frame < 0)
            {
                throw new InvalidDataException($"The timeline names a negative frame ({step.Frame}).");
            }

            if (string.IsNullOrWhiteSpace(step.Action))
            {
                throw new InvalidDataException($"The timeline has a step without an action at frame {step.Frame}.");
            }
        }

        foreach (var checkpoint in checkpoints)
        {
            if (checkpoint.Frame < 0)
            {
                throw new InvalidDataException($"The checkpoint '{checkpoint.Name}' names a negative frame ({checkpoint.Frame}).");
            }

            if (string.IsNullOrWhiteSpace(checkpoint.Name))
            {
                throw new InvalidDataException($"A checkpoint at frame {checkpoint.Frame} has no name.");
            }
        }

        var duplicate = checkpoints.GroupBy(c => c.Name, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw new InvalidDataException($"Two checkpoints are named '{duplicate.Key}'.");
        }

        return new Timeline(file?.Seed ?? 0, steps, checkpoints);
    }

    public IEnumerable<TimelineStep> At(int frame) => Steps.Where(s => s.Frame == frame);

    public Checkpoint? CheckpointAt(int frame) => Checkpoints.FirstOrDefault(c => c.Frame == frame);

    /// <summary>The first action the timeline names that <paramref name="isKnown"/> rejects; null when all are known.</summary>
    public string? FirstUnknownAction(Func<string, bool> isKnown)
    {
        ArgumentNullException.ThrowIfNull(isKnown);
        return Steps.Select(s => s.Action).FirstOrDefault(a => !isKnown(a));
    }

    private sealed record TimelineFile(int Seed, List<StepFile>? Timeline, List<CheckpointFile>? Checkpoints);

    private sealed record StepFile(int Frame, string? Action, bool Down);

    private sealed record CheckpointFile(int Frame, string? Name);
}
