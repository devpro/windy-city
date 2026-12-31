using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public sealed class TrackTest
{
    private static readonly string s_assets = Path.Combine(AppContext.BaseDirectory, "Assets");
    private static readonly CityMap s_map = CityMap.Load(Path.Combine(s_assets, "City/chicago.json"));

    // finds the fast line of each car on each track once, because it takes a moment
    private static readonly Circuit[][] s_circuits =
    [
        .. Track.All.AsParallel().AsOrdered().Select(track => new Circuit(track.Bends, CarSpec.All[0])).Select(first => new[] { first, new Circuit(first, CarSpec.All[1]) })
    ];

    public static TheoryData<int> Tracks => [.. Enumerable.Range(0, Track.All.Count)];

    [Theory]
    [MemberData(nameof(Tracks))]
    public void Track_IsFreeOfHousesAndWater(int number)
    {
        var circuit = s_circuits[number][0];
        var places = Enumerable.Range(0, circuit.Count)
            .SelectMany(i => new[] { -1, 0, 1 }.Select(side => circuit.GetCenter(i) + (circuit.GetRight(i) * side * (circuit.GetHalfWidth(i) + 0.5f)))).ToList();
        var houses = s_map.Buildings.Where(building => building.Base < 5).SelectMany(building => places
            .Where(place => Vector2.Distance(building.Outline[0], place) < 300 && Polygon.Contains(building.Outline, place)).Select(place => $"{building.Name} at {place}"));
        string.Join("; ", houses).Should().BeEmpty();

        var bridges = s_map.Streets.Where(street => street.IsBridge).SelectMany(street => Lines.Resample(street.Points, 2, false).Select(point => (Point: point, Half: street.Width / 2))).ToList();
        var wet = Enumerable.Range(0, circuit.Count).Select(circuit.GetCenter)
            .Where(place => s_map.Water.Count(ring => Polygon.Contains(ring, place)) % 2 == 1 && !bridges.Any(bridge => Vector2.Distance(bridge.Point, place) < bridge.Half + 3));
        wet.Should().BeEmpty();
    }

    [Theory]
    [MemberData(nameof(Tracks))]
    public void Track_IsFreeOfWhatTheCityBuilds(int number)
    {
        var circuit = s_circuits[number][0];
        var city = new CityBuilder(s_map, circuit, new Random(7), s_assets);
        // looks near the track only, because the whole city takes too long
        var near = Enumerable.Range(0, circuit.Count).Select(circuit.GetCenter).SelectMany(place => from x in new[] { -1, 0, 1 } from y in new[] { -1, 0, 1 } select GetCell(place) + new Point(x, y)).ToHashSet();
        var inside = city.Walls.Values.Append(city.Solids).Append(city.Scenery.Far).Append(city.Scenery.Glass).SelectMany(shapes => new[] { 0.6f, 2.5f }.SelectMany(shapes.GetOutline))
            .SelectMany(line => new[] { line.From, (line.From + line.To) / 2, line.To }).Where(place => near.Contains(GetCell(place)) && circuit.GetExcess(place) < -0.1f).Distinct().ToList();
        inside.Should().BeEmpty("a car would drive through it in a race");

        static Point GetCell(Vector2 place)
        {
            return new Point((int)MathF.Floor(place.X / 15), (int)MathF.Floor(place.Y / 15));
        }
    }

    [Theory]
    [MemberData(nameof(Tracks))]
    public void Drivers_FinishARace(int number)
    {
        var circuits = s_circuits[number];
        var race = new Race([.. Enumerable.Range(0, 4).Select(i => new Racer($"{i}", new Car(CarSpec.All[i % 2], default, 0), circuits[i % 2], 0.92f - (i * 0.015f)))], 1);
        var (wall, touch) = (0f, 0f);
        for (var time = 0f; time < 240 && race.Racers.Any(racer => racer.FinishTime is null); time += 1 / 60f)
        {
            var player = race.Player;
            race.Update(Driver.Drive(player.Car, player.Circuit, player.Progress, 0.92f), 1 / 60f);
            // knows a touch between two cars from a wall, because this player never looks at the others
            var isTouch = race.Racers.Skip(1).Any(racer => Vector2.Distance(racer.Car.Position, player.Car.Position) < 5);
            (wall, touch) = isTouch ? (wall, MathF.Max(touch, player.Car.LastHit)) : (MathF.Max(wall, player.Car.LastHit), touch);
            player.Car.LastHit = 0;
        }

        race.Racers.Should().OnlyContain(racer => racer.FinishTime != null);
        wall.Should().BeLessThan(6);
        touch.Should().BeLessThan(15);
    }

    [Theory]
    [MemberData(nameof(Tracks))]
    public void Line_StaysBetweenTheWalls(int number)
    {
        var circuit = s_circuits[number][1];
        Enumerable.Range(0, circuit.Count).Should().OnlyContain(i => MathF.Abs(circuit.GetSide(circuit.GetLine(i), i)) < circuit.GetHalfWidth(i) - 1);
    }

    [Theory]
    [MemberData(nameof(Tracks))]
    public void Track_MixesCornersOfBothSides_WithoutAnEndlessStraight(int number)
    {
        var circuit = s_circuits[number][0];
        var corners = FindCorners(circuit);

        corners.Count.Should().BeGreaterThanOrEqualTo(10);
        corners.Count(corner => corner.Turn < 0).Should().BeGreaterThanOrEqualTo(3);
        corners.Count(corner => corner.Turn > 0).Should().BeGreaterThanOrEqualTo(3);
        corners.Select((corner, i) => (corners[(i + 1) % corners.Count].First - corner.Last + circuit.Count) % circuit.Count * Circuit.Spacing).Max().Should().BeInRange(300, 1100);
    }

    [Theory]
    [MemberData(nameof(Tracks))]
    public void Track_NeverMeetsItself(int number)
    {
        const int near = 25;
        var circuit = s_circuits[number][0];
        var meetings = from i in Enumerable.Range(0, circuit.Count)
                       from j in Enumerable.Range(i, circuit.Count - i)
                       where Math.Min(j - i, circuit.Count - j + i) > near
                       where Vector2.Distance(circuit.GetCenter(i), circuit.GetCenter(j)) < circuit.GetHalfWidth(i) + circuit.GetHalfWidth(j) + 2
                       select circuit.GetCenter(i);
        meetings.Should().BeEmpty("a wall would stand across the road");
    }

    [Theory]
    [MemberData(nameof(Tracks))]
    public void Track_NamesEveryStreet_InItsOrder(int number)
    {
        var circuit = s_circuits[number][0];
        var streets = Enumerable.Range(0, circuit.Count).Select(circuit.GetStreet).ToList();

        // finds the streets of the bends again, even where a wide corner stays far from its bend
        streets.Where((street, i) => i == 0 || streets[i - 1] != street)
            .Should().Equal(Track.All[number].Bends.Select(bend => bend.Street).Where((street, i) => i == 0 || Track.All[number].Bends[i - 1].Street != street));
    }

    [Fact]
    public void Chicane_MakesTheDriversBrake()
    {
        var circuit = s_circuits[0][0];
        var slowest = Enumerable.Range(0, circuit.Count).Where(i => circuit.GetCenter(i).X is > -450 and < -300 && circuit.GetCenter(i).Y < -800).Min(circuit.GetSpeed);
        (slowest * 3.6f).Should().BeInRange(60, 200);
    }

    /// <summary>
    /// Finds the parts of the lap that turn to one side by twenty degrees or more, tighter than a radius of 150 meters.
    /// </summary>
    private static List<(int First, int Last, float Turn)> FindCorners(Circuit circuit)
    {
        var turns = Enumerable.Range(0, circuit.Count).Select(i => MathHelper.WrapAngle(Car.GetHeading(circuit.GetForward(i + 1)) - Car.GetHeading(circuit.GetForward(i)))).ToArray();
        var corners = new List<(int First, int Last, float Turn)>();
        for (var i = 0; i < turns.Length; i++)
        {
            var (first, sum) = (i, 0f);
            while (i < turns.Length && MathF.Abs(turns[i]) > Circuit.Spacing / 150 && MathF.Sign(turns[i]) == MathF.Sign(turns[first]))
            {
                sum += turns[i++];
            }

            if (MathF.Abs(sum) > 0.35f)
            {
                corners.Add((first, i, sum));
            }

            // looks again at the point that ended a corner, because the next one can start there
            i = Math.Max(first, i - 1);
        }

        return corners;
    }

    [Fact]
    public void Tracks_HaveTheirOwnStart()
    {
        Track.All.Select(track => track.Name).Should().OnlyHaveUniqueItems();
        Track.All.SelectMany(one => Track.All.Where(two => two != one).Select(two => Vector2.Distance(one.Start, two.Start))).Should().OnlyContain(distance => distance > 100);
    }
}
