using System.Reflection;
using HarmonyLib;

namespace MelvorMods.Core;

/// <summary>
/// Finds a patch class's target as Harmony does when it patches, without patching: a mod can tell, before it changes
/// anything in the game, whether every one of its patches would attach.
/// </summary>
internal static class PatchTargets
{
    /// <summary>
    /// One line for each <c>[HarmonyPatch]</c> class among <paramref name="types"/> that has no target, naming the class
    /// and why; empty when every class has one.
    /// </summary>
    public static IReadOnlyList<string> Unresolved(IEnumerable<Type> types) =>
        [.. types.Where(IsPatchClass).Select(t => Why(t) is { } why ? $"{t.Name}: {why}" : null).OfType<string>()];

    /// <summary>Why <paramref name="patchClass"/> has no target, or null when it has one.</summary>
    public static string? Why(Type patchClass)
    {
        ArgumentNullException.ThrowIfNull(patchClass);
        try
        {
            if (patchClass.GetMethod("TargetMethod", Static, Type.EmptyTypes) is { } custom)
                return custom.Invoke(null, null) is MethodBase ? null : "its TargetMethod finds no method";
            return Resolve(HarmonyMethod.Merge(HarmonyMethodExtensions.GetFromType(patchClass)));
        }
        catch (TargetInvocationException e)
        {
            return e.InnerException?.Message ?? e.Message;
        }
        catch (Exception e) when (e is AmbiguousMatchException or ArgumentException or TypeLoadException)
        {
            return e.Message;
        }
    }

    private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    private static bool IsPatchClass(Type type) => type.IsDefined(typeof(HarmonyPatch), inherit: false);

    // The cases Harmony's own lookup knows; a kind none of the mods uses yet is not taken as found.
    private static string? Resolve(HarmonyMethod info)
    {
        if (info.declaringType is not { } type)
            return "its target type isn't in the game";
        var kind = info.methodType ?? MethodType.Normal;
        MethodBase? found = kind switch
        {
            MethodType.Normal when info.methodName != null => AccessTools.DeclaredMethod(
                type,
                info.methodName,
                info.argumentTypes
            ),
            MethodType.Getter when info.methodName != null => AccessTools.DeclaredPropertyGetter(
                type,
                info.methodName
            ),
            MethodType.Setter when info.methodName != null => AccessTools.DeclaredPropertySetter(
                type,
                info.methodName
            ),
            MethodType.Constructor => AccessTools.DeclaredConstructor(type, info.argumentTypes),
            MethodType.StaticConstructor => AccessTools.GetDeclaredConstructors(type).FirstOrDefault(c => c.IsStatic),
            MethodType.Normal or MethodType.Getter or MethodType.Setter => null,
            _ => throw new ArgumentException($"a {kind} target isn't checked before patching"),
        };
        if (found != null)
            return null;
        var name = info.methodName ?? (kind == MethodType.Constructor ? "constructor" : "?");
        var arguments = info.argumentTypes is { } args ? $"({string.Join(", ", args.Select(a => a.Name))})" : "";
        return $"{type.Name}.{name}{arguments} isn't in the game";
    }
}
