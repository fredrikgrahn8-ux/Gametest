using System.Reflection;
using System.Xml.Linq;
using Gametest.Rules.Ledger;
using Gametest.Rules.Saving;
using Gametest.Rules.Services;
using Gametest.ServiceHost;
using Gametest.Services.Economy;
using Gametest.Services.Saving;

namespace Gametest.Rules.Tests.Services;

/// <summary>
/// Concept 16.1: the modules in the service host speak as strangers. Each is a project of its own that sees only the
/// rule library, so the compiler stops one from reaching another's objects; these tests hold that shape.
/// </summary>
public class StrangersTests
{
    private static readonly string Root = FindRoot();
    private static readonly string[] ProjectFolders = ["src", "tests", "client"];

    [Fact]
    public void EveryModuleProjectReferencesOnlyTheRuleLibrary()
    {
        var projects = Directory.GetDirectories(Path.Combine(Root, "src"), "Gametest.Services.*")
            .SelectMany(d => Directory.GetFiles(d, "*.csproj"))
            .ToList();

        Assert.Equal(9, projects.Count);
        foreach (var project in projects)
        {
            var xml = XDocument.Load(project);
            var references = xml.Descendants("ProjectReference").Select(r => (string?)r.Attribute("Include") ?? "").ToList();
            var reference = Assert.Single(references);
            Assert.EndsWith("Gametest.Rules.csproj", reference.Replace('\\', '/'), StringComparison.Ordinal);
            // The economy keeps its ledger and the saving its saved players in PostgreSQL, so those two alone have Npgsql; no module has any other package.
            Assert.All(
                xml.Descendants("PackageReference").Select(r => (string?)r.Attribute("Include")),
                package => Assert.True(PackageIsAllowed(project, package), $"{Path.GetFileName(project)} may not reference {package}."));
        }
    }

    [Fact]
    public void OnlyTheEconomyAndTheSavingMayReferenceNpgsql()
    {
        Assert.True(PackageIsAllowed("src/Gametest.Services.Economy/Gametest.Services.Economy.csproj", "Npgsql"));
        Assert.True(PackageIsAllowed("src/Gametest.Services.Saving/Gametest.Services.Saving.csproj", "Npgsql"));
        Assert.False(PackageIsAllowed("src/Gametest.Services.Economy/Gametest.Services.Economy.csproj", "Newtonsoft.Json"));
        Assert.False(PackageIsAllowed("src/Gametest.Services.Social/Gametest.Services.Social.csproj", "Npgsql"));
        Assert.False(PackageIsAllowed("src/Gametest.Services.Social/Gametest.Services.Social.csproj", null));
    }

    private static bool PackageIsAllowed(string projectPath, string? package) =>
        package == "Npgsql"
        && (Path.GetFileName(projectPath), Path.GetFileName(Path.GetDirectoryName(projectPath)))
            is ("Gametest.Services.Economy.csproj", "Gametest.Services.Economy") or ("Gametest.Services.Saving.csproj", "Gametest.Services.Saving");

    [Fact]
    public void OnlyTheServiceHostAndTheTestsReferenceAModule()
    {
        var referring = ProjectFolders
            .SelectMany(folder => Directory.GetFiles(Path.Combine(Root, folder), "*.csproj", SearchOption.AllDirectories))
            .Where(path => !IsBuildOutput(path))
            .Where(path => XDocument.Load(path).Descendants("ProjectReference")
                .Any(r => ((string?)r.Attribute("Include") ?? "").Contains("Gametest.Services.", StringComparison.Ordinal)))
            .Select(Path.GetFileName)
            .ToList();

        Assert.Equal(["Gametest.ServiceHost.csproj", "Gametest.Services.Tests.csproj"], referring);
    }

    [Fact]
    public void InTheServiceHostOnlyTheListNamesAModule()
    {
        var host = Path.Combine(Root, "src", "Gametest.ServiceHost");
        var sources = Directory.GetFiles(host, "*.cs", SearchOption.AllDirectories).Where(path => !IsBuildOutput(path)).ToList();

        Assert.Contains(sources, path => Path.GetFileName(path) == "ServiceModules.cs");
        var naming = sources
            .Where(path => File.ReadAllText(path).Contains("Gametest.Services", StringComparison.Ordinal))
            .Select(Path.GetFileName);
        Assert.Equal(["ServiceModules.cs"], naming);

        // A global using in the list would let every other file name a module without the text above.
        var globals = sources
            .Where(path => File.ReadLines(path).Any(line =>
                line.TrimStart().StartsWith("global using", StringComparison.Ordinal) && line.Contains("Gametest.Services", StringComparison.Ordinal)))
            .Select(Path.GetFileName);
        Assert.Empty(globals);

        var usings = XDocument.Load(Path.Combine(host, "Gametest.ServiceHost.csproj")).Descendants("Using")
            .Select(u => (string?)u.Attribute("Include") ?? "");
        Assert.DoesNotContain(usings, u => u.StartsWith("Gametest.Services", StringComparison.Ordinal));
    }

    [Fact]
    public void AModuleHoldsNoStateOfItsOwn()
    {
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;
        Assert.NotEmpty(AllInstanceFields(typeof(ServiceModule)));

        Assert.Equal(9, ServiceModules.All.Count);
        foreach (var type in ServiceModules.All.Select(m => m.GetType()))
        {
            // The economy's handle to the ledger's store and the saving's handle to the save store are not state of the
            // module: the ledger and the saved players are kept in the store. Their fence guards are what they know of the
            // cell servers' fencing numbers (concept 16.10), fed from the partition map. No other module is excused.
            var keeper = type == typeof(EconomyModule) || type == typeof(SavingModule);
            Assert.All(AllInstanceFields(type).Where(f => !(type == typeof(EconomyModule) && f.FieldType == typeof(ILedgerStore))
                && !(type == typeof(SavingModule) && f.FieldType == typeof(ISaveStore))
                && !(keeper && f.FieldType == typeof(FenceGuard))), f => Assert.Equal(typeof(ServiceModule), f.DeclaringType));
            Assert.Empty(type.GetFields(BindingFlags.Static | all));
        }
    }

    // Private fields of base classes are not returned by GetFields on a derived type, so walk the chain.
    private static IEnumerable<FieldInfo> AllInstanceFields(Type? type)
    {
        for (; type is not null && type != typeof(object); type = type.BaseType)
        {
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                yield return field;
            }
        }
    }

    private static bool IsBuildOutput(string path) =>
        path.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj");

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Gametest.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("No folder above the tests holds Gametest.slnx.");
    }
}
