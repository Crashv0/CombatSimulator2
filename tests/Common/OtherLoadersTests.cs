using MelvorMods.CombatSimulator2.Common;
using Xunit;

namespace MelvorMods.CombatSimulator2.Tests;

/// <summary>Another loader and its mods, as a report names them, and its log kept across a CS2 host's start.</summary>
public sealed class OtherLoadersTests
{
    private const string GameSession = """
        [07:14:50] Melvor Mod Loader 0.3.0 starting (.NET 10.0.15)
        [07:14:50] Game data folder: C:\Games\Melvor Idle 2\data_GamesByMalcs.Melvor2_windows_x86_64
        [07:14:51] Game started
        [07:14:52] [ActionQueue] Ready. Press F6 while a character is open.
        [07:14:52] Mod loaded: ActionQueue 0.15.0 (ActionQueue.dll)
        [07:14:53] Mod loaded: Melvor Card Compendium 0.9.93 (MelvorCardCompendium.dll)
        [07:14:53] 2 mod(s) loaded

        """;

    private const string HostSession = """
        [07:15:43] Melvor Mod Loader 0.3.0 starting (.NET 10.0.15)
        [07:15:43] Game data folder: C:\Games\Melvor Idle 2\data_GamesByMalcs.Melvor2_windows_x86_64
        [07:15:44] Game started

        """;

    [Fact]
    public void TheEntryAssemblyIsReadFromTheDotnetSection()
    {
        Assert.Equal(
            "MelvorModLoader",
            OtherLoaders.EntryAssembly("[dotnet]\n\nproject/assembly_name=\"MelvorModLoader\"\n")
        );
        Assert.Null(OtherLoaders.EntryAssembly("[application]\nproject/assembly_name=\"MelvorModLoader\"\n"));
        Assert.Null(OtherLoaders.EntryAssembly(""));
    }

    [Fact]
    public void OnlyFoldersThatArentOursAreOthers()
    {
        var folders = OtherLoaders.OtherFolders(
            ["RecipeRates", "CombatSimulator2", "_loader", "ActionQueue", "mElvMcp"],
            new HashSet<string>(["CombatSimulator2", "mElvMcp"])
        );

        Assert.Equal(["ActionQueue", "RecipeRates"], folders);
    }

    [Fact]
    public void TheLogNamesTheLoaderAndEachModWithItsVersion()
    {
        var (version, mods) = OtherLoaders.FromMmlLog(GameSession)!.Value;

        Assert.Equal("0.3.0", version);
        Assert.Equal(["ActionQueue 0.15.0", "Melvor Card Compendium 0.9.93"], mods);
    }

    [Fact]
    public void TheLastSessionInTheLogIsTheOneRead()
    {
        var older = GameSession.Replace("0.3.0", "0.2.0", StringComparison.Ordinal);

        Assert.Equal("0.3.0", OtherLoaders.FromMmlLog(older + HostSession)!.Value.Version);
        Assert.Empty(OtherLoaders.FromMmlLog(older + HostSession)!.Value.Mods);
    }

    [Fact]
    public void TheSummaryLineNamesWhatIsThere()
    {
        var mml = OtherLoaders.FromMmlLog(GameSession);

        Assert.Equal(
            "Melvor Mod Loader 0.3.0: ActionQueue 0.15.0, Melvor Card Compendium 0.9.93",
            OtherLoaders.Describe("MelvorModLoader", mml, ["ActionQueue", "MelvorCardCompendium"])
        );
        Assert.Equal("Melvor Mod Loader: ActionQueue", OtherLoaders.Describe("MelvorModLoader", null, ["ActionQueue"]));
        Assert.Equal("loader SomeLoader: Thing", OtherLoaders.Describe("SomeLoader", null, ["Thing"]));
        Assert.Equal("Thing", OtherLoaders.Describe(null, null, ["Thing"]));
        Assert.Equal("none", OtherLoaders.Describe(null, null, []));
    }

    [Fact]
    public void TheGameSessionIsKeptAndTheHostsLeftOut()
    {
        const string appended = "[07:16:10] [ActionQueue] Queue saved.\n";

        Assert.Equal(GameSession + appended, OtherLoaders.KeepGameSession(GameSession, HostSession + appended));
        Assert.Equal(GameSession, OtherLoaders.KeepGameSession(GameSession, HostSession));
    }

    [Fact]
    public void AHostThatMovedItsLogEarlyLeavesOnlyItsFirstLines()
    {
        const string firstLines = """
            [07:46:33] Melvor Mod Loader 0.3.0 starting (.NET 10.0.15)
            [07:46:33] Game data folder: C:\Games\Melvor Idle 2\data_GamesByMalcs.Melvor2_windows_x86_64

            """;
        const string appended = "[07:46:40] [ActionQueue] Queue saved.\n";

        Assert.Equal(GameSession + appended, OtherLoaders.KeepGameSession(GameSession, firstLines + appended));
    }

    [Fact]
    public void ALogNotBegunAfreshIsLeftAsItIs()
    {
        Assert.Null(OtherLoaders.KeepGameSession(GameSession, GameSession + "[07:16:10] more\n"));
        Assert.Null(OtherLoaders.KeepGameSession(GameSession, "something else entirely\n"));
    }
}
