using System.Reflection;

namespace MelvorMods.Core;

/// <summary>
/// Melvor Mod Loader, when installed, starts in a worker of ours too, with its mods: it must, since a mod may add to
/// the game's data as it loads, and a worker's copies read the live game's saves, which only read right against the
/// same data. Its log is beside the game, shared with the live game's loader, and begun afresh by this start; by the
/// time this mod loads it has written only its first lines, and its mods load on the first frame. From here on the
/// worker's loader writes to a log of its own in the mod's log folder, so the live game can put the player's log back.
/// The loader isn't ours: its log's file is found by name, and a loader that changed it only costs a warning.
/// </summary>
internal static class WorkerOtherLoaderLog
{
    public static void MoveAside(string id, string role, string dataRoot)
    {
        var log = AppDomain
            .CurrentDomain.GetAssemblies()
            .FirstOrDefault(a => a.GetName().Name == "MelvorModLoader")
            ?.GetType("MelvorModLoader.Log");
        if (log == null)
            return;
        var file = log.GetField("<FilePath>k__BackingField", BindingFlags.NonPublic | BindingFlags.Static);
        if (file?.FieldType != typeof(string))
        {
            Log.Write(id, "WARN worker: Melvor Mod Loader's log can't be moved; its lines go to the game's log");
            return;
        }
        try
        {
            var folder = Path.Combine(dataRoot, "logs");
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, $"MelvorModLoader.{role}.log");
            File.WriteAllText(path, "");
            file.SetValue(null, path);
            Log.Write(id, $"worker: Melvor Mod Loader's log moved to logs/MelvorModLoader.{role}.log");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Write(id, $"WARN worker: Melvor Mod Loader's log not moved: {e.Message}");
        }
    }
}
