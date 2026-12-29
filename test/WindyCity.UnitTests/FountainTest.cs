using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public class FountainTest
{
    [Fact]
    public void Water_FallsBackIntoTheFountain()
    {
        var pool = Fountain.FindPool(CityMap.Load(Path.Combine(AppContext.BaseDirectory, "Assets/City/chicago.json")));
        pool.Should().NotBeNull();
        for (var time = -3f; time < 60; time += 0.37f)
        {
            Fountain.GetSplashes(time).Should().OnlyContain(splash => splash.Place.Y > 2 && splash.Place.Y < 46 && Polygon.Contains(pool!, new Vector2(splash.Place.X, splash.Place.Z)));
        }
    }
}
