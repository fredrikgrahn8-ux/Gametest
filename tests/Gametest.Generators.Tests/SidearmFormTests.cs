using System.Numerics;

namespace Gametest.Generators.Tests;

/// <summary>
/// The rules of the sheath that the pistols hang in, and of where the hand, the muzzle and the strap are. All is in the weapon's own coordinates: x ahead along the bore, y up and z to the right, from the receiver's rear.
/// </summary>
public class SidearmFormTests
{
    private const float Millimetre = 0.001f;
    private const float StepMillimetres = 5;
    private const float OutMillimetres = 110;

    private static readonly WeaponFrame Pistol = CarbineLibrary.FindFrame("frame-pistol");

    /// <summary>All there are of the drafts, by name; and there are three.</summary>
    public static TheoryData<string> Three() => [.. Names];

    private static string[] Names => [.. CarbineLibrary.ExamplesOf(Pistol).Select(e => e.Name)];

    private static CarbineMix Mix(string name) => CarbineMix.Of(CarbineLibrary.ExamplesOf(Pistol).Single(e => e.Name == name));

    private static SidearmForm Form(string name = "pistol") => SidearmForm.Of(Mix(name), CarbineBench.Middle());

    private static IReadOnlyList<TargetPart> Bodies(CarbineMix mix) => mix.Frame.Assemble(mix.Frame.Range.Usual, mix.Parts, mix.Finish);

    private static (string Name, MeshGeometry.Solid Solid)[] Pieces(IEnumerable<(string Name, Mesh Mesh)> bodies) =>
        [.. bodies.SelectMany(b => MeshGeometry.Pieces(b.Mesh).Select(m => (b.Name, new MeshGeometry.Solid(m))))];

    private static (string Name, MeshGeometry.Solid Solid)[] Own(CarbineMix mix) => Pieces(Bodies(mix).Select(b => (b.Name, b.Mesh)));

    private static (string Name, MeshGeometry.Solid Solid)[] Sheath(float ahead = 0, float up = 0, float right = 0) => Pieces(
        Form().Sheath.Select(b => (b.Name, b.Mesh with { Positions = [.. b.Mesh.Positions.Select((at, i) => at + (new[] { ahead, up, right }[i % 3] * Millimetre))] })));

    [Theory]
    [MemberData(nameof(Three))]
    public void TheyAllLieInTheSheath(string name)
    {
        var mix = Mix(name);
        var (pistol, sheath) = (Own(mix), Sheath());
        ThingRules.None(Through(pistol, sheath));

        // A glove goes round the grip and the magazine in it from every side.
        var m = Pistol.Layout(Pistol.Range.Usual);
        var held = Pieces(new[] { CarbineSlot.Grip, CarbineSlot.Feed }.SelectMany(slot => mix.Parts[slot].Build(m)).Select(b => (b.Name, b.Mesh)));
        ThingRules.None(
            from other in sheath
            from at in Spread(other.Solid)
            from one in held
            let away = Away(at, one.Solid) / Millimetre
            where away < 25
            select $"the {other.Name} is {away} mm from the {one.Name}, at {at}");
    }

    /// <summary>What is carried at a run does not fall out to a side: moved by little more than a thumb's breadth any way but back it is stopped.</summary>
    [Theory]
    [MemberData(nameof(Three))]
    public void ItIsHeldOnEverySideButBehind(string name)
    {
        var pistol = Own(Mix(name));
        Assert.All(
            new (string Way, float Ahead, float Up, float Right)[] { ("up", 0, 12, 0), ("down", 0, -12, 0), ("to the right", 0, 0, 12), ("to the left", 0, 0, -12), ("ahead", 12, 0, 0) },
            moved => Assert.True(Through(pistol, Sheath(-moved.Ahead, -moved.Up, -moved.Right)).Any(), $"nothing stops it {moved.Way}"));
    }

    [Theory]
    [MemberData(nameof(Three))]
    public void TheyComeOutStraightBack(string name)
    {
        var pistol = Own(Mix(name));
        for (var back = 0f; back <= OutMillimetres; back += StepMillimetres)
        {
            ThingRules.None(Through(pistol, Sheath(ahead: back)).Select(fault => $"{back} mm out {fault}"));
        }

        // And then the last of it is behind the mouth.
        Assert.True(pistol.Max(p => p.Solid.Box.Max.X) / Millimetre - OutMillimetres < Trough(Sheath()).Min(p => p.Solid.Box.Min.X) / Millimetre - 5, "the muzzle is still in the mouth");
    }

    /// <summary>
    /// From 70 to 130 mm out from the skin is the room that is set aside for it: its inner face is at the one and nothing of it or of the pistol is farther out than the other. The straps go in to the one who wears it, and are not
    /// farther out than the rest.
    /// </summary>
    [Theory]
    [MemberData(nameof(Three))]
    public void TheSheathKeepsToItsRoom(string name)
    {
        var (pistol, sheath) = (Own(Mix(name)), Sheath());
        var inner = Trough(sheath).Min(p => p.Solid.Box.Min.Z) / Millimetre;
        Assert.True(pistol.Min(p => p.Solid.Box.Min.Z) / Millimetre > inner, "the pistol is farther in than the sheath");
        Assert.InRange((pistol.Concat(sheath).Max(p => p.Solid.Box.Max.Z) / Millimetre) - inner, 40, 60);
        Assert.InRange(Form(name).StrapAt.Z / Millimetre, inner - 0.1f, inner + 0.1f);
    }

    [Fact]
    public void ItsPointsLieOnIt()
    {
        var (form, sheath) = (Form(), Sheath());
        Assert.All(new[] { form.SheathMouth, form.StrapAt }, at => Assert.InRange(Trough(sheath).Min(p => Away(at, p.Solid)) / Millimetre, 0, 2));
        // The mouth is where the muzzle goes in and out: on the bore's way, and nothing of the sheath before it.
        Assert.Equal(Trough(sheath).Min(p => p.Solid.Box.Min.X), form.SheathMouth.X, Millimetre);

        // Where the shot comes out: on the bore, in the foremost face, with the hole before it and steel round that.
        var pistol = Own(Mix("pistol"));
        Assert.Equal((0, 0), (form.Muzzle.Y, form.Muzzle.Z));
        Assert.Equal(pistol.Max(p => p.Solid.Box.Max.X), form.Muzzle.X, Millimetre / 10);
        float Deep(float up) => pistol.SelectMany(p => MeshGeometry.Crossings(p.Solid, form.Muzzle + new Vector3(0.02f, up * Millimetre, 0.0001f), -Vector3.UnitX)).Min() / Millimetre - 20;
        Assert.True(Deep(0.1f) > 10, "the bore is stopped");
        Assert.Contains(Enumerable.Range(4, 9), up => Deep(up) < 1);

        // And the palm is in the middle of the grip, whose way down goes out through its foot.
        var grip = pistol.Single(p => p.Name == "grip").Solid;
        Assert.True(MeshGeometry.Inside(grip, form.GripAt + new Vector3(0.0001f, 0.0002f, 0.0001f)));
        Assert.Equal(1, form.GripDown.Length(), 1e-5f);
        Assert.InRange(MeshGeometry.Crossings(grip, form.GripAt, form.GripDown).Max() / Millimetre, 35, 60);
        Assert.InRange(MeshGeometry.Crossings(grip, form.GripAt, -form.GripDown).Max() / Millimetre, 45, 75);
    }

    [Fact]
    public void EveryBodyIsClosedAndLooksOut() => ThingRules.None(new ThingRules(Form().Sheath).Unsound());

    [Fact]
    public void NoTwoFacesFightToBeSeen() => ThingRules.None(new ThingRules(Form().Sheath).Fighting());

    /// <summary>Of one piece with its straps: each piece runs into another.</summary>
    [Fact]
    public void NothingOfItHangsInTheAir()
    {
        var left = Sheath().ToList();
        var next = new Queue<MeshGeometry.Solid>([left[0].Solid]);
        left.RemoveAt(0);
        while (next.TryDequeue(out var from))
        {
            foreach (var met in left.Where(p => MeshGeometry.Meet(from, p.Solid)).ToArray())
            {
                left.Remove(met);
                next.Enqueue(met.Solid);
            }
        }

        Assert.Empty(left.Select(p => p.Name));
    }

    /// <summary>The strap to the belt goes with the hips and all else with the thigh, so that it can be hung apart, or left out.</summary>
    [Fact]
    public void TheBeltStrapIsABodyOfItsOwn()
    {
        var (form, sheath) = (Form(), Sheath());
        var strap = Assert.Single(sheath, p => p.Name == SidearmForm.BeltStrap);
        // It alone is behind the pistol's rear, where the belt is.
        Assert.InRange(strap.Solid.Box.Min.X / Millimetre, -80, -50);
        var others = sheath.Where(p => p != strap).ToArray();
        Assert.All(others, p => Assert.InRange(p.Solid.Box.Min.X / Millimetre, 0, 250));
        // No wear is asked for on it, so the rest can be worn without it; and the buckle is on the strap that stays on the thigh.
        ThingRules.None(new ThingRules([.. form.Sheath.Where(b => b.Name != SidearmForm.BeltStrap)]).Misplaced(form.WearPlaces));
        Assert.Contains(others, p => p.Name == "straps" && MeshGeometry.Meet(p.Solid, others.Single(o => o.Name == "buckle").Solid));
    }

    [Fact]
    public void ItIsWornWhereItIs()
    {
        var form = Form();
        ThingRules.None(new ThingRules(form.Sheath).Misplaced(form.WearPlaces));
        // Most at the mouth, where the pistol goes in and out.
        Assert.Contains(form.WearPlaces, w => w.Cause == WearCause.MovingParts && MathF.Abs(w.Along.X) > 0.99f && MathF.Min(MathF.Abs(w.From.X - form.SheathMouth.X), MathF.Abs(w.To.X - form.SheathMouth.X)) < 0.02f);
    }

    [Fact]
    public void TheSheathIsLightEnough()
    {
        Assert.Equal(250, SidearmForm.MostSheathTriangles);
        Assert.InRange(new ThingRules(Form().Sheath).Triangles, 60, SidearmForm.MostSheathTriangles);
    }

    /// <summary>Which of the two somebody has follows from the number alone; the third is for the bench.</summary>
    [Fact]
    public void TwoPistolsAreAbroad()
    {
        Assert.Equal(["pistol", "pistol mended", "pistol", "pistol mended"], Enumerable.Range(0, 4).Select(SidearmForm.NameFor));
        Assert.Equal(SidearmForm.NameFor(1), SidearmForm.NameFor(-1));
        Assert.All(Enumerable.Range(0, 2), person => Assert.Equal(Pistol, CarbineLine.Read(SidearmForm.NameFor(person)).Mix.Frame));
    }

    /// <summary>There is one sheath for all, and no long weapon goes in it.</summary>
    [Fact]
    public void ItIsForPistols()
    {
        Assert.All(Names, name => Assert.Equal(Form().Sheath.Select(b => MeshAssert.Hash(b.Mesh)), Form(name).Sheath.Select(b => MeshAssert.Hash(b.Mesh))));
        Assert.Contains("carbine", Assert.Throws<ArgumentException>(() => SidearmForm.Of(CarbineMix.Of(CarbineLibrary.Examples[0]), CarbineBench.Middle())).Message, StringComparison.Ordinal);
        Assert.Throws<ArgumentNullException>(() => SidearmForm.Of(null!, CarbineBench.Middle()));
        Assert.Throws<ArgumentNullException>(() => SidearmForm.Of(Mix("pistol"), null!));
    }

    private static (string Name, MeshGeometry.Solid Solid)[] Trough((string Name, MeshGeometry.Solid Solid)[] sheath) => [.. sheath.Where(p => p.Name == "sheath")];

    /// <summary>Where the one is more than a millimetre inside the other: so much either would give.</summary>
    private static IEnumerable<string> Through((string Name, MeshGeometry.Solid Solid)[] pistol, (string Name, MeshGeometry.Solid Solid)[] sheath)
    {
        static IEnumerable<string> Deep((string Name, MeshGeometry.Solid Solid) one, (string Name, MeshGeometry.Solid Solid) other) =>
            Spread(one.Solid, other.Solid.Box).Where(at => MeshGeometry.Inside(other.Solid, at) && Away(at, other.Solid) > Millimetre).Take(1).Select(at => $"the {one.Name} goes into the {other.Name} at {at}");
        return from one in pistol from other in sheath where Meets(one.Solid.Box, other.Solid.Box) from fault in Deep(one, other).Concat(Deep(other, one)) select fault;
    }

    private static bool Meets((Vector3 Min, Vector3 Max) a, (Vector3 Min, Vector3 Max) b) => Vector3.Min(a.Max, b.Max) is var most && Vector3.Max(a.Min, b.Min) is var least && Vector3.Max(most, least) == most;

    /// <summary>Points spread over a surface, no farther from each other than three millimetres, and if a box is told only those in it.</summary>
    private static IEnumerable<Vector3> Spread(MeshGeometry.Solid solid, (Vector3 Min, Vector3 Max)? within = null) =>
        from t in within is { } box ? solid.Within(box, 0) : solid.Triangles
        let longest = MathF.Max(Vector3.Distance(t.A, t.B), MathF.Max(Vector3.Distance(t.B, t.C), Vector3.Distance(t.C, t.A)))
        let steps = Math.Max(1, (int)MathF.Ceiling(longest / 0.003f))
        from i in Enumerable.Range(0, steps + 1)
        from j in Enumerable.Range(0, steps + 1 - i)
        let at = t.A + ((t.B - t.A) * i / steps) + ((t.C - t.A) * j / steps)
        where within is not { } room || at == Vector3.Clamp(at, room.Min, room.Max)
        select at;

    private static float Away(Vector3 at, MeshGeometry.Solid from) => MeshGeometry.Nearest(new WearPlace("", WearCause.Hands, at, at, 1, 1), from);
}
