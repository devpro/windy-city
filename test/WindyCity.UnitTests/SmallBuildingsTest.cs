using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public sealed class SmallBuildingsTest
{
    private static readonly CityMap s_map = CityMap.Load(Path.Combine(AppContext.BaseDirectory, "Assets/City/chicago.json"));

    [Theory]
    [InlineData(253.7f, -1044.6f, BuildingKind.Kiosk)]
    [InlineData(237.9f, -382.8f, BuildingKind.Shelter)]
    [InlineData(597.2f, -308.4f, BuildingKind.Vent)]
    [InlineData(917, -984.1f, BuildingKind.Kiosk)]
    public void SmallBuilding_IsNoHouse(float x, float y, BuildingKind kind)
    {
        s_map.Buildings.MinBy(building => Vector2.Distance(building.Outline[0], new(x, y)))!.Kind.Should().Be(kind);
    }

    [Fact]
    public void RaisedStation_StandsAtTheElevatedRailway()
    {
        // a bus station that hangs in the air looks like a house without its lower half
        var rails = s_map.Rails.SelectMany(rail => Lines.Resample(rail, 2, false)).ToArray();
        s_map.Buildings.Where(building => building.Base == 6.6f && building.Height == 10.4f).Should().NotBeEmpty()
            .And.OnlyContain(building => building.Outline.Any(corner => rails.Any(rail => Vector2.Distance(rail, corner) < 11)));
    }

    [Fact]
    public void EveryKind_HasAShapeInsideItsPlace()
    {
        Vector2[] outline = [new(10, 10), new(16, 10), new(16, 13), new(10, 13)];
        foreach (var kind in Enum.GetValues<BuildingKind>().Except([BuildingKind.House, BuildingKind.Bridgehouse]))
        {
            // turns the outline too, because the map goes around a house in both ways
            foreach (var ring in new[] { outline, [.. outline.Reverse()] })
            {
                var (solids, scenery) = (new MeshBuilder(), new Scenery(null));
                SmallBuildings.Add(solids, scenery, new Building(null, 4.2f, kind == BuildingKind.Platform ? 1 : 0, null, null, ring, kind), new Vector2(13, 30));
                var cut = new[] { solids, scenery.Far, scenery.Glass }.SelectMany(shapes => shapes.GetOutline(1.2f).Concat(shapes.GetOutline(1.9f))).ToArray();
                cut.Should().NotBeEmpty($"a {kind} is seen from a car");
                cut.Should().OnlyContain(line => line.From.X > 8.8f && line.From.X < 17.2f && line.From.Y > 8.8f && line.From.Y < 14.2f, $"a {kind} stays on its place");
            }
        }
    }

    [Fact]
    public void Shelter_IsMadeOfGlass()
    {
        var (solids, scenery) = (new MeshBuilder(), new Scenery(null));
        StreetFurniture.AddShelter(solids, scenery, null, Vector2.Zero, Vector2.UnitX, Vector2.UnitY, 0);
        var back = scenery.Glass.GetOutline(1.2f).Where(line => line.From.Y > 0.7f && line.To.Y > 0.7f).SelectMany(line => new[] { line.From.X, line.To.X }).ToArray();
        (back.Max() - back.Min()).Should().BeGreaterThan(3, "the whole back is glass");
        // leaves the side of the road open
        scenery.Glass.GetOutline(1.2f).Concat(solids.GetOutline(1.2f)).Should().NotContain(line => line.From.Y < 0 && line.To.Y < 0 && MathF.Abs(line.From.X - line.To.X) > 0.3f);
    }
}
