using Common;
using Xunit;

namespace TokenService.IntegrationTests;

public sealed class PlaceLauncherRequestTests
{
    [Fact]
    public void CheckGameJobStatus_IsRecognized()
    {
        Assert.True(PlaceLauncherRequest.IsCheckGameJobStatus("CheckGameJobStatus"));
        Assert.True(PlaceLauncherRequest.IsCheckGameJobStatus("checkgamejobstatus"));
        Assert.False(PlaceLauncherRequest.IsCheckGameJobStatus("RequestGame"));
    }

    [Fact]
    public void FollowUser_IsRecognized()
    {
        Assert.True(PlaceLauncherRequest.IsFollowUser("RequestFollowUser"));
        Assert.False(PlaceLauncherRequest.IsFollowUser("RequestGame"));
    }

    [Fact]
    public void FirstJobId_PrefersDesktopJobIdThenIosGameId()
    {
        Assert.Equal("job-1", PlaceLauncherRequest.FirstJobId(null, "job-1", "game-2"));
        Assert.Equal("game-2", PlaceLauncherRequest.FirstJobId("", "  ", "game-2"));
        Assert.Null(PlaceLauncherRequest.FirstJobId(null, "", " "));
    }
}
