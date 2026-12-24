using Common;
using Xunit;

namespace TokenService.IntegrationTests;

public sealed class PlaceLauncherJobPollTests
{
    [Fact]
    public void MissingJob_IsTerminal()
    {
        Assert.Equal(PlaceLauncherJobPollKind.Terminal, PlaceLauncherJobPoll.Classify(false, "running"));
    }

    [Theory]
    [InlineData("starting")]
    [InlineData("LOADING")]
    [InlineData("pending")]
    public void StartingJobs_KeepWaiting(string status)
    {
        Assert.Equal(PlaceLauncherJobPollKind.Waiting, PlaceLauncherJobPoll.Classify(true, status));
    }

    [Fact]
    public void RunningJob_IsReady()
    {
        Assert.Equal(PlaceLauncherJobPollKind.Ready, PlaceLauncherJobPoll.Classify(true, "running"));
    }

    [Theory]
    [InlineData("stopped")]
    [InlineData("expired")]
    [InlineData("shutting_down")]
    [InlineData(null)]
    public void DeadOrUnknownJobs_AreTerminal(string? status)
    {
        Assert.Equal(PlaceLauncherJobPollKind.Terminal, PlaceLauncherJobPoll.Classify(true, status));
    }
}
