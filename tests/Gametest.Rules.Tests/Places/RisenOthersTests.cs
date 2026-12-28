using Gametest.Logic;
using Gametest.Rules.Protocol;
using Gametest.Rules.Sending;

namespace Gametest.Rules.Tests.Places;

// How another player is drawn who stands up where one practises. How its body is comes reliably, and where it is does not: either may
// come first, and it is never drawn on the way from where it lay.
public class RisenOthersTests
{
    private const int Two = 2;
    private static readonly State Lay = new(0, 0, 1_000);
    private static readonly State Start = new(4_800, 0, -9_000);

    /// <summary>What comes of the turn it stands up in, or late, and in which order.</summary>
    public enum Comes
    {
        /// <summary>The body and then the place, in the same turn.</summary>
        BodyFirst,

        /// <summary>The place and then the body.</summary>
        PlaceFirst,

        /// <summary>The place half a second before the body, while it stands and then walks off.</summary>
        BodyLate,

        /// <summary>The body, a place from before it, and the place half a second later, as for one far off.</summary>
        PlaceLate,
    }

    [Theory]
    [InlineData(Comes.BodyFirst, 4_800)]
    [InlineData(Comes.PlaceFirst, 4_800)]
    [InlineData(Comes.BodyLate, 4_800)]
    [InlineData(Comes.PlaceLate, 4_800)]
    [InlineData(Comes.BodyFirst, 200)]
    [InlineData(Comes.PlaceFirst, 200)]
    [InlineData(Comes.BodyLate, 200)]
    [InlineData(Comes.PlaceLate, 200)]
    public void NobodyIsDrawnBetweenWhereItLayAndItsStart(Comes comes, int cm)
    {
        var start = Start with { XCm = cm };
        var window = new Watcher();
        window.Take(Body(BodyState.Downed));
        for (var turn = 1u; turn <= 60; turn++)
        {
            window.Take(At(turn, Lay));
        }

        for (var turn = 61u; turn <= 95; turn++)
        {
            var place = turn < 64 ? start : start with { XCm = cm + ((Math.Min((int)turn, 90) - 63) * 60) };
            if (turn == (comes == Comes.BodyLate ? 66 : 61) && comes != Comes.PlaceFirst)
            {
                window.Take(Body(BodyState.Healthy));
            }

            window.Take(At(turn, comes == Comes.PlaceLate && turn < 63 ? Lay : place));
            if (turn == 61 && comes == Comes.PlaceFirst)
            {
                window.Take(Body(BodyState.Healthy));
            }
        }

        Assert.DoesNotContain(window.Shown, s => s.XCm > 0 && s.XCm < cm);
        Assert.Equal(1, window.Anew);
        Assert.Equal(cm + (27 * 60), window.Shown[^1].XCm);

        // It walks from there as anybody does, with no leap.
        var walked = window.Shown.Where(s => s.XCm >= cm).Select(s => s.XCm).ToList();
        Assert.All(walked.Zip(walked.Skip(1)), w => Assert.InRange(w.Second - w.First, 0, 30));
    }

    // One who runs as it falls is drawn on to where it lies: the last steps are a way and no new place.
    [Fact]
    public void WhoRunsAsItFallsIsDrawnToWhereItLies()
    {
        var window = new Watcher();
        for (var turn = 1u; turn <= 20; turn++)
        {
            window.Take(At(turn, new State((int)Math.Min(turn, 12) * 80, 0, 0)));
            if (turn == 10)
            {
                window.Take(Body(BodyState.Downed));
            }
        }

        Assert.Equal(0, window.Anew);
        Assert.All(window.Shown.Zip(window.Shown.Skip(1)), w => Assert.InRange(w.Second.XCm - w.First.XCm, 0, 30));
    }

    // Its own start is where it lay: it walks off from there, and nothing waits for a new place any more.
    [Fact]
    public void WhoStandsUpWhereItLayWalksOffFromThere()
    {
        var window = new Watcher();
        window.Take(Body(BodyState.Downed));
        for (var turn = 1u; turn <= 120; turn++)
        {
            if (turn == 60)
            {
                window.Take(Body(BodyState.Healthy));
            }

            window.Take(At(turn, turn < 90 ? Lay : Lay with { XCm = ((int)turn - 89) * 60 }));
        }

        Assert.Equal(0, window.Anew);
    }

    // It falls again at once, and stands up again: each time it is in a new place.
    [Fact]
    public void EachStandingUpIsANewPlace()
    {
        var risen = new RisenOthers();
        var turn = 0L;
        bool Sees(State at, bool isDown) => risen.IsNewPlace(new Other(Two, at, Body: (byte)(isDown ? BodyState.Downed : BodyState.Healthy)), true, ++turn * 100);

        foreach (var lies in new[] { Lay, Lay with { XCm = 900 } })
        {
            Assert.False(Sees(lies, true));
            Assert.False(Sees(lies, true));
            Assert.True(Sees(Start, false));
            Assert.False(Sees(Start with { XCm = 4_700 }, false));
        }

        // Out of sight and back it is somebody new.
        Assert.False(Sees(Lay, true));
        risen.Forget(Two);
        Assert.False(Sees(Start, false));
    }

    // What says nothing new of where it is does not show that it has come to rest.
    [Fact]
    public void OnlyANewStateShowsThatItLiesStill()
    {
        var risen = new RisenOthers();
        var fallen = new Other(Two, Lay, Body: (byte)BodyState.Downed);
        Assert.False(risen.IsNewPlace(fallen, true, 100));
        Assert.False(risen.IsNewPlace(fallen, false, 200));
        Assert.False(risen.IsNewPlace(fallen with { State = Lay with { XCm = 80 } }, true, 300));
    }

    private static Rarely Body(BodyState body) => new(Two, 0, 2, 100, (byte)body);

    private static Positions At(uint turn, State state) => new(turn, [new Moved(Two, state)], new You(100, 0, 0));

    // The window as far as another player goes, as Match.ShowWorld does it, looked at sixty times a second.
    private sealed class Watcher
    {
        private readonly View view = new(1);
        private readonly RisenOthers risen = new();
        private readonly Interpolator interpolator = new();
        private long nowMs;

        public List<State> Shown { get; } = [];

        public int Anew { get; private set; }

        public void Take(IMessage message)
        {
            if (view.Take(message) is not { } taken)
            {
                return;
            }

            var other = Assert.Single(taken.Snapshot.Others);
            if (risen.IsNewPlace(other, taken.Moved.Contains(Two), nowMs))
            {
                Anew++;
                interpolator.StartAnew();
            }

            if (taken.Moved.Contains(Two))
            {
                interpolator.Add(nowMs, other.State);
            }

            for (var until = nowMs + 100; nowMs < until; nowMs += 10)
            {
                Shown.Add(interpolator.Sample(nowMs)!.Value);
            }
        }
    }
}
