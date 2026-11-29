using MelvorMods.CombatSimulator2.Game;
using Xunit;

namespace MelvorMods.CombatSimulator2.Tests;

/// <summary>What a slow check's log lines say: the stage it is stuck in, and how long the earlier stages took.</summary>
public sealed class CheckStagesTests
{
    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

    [Fact]
    public void ANoticeNamesTheStageAndTheStagesBeforeIt()
    {
        var stages = new CheckStages("gear check", "starting its thread");
        stages.Stage("building a copy", S(0.1));
        stages.Stage("preparing the copy", S(2.5));

        Assert.Equal(
            "gear check still running after 10.0 s: preparing the copy for 7.5 s; "
                + "before it: starting its thread 0.1 s, building a copy 2.4 s",
            stages.Notice(S(10))
        );
    }

    [Fact]
    public void ANoticeInTheFirstStageListsNothingBefore()
    {
        var stages = new CheckStages("gear check", "starting its thread");

        Assert.Equal("gear check still running after 10.0 s: starting its thread for 10.0 s", stages.Notice(S(10)));
    }

    [Fact]
    public void ANoticeSaysWhereInItsStageTheCheckIs()
    {
        var stages = new CheckStages("targets check", "starting its thread");
        stages.Stage("checking targets", S(1));
        stages.Detail("Murkwoods/MurkwoodSpider, 57 of 182");

        Assert.Equal(
            "targets check still running after 10.0 s: checking targets (Murkwoods/MurkwoodSpider, 57 of 182) for 9.0 s; "
                + "before it: starting its thread 1.0 s",
            stages.Notice(S(10))
        );

        stages.Stage("posting", S(11));
        Assert.StartsWith("targets check still running after 12.0 s: posting for 1.0 s;", stages.Notice(S(12)));
    }

    [Fact]
    public void ACheckInTimeWritesNothing()
    {
        var stages = new CheckStages("gear check", "starting its thread");
        stages.Stage("reading gear", S(0.5));

        Assert.Null(stages.Finish(S(1)));
    }

    [Fact]
    public void ACheckNoticedSaysWhenItFinished()
    {
        var stages = new CheckStages("gear check", "starting its thread");
        stages.Notice(S(10));

        Assert.Equal("gear check finished after 12.3 s", stages.Finish(S(12.3)));
        Assert.Null(stages.Finish(S(13)));
    }

    [Fact]
    public void NoNoticeAfterTheCheckFinished()
    {
        var stages = new CheckStages("gear check", "starting its thread");
        stages.Finish(S(1));

        Assert.Null(stages.Notice(S(10)));
        Assert.Equal(0, stages.Noticed);
    }
}
