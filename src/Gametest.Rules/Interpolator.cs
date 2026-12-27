using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>
/// Shows another player's states a delay behind, blending linearly between them. The delay follows how often the
/// states arrive: the median of the last three gaps plus a margin, never below the constructor's minimum. The delay
/// in use glides toward that target, so the shown time never runs backwards. A jump farther than <see cref="NewPlaceCm"/>
/// is not blended, nor is what comes after <see cref="StartAnew"/> with what came before.
/// </summary>
public sealed class Interpolator(int delayMs = Interpolator.MinDelayMs)
{
    public const int MinDelayMs = 150;
    public const int MarginMs = 50;
    public const int MaxDelayMs = 1500;

    /// <summary>
    /// Farther than this between two states nobody has gone, in centimetres: a runner whose states are lost for five seconds comes
    /// 40 m. It is a new place, as when one wakes in the outpost, and the body stands there at once.
    /// </summary>
    public const int NewPlaceCm = 5_000;

    private const double GrowPerMs = 0.5;
    private const double ShrinkPerMs = 1.0;

    private readonly List<(long At, State State)> _samples = [];
    private double _delay;
    private long _lastSampleAt;
    private bool _sampled;

    /// <summary>The delay in use, in milliseconds, as of the latest <see cref="Sample"/>.</summary>
    public double DelayMs => _delay;

    /// <summary>The delay the glide moves toward, from the gaps between the states received so far.</summary>
    public double TargetDelayMs
    {
        get
        {
            var min = Math.Min(delayMs, MaxDelayMs);
            if (_samples.Count < 2)
            {
                return min;
            }

            var g0 = _samples[^1].At - _samples[^2].At;
            if (_samples.Count == 2)
            {
                return Math.Clamp(g0 + MarginMs, min, MaxDelayMs);
            }

            var g1 = _samples[^2].At - _samples[^3].At;
            double estimate;
            if (_samples.Count == 3)
            {
                estimate = (g0 + g1) / 2.0;
            }
            else
            {
                var g2 = _samples[^3].At - _samples[^4].At;
                estimate = Math.Max(Math.Min(g0, g1), Math.Min(Math.Max(g0, g1), g2));
            }

            return Math.Clamp(estimate + MarginMs, min, MaxDelayMs);
        }
    }

    /// <summary>
    /// The next state is in a new place, however near: the body stands there at once, and nothing of the way between is shown. Until it
    /// is added there is nothing to show.
    /// </summary>
    public void StartAnew() => _samples.Clear();

    public void Add(long receivedAtMs, State state)
    {
        if (_samples.Count > 0 && receivedAtMs >= _samples[^1].At && Cell.DistanceCm(_samples[^1].State, state) > NewPlaceCm)
        {
            _samples.Clear();
        }

        var index = _samples.Count;
        while (index > 0 && _samples[index - 1].At > receivedAtMs)
        {
            index--;
        }

        _samples.Insert(index, (receivedAtMs, state));
        // Keep a few seconds at most.
        while (_samples.Count > 2 && _samples[1].At < receivedAtMs - 5000)
        {
            _samples.RemoveAt(0);
        }
    }

    public State? Sample(long nowMs)
    {
        if (_samples.Count == 0)
        {
            return null;
        }

        Glide(nowMs);
        var target = nowMs - _delay;
        if (target <= _samples[0].At)
        {
            return _samples[0].State;
        }

        if (target >= _samples[^1].At)
        {
            return _samples[^1].State;
        }

        var i = 1;
        while (_samples[i].At < target)
        {
            i++;
        }

        var (t0, a) = _samples[i - 1];
        var (t1, b) = _samples[i];
        var f = (target - t0) / (t1 - t0);
        var diff = Heading.Normalise(b.HeadingCentiDegrees - a.HeadingCentiDegrees);
        return new State(
            (int)Math.Round(a.XCm + ((b.XCm - a.XCm) * f)),
            (int)Math.Round(a.ZCm + ((b.ZCm - a.ZCm) * f)),
            Heading.Normalise((int)Math.Round(a.HeadingCentiDegrees + (diff * f))));
    }

    private void Glide(long nowMs)
    {
        var goal = TargetDelayMs;
        if (!_sampled)
        {
            _delay = goal;
            _sampled = true;
        }
        else
        {
            var elapsed = Math.Max(0, nowMs - _lastSampleAt);
            _delay = goal > _delay
                ? Math.Min(goal, _delay + (GrowPerMs * elapsed))
                : Math.Max(goal, _delay - (ShrinkPerMs * elapsed));
        }

        _lastSampleAt = Math.Max(_lastSampleAt, nowMs);
    }
}
