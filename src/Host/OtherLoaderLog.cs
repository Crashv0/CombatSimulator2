using MelvorMods.CombatSimulator2.Common;

namespace MelvorMods.CombatSimulator2.Host;

/// <summary>
/// Melvor Mod Loader begins its log afresh whenever it starts, and it starts in CS2's host too: each host start would
/// cost the player the game's session in <c>MelvorModLoader.log</c>, the log its mods' authors ask for. The host's
/// loader writes its first lines there, then a log of its own (WorkerOtherLoaderLog). The log is read just before a
/// host starts and put back once that start is over, with what the game wrote meanwhile.
/// </summary>
internal sealed class OtherLoaderLog : IDisposable
{
    private readonly string _path;
    private readonly string _before;

    private OtherLoaderLog(string path, string before)
    {
        _path = path;
        _before = before;
    }

    /// <summary>The log beside the game as it is now; null when there is none, or it can't be read.</summary>
    public static OtherLoaderLog? Read()
    {
        if (Path.GetDirectoryName(Environment.ProcessPath) is not { } game)
            return null;
        var path = Path.Combine(game, OtherLoaders.MmlLogFile);
        try
        {
            return File.Exists(path) ? new OtherLoaderLog(path, File.ReadAllText(path)) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Puts the game's session back when the host began the file afresh; otherwise leaves it.</summary>
    public void Dispose()
    {
        try
        {
            if (OtherLoaders.KeepGameSession(_before, File.ReadAllText(_path)) is not { } text)
                return;
            File.WriteAllText(_path, text);
            Log.Info("Melvor Mod Loader's log kept across the host's start");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Warn("Melvor Mod Loader's log not put back after the host's start", e);
        }
    }
}
