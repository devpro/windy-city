using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public sealed class EmptyLotsTest
{
    [Fact]
    public void Find_StaysAwayFromHousesAndRoads()
    {
        Vector2[] house = [new(0, 0), new(60, 0), new(60, 200), new(0, 200)];
        var road = Enumerable.Range(0, 41).Select(i => (new Vector2(150, i * 5), 10f));
        var lots = EmptyLots.Find(Vector2.Zero, new(200, 200), [house], road, new(24, 17), new(60, 60));
        lots.Should().NotBeEmpty();
        lots.Should().OnlyContain(lot => lot.Low.X > 60 && (lot.High.X <= 141 || lot.Low.X >= 159) && lot.High.X <= 200 && lot.High.Y <= 200);
        lots.Should().OnlyContain(lot => lot.High.X - lot.Low.X >= 24 && lot.High.Y - lot.Low.Y >= 17);
        // looks at each pair once
        lots.SelectMany((one, i) => lots.Skip(i + 1).Select(two => (one, two)))
            .Should().OnlyContain(pair => pair.one.High.X <= pair.two.Low.X || pair.two.High.X <= pair.one.Low.X || pair.one.High.Y <= pair.two.Low.Y || pair.two.High.Y <= pair.one.Low.Y);
    }

    [Fact]
    public void Find_GivesNothing_WhenAHouseFillsThePlace()
    {
        EmptyLots.Find(Vector2.Zero, new(100, 100), [[new(0, 0), new(100, 0), new(100, 100), new(0, 100)]], [], new(24, 17), new(60, 60)).Should().BeEmpty();
    }
}
