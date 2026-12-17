using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>Shows another player's states a fixed delay behind, blending linearly between them.</summary>
public sealed class Interpolator(int delayMs = 150)
{
    private readonly List<(long At, State State)> _samples = [];

    public void Add(long receivedAtMs, State state)
    {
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

        var target = nowMs - delayMs;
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
        var f = (double)(target - t0) / (t1 - t0);
        var diff = Heading.Normalise(b.HeadingCentiDegrees - a.HeadingCentiDegrees);
        return new State(
            (int)Math.Round(a.XCm + ((b.XCm - a.XCm) * f)),
            (int)Math.Round(a.ZCm + ((b.ZCm - a.ZCm) * f)),
            Heading.Normalise((int)Math.Round(a.HeadingCentiDegrees + (diff * f))));
    }
}
