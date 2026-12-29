using Gametest.Rules.Sounds;

namespace Gametest.Generators.Tests;

public class WeaponVoiceTests
{
    [Fact]
    public void EveryMuzzleThatThereIsHasAVoice()
    {
        foreach (var muzzle in CarbineLibrary.All.Where(p => p.Slot == CarbineSlot.Muzzle))
        {
            var mix = new CarbineMix(CarbineLibrary.Standard.With(muzzle), CarbineLibrary.Finishes[0]);
            Assert.InRange(WeaponVoice.Of(mix, CarbineBench.Middle()).BarrelMm, 280, 700);
        }
    }

    // The carbine that is seen in everybody's hands is the first example, and what the ear and its tests have of it is written down in one place.
    [Fact]
    public void TheShotThatIsHeardIsThatOfTheCarbineThatIsSeen()
    {
        var seen = WeaponVoice.Of(CarbineMix.Of(CarbineLibrary.Examples[0]), CarbineBench.Middle());
        Assert.Equal((ShotWeapon.Carbine, false), (ShotSounds.Weapon.Weapon, seen.IsRifle));
        Assert.Equal((seen.BarrelMm, seen.Muzzle.ToString()), (ShotSounds.Weapon.BarrelMm, ShotSounds.Weapon.Muzzle.ToString()));
    }

    [Theory]
    [InlineData("standard", false, MuzzleVoice.Brake)]
    [InlineData("heavy", false, MuzzleVoice.Brake)]
    [InlineData("smooth", false, MuzzleVoice.Slim)]
    [InlineData("hunter's", true, MuzzleVoice.Slim)]
    [InlineData("precise", true, MuzzleVoice.Brake)]
    public void AnExampleSoundsAsWhatItIsMadeOf(string name, bool isRifle, MuzzleVoice muzzle)
    {
        var voice = WeaponVoice.Of(CarbineMix.Of(CarbineLibrary.Examples.First(e => e.Name == name)), CarbineBench.Middle());
        Assert.Equal((isRifle, muzzle), (voice.IsRifle, voice.Muzzle));
        Assert.Equal((isRifle ? RifleFrame.Frame : CarbineTarget.Frame).Range.As(CarbineBench.Middle()).BarrelMm, voice.BarrelMm);
    }
}
