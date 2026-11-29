using Godot;
using HarmonyLib;
using MelvorMods.CombatSimulator2.Common;

namespace MelvorMods.CombatSimulator2.Game;

/// <summary>
/// The game's plural texts, such as a combat effect's "for 3 turns" that a setup's pages describe on CS2's check
/// threads, come from Godot's translation server. Its plural rules keep one cache and one expression per language with
/// no lock, and even a cached answer reorders the cache: two threads asking at once can corrupt it, which gives a wrong
/// form at best and stops the whole process at worst. So every call, the game's own on the main thread included, goes
/// one at a time; each is a lookup of a few microseconds.
/// </summary>
/// <remarks>
/// The lock is taken and released in this one method, around the server's own call, so no thread can leave it held: a
/// held lock stops the main thread at its next plural text, and the game with it. A wait long enough to be noticed is
/// logged with the thread holding it, so a report from a stuck panel shows where.
/// </remarks>
[HarmonyPatch(typeof(TranslationServer), nameof(TranslationServer.TranslatePlural))]
internal static class SerializePlurals
{
    private const int NoticedWaitMs = 5000;

    private static readonly Lock _lock = new();
    private static string _holder = "";

    private static bool Prefix(
        StringName message,
        StringName pluralMessage,
        int n,
        StringName? context,
        ref StringName __result
    )
    {
        if (!_lock.TryEnter(NoticedWaitMs))
        {
            Log.Warn($"plural text waited {NoticedWaitMs / 1000} s for {_holder}; still waiting on {Who()}");
            _lock.Enter();
        }
        try
        {
            _holder = Who();
            // Through the server's own method, not its C# wrapper, which would come back here.
            __result = TranslationServer
                .Singleton.Call(
                    TranslationServer.MethodName.TranslatePlural,
                    message,
                    pluralMessage,
                    n,
                    context ?? new StringName()
                )
                .AsStringName();
        }
        finally
        {
            _holder = "";
            _lock.Exit();
        }
        return false;
    }

    private static string Who() =>
        $"thread {System.Environment.CurrentManagedThreadId} ({Thread.CurrentThread.Name ?? "unnamed"})";
}
