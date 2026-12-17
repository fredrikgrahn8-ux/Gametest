namespace Gametest.Rules.Tests.Services;

/// <summary>A log that can be read while the runner writes to it.</summary>
internal sealed class SafeLog : StringWriter
{
    private readonly Lock _gate = new();

    public override Task WriteLineAsync(string? value)
    {
        lock (_gate)
        {
            WriteLine(value);
        }

        return Task.CompletedTask;
    }

    public override string ToString()
    {
        lock (_gate)
        {
            return base.ToString();
        }
    }
}
