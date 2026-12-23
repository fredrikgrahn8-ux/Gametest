using Gametest.Generators;
using Gametest.Logic;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The lists that a weapon is mixed with: which weapon it is, an example of it, a part for each slot and a finish, all filled from
/// <see cref="CarbineLibrary"/>, whatever it has. Another weapon begins with its first example; an example sets the others; what is no example is shown as a mix of one's
/// own. They stand in a row, and in more where it is narrow. What cannot be on the weapon with the rest is grey in its list, and says why where it is pointed at; a list with nothing to choose
/// between is grey itself.
/// </summary>
internal sealed partial class MixPickers : HFlowContainer
{
    private readonly OptionButton weapon = new();
    private readonly OptionButton example = new();
    private readonly OptionButton finish = new();
    private readonly List<OptionButton> parts = [];
    private readonly Button surprise = new() { Text = "surprise me", SizeFlagsVertical = SizeFlags.ShrinkEnd };
    private readonly Func<CarbineRecipe> measures;
    private CarbineMix mix;
    private IReadOnlyList<CarbineExample> examples = [];

    /// <summary>For Godot, which wants every node to have a constructor without parameters.</summary>
    public MixPickers()
        : this(CarbineMix.Of(CarbineLibrary.Examples[0]), CarbineBench.Middle)
    {
    }

    /// <summary>Lists that begin with this mix.</summary>
    /// <param name="mix">The mix.</param>
    /// <param name="measures">The measures that the weapon has when a list is opened: not every part can be on every size.</param>
    public MixPickers(CarbineMix mix, Func<CarbineRecipe> measures)
    {
        (this.mix, this.measures) = (mix, measures);
        AddThemeConstantOverride("h_separation", 12);
        AddThemeConstantOverride("v_separation", 6);
        Add("weapon", weapon, CarbineLibrary.Frames.Select(f => f.Name), place => CarbineMix.FirstOf(CarbineLibrary.Frames[place]));
        // The last says only what is shown, and cannot be chosen.
        Add("example", example, [], place => place < examples.Count ? CarbineMix.Of(examples[place]) : null);
        FillExamples();
        foreach (var slot in Enum.GetValues<CarbineSlot>())
        {
            var offered = CarbineLibrary.In(slot);
            var picker = new OptionButton();
            parts.Add(picker);
            Add(Words(slot), picker, offered.Select(p => p.Name), place => this.mix with { Parts = this.mix.Parts.With(offered[place]) });
        }

        Add("finish", finish, CarbineLibrary.Finishes.Select(f => f.Name), place => this.mix with { Finish = CarbineLibrary.Finishes[place] });
        surprise.Pressed += () => Surprised?.Invoke();
        AddChild(surprise);
        Offer(true, "");
        Show(mix);
    }

    /// <summary>Another mix was picked in the lists.</summary>
    public event Action<CarbineMix>? Picked;

    /// <summary>A mix at random was asked for.</summary>
    public event Action? Surprised;

    /// <summary>Shows what a mix is made of.</summary>
    public void Show(CarbineMix shown)
    {
        var another = shown.Frame != mix.Frame;
        mix = shown;
        if (another)
        {
            FillExamples();
        }

        weapon.Selected = Place(CarbineLibrary.Frames, mix.Frame);
        example.Selected = mix.Example is { } known ? Place(examples, known) : examples.Count;
        foreach (var (slot, picker) in Enum.GetValues<CarbineSlot>().Zip(parts))
        {
            picker.Selected = Place(CarbineLibrary.In(slot), mix.Parts[slot]);
        }

        finish.Selected = Place(CarbineLibrary.Finishes, mix.Finish);
    }

    /// <summary>The same weapon with any parts that can be together in these measures and any finish, but not what is there already.</summary>
    public static CarbineMix Another(CarbineMix than, CarbineRecipe recipe)
    {
        // Not for ever: the library may have no other.
        var other = than;
        for (var tries = 0; tries < 100 && other.Finish == than.Finish && other.Parts.All.SequenceEqual(than.Parts.All); tries++)
        {
            other = CarbineMix.Random(count => GD.RandRange(0, count - 1), than.Frame, recipe);
        }

        return other;
    }

    /// <summary>Whether something can be picked, and if not, the reason that is told where it is pointed at.</summary>
    public void Offer(bool offered, string reason)
    {
        foreach (var button in parts.Append(weapon).Append(example).Append(finish).Append<Button>(surprise))
        {
            var isOnly = button is OptionButton { ItemCount: 1 };
            button.Disabled = !offered || isOnly;
            var alone = isOnly ? "there is no other yet" : "";
            button.TooltipText = offered ? alone : reason;
        }
    }

    /// <summary>The examples of the weapon that is shown, and last what is none of them.</summary>
    private void FillExamples()
    {
        examples = CarbineLibrary.ExamplesOf(mix.Frame);
        example.Clear();
        foreach (var name in examples.Select(e => e.Name).Append(CarbineMix.OwnName))
        {
            example.AddItem(name);
        }

        example.SetItemDisabled(examples.Count, true);
    }

    // What is retired is in no list, and then nothing is chosen in it: -1.
    private static int Place<T>(IReadOnlyList<T> list, T one)
        where T : class => list.TakeWhile(x => x != one).Count() is var place && place < list.Count ? place : -1;

    private static string Words(CarbineSlot slot) => slot.ToString().ToLowerInvariant();

    private void Choose(CarbineMix chosen)
    {
        Show(chosen);
        Picked?.Invoke(chosen);
    }

    /// <summary>Greys what cannot be chosen now, and tells why. It is asked when a list is opened, and not before: it takes some milliseconds.</summary>
    private void Refuse(OptionButton picker, Func<int, CarbineMix?> mixed)
    {
        var (list, recipe, fits) = (picker.GetPopup(), measures(), new Dictionary<WeaponFrame, CarbineFit>());
        for (var place = 0; place < picker.ItemCount; place++)
        {
            if (mixed(place) is { } asked)
            {
                var fit = fits.TryGetValue(asked.Frame, out var known) ? known : fits[asked.Frame] = new CarbineFit(asked.Frame, asked.Frame.Range.As(recipe));
                var why = fit.WhyNot(asked.Parts);
                list.SetItemDisabled(place, why is not null);
                list.SetItemTooltip(place, why ?? "");
            }
        }
    }

    private void Add(string label, OptionButton picker, IEnumerable<string> names, Func<int, CarbineMix?> mixed)
    {
        foreach (var name in names)
        {
            picker.AddItem(name);
        }

        // What it shows can be chosen again: from the family that leads back to the one carbine.
        picker.AllowReselect = true;
        picker.ItemSelected += place =>
        {
            if (mixed((int)place) is { } chosen)
            {
                Choose(chosen);
            }
        };
        picker.GetPopup().AboutToPopup += () => Refuse(picker, mixed);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 0);
        var over = new Label { Text = label, Modulate = new Color(1, 1, 1, 0.7f) };
        over.AddThemeFontSizeOverride("font_size", 13);
        column.AddChild(over);
        column.AddChild(picker);
        AddChild(column);
    }
}
