using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public class FamousTowersTest
{
    private static readonly Lazy<CityBuilder> s_city = new(() => new CityBuilder(
        CityMap.Load(Path.Combine(AppContext.BaseDirectory, "Assets/City/chicago.json")), new Circuit(Track.All[0].Bends, CarSpec.All[0]), new Random(7)));

    [Fact]
    public void WrigleyBuilding_EndsWithACrown()
    {
        var place = new Vector2(180.5f, -1169);
        var tower = GetWidth(place, 12, 85);
        tower.Should().BeInRange(14, 22);
        GetWidth(place, 12, 110).Should().BeLessThan(tower * 0.85f);
        GetWidth(place, 12, 131).Should().BeInRange(0.1f, 2);
    }

    [Theory]
    [InlineData(-123.2f, -1025)]
    [InlineData(-177.6f, -996.9f)]
    public void MarinaCity_HasABalconyOnEachFloor(float x, float y)
    {
        for (var floor = 55.3f; floor < 160; floor += 2.8f)
        {
            var balcony = GetWidth(new(x, y), 25, floor);
            balcony.Should().BeGreaterThan(34);
            GetWidth(new(x, y), 25, floor + 1.5f).Should().BeLessThan(balcony - 2, "the glass stands back from the edge of the balcony");
        }
    }

    [Fact]
    public void HancockTower_LeansInward()
    {
        // stands on a wide foot, and no plain block of the map hides its walls
        var place = new Vector2(324, -2206);
        GetWidth(place, 60, 5).Should().BeInRange(80, 86);
        GetWidth(place, 60, 170).Should().BeInRange(62, 72);
        GetWidth(place, 60, 330).Should().BeInRange(48, 55);
    }

    [Fact]
    public void TribuneTower_EndsWithACrown()
    {
        var place = new Vector2(273.7f, -1267.5f);
        var shaft = GetWidth(place, 24, 100);
        shaft.Should().BeInRange(29, 34);
        // stands inside its ring of buttresses
        GetWidth(place, 24, 132).Should().BeInRange(12, shaft * 0.75f);
    }

    [Theory]
    [InlineData(767.7f, -920.9f, 11)]
    [InlineData(794.3f, -917.8f, 11)]
    public void StRegis_SwellsAndNarrows(float x, float y, float reach)
    {
        // measures across the row of towers, because each one touches the next along it
        var widths = new[] { 22.4f, 67.2f, 112 }.Select(height => GetDepth(new(x, y), reach, height)).ToArray();
        MathF.Abs(widths[0] - widths[1]).Should().BeGreaterThan(2.5f);
        widths[2].Should().BeApproximately(widths[0], 0.3f);
    }

    [Fact]
    public void TrumpTower_EndsWithAPoint()
    {
        var place = new Vector2(46.9f, -1110.7f);
        GetWidth(place, 4, 364).Should().BeInRange(3.6f, 4.4f);
        GetWidth(place, 4, 420).Should().BeInRange(0.01f, 0.4f);
    }

    private static float GetDepth(Vector2 place, float reach, float height)
    {
        var points = s_city.Value.Walls.Values.Append(s_city.Value.Solids).SelectMany(shapes => shapes.GetOutline(height, place)).SelectMany(line => new[] { line.From, line.To })
            .Where(point => MathF.Abs(point.X - place.X) < reach && MathF.Abs(point.Y - place.Y) < 25).ToArray();
        return points.Max(point => point.Y) - points.Min(point => point.Y);
    }

    private static float GetWidth(Vector2 place, float reach, float height)
    {
        var points = s_city.Value.Walls.Values.Append(s_city.Value.Solids).SelectMany(shapes => shapes.GetOutline(height, place)).SelectMany(line => new[] { line.From, line.To })
            .Where(point => Vector2.Distance(point, place) < reach).ToArray();
        return points.Length == 0 ? 0 : points.Max(point => point.X) - points.Min(point => point.X);
    }
}
