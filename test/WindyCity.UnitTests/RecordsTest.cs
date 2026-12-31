using AwesomeAssertions;
using Xunit;

namespace WindyCity.UnitTests;

public sealed class RecordsTest : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"windy-city-{Guid.NewGuid():N}.json");

    public void Dispose()
    {
        File.Delete(_path);
    }

    [Fact]
    public void BestTimes_ComeBackFromTheDisk()
    {
        var records = Open();
        records.AddLap(Track.All[0], 92.5f, "Lasley").Should().BeTrue();
        records.AddRace(Track.All[0], 3, 290, "Canyon").Should().BeTrue();

        var later = Open();

        later.GetLap(Track.All[0]).Should().Be(new BestTime(92.5f, "Lasley"));
        later.GetRace(Track.All[0], 3).Should().Be(new BestTime(290, "Canyon"));
        later.GetRace(Track.All[0], 2).Should().BeNull();
        later.GetLap(Track.All[1]).Should().BeNull();
    }

    [Fact]
    public void AddLap_KeepsOnlyAShorterTime()
    {
        var records = new Records();
        records.AddLap(Track.All[0], 90, "Lasley");

        records.AddLap(Track.All[0], 91, "Canyon").Should().BeFalse();
        records.GetLap(Track.All[0])!.Car.Should().Be("Lasley");
        records.AddLap(Track.All[0], 89, "Canyon").Should().BeTrue();
        records.GetLap(Track.All[0]).Should().Be(new BestTime(89, "Canyon"));
    }

    [Fact]
    public void GetLap_ForgetsTheTime_WhenTheLapChanges()
    {
        var records = new Records();
        var track = Track.All[0];
        records.AddLap(track, 90, "Lasley");

        records.GetLap(track with { Bends = [.. track.Bends.Skip(1)] }).Should().BeNull();
        records.GetLap(track with { Hint = "Another text" }).Should().NotBeNull();
    }

    private Records Open()
    {
        return new Records(new SaveFile<Dictionary<string, BestTime>>(_path));
    }
}
