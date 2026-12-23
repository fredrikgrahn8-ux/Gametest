using System.Text;

namespace Gametest.Generators;

/// <summary>Which sheet a phone-page tile is cut from.</summary>
public enum PhoneSource
{
    New,
    Approved,
}

/// <summary>One sheet cell (400 × 300) placed on a phone page; <c>Carbine</c> is 0-based.</summary>
public sealed record PhonePlacement(
    int Carbine, PhoneSource Source, bool Silhouette, int SourceX, int SourceY, int PageX, int PageY);

/// <summary>One phone page: its letter and the cells on it.</summary>
public sealed record PhonePage(char Letter, IReadOnlyList<PhonePlacement> Placements);

/// <summary>What an area of a material page shows.</summary>
public enum MaterialView
{
    /// <summary>The whole carbine, lit.</summary>
    Whole,

    /// <summary>The receiver and the grip, lit and close.</summary>
    Close,

    /// <summary>The whole carbine in black.</summary>
    Silhouette,
}

/// <summary>One area of a material page, in pixels, and the scale the carbine is drawn at in it.</summary>
public sealed record MaterialArea(MaterialView View, int X, int Y, int Width, int Height, float PixelsPerMetre);

/// <summary>
/// Which sheet cell goes where on each 800 × 1200 phone page. Without the approved sheet a page holds four carbines
/// in a 2 × 2 block of lit-over-silhouette pairs; with it, two carbines, new on the left and approved on the right.
/// </summary>
public static class PhoneLayout
{
    public const int Width = 800;
    public const int Height = 1200;

    private const int MaxCarbines = SheetLayout.Columns * SheetLayout.Rows;

    // The whole carbine at a scale where the longest recipe, 940 mm, fills the page's width but for a margin.
    private const float WholePixelsPerMetre = 800f;
    private const float ClosePixelsPerMetre = 2500f;

    /// <summary>
    /// The areas of a material page, from the top: the whole carbine lit, the receiver and the grip at 2.5 pixels a
    /// millimetre, and the silhouette. They are drawn for the page and not cut from a sheet, where a millimetre is less
    /// than half a pixel.
    /// </summary>
    public static IReadOnlyList<MaterialArea> MaterialAreas { get; } =
    [
        new(MaterialView.Whole, 0, 0, Width, 300, WholePixelsPerMetre),
        new(MaterialView.Close, 0, 300, Width, 600, ClosePixelsPerMetre),
        new(MaterialView.Silhouette, 0, 900, Width, 300, WholePixelsPerMetre),
    ];

    public static IReadOnlyList<PhonePage> Pages(int carbines, bool withApproved)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(carbines, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(carbines, MaxCarbines);
        var perPage = withApproved ? 2 : 4;
        var pages = new List<PhonePage>();
        for (var start = 0; start < carbines; start += perPage)
        {
            var placements = new List<PhonePlacement>();
            for (var slot = 0; slot < perPage && start + slot < carbines; slot++)
            {
                var carbine = start + slot;
                var sourceX = carbine % SheetLayout.Columns * SheetLayout.CellWidth;
                var sourceY = carbine / SheetLayout.Columns * SheetLayout.CellHeight;
                var pageY = withApproved ? slot * 2 * SheetLayout.CellHeight : slot / 2 * 2 * SheetLayout.CellHeight;
                var newX = withApproved ? 0 : slot % 2 * SheetLayout.CellWidth;
                Add(placements, carbine, PhoneSource.New, sourceX, sourceY, newX, pageY);
                if (withApproved)
                {
                    Add(placements, carbine, PhoneSource.Approved, sourceX, sourceY, SheetLayout.CellWidth, pageY);
                }
            }

            pages.Add(new PhonePage((char)('A' + pages.Count), placements));
        }

        return pages;
    }

    /// <summary>The page letters of <paramref name="count"/> trial pages, continuing after the sheet's own <paramref name="sheetPages"/>.</summary>
    public static IReadOnlyList<char> TrialLetters(int sheetPages, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(sheetPages);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(sheetPages + count, 26);
        return Enumerable.Range(sheetPages, count).Select(i => (char)('A' + i)).ToList();
    }

    private static void Add(List<PhonePlacement> list, int carbine, PhoneSource source, int sx, int sy, int px, int py)
    {
        list.Add(new PhonePlacement(carbine, source, false, sx, sy, px, py));
        list.Add(new PhonePlacement(carbine, source, true, sx, sy, px, py + SheetLayout.CellHeight));
    }

    /// <summary>The pages file: header, then one line per carbine (page letter, 1-based number, name), LF ends.</summary>
    public static string PagesFile(IReadOnlyList<PhonePage> pages, IReadOnlyList<string> names)
    {
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(names);
        var text = new StringBuilder("page\tnumber\tname\n");
        var seen = 0;
        foreach (var page in pages)
        {
            foreach (var p in page.Placements.Where(p => p.Source == PhoneSource.New && !p.Silhouette))
            {
                if (p.Carbine >= names.Count)
                {
                    throw new ArgumentException("There are fewer names than carbines.", nameof(names));
                }

                text.Append(page.Letter).Append('\t').Append(p.Carbine + 1).Append('\t').Append(names[p.Carbine]).Append('\n');
                seen++;
            }
        }

        return seen == names.Count ? text.ToString() : throw new ArgumentException("The names do not match the carbines.", nameof(names));
    }
}
