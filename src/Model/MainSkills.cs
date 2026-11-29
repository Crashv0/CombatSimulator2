namespace MelvorMods.CombatSimulator2.Model;

/// <summary>
/// A run's main skill, which "XP · main skill" ranks by: the skills its stance trains, the one with the most XP first.
/// A stance that trains two (Slash: Strength and Attack) has both, and its XP is theirs added up: ranked by one of
/// them, it would lose to any stance that puts all its XP in that one.
/// </summary>
public static class MainSkills
{
    private const char Join = '+';

    /// <summary>The main skill of a stance that trains <paramref name="skills"/>, the one with the most XP first.</summary>
    public static string Of(IEnumerable<string> skills) => string.Join(Join, skills);

    /// <summary>The skills a main skill (or the id in an <c>xp:</c> key) stands for: one, or a stance's several.</summary>
    public static string[] In(string mainSkill)
    {
        ArgumentNullException.ThrowIfNull(mainSkill);
        return mainSkill.Split(Join);
    }

    /// <summary>
    /// The XP keys a comparison measures its sides in. A is the baseline: B is measured in A's skills, as the search
    /// measures a set against current gear, when one side's skills hold the other's (Crush's Strength in Slash's
    /// Strength and Attack) or both train the same skill most (Long-Range and Powerful, Ranged). Otherwise each side
    /// keeps its own key, and the two train different skills.
    /// </summary>
    public static (string A, string B) Shared(string keyA, string keyB)
    {
        ArgumentNullException.ThrowIfNull(keyA);
        ArgumentNullException.ThrowIfNull(keyB);
        if (keyA == keyB || !IsXp(keyA) || !IsXp(keyB))
            return (keyA, keyB);
        var a = In(keyA[3..]);
        var b = In(keyB[3..]);
        return b.All(a.Contains) || a.All(b.Contains) || a[0] == b[0] ? (keyA, keyA) : (keyA, keyB);
    }

    private static bool IsXp(string key) => key.StartsWith("xp:", StringComparison.Ordinal);
}
