using MelvorMods.CombatSimulator2.Common;
using MelvorMods.Core;

namespace MelvorMods.CombatSimulator2.Engine;

internal static partial class BugReport
{
    /// <summary>Another loader in the game's folder and the mods beside ours, as the files there say.</summary>
    internal sealed record Others(
        string? EntryAssembly,
        (string Version, IReadOnlyList<string> Mods)? Mml,
        IReadOnlyList<string> Folders
    )
    {
        public string Line => OtherLoaders.Describe(EntryAssembly, Mml, Folders);

        public IReadOnlyList<string> Mods => Mml is { Mods.Count: > 0 } mml ? mml.Mods : Folders;
    }

    private static string? GameFolder => Path.GetDirectoryName(Environment.ProcessPath);

    // What can't be read counts as absent: a report is still made. The mods folder is the one CS2's folder is in.
    private static Others ReadOthers(string dataRoot)
    {
        if (GameFolder is not { } game)
            return new Others(null, null, []);
        string? Read(string name)
        {
            try
            {
                var path = Path.Combine(game, name);
                return File.Exists(path) ? File.ReadAllText(path) : null;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }
        IReadOnlyList<string> folders = [];
        try
        {
            if (Path.GetDirectoryName(Path.GetFullPath(dataRoot)) is { } mods && Directory.Exists(mods))
            {
                var ours = ModTable.Process.Mods().Select(m => m.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var entries = Directory
                    .EnumerateDirectories(mods)
                    .Concat(Directory.EnumerateFiles(mods, "*.dll"))
                    .Select(Path.GetFileName)
                    .OfType<string>();
                folders = OtherLoaders.OtherFolders(entries, ours);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // An unreadable mods folder names no other mods; the loader and its log are still read.
        }
        var entry = Read(OtherLoaders.OverrideFile) is { } cfg ? OtherLoaders.EntryAssembly(cfg) : null;
        var mml = Read(OtherLoaders.MmlLogFile) is { } log ? OtherLoaders.FromMmlLog(log) : null;
        return new Others(entry, mml, folders);
    }
}
