using Gametest.Rules.Gui;

namespace Gametest.Rules.Tests.Gui;

/// <summary>The owner's numbers: the locked file when it is there, else the copy among the tests.</summary>
internal static class GuiLimitsFile
{
    public static GuiLimits Read()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "Gametest.slnx")))
        {
            root = root.Parent;
        }

        Assert.NotNull(root);
        var locked = Path.Combine(root.FullName, "thresholds", "gui.json");
        return GuiLimits.Read(File.ReadAllText(File.Exists(locked)
            ? locked
            : Path.Combine(root.FullName, "tests", "Gametest.Rules.Tests", "Gui", "gui-limits.json")));
    }
}
