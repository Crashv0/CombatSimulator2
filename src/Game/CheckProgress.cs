using System.Diagnostics;
using MelvorMods.CombatSimulator2.Common;

namespace MelvorMods.CombatSimulator2.Game;

/// <summary>
/// Where a background check is, for the log when it takes far longer than it should. A check that never finishes
/// says nothing of itself: the panel just keeps saying it is checking. So the check names each stage as it starts, and
/// a check still running at each of <see cref="Notices"/> logs the stage it is in and how long the earlier ones took;
/// one that finishes after a notice says how long it took in all. A check that finishes in time writes nothing.
/// </summary>
internal sealed class CheckProgress : IDisposable
{
    // Soon enough to be in a report sent from a stuck panel, then rarely: a check that never ends logs three lines.
    private static readonly TimeSpan[] Notices =
    [
        TimeSpan.FromSeconds(10),
        TimeSpan.FromMinutes(1),
        TimeSpan.FromMinutes(5),
    ];

    private readonly Stopwatch _watch = Stopwatch.StartNew();
    private readonly CheckStages _stages;
    private readonly Timer _timer;

    /// <summary>Starts timing <paramref name="what"/> (a gear check), in <paramref name="firstStage"/>.</summary>
    public CheckProgress(string what, string firstStage)
    {
        _stages = new CheckStages(what, firstStage);
        _timer = new Timer(_ => Notice(), null, Notices[0], Timeout.InfiniteTimeSpan);
    }

    /// <summary>Ends the stage in progress and starts <paramref name="stage"/>.</summary>
    public void Stage(string stage) => _stages.Stage(stage, _watch.Elapsed);

    /// <summary>Where in its stage the check is, for a stage that works through many things.</summary>
    public void Detail(string detail) => _stages.Detail(detail);

    /// <summary>The check is over, done or failed. Main thread or the check's own.</summary>
    public void Finish()
    {
        Dispose();
        if (_stages.Finish(_watch.Elapsed) is { } line)
            Log.Info(line);
    }

    public void Dispose() => _timer.Dispose();

    private void Notice()
    {
        if (_stages.Notice(_watch.Elapsed) is not { } line)
            return;
        Log.Warn(line);
        if (_stages.Noticed >= Notices.Length)
            return;
        var due = Notices[_stages.Noticed] - _watch.Elapsed;
        try
        {
            _timer.Change(due < TimeSpan.Zero ? TimeSpan.Zero : due, Timeout.InfiniteTimeSpan);
        }
        catch (ObjectDisposedException)
        {
            // The check finished, and disposed the timer, since the notice: nothing is left to log, and a throw on
            // a timer's thread would end the process.
        }
    }
}
