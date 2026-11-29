using System.Globalization;

namespace MelvorMods.CombatSimulator2.Game;

/// <summary>
/// The stages a background check has been through and the one it is in, with the lines its log gets when it takes
/// too long; times are read from the check's own clock and passed in. Safe to use from the check's thread and a timer
/// at once.
/// </summary>
internal sealed class CheckStages(string what, string firstStage)
{
    private readonly Lock _lock = new();
    private readonly List<(string Stage, TimeSpan Took)> _done = [];
    private string _stage = firstStage;
    private string? _detail;
    private TimeSpan _stageStart;
    private bool _finished;

    /// <summary>How many times the check was noticed still running.</summary>
    public int Noticed { get; private set; }

    /// <summary>Ends the stage in progress at <paramref name="now"/> and starts <paramref name="stage"/>.</summary>
    public void Stage(string stage, TimeSpan now)
    {
        lock (_lock)
        {
            _done.Add((_stage, now - _stageStart));
            _stage = stage;
            _detail = null;
            _stageStart = now;
        }
    }

    /// <summary>Where in its stage the check is (a target, a side), until the next stage starts.</summary>
    public void Detail(string detail)
    {
        lock (_lock)
            _detail = detail;
    }

    /// <summary>
    /// The line for a check still running at <paramref name="now"/>: its stage and how long it has been in it, then
    /// the stages before it with how long each took. Null once the check finished.
    /// </summary>
    public string? Notice(TimeSpan now)
    {
        lock (_lock)
        {
            if (_finished)
                return null;
            Noticed++;
            var before =
                _done.Count == 0
                    ? ""
                    : "; before it: " + string.Join(", ", _done.Select(d => $"{d.Stage} {Seconds(d.Took)}"));
            var at = _detail == null ? "" : $" ({_detail})";
            return $"{what} still running after {Seconds(now)}: {_stage}{at} for {Seconds(now - _stageStart)}{before}";
        }
    }

    /// <summary>
    /// Ends the check at <paramref name="now"/>. After a notice, the line saying how long it took in all; otherwise,
    /// and when already finished, null.
    /// </summary>
    public string? Finish(TimeSpan now)
    {
        lock (_lock)
        {
            if (_finished)
                return null;
            _finished = true;
            return Noticed == 0 ? null : $"{what} finished after {Seconds(now)}";
        }
    }

    private static string Seconds(TimeSpan t) => t.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture) + " s";
}
