namespace Gametest.Rules;

/// <summary>
/// Frame-rate figures over the last few seconds of frames (by summed frame time): the average frames per
/// second and the longest frame. A frame time that is zero, negative or not finite is ignored.
/// </summary>
public sealed class FrameRate
{
    private readonly double _windowSeconds;
    private readonly Queue<double> _frames = new();
    private double _sum;

    public FrameRate(double windowSeconds = 5.0)
    {
        if (!double.IsFinite(windowSeconds) || windowSeconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(windowSeconds), windowSeconds, "The window must be a positive, finite number of seconds.");
        }

        _windowSeconds = windowSeconds;
    }

    public int Frames => _frames.Count;

    public double AverageFps => _frames.Count == 0 ? 0 : _frames.Count / _sum;

    public double WorstFrameMs => _frames.Count == 0 ? 0 : _frames.Max() * 1000.0;

    public void Add(double frameSeconds)
    {
        if (!double.IsFinite(frameSeconds) || frameSeconds <= 0)
        {
            return;
        }

        _frames.Enqueue(frameSeconds);
        _sum += frameSeconds;
        while (_frames.Count > 1 && _sum - _frames.Peek() >= _windowSeconds)
        {
            _sum -= _frames.Dequeue();
        }
    }
}
