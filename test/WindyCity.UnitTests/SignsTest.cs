using AwesomeAssertions;
using Xunit;

namespace WindyCity.UnitTests;

public sealed class SignsTest
{
    [Theory]
    [InlineData("North Michigan Avenue", "N Michigan Ave")]
    [InlineData("East Upper Wacker Drive", "E Wacker Dr")]
    [InlineData("West Washington Street", "W Washington St")]
    public void Street_HasItsShortName(string street, string sign)
    {
        Signs.Shorten(street).Should().Be(sign);
    }

    [Theory]
    [InlineData("North Franklin Street", "South Franklin Street", true)]
    [InlineData("East Upper Wacker Drive", "West Wacker Drive", true)]
    [InlineData("North Franklin Street", "West Lake Street", false)]
    [InlineData(null, "West Lake Street", false)]
    public void Street_IsTheSame_OnBothSidesOfTheCenter(string? one, string? other, bool isSame)
    {
        // the sign at a crossing would name the street on which the driver already is
        Signs.IsSameStreet(one, other).Should().Be(isSame);
    }

    [Fact]
    public void EveryShopName_HasOnlyLettersOfTheImage()
    {
        Signs.Simplify("Café Descartes’ № 1").Should().Be("Cafe Descartes'  1");
        var map = CityMap.Load(Path.Combine(AppContext.BaseDirectory, "Assets/City/chicago.json"));
        map.Shops.Should().NotBeEmpty();
        foreach (var name in map.Shops.Select(shop => Signs.Simplify(shop.Name)))
        {
            Signs.Measure(name, 1).Should().BeGreaterThanOrEqualTo(0);
        }
    }
}
