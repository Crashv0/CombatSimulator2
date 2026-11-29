using System.Reflection;
using HarmonyLib;

namespace MelvorMods.Core;

/// <param name="StandDown">Why the mod stays off, or null when it may run.</param>
/// <param name="CanShow">Whether Core's own patches would attach, so a mod that stays off can still say so in game.</param>
internal readonly record struct SelfCheckResult(string? StandDown, bool CanShow);

// A pre-release on a game build its manifest doesn't list runs only once it has found the game it knows: every patch
// of its own and of the shared code would attach, and the mod's own list of what it relies on is all there. Nothing
// is patched or loaded before this.
internal static partial class ModEntry
{
    private static SelfCheckResult CheckSelf(Manifest manifest, Assembly assembly, string dataRoot, string reason)
    {
        var failures = new List<string>();
        Type[] types;
        try
        {
            types = assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException e)
        {
            types = [.. e.Types.OfType<Type>()];
            failures.Add(
                $"{e.Types.Length - types.Length} of its types don't load: {e.LoaderExceptions.FirstOrDefault()?.Message}"
            );
        }
        var shared = PatchTargets.Unresolved(types.Where(IsShared));
        failures.AddRange(shared);
        failures.AddRange(PatchTargets.Unresolved(types.Where(t => !IsShared(t))));
        failures.AddRange(GameChecks(types, dataRoot));
        if (failures.Count == 0)
        {
            Log.Write(_id, $"{reason}; its self-check passed, so it runs unchecked");
            return new(null, true);
        }
        foreach (var failure in failures)
            Log.Write(_id, $"self-check: {failure}");
        if (GameBuilds.DevBuild)
        {
            Log.Write(_id, $"{reason}; its self-check failed ({failures.Count}); loading anyway (Debug build)");
            return new(null, true);
        }
        Log.Write(_id, $"stays off: {reason}; its self-check failed ({failures.Count}), so it waits for an update");
        return new($"{manifest.Name} {manifest.Version} isn't checked with game build {_build}", shared.Count == 0);
    }

    private static bool IsShared(Type type) =>
        type.GetCustomAttribute<HarmonyPatchCategory>()?.info.category == Standalone.PatchCategory;

    // The mod's own list, from a throwaway instance: its Load hasn't run, and won't if anything is missing.
    private static IReadOnlyList<string> GameChecks(Type[] types, string dataRoot)
    {
        var mod = types.FirstOrDefault(t => typeof(IMod).IsAssignableFrom(t) && t is { IsAbstract: false });
        if (mod == null)
            return [];
        try
        {
            return ((IMod)Activator.CreateInstance(mod)!).CheckGame(dataRoot);
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return [$"its own check failed: {e.GetBaseException().Message}"];
        }
    }

    // A mod with pause-menu entries says there that it stays off.
    static partial void ShowStoodDown(ModContext context, string reason);
}
