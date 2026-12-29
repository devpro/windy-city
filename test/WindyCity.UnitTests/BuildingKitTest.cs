using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public sealed class BuildingKitTest
{
    private static readonly BuildingKit s_kit = new(Path.Combine(AppContext.BaseDirectory, "Assets/Buildings"));

    [Theory]
    [InlineData(20, 21, 21, true)]
    [InlineData(10, 21, 21, true)]
    [InlineData(20, 7, 21, true)]
    [InlineData(7, 7, 7, false)]
    [InlineData(80, 60, 80, false)]
    public void House_GetsAModelOnlyNearItsRealSize(float width, float height, float depth, bool isExpected)
    {
        var house = new Building(null, height, 0, null, null, [new(0, 0), new(width, 0), new(width, depth), new(0, depth)]);
        s_kit.TryPlace(new PropBuilder(), house, new(width / 2, -10)).Should().Be(isExpected);
    }

    [Fact]
    public void SameModel_IsNeverSeenTwiceInARow()
    {
        var kit = new BuildingKit(Path.Combine(AppContext.BaseDirectory, "Assets/Buildings"));
        var props = new PropBuilder();
        // stands for a row of houses with the same size, where one model fits better than all the others
        var names = Enumerable.Range(0, 5).Select(i => kit.TryPlace(props, new Building(null, 14.8f, 0, null, null, [new(i * 13, 0), new((i * 13) + 12.9f, 0), new((i * 13) + 12.9f, 21.6f), new(i * 13, 21.6f)]), new((i * 13) + 6, 40)) ? kit.LastModel : null).OfType<string>().ToArray();
        names.Should().HaveCountGreaterThan(2).And.OnlyHaveUniqueItems();
    }

    [Fact]
    public void ModelWithoutABackWall_TellsWhichSideIsOpen()
    {
        var map = CityMap.Load(Path.Combine(AppContext.BaseDirectory, "Assets/City/chicago.json"));
        var kit = new BuildingKit(Path.Combine(AppContext.BaseDirectory, "Assets/Buildings"));
        // shows its back to the plaza of the Flamingo
        var house = map.Buildings.First(building => building.Name == "Wintrust Financial Corparation");
        var center = new Vector2(-374.8f, 57.2f);
        var road = new Vector2[] { new(-90, 0), new(90, 0), new(0, -90), new(0, 90) }.Select(way => center + way).First(road => kit.FindScale(house, road) is not null);
        kit.TryPlace(new PropBuilder(), house, road).Should().BeTrue();
        kit.LastOpenings.Should().NotBeEmpty();
        // puts the outside of the new wall on the side that looks away from the house
        kit.LastOpenings.Should().OnlyContain(side => Vector2.Dot(new Vector2(side.To.Y - side.From.Y, side.From.X - side.To.X), ((side.From + side.To) / 2) - center) > 0);
    }

    [Fact]
    public void ModelsOfTheCity_KeepTheirFloorsAtTheHeightOfAPerson()
    {
        var map = CityMap.Load(Path.Combine(AppContext.BaseDirectory, "Assets/City/chicago.json"));
        var scales = map.Buildings.Select(house => s_kit.FindScale(house, house.Outline[0] - new Vector2(0, 20))).OfType<Vector3>().ToArray();
        scales.Should().HaveCountGreaterThan(300, "the city still has modelled houses");
        scales.Should().OnlyContain(scale => MathF.Min(scale.X, MathF.Min(scale.Y, scale.Z)) > 0.7f && MathF.Max(scale.X, MathF.Max(scale.Y, scale.Z)) < 1.45f);
    }
}
