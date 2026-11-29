using System.Text.RegularExpressions;

namespace MelvorMods.CombatSimulator2.Common;

/// <summary>
/// Another mod loader installed in the game's folder, and the mods it runs: what a bug report names, since such mods
/// run in the same game as CS2 and CS2's own mod table never sees them. Melvor Mod Loader (MML) is the one known by
/// name: it is installed by an <c>override.cfg</c> that makes its assembly the game's entry, runs the DLLs it finds
/// under <c>mods/</c>, and writes <c>MelvorModLoader.log</c> beside the game, begun afresh each time a game starts.
/// Read from the files' text: nothing here touches the disk.
/// </summary>
internal static partial class OtherLoaders
{
    public const string OverrideFile = "override.cfg";
    public const string MmlLogFile = "MelvorModLoader.log";
    public const string MmlAssembly = "MelvorModLoader";

    /// <summary>
    /// The assembly <c>override.cfg</c> makes the game's entry in place of the game's own, as Godot reads
    /// <c>project/assembly_name</c> in its <c>[dotnet]</c> section; null when it names none.
    /// </summary>
    public static string? EntryAssembly(string overrideCfg)
    {
        ArgumentNullException.ThrowIfNull(overrideCfg);
        var section = "";
        foreach (var raw in overrideCfg.Split('\n'))
        {
            var line = raw.Trim();
            if (line.StartsWith('[') && line.EndsWith(']'))
                section = line[1..^1];
            else if (section == "dotnet" && AssemblyName().Match(line) is { Success: true } match)
                return match.Groups[1].Value;
        }
        return null;
    }

    /// <summary>
    /// The folders and loose DLLs under <c>mods/</c> that aren't ours: every entry given, less the mods our own
    /// loaders run (<paramref name="ours"/>, by id) and the folders our loaders keep there, in name order.
    /// </summary>
    public static IReadOnlyList<string> OtherFolders(IEnumerable<string> entries, IReadOnlySet<string> ours) =>
        [.. entries.Where(e => !ours.Contains(e) && !e.StartsWith('_')).Order(StringComparer.OrdinalIgnoreCase)];

    /// <summary>MML's version and its mods with theirs, from its log; null when the log names no session.</summary>
    public static (string Version, IReadOnlyList<string> Mods)? FromMmlLog(string log)
    {
        ArgumentNullException.ThrowIfNull(log);
        // The last session in the file: the one running now.
        if (MmlStart().Matches(log) is not { Count: > 0 } starts)
            return null;
        var start = starts[^1];
        var session = log[start.Index..];
        return (
            start.Groups[1].Value,
            [.. MmlModLoaded().Matches(session).Select(m => $"{m.Groups[1].Value} {m.Groups[2].Value}")]
        );
    }

    /// <summary>
    /// The summary's line for other mods: the loader with its version and mods, the folders when no log names
    /// them, or <c>none</c>.
    /// </summary>
    public static string Describe(
        string? entryAssembly,
        (string Version, IReadOnlyList<string> Mods)? mml,
        IReadOnlyList<string> folders
    )
    {
        if (entryAssembly == MmlAssembly)
        {
            var mods = mml is { Mods.Count: > 0 } known ? known.Mods : folders;
            var loader = mml is { } m ? $"Melvor Mod Loader {m.Version}" : "Melvor Mod Loader";
            return mods.Count == 0 ? $"{loader}, no mods" : $"{loader}: {string.Join(", ", mods)}";
        }
        if (entryAssembly != null)
            return folders.Count == 0
                ? $"loader {entryAssembly}"
                : $"loader {entryAssembly}: {string.Join(", ", folders)}";
        return folders.Count == 0 ? "none" : string.Join(", ", folders);
    }

    /// <summary>
    /// MML's log as it was before a CS2 host started (<paramref name="before"/>), with what the game added since:
    /// the host's MML began the file afresh with the first lines of its start-up, which are left out. Null when the
    /// file wasn't begun afresh (it still starts with what it held), or doesn't start with an MML start-up.
    /// </summary>
    public static string? KeepGameSession(string before, string now)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(now);
        if (now.StartsWith(before, StringComparison.Ordinal))
            return null;
        var lines = now.Split('\n');
        if (!MmlStart().IsMatch(lines[0]))
            return null;
        // The host's loader writes its start-up's first lines here, then a log of its own: what follows them is the
        // game's.
        var own = lines.TakeWhile(l => MmlStartUp().IsMatch(l)).Count();
        return before + string.Join('\n', lines.Skip(own));
    }

    [GeneratedRegex("""^project/assembly_name\s*=\s*"([^"]+)"\s*$""")]
    private static partial Regex AssemblyName();

    [GeneratedRegex(@"Melvor Mod Loader (\S+) starting")]
    private static partial Regex MmlStart();

    [GeneratedRegex(@"Mod loaded: (.+?) (\S+) \(")]
    private static partial Regex MmlModLoaded();

    // The lines MML writes as it starts, before any mod loads.
    [GeneratedRegex(@"^\[[^\]]*\] (Melvor Mod Loader \S+ starting|Game data folder: |Game started\r?$)")]
    private static partial Regex MmlStartUp();
}
