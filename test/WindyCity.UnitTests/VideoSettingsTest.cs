using AwesomeAssertions;
using Xunit;

namespace WindyCity.UnitTests;

public sealed class VideoSettingsTest : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"windy-city-{Guid.NewGuid():N}.json");

    public void Dispose()
    {
        File.Delete(_path);
    }

    [Fact]
    public void FirstStart_IsTheMostBeautiful()
    {
        new VideoSettings().GetLevel().Should().Be("Beautiful");
    }

    [Theory]
    [InlineData(1920, 1080, 2880, 1620)]
    [InlineData(2560, 1440, 3840, 2160)]
    [InlineData(3440, 1440, 5160, 2160)]
    [InlineData(3840, 2160, 3840, 2160)]
    [InlineData(7680, 4320, 7680, 4320)]
    public void GetSize_AddsPixels_OnlyToAScreenThatHasFew(int width, int height, int wide, int high)
    {
        VideoSettings.Beautiful.GetSize(width, height).Should().Be((wide, high));
    }

    [Fact]
    public void GetSize_TakesPixelsAway_OnEveryScreen()
    {
        (VideoSettings.Light with { Picture = 50 }).GetSize(3840, 2160).Should().Be((1920, 1080));
    }

    [Theory]
    [InlineData(2560, 1440, 1920, 1080)]
    [InlineData(1920, 1200, 1728, 1080)]
    [InlineData(1280, 720, 1280, 720)]
    public void GetSize_FollowsTheResolution_ButKeepsTheShapeOfTheScreen(int screenWidth, int screenHeight, int width, int height)
    {
        var video = VideoSettings.Beautiful with { Width = 1920, Height = 1080, Picture = 100 };

        video.GetSize(screenWidth, screenHeight).Should().Be((width, height));
    }

    [Fact]
    public void Resolutions_HaveTheShapeOfTheScreen_AndTurnAround()
    {
        (int, int)[] modes = [(2560, 1440), (640, 480), (1920, 1200), (1920, 1080), (1920, 1080), (1366, 768), (3840, 2160)];

        var sizes = VideoSettings.FindResolutions(modes, (2560, 1440));

        sizes.Should().Equal((1366, 768), (1920, 1080), (2560, 1440));
        var video = VideoSettings.Balanced.TurnResolution(-1, sizes);
        (video.Width, video.Height).Should().Be((2560, 1440));
        video.GetLevel().Should().Be("Balanced");
        video.TurnLevel(1).Height.Should().Be(1440);
        video.TurnResolution(1, sizes).Should().Be(VideoSettings.Balanced);
        (video with { Width = 1440, Height = 900 }).TurnResolution(1, sizes).Height.Should().Be(768);
    }

    [Fact]
    public void Resolutions_OfATelevision_GoUpTo4K()
    {
        // has the wider mode of the cinema too, which would leave black bars
        (int, int)[] modes = [(4096, 2160), (3840, 2160), (2560, 1440), (1920, 1080), (1280, 720), (720, 576)];

        var sizes = VideoSettings.FindResolutions(modes, (3840, 2160));

        sizes.Should().Equal((1280, 720), (1920, 1080), (2560, 1440), (3840, 2160));
        VideoSettings.Beautiful.TurnResolution(-1, sizes).GetSize(3840, 2160).Should().Be((3840, 2160));
    }

    [Fact]
    public void Repair_TakesABrokenResolutionAway()
    {
        (VideoSettings.Light with { Width = -5, Height = 1080 }).Repair().Should().Be(VideoSettings.Light);
    }

    [Fact]
    public void Levels_FollowEachOther_AndKeepTheFrameRate()
    {
        var video = VideoSettings.Beautiful with { ShowsRate = true };

        var light = video.TurnLevel(1);

        light.Should().Be(VideoSettings.Light with { ShowsRate = true });
        light.TurnLevel(1).GetLevel().Should().Be("Balanced");
        light.TurnLevel(-1).Should().Be(video);
    }

    [Fact]
    public void Light_LeavesOutTheMirrorsAndTheSoftShade()
    {
        (VideoSettings.Light.Mirrors, VideoSettings.Light.HasSoftShade).Should().Be((0, false));
        VideoSettings.Beautiful.TurnMirrors(1).Mirrors.Should().Be(0);
        VideoSettings.Beautiful.TurnMirrors(-1).Mirrors.Should().Be(1);
    }

    [Fact]
    public void OneOtherValue_MakesAnOwnChoice_WhichStillLeadsToALevel()
    {
        var video = VideoSettings.Balanced.TurnDetails(1);

        video.GetLevel().Should().Be("Own choice");
        video.TurnLevel(1).GetLevel().Should().Be("Light");
        video.TurnLevel(-1).GetLevel().Should().Be("Beautiful");
    }

    [Fact]
    public void Choices_ComeBackFromTheDisk_AndABadValueIsReplaced()
    {
        var file = new SaveFile<VideoSettings>(_path);
        file.Load().Should().BeNull();

        file.Save(VideoSettings.Light).Should().BeTrue();
        file.Load().Should().Be(VideoSettings.Light);

        File.WriteAllText(_path, """{"Picture":9000,"Edges":3,"Shadows":-1,"Details":100,"Mirrors":7}""");
        file.Load()!.Repair().Should().Be(VideoSettings.Beautiful with { Details = 100 });
    }
}
