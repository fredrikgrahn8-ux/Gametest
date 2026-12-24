using Gametest.Rules.Sounds;

namespace Gametest.Rules.Tests.Sounds;

public class VoiceTableTests
{
    [Fact]
    public void TheQuietestGivesWayAndTheQuieterIsNotPlayed()
    {
        var voices = new VoiceTable();
        for (var i = 0; i < VoiceTable.Most; i++)
        {
            Assert.Equal(i, voices.Take(new SoundLayer(Sound.Bolt, -30 - i), 0, 2));
        }

        Assert.Equal(-1, voices.Take(new SoundLayer(Sound.Bolt, -80), 1, 1));
        Assert.Equal(VoiceTable.Most - 1, voices.Take(new SoundLayer(Sound.Bolt, -20), 1, 1));
        Assert.Equal(VoiceTable.Most, voices.Taken(1.5));
        Assert.Equal(0, voices.Taken(2.5));
    }

    [Fact]
    public void ALoopKeepsItsVoiceUntilItIsLetGo()
    {
        var voices = new VoiceTable();
        var voice = voices.Take(new SoundLayer(Sound.WindLow, -40, Key: "wind"), 0, 0);

        Assert.Equal(voice, voices.Of("wind", 1e6));
        Assert.Empty(voices.Over(new HashSet<string> { "wind" }, 1));
        Assert.Equal([voice], voices.Over(new HashSet<string>(), 1));
        voices.Free(voice);
        Assert.Equal(-1, voices.Of("wind", 1));
    }
}
