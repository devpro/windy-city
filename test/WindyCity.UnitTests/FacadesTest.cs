using AwesomeAssertions;
using Xunit;

namespace WindyCity.UnitTests;

public class FacadesTest
{
    [Fact]
    public void EveryFamousName_IsOnTheMap()
    {
        // a name with a mistake would silently leave a famous building without its look
        var map = CityMap.Load(Path.Combine(AppContext.BaseDirectory, "Assets/City/chicago.json"));
        Facades.FamousNames.Should().OnlyContain(name => map.Buildings.Any(building => building.Name != null && building.Name.Contains(name)));
    }

    [Fact]
    public void Band_CutsAWall()
    {
        var facade = new Facade(default, 3, 4, 0.5f, 0.5f, Bands: [(10, 20), (40, 50)]);
        facade.Cut(new(0, 5, 0, 45)).Should().Equal((new WallPiece(0, 5, 0, 10), false), (new(0, 5, 10, 20), true), (new(0, 5, 20, 40), false), (new(0, 5, 40, 45), true));
        // starts inside a band, as the wall over a lower roof does
        facade.Cut(new(0, 5, 15, 30)).Should().Equal((new WallPiece(0, 5, 15, 20), true), (new(0, 5, 20, 30), false));
    }
}
