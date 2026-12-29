using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public class LandmarkModelsTest
{
    private static readonly string s_assets = Path.Combine(AppContext.BaseDirectory, "Assets");

    private static readonly Lazy<Vector2[]> s_corners = new(() =>
    {
        var props = new PropBuilder();
        LandmarkModels.Build(props, new Obstacles(), Path.Combine(s_assets, "Landmarks"));
        return [.. props.Groups.SelectMany(group => new[] { 5f, 20 }.SelectMany(height => group.Mesh.GetOutline(height))).SelectMany(line => new[] { line.From, line.To })];
    });

    [Theory]
    [InlineData("Harold Washington Library Center")]
    [InlineData("Kluczynski Federal Building")]
    [InlineData("Chicago Loop Post Office")]
    [InlineData("Dirksen Federal Building and US Courthouse")]
    public void Model_StandsOnItsHouseOfTheMap(string name)
    {
        var house = CityMap.Load(Path.Combine(s_assets, "City/chicago.json")).Buildings.First(building => building.Name == name);
        LandmarkModels.Has(house).Should().BeTrue();
        var (low, high) = (house.Outline.Aggregate(Vector2.Min), house.Outline.Aggregate(Vector2.Max));
        var inside = s_corners.Value.Where(point => point.X > low.X - 4 && point.X < high.X + 4 && point.Y > low.Y - 4 && point.Y < high.Y + 4).ToArray();

        Vector2.Distance(inside.Aggregate(Vector2.Min), low).Should().BeLessThan(4, "only the lamps on its walls stand out");
        Vector2.Distance(inside.Aggregate(Vector2.Max), high).Should().BeLessThan(4, "only the lamps on its walls stand out");
    }

    [Theory]
    [InlineData(0, -1)]
    [InlineData(1, 0)]
    [InlineData(-0.6f, 0.8f)]
    public void Rider_LooksToTheFront(float x, float y)
    {
        var front = new Vector2(x, y);
        var props = new PropBuilder();
        LandmarkModels.AddStatue(props, Path.Combine(s_assets, "Landmarks"), new(100, 50), front, true);
        // cuts through the head of the horse, which is far before the rider
        var points = props.Groups.SelectMany(group => group.Mesh.GetOutline(2.05f + 2.9f)).Select(line => Vector2.Dot(line.From - new Vector2(100, 50), front)).ToArray();
        points.Max().Should().BeGreaterThan(1.5f);
        points.Min().Should().BeGreaterThan(-1.5f);
    }

    [Fact]
    public void Plaza_StopsACarAtTheFlamingo_ButLeavesTheRaceFree()
    {
        var obstacles = new Obstacles();
        LandmarkModels.Build(new PropBuilder(), obstacles, Path.Combine(s_assets, "Landmarks"));
        obstacles.FindWayBack(new(-227.3f, 16.4f), 1.5f).Should().NotBeNull();

        var circuit = new Circuit(Track.All.First(track => track.Name == "Skyscraper Sprint").Bends, CarSpec.All[0]);
        Enumerable.Range(0, circuit.Count).Should().OnlyContain(i => obstacles.FindWayBack(circuit.GetCenter(i), circuit.GetHalfWidth(i)) == null);
    }
}
