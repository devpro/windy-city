using Microsoft.Xna.Framework;
using SampleKit.Models;
using static WindyCity.MeshBuilder;

namespace WindyCity;

/// <summary>
/// Raises the city from the map: the buildings, the elevated railway, the bridges, the trees and the walls of the race.
/// </summary>
public sealed class CityBuilder
{
    public const float WaterLevel = -4.5f;
    public const float DeckHeight = 6.6f;

    // is half of the way between the two rows of columns of the railway
    private const float ColumnSide = 7;

    // are the streets with lights, crossings, awnings and flags
    private static readonly string[] s_avenues = ["Michigan Avenue", "State Street", "LaSalle Street", "LaSalle Drive"];

    private static readonly Vector2 s_bean = new(306, -411);
    private static readonly Color s_steel = new(104, 80, 64);
    private static readonly Color s_bridge = new(98, 50, 42);
    private static readonly Color s_concrete = new(150, 147, 140);
    private static readonly Color s_pole = new(38, 42, 42);
    private static readonly Color s_blue = new(104, 164, 194);
    private static readonly Color s_white = new(186, 186, 182);
    private static readonly Color s_soil = new(62, 50, 40);
    private static readonly Color[] s_awnings = [new(38, 70, 54), new(108, 36, 40), new(36, 50, 80), new(48, 46, 46), new(140, 112, 72)];

    private static readonly Color[] s_boards = [new(30, 32, 34), new(26, 52, 42), new(96, 28, 32), new(28, 42, 74), new(66, 48, 36), new(44, 44, 48)];

    // is the line in the middle of the two tracks, which the columns follow
    private static readonly Vector2[][] s_railway =
    [
        [new(-545, 238.5f), new(-310, 235.5f), new(-88, 232), new(46, 226)],
        [new(77, 200), new(70, -136), new(60, -600), new(60, -715)],
        [new(40, -750), new(-172, -753), new(-540, -750)],
        [new(-574, -712), new(-571, -467), new(-563, 0), new(-557, 200)],
        [new(-578, -790), new(-580, -880)],
        [new(-580, -1010), new(-583, -1150)],
        [new(-600, -749), new(-815, -749)],
        [new(78, 270), new(76, 400), new(40, 482), new(13, 569)]
    ];

    /// <summary>
    /// Is the part of the city with real houses, where the free drive stays.
    /// </summary>
    public static readonly (Vector2 Low, Vector2 High) Border = (new(-1270, -1520), new(2400, 1420));

    // is the road that goes on behind the walls of the race, in meters
    private const float TrackMargin = 0.6f;

    // is the size of the squares in which the trees change their form, in meters

    // is the center of the city between the railway and the river, where an empty place is a plaza and no parking lot
    private static readonly (Vector2 Low, Vector2 High) s_loop = (new(-600, -800), new(260, 260));

    private readonly CityMap _map;
    private readonly Circuit _circuit;
    private readonly Random _random;
    private readonly int[] _avenue;
    private readonly BoundingBox[] _waterBoxes;
    private readonly ILookup<Point, (Vector2 Point, float Half)> _roads;
    private readonly ILookup<Point, Vector2[]> _houses;
    private readonly ILookup<Point, Vector2> _trees;
    private readonly Signs? _signs;
    private readonly ILookup<Point, Vector2> _lamps;

    /// <param name="assets">The folder with the models, or null for a city without them.</param>
    public CityBuilder(CityMap map, Circuit circuit, Random random, string? assets = null)
    {
        (_map, _circuit, _random) = (map, circuit, random);
        Scenery = new Scenery(assets);
        _avenue = [.. Enumerable.Range(0, circuit.Count).Where(i => s_avenues.Contains(circuit.GetStreet(i)))];
        _roads = map.Streets.SelectMany(street => Lines.Resample(street.Points, 6, false).Select(point => (Point: point, Half: street.Width / 2))).ToLookup(road => GetKey(road.Point));
        _houses = map.Buildings.SelectMany(building => GetHouseKeys(building.Outline).Select(key => (Key: key, building.Outline))).ToLookup(house => house.Key, house => house.Outline);
        (_trees, _lamps) = (map.Trees.ToLookup(GetKey), map.Lamps.ToLookup(GetKey));
        // leaves out the fountains, which are no hole in the ground
        Water = [.. map.Water.Where(ring => MathF.Abs(Polygon.GetArea(ring)) > 4000)];
        _waterBoxes = [.. Water.Select(ring => BoundingBox.CreateFromPoints(ring.Select(point => new Vector3(point, 0))))];
        foreach (var street in map.Streets)
        {
            for (var i = 0; i < street.Points.Length - 1; i++)
            {
                Pavement.AddRoad(street.Points[i], street.Points[i + 1], street.Width / 2, street.Width / 2);
            }
        }

        for (var i = 0; i < circuit.Count; i++)
        {
            Pavement.AddRoad(circuit.GetCenter(i), circuit.GetCenter(i + 1), circuit.GetHalfWidth(i) + TrackMargin, circuit.GetHalfWidth(i + 1) + TrackMargin);
        }

        _signs = assets is null ? null : new Signs(Props, File.ReadAllBytes(Path.Combine(assets, "Signs/letters.png")));
        AddBuildings(assets is null ? null : new BuildingKit(Path.Combine(assets, "Buildings")));
        AddHancock();
        AddSuburbs();
        AddRailway();
        AddBridges();
        AddWalls();
        AddLamps();
        AddCrossings();
        if (assets is not null)
        {
            AddParkedCars(Path.Combine(assets, "Car"));
        }

        AddStart(_circuit.GetCenter(0), _circuit.GetForward(0), _circuit.GetHalfWidth(0));
        // shows the start of the other races too, so that a player finds them in the free drive
        foreach (var track in WindyCity.Track.All.Where(track => _circuit.GetExcess(track.Start) > track.Bends[0].HalfWidth + 3))
        {
            AddStart(track.Start, track.Forward, track.Bends[0].HalfWidth);
        }

        AddFountain();
        AddBean();
        NavyPier.Build(this);
        Landmarks.Build(this);
        AddBanks();
        AddBorder();
        AddMapLamps();
        AddStreetLamps();
        AddTrees();
        AddMapFurniture();
        AddFurniture();
        AddStreetTrees();
        foreach (var park in map.Parks)
        {
            Grass.Flat(park, 0, Color.White, Vector4.Zero);
        }

        AddRoadShapes();
        foreach (var street in map.Streets)
        {
            Roads.Ribbon(street.Points, _ => street.Width / 2, 0, Color.White, new Vector4(street.Width / 2, street.Width > 13 || (street.IsOneWay && street.Width > 7) ? 1 : 0, MathF.Round((street.Width - 1) / Way.LaneWidth), street.IsOneWay ? 1 : 0));
        }

        Track.Ribbon([.. Enumerable.Range(0, circuit.Count).Select(circuit.GetCenter)], i => circuit.GetHalfWidth(i) + TrackMargin, 0, Color.White, new Vector4(9, 2, 0, 0), true);
        // comes after the road, because the ground is painted in this order
        AddCrossingPaint();
        // comes after all that stands in the way of a car
        ParkAlongStreets();
        AddLots();
        OpenStreets = new StreetGraph(map.Streets, place => Obstacles.FindWayBack(place, 1.1f) is null);
        RaceStreets = new StreetGraph(map.Streets, place => circuit.GetExcess(place) > 3 && Obstacles.FindWayBack(place, 1.1f) is null);
        AddSignals();
        AddStreetCrossings();
        (OpenPavements, RacePavements) = (new Pavements(map, this, null), new Pavements(map, this, circuit));
    }

    /// <summary>
    /// Gets the streets on which the traffic drives, when the walls of the race are away.
    /// </summary>
    public StreetGraph OpenStreets { get; }

    /// <summary>
    /// Gets the streets that stay open behind the walls of the race.
    /// </summary>
    public StreetGraph RaceStreets { get; }

    public Pavements OpenPavements { get; }

    public Pavements RacePavements { get; }

    public List<ParkedCar> Parked { get; } = [];

    public List<Signal> Signals { get; } = [];

    /// <summary>
    /// Gets the places over which the street lamps hang.
    /// </summary>
    public List<Vector2> Lamps { get; } = [];

    /// <summary>
    /// Gets the trees, with the reach of their leaves.
    /// </summary>
    public List<(Vector2 Place, float Reach)> Trees { get; } = [];

    /// <summary>
    /// Gets the outlines of the houses that stand on the ground.
    /// </summary>
    public IEnumerable<Vector2[]> Houses => _map.Buildings.Where(building => building.Base < 2.5f).Select(building => building.Outline);

    public IReadOnlyList<Vector2[]> Water { get; }

    public MeshBuilder Solids { get; } = new();

    /// <summary>
    /// Gets the walls of each material, which are drawn with its images.
    /// </summary>
    public IReadOnlyDictionary<WallMaterial, MeshBuilder> Walls { get; } = Enum.GetValues<WallMaterial>().ToDictionary(material => material, _ => new MeshBuilder());

    /// <summary>
    /// Gets the concrete walls of the race, which are away in the free drive.
    /// </summary>
    public MeshBuilder Barriers { get; } = new();

    /// <summary>
    /// Gets the smooth parts of these walls.
    /// </summary>
    public MeshBuilder BarrierParts { get; } = new();

    public Obstacles Obstacles { get; } = new();

    public Pavement Pavement { get; } = new();

    /// <summary>
    /// Gets the sides of the kerbs, between the road and the pavement.
    /// </summary>
    public MeshBuilder Kerbs { get; } = new();

    /// <summary>
    /// Gets the line of stone along the edge of the pavement.
    /// </summary>
    public MeshBuilder KerbTops { get; } = new(100_000);

    public PropBuilder Props { get; } = new();

    /// <summary>
    /// Gets the trees, the lamps and the other objects of the streets.
    /// </summary>
    public Scenery Scenery { get; }

    public MeshBuilder Fences { get; } = new();

    public MeshBuilder Grass { get; } = new(100_000);

    /// <summary>
    /// Gets the asphalt and the lines of the parking lots, which lie as high as the pavement.
    /// </summary>
    public MeshBuilder Lots { get; } = new(100_000);

    public MeshBuilder Roads { get; } = new(100_000);

    public MeshBuilder Track { get; } = new(100_000);

    public MeshBuilder Decks { get; } = new(100_000);

    /// <summary>
    /// Makes one car of the elevated train, which looks to -Z and stands on the height zero.
    /// </summary>
    public static MeshBuilder CreateTrainCar()
    {
        var builder = new MeshBuilder(100_000);
        var silver = new Color(158, 161, 164);
        var windows = new Vector4(1.82f, 2.5f, 0.74f, 0.4f);
        const float side = 1.42f;
        const float end = 7.2f;
        foreach (var x in new[] { -side, side })
        {
            var normal = new Vector3(MathF.Sign(x), 0, 0);
            // goes along the wall in the direction that the shader expects
            var from = -end * MathF.Sign(x);
            builder.Quad(new(x, 0.9f, from), new(x, 0.9f, -from), new(x, 3.4f, -from), new(x, 3.4f, from), normal, silver * 1f, windows, new(0, 0), new(14.56f, 2.5f));
            builder.Quad(new(x, 0.45f, -end), new(x, 0.45f, end), new(x, 0.9f, end), new(x, 0.9f, -end), normal, silver, Plain(0.35f, 0.7f));
        }

        foreach (var z in new[] { -end, end })
        {
            builder.Quad(new(-side, 0.45f, z), new(side, 0.45f, z), new(side, 3.4f, z), new(-side, 3.4f, z), new(0, 0, MathF.Sign(z)), new Color(60, 70, 88), Plain(0.3f, 0.4f));
        }

        builder.Quad(new(-side, 3.4f, -end), new(side, 3.4f, -end), new(side, 3.4f, end), new(-side, 3.4f, end), Vector3.Up, new Color(120, 122, 124), Plain(0.5f, 0.5f));
        builder.Beam(new(0, 3.65f, -4), new(0, 3.65f, 4), 1.7f, 0.3f, new Color(96, 98, 100), Plain());
        builder.Beam(new(0, 0.5f, -5.6f), new(0, 0.5f, 5.6f), 2.2f, 0.45f, new Color(34, 34, 36), Plain());
        return builder;
    }

    /// <summary>
    /// Finds the place on a street that a house looks to, or null when it stands in a yard.
    /// </summary>
    private static Vector2? FindRoad(Vector2[] outline, Street[] streets)
    {
        var middle = outline.Aggregate(Vector2.Zero, (sum, point) => sum + point) / outline.Length;
        var reach = outline.Max(point => Vector2.Distance(point, middle)) + 24;
        var (best, found) = (reach * reach, (Vector2?)null);
        foreach (var street in streets)
        {
            for (var i = 0; i < street.Points.Length - 1; i++)
            {
                var place = Vector2.Lerp(street.Points[i], street.Points[i + 1], RoutePlanner.GetShare(street.Points[i], street.Points[i + 1], middle));
                var distance = Vector2.DistanceSquared(place, middle);
                if (distance < best)
                {
                    (best, found) = (distance, place);
                }
            }
        }

        return found;
    }

    private void AddBuildings(BuildingKit? kit)
    {
        var models = new List<Building>();
        // starts with the houses beside the road, where a model is worth it
        foreach (var building in kit is null ? [] : _map.Buildings.Where(building => building.Base == 0 && !Facades.IsFamous(building)))
        {
            var center = building.Outline.Aggregate(Vector2.Zero, (sum, point) => sum + point) / building.Outline.Length;
            var near = Enumerable.Range(0, _circuit.Count).MinBy(i => Vector2.DistanceSquared(_circuit.GetCenter(i), center));
            if (building.Outline.Min(point => Vector2.Distance(point, _circuit.GetCenter(near))) < 34 && kit!.TryPlace(Props, building, _circuit.GetCenter(near)))
            {
                models.Add(building);
            }
        }

        // goes on with the other streets, where the free drive passes
        var streets = _map.Streets.Where(street => street.Width > 5 && !street.IsBridge).ToArray();
        var others = kit is null ? [] : _map.Buildings.Where(building => building.Base == 0 && !Facades.IsFamous(building) && !models.Contains(building) && IsInside(building.Outline[0], 0))
            .AsParallel().AsOrdered().Select(building => (Building: building, Road: FindRoad(building.Outline, streets))).ToArray();
        foreach (var (building, road) in others)
        {
            // keeps the plain house when the box of the model would stand on the road
            if (road is { } place && BuildingKit.FindBox(building.Outline) is { } box && !GetCorners(box).Any(corner => IsOnRoad(corner, 1)) && kit!.TryPlace(Props, building, place))
            {
                models.Add(building);
            }
        }


        var drawn = new List<Building>();
        foreach (var building in _map.Buildings)
        {
            if (building is { Name: "Willis Tower", Height: > 500 })
            {
                AddAntenna(building.Outline, building.Height);
                continue;
            }

            // leaves out the houses that have a model, the parts that the map draws inside them, and the canopies that hang on them
            var middle = building.Outline.Aggregate(Vector2.Zero, (sum, point) => sum + point) / building.Outline.Length;
            if (building.Base > 0 && building.Height - building.Base < 1.5f)
            {
                AddRoof(building);
                continue;
            }

            if (building.Base < 2.5f)
            {
                // stops a car at the box of a model, which hides the outline of the map
                Obstacles.AddRing(models.Contains(building) && BuildingKit.FindBox(building.Outline) is { } box ? GetCorners(box) : building.Outline);
            }

            if (models.Any(model => model == building || Polygon.Contains(model.Outline, middle)
                || (building.Base > 0 && building.Outline.Any(point => Polygon.Contains(model.Outline, point)))))
            {
                continue;
            }

            if (building.Kind == BuildingKind.House)
            {
                drawn.Add(building);
            }
            else
            {
                AddSmallBuilding(building, streets);
            }
        }

        var shared = new SharedWalls([.. drawn.Select(building => new Block(building.Outline, building.Base, building.Height))]);
        foreach (var (number, building) in drawn.Index())
        {
            // gives the same look to all the parts of a building
            var random = new Random(building.Name is { } name ? name.Sum(letter => letter * 31) : (int)building.Outline[0].X * 7919 ^ (int)building.Outline[0].Y);
            var facade = Facades.Choose(building, random);
            AddBlock(building.Outline, building.Base, building.Height, facade, random, (from, to, low, high) => shared.GetPieces(number, from, to, low, high));
        }

        AddShopSigns([.. drawn.Where(building => building.Base == 0 && building.Height > 6 && !BuildingKit.IsInPark(building))]);
    }

    /// <summary>
    /// Hangs the names of the shops over their windows, on the wall that looks to a road.
    /// </summary>
    private void AddShopSigns(Building[] houses)
    {
        if (_signs is null)
        {
            return;
        }

        const float height = 4.62f;
        const float size = 0.42f;
        var boxes = houses.Select(house => (Low: house.Outline.Aggregate(Vector2.Min) - new Vector2(6), High: house.Outline.Aggregate(Vector2.Max) + new Vector2(6))).ToArray();
        var done = new List<(Vector2 Place, float Half)>();
        foreach (var shop in _map.Shops)
        {
            var name = Signs.Simplify(shop.Name);
            var half = (Signs.Measure(name, size) / 2) + (size * 0.5f);
            if (name.Length < 2 || half > 5)
            {
                continue;
            }

            var walls = from i in Enumerable.Range(0, houses.Length)
                        where shop.Place.X > boxes[i].Low.X && shop.Place.X < boxes[i].High.X && shop.Place.Y > boxes[i].Low.Y && shop.Place.Y < boxes[i].High.Y
                        let ring = Polygon.GetArea(houses[i].Outline) < 0 ? [.. houses[i].Outline.Reverse()] : houses[i].Outline
                        from j in Enumerable.Range(0, ring.Length)
                        let a = ring[j]
                        let b = ring[(j + 1) % ring.Length]
                        let length = Vector2.Distance(a, b)
                        where length > (half * 2) + 0.4f
                        let way = (b - a) / length
                        let foot = a + (way * Math.Clamp(Vector2.Dot(shop.Place - a, way), half + 0.2f, length - half - 0.2f))
                        let gap = Vector2.Distance(foot, shop.Place)
                        where gap < 25
                        orderby gap
                        select (Foot: foot, Way: way, Out: new Vector2(way.Y, -way.X));
            foreach (var (foot, way, outside) in walls)
            {
                // needs a free front, with a road before it
                var place = foot + (outside * 0.42f);
                if (FindRoadBeside(foot, 14) is not { } road || Vector2.Dot(Vector2.Normalize(road - foot), outside) < 0.4f
                    || _houses[GetHouseKey(foot + outside)].Any(outline => Polygon.Contains(outline, foot + (outside * 1.5f)))
                    || done.Any(other => Vector2.Distance(other.Place, place) < other.Half + half + 0.3f))
                {
                    continue;
                }

                done.Add((place, half));
                var board = s_boards[name.Sum(letter => letter) % s_boards.Length];
                _signs.Add(name, At(place, height), -way, size, board, new Color(226, 220, 204), 0.12f);
                break;
            }
        }
    }

    private void AddSmallBuilding(Building building, Street[] streets)
    {
        if (building.Kind == BuildingKind.Bridgehouse)
        {
            // is a tower of stone on the downtown bridges, from which each one is opened
            var height = building.Name!.StartsWith("DuSable", StringComparison.Ordinal) ? 12 : 7.6f;
            AddBlock(building.Outline, 0, height, new Facade(new Color(172, 164, 146), 3, 3.8f, 0.34f, 0.56f, WallMaterial.Stone), new Random(3));
            SmallBuildings.AddRoof(Solids, building.Outline, height, 2.2f, new Color(74, 82, 80));
            return;
        }

        if (building.Kind == BuildingKind.Monument)
        {
            // stops a car at the base of a statue too, because it stands far inside a large outline
            var middle = building.Outline.Aggregate(Vector2.Zero, (sum, point) => sum + point) / building.Outline.Length;
            Obstacles.AddRing([.. building.Outline.Select(point => Vector2.Lerp(middle, point, SmallBuildings.Pedestal))]);
        }

        // gives the obstacles too, because a shelter may be longer than its outline on the map
        SmallBuildings.Add(Solids, Scenery, building, FindRoad(building.Outline, streets), Obstacles);
    }

    /// <summary>
    /// Adds a roof on posts, such as the entrance of a station.
    /// </summary>
    private void AddRoof(Building building)
    {
        // is the height that the map gives when nobody measured it, which is right only for the stations of the elevated railway
        var isGuessed = MathF.Abs(building.Height - 10) < 0.01f;
        var isStation = _map.Rails.Any(rail => rail.Any(point => Vector2.Distance(point, building.Outline[0]) < 25));
        var top = isGuessed && !isStation ? 4.4f : building.Height;
        AddBlock(building.Outline, top - 0.4f, top, new Facade(new Color(120, 122, 122), 1000, 4, 0, 0), new Random(1));
        if (isGuessed && isStation)
        {
            return;
        }

        foreach (var corner in Lines.Resample(building.Outline, 7, true))
        {
            if (!IsOnRoad(corner, 0.5f) && IsFree(corner, 1))
            {
                Obstacles.AddPost(corner, 0.15f);
                Solids.Beam(At(corner), At(corner, top - 0.4f), 0.16f, 0.16f, s_pole, Plain(0.5f, 0.3f));
            }
        }
    }

    private static Vector2[] GetCorners((Vector2 Center, Vector2 Along, Vector2 Across, Vector2 Size) box)
    {
        var (along, across) = (box.Along * box.Size.X / 2, box.Across * box.Size.Y / 2);
        return [box.Center - along - across, box.Center + along - across, box.Center + along + across, box.Center - along + across];
    }

    private void AddBlock(
        IReadOnlyList<Vector2> outline, float start, float height, Facade facade, Random random, Func<Vector2, Vector2, float, float, List<WallPiece>>? getPieces = null)
    {
        var area = Polygon.GetArea(outline);
        if (area < 0)
        {
            // turns every outline the same way, because the shader finds the direction of a wall from its normal
            outline = [.. outline.Reverse()];
            area = -area;
        }

        var walls = Walls[facade.Material];
        var parapet = height - start > 8 ? 1.2f : 0.2f;
        // hides the shops in the number of the building, which also chooses the windows with light
        var number = random.NextSingle();
        var hasShops = start == 0 && (height > 9 || (height is > 4.4f and < 5.2f)) && MathF.Abs(area) > 120;
        // fits whole floors into a low house, because half a window under the roof shows at once
        var floor = start == 0 && height < 30 ? (height - parapet) / MathF.Max(1, MathF.Round((height - parapet) / facade.Floor)) : facade.Floor;
        var wall = facade.Wall * 1f;
        wall.A = (byte)(hasShops ? 140 + (number * 110) : number * 110);
        for (var i = 0; i < outline.Count; i++)
        {
            var (a, b) = (outline[i], outline[(i + 1) % outline.Count]);
            var length = Vector2.Distance(a, b);
            if (length < 0.05f)
            {
                continue;
            }

            var way = (b - a) / length;
            var normal = At(new Vector2(way.Y, -way.X));
            // ends each wall on a whole bay, so that no window is cut
            var bays = MathF.Round(length / facade.Bay);
            var style = bays < 1 ? Plain() : new Vector4(facade.Bay, floor, facade.Width, facade.Height);
            var stretch = bays < 1 ? 1 : bays * facade.Bay / length;
            foreach (var (piece, isBand) in GetPieces(a, b, start, height - parapet).SelectMany(facade.Cut))
            {
                var (from, to) = (a + (way * piece.From), a + (way * piece.To));
                walls.Quad(
                    At(from, piece.Low), At(to, piece.Low), At(to, piece.High), At(from, piece.High), normal, isBand ? facade.Wall * 0.6f : wall, isBand ? Plain(0.6f, 0.3f) : style,
                    new Vector2(piece.From * stretch, piece.Low), new Vector2(piece.To * stretch, piece.High));
            }

            // needs the fronts of the avenue only, and leaves the rest of the city as it is
            if (hasShops && bays > 0 && length > 6 && IsOnAvenue((a + b) / 2, normal))
            {
                AddAwnings(a, way, length, 5.5f * length / (bays * facade.Bay), random);
            }

            foreach (var piece in GetPieces(a, b, height - parapet, height))
            {
                var (from, to) = (a + (way * piece.From), a + (way * piece.To));
                walls.Quad(At(from, piece.Low), At(to, piece.Low), At(to, piece.High), At(from, piece.High), normal, facade.Wall, Plain(), new(piece.From, piece.Low), new(piece.To, piece.High));
            }
        }

        // gives the houses of stone and brick a cornice, and a belt over the shops
        if (start == 0 && height is > 9 and < 160 && area > 120 && facade.Material is WallMaterial.Brick or WallMaterial.Stone)
        {
            AddLedge(walls, outline, height - 1.3f, 0.5f, 0.55f, facade.Wall, GetPieces);
            AddLedge(walls, outline, height - 0.8f, 0.9f, 0.85f, facade.Wall, GetPieces);
            AddLedge(walls, outline, 4.35f, 0.45f, 0.28f, facade.Wall, GetPieces);
        }

        Solids.Flat(outline, height - (parapet / 2), new Color(96, 94, 92), Plain());
        if (start > 2)
        {
            Solids.Flat(outline, start, new Color(80, 78, 76), Plain());
        }

        // puts the machines on the roof of a large house, which is never bare
        var center = outline.Aggregate(Vector2.Zero, (sum, point) => sum + point) / outline.Count;
        if (start == 0 && height is > 20 and < 200 && MathF.Abs(area) > 500 && Polygon.Contains(outline, center))
        {
            var size = MathF.Min(14, MathF.Sqrt(MathF.Abs(area)) * 0.3f);
            Solids.Beam(At(center - new Vector2(size / 2, 0), height + 4), At(center + new Vector2(size / 2, 0), height + 4), size * 0.7f, 5, new Color(112, 108, 104), Plain());
            // sets a water tank beside the machines of an old house
            var tank = center + new Vector2((size / 2) + 3.5f, 0);
            if (facade.Material is WallMaterial.Brick or WallMaterial.Stone && height < 75 && number < 0.55f && Polygon.Contains(outline, tank + new Vector2(2, 0)))
            {
                StreetFurniture.AddWaterTank(Solids, tank, height);
            }
        }

        List<WallPiece> GetPieces(Vector2 from, Vector2 to, float low, float high)
        {
            return getPieces?.Invoke(from, to, low, high) ?? [new WallPiece(0, Vector2.Distance(from, to), low, high)];
        }
    }

    /// <summary>
    /// Adds a band of stone that stands out around a house.
    /// </summary>
    private static void AddLedge(
        MeshBuilder builder, IReadOnlyList<Vector2> outline, float low, float size, float depth, Color color, Func<Vector2, Vector2, float, float, List<WallPiece>> getPieces)
    {
        var count = outline.Count;
        for (var i = 0; i < count; i++)
        {
            var (a, b) = (outline[i], outline[(i + 1) % count]);
            var length = Vector2.Distance(a, b);
            if (length < 0.05f)
            {
                continue;
            }

            var normal = GetNormal(a, b);
            var outA = a + GetCorner(GetNormal(outline[(i + count - 1) % count], a), normal);
            var outB = b + GetCorner(normal, GetNormal(b, outline[(i + 2) % count]));
            // stops where a higher part of the same building has the wall, with its own ledge
            foreach (var (from, to) in getPieces(a, b, low, low + size).Where(piece => piece.High - piece.Low > size - 0.01f).Select(piece => (piece.From / length, piece.To / length)))
            {
                var (inFrom, inTo) = (Vector2.Lerp(a, b, from), Vector2.Lerp(a, b, to));
                var (outFrom, outTo) = (from < 0.001f ? outA : inFrom + (normal * depth), to > 0.999f ? outB : inTo + (normal * depth));
                builder.Quad(At(outFrom, low), At(outTo, low), At(outTo, low + size), At(outFrom, low + size), At(normal), color, Plain(), new(from * length, low), new(to * length, low + size));
                builder.Quad(At(inFrom, low), At(inTo, low), At(outTo, low), At(outFrom, low), Vector3.Down, color, Plain());
                builder.Quad(At(inFrom, low + size), At(inTo, low + size), At(outTo, low + size), At(outFrom, low + size), Vector3.Up, color, Plain());
            }
        }

        // moves a corner out along both of its walls, but not far away on a sharp one
        Vector2 GetCorner(Vector2 before, Vector2 after)
        {
            return (before + after) * depth / MathF.Max(1 + Vector2.Dot(before, after), 0.5f);
        }

        static Vector2 GetNormal(Vector2 from, Vector2 to)
        {
            var way = to - from;
            return way == Vector2.Zero ? Vector2.Zero : Vector2.Normalize(new Vector2(way.Y, -way.X));
        }
    }

    /// <summary>
    /// Adds an antenna of the Willis Tower, which gets thinner in steps. The map knows its widest part only.
    /// </summary>
    private void AddAntenna(Vector2[] outline, float top)
    {
        const float roof = 440;
        var center = outline.Aggregate(Vector2.Zero, (sum, point) => sum + point) / outline.Length;
        (float Part, float Width)[] steps = [(0.32f, 1), (0.64f, 0.66f), (0.94f, 0.36f), (1, 0.12f)];
        var low = roof;
        foreach (var (part, width) in steps)
        {
            var high = MathHelper.Lerp(roof, top, part);
            Vector2[] ring = [.. outline.Select(point => center + ((point - center) * width))];
            for (var i = 0; i < ring.Length; i++)
            {
                var (a, b) = (ring[i], ring[(i + 1) % ring.Length]);
                // glows a little, because lamps on the roof light the antennas at night
                Solids.Quad(At(a, low), At(b, low), At(b, high), At(a, high), Vector3.Normalize(At(((a + b) / 2) - center)), s_white, Plain(0.6f, 0, 0.03f));
            }

            Solids.Flat(ring, high, s_white, Plain());
            low = high;
        }
    }

    /// <summary>
    /// Builds the Hancock tower by hand, because it stands north of the map and closes the view of Michigan Avenue.
    /// </summary>
    private void AddHancock()
    {
        var black = new Color(34, 33, 34);
        var center = new Vector2(340, -2204);
        const float height = 344;
        Vector2[] corners = [new(-1, -1), new(1, -1), new(1, 1), new(-1, 1)];
        var (low, high) = (new Vector2(25, 40), new Vector2(15, 24.5f));
        for (var i = 0; i < 4; i++)
        {
            var (one, two) = (corners[i], corners[(i + 1) % 4]);
            var normal = Vector3.Normalize(At((one + two) / 2, 0.05f));
            var width = Vector2.Distance(one * low, two * low);
            Solids.Quad(
                Get(one, 0), Get(two, 0), Get(two, height), Get(one, height), normal, black, new Vector4(3, 3.4f, 0.7f, 0.6f), default, new Vector2(MathF.Round(width / 3) * 3, height));
            // draws the crosses that hold the tower
            for (var floor = 0; floor < 5; floor++)
            {
                var (from, to) = (floor * height / 5, (floor + 1) * height / 5);
                Solids.Beam(Get(one * 1.02f, from), Get(two * 1.02f, to), 2, 2, new Color(58, 56, 56), Plain(0.5f, 0.3f));
                Solids.Beam(Get(two * 1.02f, from), Get(one * 1.02f, to), 2, 2, new Color(58, 56, 56), Plain(0.5f, 0.3f));
            }
        }

        Solids.Flat([.. corners.Select(corner => center + (corner * high))], height, black, Plain());
        foreach (var side in new[] { -12, 12 })
        {
            Solids.Beam(At(center + new Vector2(0, side), height), At(center + new Vector2(0, side), height + 60), 3.4f, 3.4f, new Color(190, 188, 184), Plain());
            Solids.Beam(At(center + new Vector2(0, side), height + 60), At(center + new Vector2(0, side), height + 112), 1.4f, 1.4f, new Color(150, 80, 70), Plain());
        }

        Vector3 Get(Vector2 corner, float at)
        {
            return At(center + (corner * Vector2.Lerp(low, high, at / height)), at);
        }
    }

    /// <summary>
    /// Fills the land around the map with plain blocks, so that no street ends in an empty field.
    /// </summary>
    private void AddSuburbs()
    {
        // leaves the places of the real towers around the map free
        Vector2[][] towers = [.. _map.Buildings.Select(building => building.Outline).Where(outline => !IsInside(outline[0], -60))];
        for (var x = -2500; x < 1000; x += 95)
        {
            for (var y = -3000; y < 2900; y += 110)
            {
                var isOnMap = x is > -1290 and < 1600 && y is > -1540 and < 1440;
                var isLake = x > (y < 0 ? 760 : 420);
                var isHancock = Vector2.Distance(new(x, y), new(340, -2204)) < 130;
                if (isOnMap || isLake || isHancock)
                {
                    continue;
                }

                // is lower far from the center, but stays high along the lake in the north
                var closeness = MathHelper.Clamp(1.2f - (new Vector2(MathF.Max(0, -900 - x), MathF.Max(0, MathF.Abs(y) - 1500)).Length() / 1500), 0.1f, 1);
                var isTower = _random.NextSingle() < 0.24f * closeness;
                var height = isTower ? 60 + (_random.NextSingle() * 130 * closeness) : 9 + (_random.NextSingle() * 26 * closeness);
                var size = new Vector2(24 + (_random.NextSingle() * 14), isTower ? 24 : 32 + (_random.NextSingle() * 14)) * (isTower ? 0.6f : 1);
                // moves the row at the north edge back, because Ohio Street passes there
                var center = new Vector2(x + 47, y + (y == -1570 ? -7 : 55));
                if (towers.Any(tower => tower.Any(corner => MathF.Abs(corner.X - center.X) < size.X + 6 && MathF.Abs(corner.Y - center.Y) < size.Y + 6) || Polygon.Contains(tower, center)))
                {
                    continue;
                }

                Vector2[] outline = [center - size, center + new Vector2(size.X, -size.Y), center + size, center + new Vector2(-size.X, size.Y)];
                AddBlock(outline, 0, height, Facades.Choose(new Building(null, height, 0, null, null, outline), _random), _random);
                if (outline.Any(corner => IsInside(corner, 5)))
                {
                    Obstacles.AddRing(outline);
                }
            }
        }
    }

    private void AddRailway()
    {
        var rust = new Color(86, 66, 54);
        foreach (var rail in _map.Rails.Where(rail => rail.Length > 1))
        {
            var points = Lines.Resample(rail, 1, false);
            for (var i = 0; i < points.Count - 1; i++)
            {
                var way = Vector2.Normalize(points[i + 1] - points[i]);
                var side = new Vector2(-way.Y, way.X);
                // leaves a gap between the sleepers, through which the light falls on the street
                var (a, b) = (points[i], points[i] + (way * 0.42f));
                foreach (var height in new[] { DeckHeight, DeckHeight - 0.18f })
                {
                    Solids.Quad(
                        At(a - (side * 1.5f), height), At(a + (side * 1.5f), height), At(b + (side * 1.5f), height), At(b - (side * 1.5f), height),
                        height == DeckHeight ? Vector3.Up : Vector3.Down, new Color(84, 74, 66), Plain());
                }
            }

            var line = Lines.Resample(rail, 6, false);
            for (var i = 0; i < line.Count - 1; i++)
            {
                var way = Vector2.Normalize(line[i + 1] - line[i]);
                var side = new Vector2(-way.Y, way.X);
                foreach (var x in new[] { -0.95f, 0.95f })
                {
                    // ends inside the sleepers, because two faces at one height flicker
                    Solids.Beam(At(line[i] + (side * x), DeckHeight - 0.08f), At(line[i + 1] + (side * x), DeckHeight - 0.08f), 0.32f, 1.1f, s_steel, Plain(0.7f));
                    Solids.Beam(At(line[i] + (side * x * 0.76f), DeckHeight + 0.16f), At(line[i + 1] + (side * x * 0.76f), DeckHeight + 0.16f), 0.09f, 0.2f, rust, Plain(0.4f, 0.8f));
                }
            }
        }

        foreach (var row in s_railway)
        {
            var points = Lines.Resample(row, 14, false);
            for (var i = 0; i < points.Count; i++)
            {
                var way = Vector2.Normalize(points[Math.Min(i + 1, points.Count - 1)] - points[Math.Max(i - 1, 0)]);
                var side = new Vector2(-way.Y, way.X) * ColumnSide;
                if (_circuit.GetExcess(points[i] + side) < 0.7f || _circuit.GetExcess(points[i] - side) < 0.7f)
                {
                    continue;
                }

                Solids.Beam(At(points[i] - side, DeckHeight - 1.15f), At(points[i] + side, DeckHeight - 1.15f), 0.5f, 0.75f, s_steel, Plain(0.7f));
                foreach (var foot in new[] { points[i] - side, points[i] + side })
                {
                    Solids.Beam(At(foot), At(foot, DeckHeight - 1.15f), 0.42f, 0.42f, s_steel, Plain(0.7f));
                    Solids.Beam(At(foot), At(foot, 0.7f), 0.8f, 0.8f, s_concrete, Plain());
                    Obstacles.AddPost(foot, 0.45f);
                    var inner = Vector2.Lerp(foot, points[i], 0.2f);
                    Solids.Beam(At(foot, DeckHeight - 2.9f), At(inner, DeckHeight - 1.7f), 0.3f, 0.3f, s_steel, Plain(0.7f));
                }
            }
        }
    }

    private void AddBridges()
    {
        foreach (var street in _map.Streets.Where(street => street.IsBridge))
        {
            var points = Lines.Resample(street.Points, 4, false);
            if (!points.Any(point => Water.Any(ring => Polygon.Contains(ring, point))))
            {
                continue;
            }

            Decks.Ribbon(street.Points, _ => street.Width / 2, 0.02f, Color.White, new Vector4(street.Width / 2, 0, 0, 0));
            for (var i = 0; i < points.Count - 1; i++)
            {
                var way = Vector2.Normalize(points[i + 1] - points[i]);
                var side = new Vector2(-way.Y, way.X) * ((street.Width / 2) + 0.4f);
                // makes the beams higher near the banks, as those of the bridges that open
                var (depth, next) = (GetDepth(i), GetDepth(i + 1));
                foreach (var edge in new[] { -side, side })
                {
                    var outside = At(Vector2.Normalize(edge));
                    Solids.Quad(
                        At(points[i] + edge, 0.1f), At(points[i + 1] + edge, 0.1f), At(points[i + 1] + edge, -next), At(points[i] + edge, -depth), outside, s_bridge, Plain(0.6f));
                }

                Solids.Quad(
                    At(points[i] - side, -0.6f), At(points[i] + side, -0.6f), At(points[i + 1] + side, -0.6f), At(points[i + 1] - side, -0.6f), Vector3.Down, s_bridge, Plain());
            }

            float GetDepth(int index)
            {
                var middle = MathF.Abs((index / (points.Count - 1f)) - 0.5f) * 2;
                return 1.2f + (2.4f * middle * middle);
            }
        }

        var quay = new Color(128, 124, 116);
        foreach (var ring in Water)
        {
            // follows the height of the ground in short pieces, because a road comes down to a bridge
            var bank = ring.SelectMany((from, i) => Enumerable.Range(0, GetCount(from, ring[(i + 1) % ring.Length])).Select(j => Vector2.Lerp(from, ring[(i + 1) % ring.Length], (float)j / GetCount(from, ring[(i + 1) % ring.Length])))).ToArray();
            for (var i = 0; i < bank.Length; i++)
            {
                var (a, b) = (bank[i], bank[(i + 1) % bank.Length]);
                var top = Pavement.GetHeight((a + b) / 2);
                Solids.Quad(At(a, top), At(b, top), At(b, WaterLevel - 1), At(a, WaterLevel - 1), At(new Vector2(a.Y - b.Y, b.X - a.X), 0.001f), quay, Plain());
            }
        }
    }

    /// <summary>
    /// Adds the concrete walls of the race. In the corners they have the blue and the white of the flag of the city.
    /// </summary>
    private void AddWalls()
    {
        var (blue, white) = (s_blue, s_white);
        for (var i = 0; i < _circuit.Count; i++)
        {
            var turn = MathF.Abs(Vector2.Dot(_circuit.GetForward(i + 4), _circuit.GetRight(i - 4)));
            var color = turn > 0.2f ? (i / 2 % 2 == 0 ? blue : white) : Color.Lerp(s_concrete, new Color(120, 117, 110), _random.NextSingle());
            var concrete = Barriers;
            foreach (var side in new[] { -1, 1 })
            {
                var (a, b) = (GetEdge(i, 0), GetEdge(i + 1, 0));
                var (farA, farB) = (GetEdge(i, 0.45f), GetEdge(i + 1, 0.45f));
                var inside = At(_circuit.GetRight(i) * -side);
                // gives the wall the wide foot of a real one, which sends a wheel back to the road
                var (kneeA, kneeB) = (GetEdge(i, 0.14f), GetEdge(i + 1, 0.14f));
                concrete.Quad(At(a), At(b), At(kneeB, 0.33f), At(kneeA, 0.33f), Vector3.Normalize(inside + new Vector3(0, 0.29f, 0)), color, Plain(), new(i * 3, 0), new((i * 3) + 3, 0.33f));
                concrete.Quad(At(kneeA, 0.33f), At(kneeB, 0.33f), At(kneeB, 1), At(kneeA, 1), inside, color, Plain(), new(i * 3, 0.33f), new((i * 3) + 3, 1));
                // shows the joint between two blocks
                var joint = _circuit.GetForward(i) * 0.03f;
                var near = At(_circuit.GetRight(i) * -side * 0.004f);
                BarrierParts.Quad(At(kneeA, 0.33f) + near, At(kneeA + joint, 0.33f) + near, At(kneeA + joint, 1) + near, At(kneeA, 1) + near, inside, new Color(48, 47, 45), Plain());
                var (wireA, wireB) = (GetEdge(i, 0.27f), GetEdge(i + 1, 0.27f));
                Fences.Quad(At(wireA, 1), At(wireB, 1), At(wireB, 3.3f), At(wireA, 3.3f), inside, new Color(128, 130, 132), Vector4.Zero, new(i * 3, 1), new((i * 3) + 3, 3.3f));
                concrete.Quad(At(farA), At(farB), At(farB, 1), At(farA, 1), -inside, color, Plain(), new(i * 3, 0), new((i * 3) + 3, 1));
                BarrierParts.Quad(At(kneeA, 1), At(farA, 1), At(farB, 1), At(kneeB, 1), Vector3.Up, color, Plain(0.75f));
                if (i % 2 == 0)
                {
                    var foot = GetEdge(i, 0.24f);
                    BarrierParts.Beam(At(foot, 1), At(foot, 3.4f), 0.07f, 0.07f, new Color(92, 94, 96), Plain(0.4f, 0.6f));
                }

                Vector2 GetEdge(int index, float more)
                {
                    return _circuit.GetCenter(index) + (_circuit.GetRight(index) * side * (_circuit.GetHalfWidth(index) + more));
                }
            }
        }
    }

    public bool IsOnTrack(Vector2 place)
    {
        return _circuit.GetExcess(place) < 2;
    }

    private void AddLamps()
    {
        for (var i = 0; i < _circuit.Count; i += 6)
        {
            // needs none under the railway
            if (_circuit.GetStreet(i) == "Van Buren Street")
            {
                continue;
            }

            var side = i % 12 == 0 ? 1 : -1;
            var right = _circuit.GetRight(i) * side;
            var foot = _circuit.GetCenter(i) + (right * (_circuit.GetHalfWidth(i) + 1.9f));
            if (!IsFree(foot, 0.5f))
            {
                continue;
            }

            AddStreetLamp(foot, right, 1.12f);
            if (s_avenues.Contains(_circuit.GetStreet(i)))
            {
                AddBanner(foot, right);
            }
        }
    }

    /// <summary>
    /// Hangs the flag of the city on a lamp post, across the road so that a driver sees it.
    /// </summary>
    private void AddBanner(Vector2 foot, Vector2 right)
    {
        var forward = new Vector2(-right.Y, right.X);
        var (near, far) = (foot + (right * 0.2f), foot + (right * 1.05f));
        Solids.Beam(At(foot, 7.05f), At(far, 7.05f), 0.05f, 0.05f, s_pole, Plain(0.5f, 0.3f));
        Solids.Beam(At(foot, 4.95f), At(far, 4.95f), 0.05f, 0.05f, s_pole, Plain(0.5f, 0.3f));
        foreach (var (low, high, color) in new[] { (5f, 5.35f, s_white), (5.35f, 5.7f, s_blue), (5.7f, 6.3f, s_white), (6.3f, 6.65f, s_blue), (6.65f, 7f, s_white) })
        {
            Solids.Quad(At(near, low), At(far, low), At(far, high), At(near, high), At(forward), color, Plain(0.9f));
        }

        foreach (var side in new[] { -0.02f, 0.02f })
        {
            AddStar(At(((near + far) / 2) + (forward * side), 6), right, 0.2f);
        }
    }

    /// <summary>
    /// Draws a red star of the flag, with six points from three crossed diamonds.
    /// </summary>
    private void AddStar(Vector3 middle, Vector2 right, float size)
    {
        for (var point = 0; point < 3; point++)
        {
            var angle = point * MathHelper.Pi / 3;
            var (along, across) = (GetPoint(angle, size), GetPoint(angle + MathHelper.PiOver2, size * 0.31f));
            Solids.Quad(middle - along, middle + across, middle + along, middle - across, At(new Vector2(-right.Y, right.X)), new Color(176, 44, 48), Plain(0.6f));
        }

        Vector3 GetPoint(float angle, float length)
        {
            return At(right * MathF.Sin(angle) * length, MathF.Cos(angle) * length);
        }
    }

    /// <summary>
    /// Parks cars behind the walls of the avenue, and a police car at each crossing.
    /// </summary>
    private void AddParkedCars(string folder)
    {
        string[] files = ["canyon_75_taxi", "exterminator_00", "kiri_94_racemod", "exterminator_00_interceptor"];
        var models = files.Select(file => Garage.Load(folder, file)).ToArray();
        Vector3[] paints = [new(0.02f, 0.02f, 0.022f), new(0.35f, 0.35f, 0.34f), new(0.03f, 0.05f, 0.08f), new(0.16f, 0.02f, 0.02f), new(0.12f, 0.13f, 0.13f)];
        var crossings = FindCrossings();
        foreach (var (index, _) in crossings)
        {
            Park(3, index, 1, 4.5f, 0.5f);
        }

        foreach (var index in _avenue.Where(index => index % 5 == 0 && crossings.TrueForAll(crossing => Math.Abs(crossing.Index - index) > 6)))
        {
            if (_random.NextSingle() < 0.45f)
            {
                Park(_random.NextSingle() < 0.45f ? 0 : _random.Next(1, 3), index, index % 2 == 0 ? 1 : -1, 3.4f, 0);
            }
        }

        void Park(int model, int index, int side, float gap, float turn)
        {
            var place = _circuit.GetCenter(index) + (_circuit.GetRight(index) * side * (_circuit.GetHalfWidth(index) + gap));
            if (IsFree(place, 2))
            {
                var heading = Car.GetHeading(_circuit.GetForward(index)) + turn;
                foreach (var offset in new[] { -Contact.CircleOffset, Contact.CircleOffset })
                {
                    Obstacles.AddPost(place + (Car.GetForward(heading) * offset), 0.9f);
                }

                Props.AddCar(files[model], models[model], place, Pavement.GetHeight(place), heading, paints[_random.Next(paints.Length)]);
            }
        }
    }

    /// <summary>
    /// Finds where the streets cross the avenue: the place on the lap, and half of the width of the street.
    /// </summary>
    private List<(int Index, float Half)> FindCrossings()
    {
        var found = new List<(int Index, float Half)>();
        for (var i = 0; i < _circuit.Count; i++)
        {
            // skips the second half of a street with two ways
            if (!s_avenues.Contains(_circuit.GetStreet(i)) || (found.Count > 0 && i - found[^1].Index < 14))
            {
                continue;
            }

            var (a, b) = (_circuit.GetCenter(i), _circuit.GetCenter(i + 1));
            var way = b - a;
            foreach (var street in _map.Streets.Where(street => street.Width > 7 && street.Name is not null && !street.IsBridge))
            {
                for (var j = 0; j < street.Points.Length - 1; j++)
                {
                    var (from, line) = (street.Points[j], street.Points[j + 1] - street.Points[j]);
                    var turn = (way.X * line.Y) - (way.Y * line.X);
                    if (MathF.Abs(turn) < 0.8f * way.Length() * line.Length() || turn == 0)
                    {
                        continue;
                    }

                    var gap = from - a;
                    var (onWay, onLine) = (((gap.X * line.Y) - (gap.Y * line.X)) / turn, ((gap.X * way.Y) - (gap.Y * way.X)) / turn);
                    if (onWay is >= 0 and < 1 && onLine is >= 0 and <= 1)
                    {
                        found.Add((i, street.Width / 2));
                        j = street.Points.Length;
                    }
                }

                if (found.Count > 0 && found[^1].Index == i)
                {
                    break;
                }
            }
        }

        return found;
    }

    /// <summary>
    /// Adds the traffic lights of the avenue. They stay green in a race, because the street is closed.
    /// </summary>
    private void AddCrossings()
    {
        foreach (var (index, half) in FindCrossings())
        {
            var place = index + (int)((half + 5) / 3);
            var (forward, right) = (_circuit.GetForward(place), _circuit.GetRight(place));
            AddSignal(_circuit.GetCenter(place) + (right * (_circuit.GetHalfWidth(place) + 1.5f)), forward, _circuit.GetCenter(index), 8.2f, true);
        }
    }

    /// <summary>
    /// Adds traffic lights to the other crossings, behind them as in most cities of the country.
    /// </summary>
    private void AddSignals()
    {
        foreach (var group in OpenStreets.Ways.Where(way => way.Street.Width > 7 && OpenStreets.FindJunction(way) is not null)
                     .GroupBy(way => (Junction: OpenStreets.FindJunction(way)!, X: MathF.Round(way.EndDirection.X), Y: MathF.Round(way.EndDirection.Y))))
        {
            var way = group.MaxBy(way => way.Street.Width)!;
            var (forward, center) = (way.EndDirection, group.Key.Junction.Center);
            if (Signals.Exists(signal => Vector2.Distance(signal.Crossing, center) < 30 && Vector2.Dot(signal.Direction, forward) > 0.8f))
            {
                continue;
            }

            var right = new Vector2(-forward.Y, forward.X);
            var end = way.Points[^1] + (forward * (MathF.Max(0, Vector2.Dot(center - way.Points[^1], forward)) + group.Key.Junction.Radius));
            var feet = new[] { 1.5f, 5, -1 }.SelectMany(far => new[] { 1.4f, 2.6f }.Select(aside => end + (forward * far) + (right * ((way.Street.Width / 2) + aside))));
            foreach (var foot in feet.Where(foot => IsInside(foot, 0) && !IsOnRoad(foot, 0.5f) && IsFree(foot, 1.5f) && Obstacles.FindWayBack(foot, 0.5f) is null).Take(1))
            {
                AddSignal(foot, forward, center, 4.6f, false);
                // names the street that crosses, and not the one on which the driver already is
                if (_signs is not null && FindCrossName(way.Street.Name, forward, center, group.Key.Junction.Radius) is { } name)
                {
                    var text = Signs.Simplify(Signs.Shorten(name));
                    var size = MathF.Min(0.34f, 0.34f * 3.3f / Signs.Measure(text, 0.34f));
                    _signs.Add(text, At(foot - (right * 2.45f) - (forward * 0.2f), 6.45f), right, size, new Color(22, 92, 62), new Color(236, 238, 234), 0.1f);
                }
            }
        }
    }

    /// <summary>
    /// Finds the name of the widest other street at a crossing.
    /// </summary>
    private string? FindCrossName(string? own, Vector2 forward, Vector2 center, float radius)
    {
        return _map.Streets.Where(street => street.Name is not null && !Signs.IsSameStreet(street.Name, own) && street.Width > 5
                && street.Points.Zip(street.Points.Skip(1)).Any(line => line.First != line.Second
                    // looks at the direction too, because a piece of the own street may have no name
                    && MathF.Abs(Vector2.Dot(Vector2.Normalize(line.Second - line.First), forward)) < 0.75f && Vector2.Distance(Vector2.Lerp(line.First, line.Second, RoutePlanner.GetShare(line.First, line.Second, center)), center) < radius + 2))
            .MaxBy(street => street.Width)?.Name;
    }

    /// <param name="reach">How far the arm goes over the road.</param>
    private void AddSignal(Vector2 foot, Vector2 forward, Vector2 crossing, float reach, bool isOnTrack)
    {
        var yellow = new Color(196, 156, 52);
        var right = new Vector2(-forward.Y, forward.X);
        Obstacles.AddPost(foot, 0.2f);
        Solids.Beam(At(foot), At(foot, 7), 0.26f, 0.26f, s_pole, Plain(0.5f, 0.3f));
        Solids.Beam(At(foot, 6.7f), At(foot - (right * (reach + 0.3f)), 7), 0.16f, 0.16f, s_pole, Plain(0.5f, 0.3f));
        foreach (var aside in reach > 6 ? new[] { 0.35f, 4.5f, reach } : [0.35f, reach])
        {
            var head = foot - (right * aside) - (forward * 0.25f);
            var top = aside < 1 ? 4.6f : 6.95f;
            var lens = At(head - (forward * 0.17f), top - 0.2f);
            Scenery.Add(ThingKind.Signal, lens, -forward, solids =>
            {
                solids.Beam(lens - At(right * 0.2f, -0.2f) + At(forward * 0.17f), lens + At(right * 0.2f, 0.2f) + At(forward * 0.17f), 0.3f, 1.15f, yellow, Plain(0.5f));
                foreach (var (drop, color) in new[] { (0, new Color(52, 16, 14)), (0.37f, new Color(56, 42, 14)), (0.74f, new Color(14, 44, 30)) })
                {
                    AddDisc(solids, lens - new Vector3(0, drop, 0), 0.14f, color);
                }
            });

            Signals.Add(new Signal(lens, forward, crossing, isOnTrack));
        }

        void AddDisc(MeshBuilder solids, Vector3 middle, float radius, Color color)
        {
            for (var i = 0; i < 5; i++)
            {
                var (a, b, c, d) = (Get(i), Get(i + 1), Get(i + 1 + 5), Get(i + 5));
                solids.Quad(a, b, c, d, At(-forward), color, Plain(0.4f));
            }

            Vector3 Get(int point)
            {
                return middle + At(right * MathF.Sin(point * MathHelper.Pi / 5) * radius, MathF.Cos(point * MathHelper.Pi / 5) * radius);
            }
        }
    }

    /// <summary>
    /// Parks cars along the kerbs of the wide streets with one way. The traffic keeps out of that lane.
    /// </summary>
    private void ParkAlongStreets()
    {
        // takes numbers of its own, so that the rest of the city does not change with the cars
        var random = new Random(11);
        VehicleKind[] kinds = [
            VehicleKind.Coupe, VehicleKind.Sedan, VehicleKind.Muscle, VehicleKind.Hatchback, VehicleKind.Mini, VehicleKind.Taxi, VehicleKind.FamilyVan, VehicleKind.Truck, VehicleKind.Van,
            VehicleKind.Saloon, VehicleKind.Saloon, VehicleKind.Estate, VehicleKind.Limousine, VehicleKind.BigCoupe, VehicleKind.Pickup
        ];
        foreach (var way in new StreetGraph(_map.Streets, _ => true).Ways.Where(way => way.Street is { IsOneWay: true, IsBridge: false, Name: not null } && way is { Lanes: 3 or 4, Length: > 45 }))
        {
            var side = random.Next(3) - 1;
            if (side == 0 || way.Street.Name!.Contains("Lake Shore", StringComparison.Ordinal))
            {
                continue;
            }

            var offset = way.GetOffset(side < 0 ? 0 : way.Lanes - 1) + (side * 0.45f);
            for (var along = 18f; along < way.Length - 16; along += 6.8f)
            {
                var (place, next) = (way.GetPlace(along, offset), way.GetPlace(along + 1, offset));
                if (random.NextSingle() > 0.7f || !IsInside(place, 0) || _circuit.GetExcess(place) < 4 || Obstacles.FindWayBack(place, 1.6f) is not null)
                {
                    continue;
                }

                var forward = Vector2.Normalize(next - place);
                var kind = kinds[random.Next(kinds.Length)];
                Parked.Add(new ParkedCar(kind, random.Next(1000), place, Car.GetHeading(forward), 0));
                foreach (var part in new[] { -kind.Reach, 0, kind.Reach })
                {
                    Obstacles.AddPost(place + (forward * part), 0.9f);
                }
            }
        }
    }

    /// <summary>
    /// Adds the parking lots of the map, and makes others of the empty places outside the center.
    /// </summary>
    private void AddLots()
    {
        // takes numbers of its own, so that the rest of the city stays as it is
        var random = new Random(23);
        const float row = 17;
        foreach (var lot in _map.Lots.Where(lot => IsInside(lot[0], 0)))
        {
            Lots.Flat(lot, 0, Color.White, Vector4.Zero);
            // leaves the lines and the cars out of a lot that is no rectangle, or too narrow to turn in
            if (BuildingKit.FindBox(lot) is { } box && MathF.Min(box.Size.X, box.Size.Y) > 12)
            {
                var isLong = box.Size.X >= box.Size.Y;
                AddStalls(box.Center, isLong ? box.Along : box.Across, isLong ? box.Across : box.Along, isLong ? box.Size : new(box.Size.Y, box.Size.X), row, random);
            }
        }

        var roads = _map.Streets.SelectMany(street => Lines.Resample(street.Points, 6, false).Select(point => (point, (street.Width / 2) + 5)))
            .Concat(Enumerable.Range(0, _circuit.Count).Select(i => (_circuit.GetCenter(i), _circuit.GetHalfWidth(i) + 6)))
            .Concat(_map.Rails.SelectMany(rail => Lines.Resample(rail, 6, false)).Select(point => (point, 9f)))
            .Concat(_map.Trees.Select(tree => (tree, 2f)))
            .Concat(Tour.Chicago.Select(sight => (sight.Place, sight.Radius)));
        var taken = _map.Buildings.Select(building => building.Outline).Concat(_map.Parks).Concat(_map.Lots).Concat(Water);
        foreach (var (low, high) in EmptyLots.Find(Border.Low, Border.High, taken, roads, new(24, row), new(66, 3 * row)))
        {
            var middle = (low + high) / 2;
            var isInLoop = middle.X > s_loop.Low.X && middle.X < s_loop.High.X && middle.Y > s_loop.Low.Y && middle.Y < s_loop.High.Y;
            // leaves the shore and the museums alone, where no lot belongs
            if (isInLoop || middle.X > 236)
            {
                continue;
            }

            Lots.Quad(At(low), At(new Vector2(high.X, low.Y)), At(high), At(new Vector2(low.X, high.Y)), Vector3.Up, Color.White, Vector4.Zero);
            AddStalls(middle, Vector2.UnitX, Vector2.UnitY, high - low, row, random);
        }
    }

    /// <summary>
    /// Paints the lines of a parking lot, and parks cars on some of its places.
    /// </summary>
    /// <param name="along">The way along the rows.</param>
    /// <param name="row">The width of a row, with the way between its two lines of cars.</param>
    private void AddStalls(Vector2 middle, Vector2 along, Vector2 across, Vector2 size, float row, Random random)
    {
        VehicleKind[] kinds = [
            VehicleKind.Coupe, VehicleKind.Sedan, VehicleKind.Hatchback, VehicleKind.Mini, VehicleKind.FamilyVan, VehicleKind.Truck, VehicleKind.Saloon, VehicleKind.Saloon, VehicleKind.Estate, VehicleKind.BigCoupe, VehicleKind.Pickup
        ];
        const float stall = 2.7f;
        const float depth = 5.2f;
        var paint = new Vector4(0, 3, 0, 0);
        var rows = Math.Max(1, (int)(size.Y / row));
        // brings the two lines of a single row closer in a narrow lot
        row = MathF.Min(row, size.Y);
        var count = (int)((size.X - 2) / stall);
        var left = -count * stall / 2;
        for (var i = 0; i < rows; i++)
        {
            var top = (i - (rows / 2f)) * row;
            foreach (var side in row < (2 * depth) + 4 ? new[] { 1 } : [1, -1])
            {
                var wall = side > 0 ? top : top + row;
                for (var j = 0; j <= count; j++)
                {
                    var x = left + (j * stall);
                    Lots.Quad(Get(x - 0.06f, wall), Get(x + 0.06f, wall), Get(x + 0.06f, wall + (side * depth)), Get(x - 0.06f, wall + (side * depth)), Vector3.Up, Color.White, paint);
                    // draws the numbers first, so that a place that is not free changes nothing after it
                    var (chance, kind, look, turn) = (random.NextSingle(), kinds[random.Next(kinds.Length)], random.Next(1000), random.NextSingle());
                    var place = GetPlace(x + (stall / 2), wall + (side * (0.35f + kind.HalfLength)));
                    if (j == count || chance > 0.58f || IsOnRoad(place, 1.5f) || Obstacles.FindWayBack(place, 1.2f) is not null || !IsFree(place, 3))
                    {
                        continue;
                    }

                    var forward = across * (turn < 0.8f ? -side : side);
                    Parked.Add(new ParkedCar(kind, look, place, Car.GetHeading(forward), Pavement.Height));
                    foreach (var part in new[] { -kind.Reach, 0, kind.Reach })
                    {
                        Obstacles.AddPost(place + (forward * part), 0.9f);
                    }
                }
            }

            // puts a container for waste at the end of the row, out of the way of the cars
            var corner = GetPlace((size.X / 2) - 1.3f, top + 1);
            if (Obstacles.FindWayBack(corner, 1.5f) is null && IsFree(corner, 3) && !IsOnRoad(corner, 1.5f))
            {
                StreetFurniture.AddDumpster(Scenery, Obstacles, corner, across, Pavement.Height);
            }

            // lights each row from its middle, between the noses of the cars
            var foot = GetPlace(0, top);
            if (Obstacles.FindWayBack(foot, 0.2f) is null && IsFree(foot, 3) && !IsOnRoad(foot, 0.6f) && !HasNear(_lamps, foot, 20))
            {
                Obstacles.AddPost(foot, 0.2f);
                Solids.Beam(At(foot), At(foot, 0.8f), 0.5f, 0.5f, s_concrete, Plain());
                Solids.Beam(At(foot), At(foot, 7.6f), 0.18f, 0.18f, s_pole, Plain(0.5f, 0.3f));
                Solids.Beam(At(foot - across, 7.7f), At(foot + across, 7.7f), 0.34f, 0.12f, new Color(196, 190, 170), Plain(0.4f, 0, 0.35f));
                Lamps.Add(foot);
            }
        }

        Vector2 GetPlace(float x, float y)
        {
            return middle + (along * x) + (across * y);
        }

        Vector3 Get(float x, float y)
        {
            return At(GetPlace(x, y));
        }
    }

    /// <summary>
    /// Paints the crossings for people at the other traffic lights, and the line where the cars stop.
    /// </summary>
    private void AddStreetCrossings()
    {
        var paint = new Vector4(9, 3, 0, 0);
        // keeps away from the crossings of the avenue, which have their own paint
        var done = FindCrossings().Select(crossing => _circuit.GetCenter(crossing.Index)).ToList();
        var own = done.Count;
        var junctions = OpenStreets.Junctions.ToArray();
        var lines = _map.Streets.SelectMany(street => street.Points.Zip(street.Points.Skip(1)).Where(line => line.First != line.Second).Select(line => (From: line.First, To: line.Second, Room: (street.Width / 2) + 1.2f))).ToArray();
        foreach (var way in OpenStreets.Ways.Where(way => way.Street is { Width: > 7, IsBridge: false } && way.Length > 30))
        {
            foreach (var (node, forward, isEnd) in new[] { (way.Points[^1], way.EndDirection, true), (way.Points[0], -way.StartDirection, false) })
            {
                var junction = junctions.Where(junction => Vector2.Distance(junction.Center, node) < junction.Radius + 1).MinBy(junction => Vector2.Distance(junction.Center, node));
                if (junction is null)
                {
                    continue;
                }

                // goes back from the crossing until no other road is under the paint
                var right = new Vector2(-forward.Y, forward.X);
                var half = (way.Street.Width / 2) - 0.4f;
                var near = lines.Where(line => MathF.Abs(Vector2.Dot(Vector2.Normalize(line.To - line.From), forward)) < 0.8f && GetDistance(line.From, line.To, node) < 50).ToArray();
                var back = Enumerable.Range(4, 24).Select(i => node - (forward * i)).FirstOrDefault(place => !near.Any(line => GetDistance(line.From, line.To, place) < line.Room || GetDistance(line.From, line.To, place - (forward * 3)) < line.Room));
                if (back == default || done.Index().Any(other => Vector2.Distance(other.Item, back) < (other.Index < own ? 24 : 6)))
                {
                    continue;
                }

                done.Add(back);
                // takes the layer that is seen there, and hides the lines of the lanes under the stripes
                var ground = _circuit.GetExcess(back) < 3 ? Track : Roads;
                var (corner, wide) = (back + (forward * 0.4f) - (right * half), right * half * 2);
                ground.Quad(
                    At(corner), At(corner + wide), At(corner + wide - (forward * 5.4f)), At(corner - (forward * 5.4f)), Vector3.Up, Color.White, new Vector4(half, 0, 0, 0), new Vector2(half, 0), new Vector2(half, 0));
                for (var x = -half; x < half - 0.5f; x += 1.2f)
                {
                    Add(ground, back + (right * x), right * 0.6f, -forward * 3);
                }

                if (isEnd)
                {
                    var middle = way.Street.IsOneWay ? -half : 0.3f;
                    Add(ground, back - (forward * 4.4f) + (right * middle), right * (half - middle), -forward * 0.5f);
                }
            }
        }

        static float GetDistance(Vector2 from, Vector2 to, Vector2 place)
        {
            return Vector2.Distance(Vector2.Lerp(from, to, RoutePlanner.GetShare(from, to, place)), place);
        }

        void Add(MeshBuilder ground, Vector2 corner, Vector2 across, Vector2 along)
        {
            ground.Quad(At(corner), At(corner + across), At(corner + across + along), At(corner + along), Vector3.Up, Color.White, paint);
        }
    }

    private void AddCrossingPaint()
    {
        var paint = new Vector4(9, 3, 0, 0);
        foreach (var (index, half) in FindCrossings())
        {
            var (center, forward, right) = (_circuit.GetCenter(index), _circuit.GetForward(index), _circuit.GetRight(index));
            var wide = _circuit.GetHalfWidth(index) - 0.4f;
            foreach (var side in new[] { -1, 1 })
            {
                var start = center + (forward * side * (half + 1.5f));
                for (var x = -wide; x < wide - 0.6f; x += 1.25f)
                {
                    Add(start + (right * x), right * 0.6f, forward * side * 3);
                }
            }

            // stops the cars before the first crossing
            Add(center - (forward * (half + 6)) - (right * wide), right * wide * 2, forward * 0.5f);
        }

        void Add(Vector2 corner, Vector2 across, Vector2 along)
        {
            Track.Quad(At(corner), At(corner + across), At(corner + across + along), At(corner + along), Vector3.Up, Color.White, paint);
        }
    }

    /// <summary>
    /// Hangs awnings over some of the shops of a wall.
    /// </summary>
    /// <param name="bay">The width of a shop window, in meters.</param>
    private void AddAwnings(Vector2 from, Vector2 way, float length, float bay, Random random)
    {
        var color = s_awnings[random.Next(s_awnings.Length)];
        var normal = new Vector2(way.Y, -way.X);
        for (var start = 0f; start + bay < length + 0.1f; start += bay)
        {
            if (random.NextSingle() < 0.4f)
            {
                continue;
            }

            var (a, b) = (from + (way * (start + 0.35f)), from + (way * (start + bay - 0.35f)));
            var (outA, outB) = (a + (normal * 1.35f), b + (normal * 1.35f));
            Solids.Quad(At(a, 4.1f), At(b, 4.1f), At(outB, 3.25f), At(outA, 3.25f), Vector3.Normalize(At(normal * 0.85f, 1.35f)), color, Plain(0.9f));
            Solids.Quad(At(outA, 3.25f), At(outB, 3.25f), At(outB, 2.95f), At(outA, 2.95f), At(normal), Color.Lerp(color, Color.White, 0.25f), Plain(0.9f));
        }
    }

    private void AddStart(Vector2 center, Vector2 forward, float halfWidth)
    {
        var half = halfWidth + 1.1f;
        var right = new Vector2(-forward.Y, forward.X);
        foreach (var side in new[] { -half, half })
        {
            Obstacles.AddPost(center + (right * side), 0.35f);
            Solids.Beam(At(center + (right * side)), At(center + (right * side), 7.4f), 0.5f, 0.5f, new Color(48, 52, 58), Plain(0.5f, 0.4f));
        }

        // paints the flag of the city: two blue bands on white, with four red stars between them
        var back = center - (forward * 0.3f);
        foreach (var (low, high, color) in new[] { (6.05f, 6.45f, 0), (6.45f, 7.15f, 1), (7.15f, 7.55f, 0) })
        {
            Solids.Beam(
                At(center - (right * half), high), At(center + (right * half), high), 0.5f, high - low, color == 0 ? new Color(104, 164, 194) : new Color(196, 196, 192), Plain(0.6f));
        }

        for (var star = -1.5f; star < 2; star++)
        {
            AddStar(At(back + (right * star * 2.2f), 6.8f), right, 0.32f);
        }

        var squares = (int)MathF.Ceiling(halfWidth);
        for (var x = -squares; x < squares; x++)
        {
            for (var row = 0; row < 2; row++)
            {
                var color = (x + row) % 2 == 0 ? new Color(190, 190, 188) : new Color(40, 40, 42);
                var a = center + (right * x) + (forward * row);
                Solids.Quad(At(a, 0.015f), At(a + right, 0.015f), At(a + right + forward, 0.015f), At(a + forward, 0.015f), Vector3.Up, color, Plain(0.8f));
            }
        }
    }

    /// <summary>
    /// Builds the three basins of the Buckingham Fountain, which stands beside Columbus Drive.
    /// </summary>
    private void AddFountain()
    {
        var center = new Vector2(671, 356);
        if (_map.Water.FirstOrDefault(ring => Polygon.Contains(ring, center)) is { } basin && MathF.Abs(Polygon.GetArea(basin)) < 12_000)
        {
            center = new Vector2((basin.Min(point => point.X) + basin.Max(point => point.X)) / 2, (basin.Min(point => point.Y) + basin.Max(point => point.Y)) / 2);
        }

        var marble = new Color(178, 156, 142);
        foreach (var (radius, low, high) in new[] { (42f, 0f, 1f), (15.5f, 1f, 4f), (9f, 4f, 6.2f), (4.5f, 6.2f, 8f) })
        {
            Vector2[] ring = [.. Enumerable.Range(0, 40).Select(i => center + (Car.GetForward(i * MathHelper.TwoPi / 40) * radius))];
            if (low == 0)
            {
                Obstacles.AddRing(ring);
            }

            for (var i = 0; i < ring.Length; i++)
            {
                var (a, b) = (ring[i], ring[(i + 1) % ring.Length]);
                Solids.Quad(At(a, low), At(b, low), At(b, high), At(a, high), At(Vector2.Normalize(a - center)), marble, Plain(0.6f));
            }

            Solids.Flat(ring, high - 0.15f, new Color(70, 104, 112), Plain(0.1f));
        }
    }

    /// <summary>
    /// Builds the Cloud Gate of Millennium Park, which everybody calls the Bean. A car can look under it, but not pass.
    /// </summary>
    private void AddBean()
    {
        var center = s_bean;
        const int rings = 40;
        const int parts = 72;
        for (var i = 0; i < rings; i++)
        {
            for (var j = 0; j < parts; j++)
            {
                var (a, b, c, d) = (Get(i, j), Get(i, j + 1), Get(i + 1, j + 1), Get(i + 1, j));
                var normal = Vector3.Normalize(((a + b + c + d) / 4) - At(center, 5) + new Vector3(0, 0.001f, 0));
                Solids.Quad(a, b, c, d, normal, new Color(206, 210, 214), Plain(0.12f, 1));
            }
        }

        Obstacles.AddRing([.. Enumerable.Range(0, 24).Select(i => center + (Car.GetForward(i * MathHelper.TwoPi / 24) * new Vector2(6.4f, 10)))]);

        // lays a paved place under it, as the real one has
        Solids.Flat([.. Enumerable.Range(0, 40).Select(i => center + (Car.GetForward(i * MathHelper.TwoPi / 40) * new Vector2(17, 21)))], Pavement.Height + 0.02f, new Color(150, 146, 138), Plain(0.8f));

        Vector3 Get(int ring, int part)
        {
            var (down, around) = (ring * MathHelper.Pi / rings, part * MathHelper.TwoPi / parts);
            var side = MathF.Pow(MathF.Sin(down), 0.8f);
            var (x, z) = (MathF.Cos(around) * side * 6.4f, MathF.Sin(around) * side * 10);
            var fall = MathF.Cos(down);
            // stands on its two ends, with an arch between them that is high enough for a person
            var foot = fall < 0 ? 4.6f - (4.6f * MathF.Pow(-fall, 0.45f)) : 4.6f + (5.4f * fall);
            var arch = 3.7f * MathF.Max(0, 1 - (z * z / 30));
            return At(center + new Vector2(x, z), MathF.Max(foot, arch));
        }
    }

    /// <summary>
    /// Puts railings along the water and stops the cars there, but leaves the bridges open.
    /// </summary>
    private void AddBanks()
    {
        var bridges = _map.Streets.Where(street => street.IsBridge)
            .Select(street => (Street: street, Points: Lines.Resample(street.Points, 2, false))).Where(bridge => bridge.Points.Any(IsWater)).ToList();
        // sorts the parts of the bridges by place, because every meter of the banks asks for them
        var decks = bridges.SelectMany(bridge => Enumerable.Range(0, bridge.Points.Count - 1).Select(i => (bridge.Street, From: bridge.Points[i], Way: bridge.Points[i + 1] - bridge.Points[i])))
            .ToLookup(deck => GetKey(deck.From));
        foreach (var ring in Water)
        {
            // keeps every corner, because a bank that is cut short leaves a gap to the water
            var pieces = ring.SelectMany((from, i) =>
            {
                var way = ring[(i + 1) % ring.Length] - from;
                var count = Math.Max(1, (int)MathF.Ceiling(way.Length() / 1.5f));
                return Enumerable.Range(0, count).Select(j => (from + (way * j / count), from + (way * (j + 1) / count)));
            });
            foreach (var (a, b) in pieces.Where(piece => Vector2.DistanceSquared(piece.Item1, piece.Item2) > 0.0001f))
            {
                var middle = (a + b) / 2;
                var side = Vector2.Normalize(new Vector2(a.Y - b.Y, b.X - a.X)) * 0.05f;
                // leaves out the lines inside the water, where the map joins two outlines
                if (!IsInside(middle, 30) || IsWater(middle + side) == IsWater(middle - side) || IsOnBridge(middle, 0, null))
                {
                    continue;
                }

                Obstacles.AddWall(a, b);
                if (_circuit.GetExcess(middle) > 1)
                {
                    Solids.Beam(At(a, 1.05f), At(b, 1.05f), 0.08f, 0.08f, s_pole, Plain(0.5f, 0.3f));
                    Solids.Beam(At(a), At(a, 1.05f), 0.08f, 0.08f, s_pole, Plain(0.5f, 0.3f));
                }
            }
        }

        foreach (var (street, points) in bridges)
        {
            for (var i = 0; i < points.Count - 1; i++)
            {
                var way = Vector2.Normalize(points[i + 1] - points[i]);
                var side = new Vector2(-way.Y, way.X) * ((street.Width / 2) + 0.4f);
                foreach (var edge in new[] { side, -side })
                {
                    var middle = ((points[i] + points[i + 1]) / 2) + edge;
                    // starts on the land, so that no gap stays between the bank and the bridge
                    if ((IsWater(middle) || IsWater(middle + (way * 4)) || IsWater(middle - (way * 4))) && !IsOnBridge(middle, -0.6f, street))
                    {
                        // draws the railing where it stops a car, and nowhere else
                        var (from, to) = (points[i] + edge, points[i + 1] + edge);
                        Obstacles.AddWall(from, to);
                        Solids.Beam(At(from, 1.15f), At(to, 1.15f), 0.16f, 0.16f, s_bridge, Plain(0.6f));
                        Solids.Beam(At(from), At(from, 1.15f), 0.14f, 0.14f, s_bridge, Plain(0.6f));
                    }
                }
            }
        }

        bool IsOnBridge(Vector2 place, float room, Street? except)
        {
            var near = from x in new[] { -1, 0, 1 }
                       from y in new[] { -1, 0, 1 }
                       from deck in decks[GetKey(place) + new Point(x, y)]
                       where deck.Street != except
                       select deck;
            return near.Any(deck =>
            {
                var away = place - deck.From;
                var share = Vector2.Dot(away, deck.Way) / MathF.Max(deck.Way.LengthSquared(), 0.0001f);
                // reaches a little over the joints, where a bend opens the outer side
                return share is > -0.3f and < 1.3f && Vector2.Distance(away, deck.Way * share) < (deck.Street.Width / 2) + 0.4f + room;
            });
        }
    }

    /// <summary>
    /// Closes the streets with concrete where the real houses end.
    /// </summary>
    private void AddBorder()
    {
        var (low, high) = Border;
        var points = Lines.Resample([low, new(high.X, low.Y), high, new(low.X, high.Y)], 6, true);
        for (var i = 0; i < points.Count; i++)
        {
            var (a, b) = (points[i], points[(i + 1) % points.Count]);
            Obstacles.AddWall(a, b);
            if (IsWater((a + b) / 2))
            {
                continue;
            }

            Solids.Beam(At(a, 0.5f), At(b, 0.5f), 0.4f, 1, i % 2 == 0 ? s_blue : s_white, Plain(0.8f));
        }
    }

    /// <summary>
    /// Lights the streets beside the circuit, which look empty without posts.
    /// </summary>
    private void AddStreetLamps()
    {
        foreach (var street in _map.Streets.Where(street => street.Width > 7 && street.Name is not null && !street.IsBridge))
        {
            var points = Lines.Resample(street.Points, 38, false);
            for (var i = 0; i < points.Count - 1; i++)
            {
                var way = Vector2.Normalize(points[i + 1] - points[i]);
                var right = new Vector2(-way.Y, way.X) * (i % 2 == 0 ? 1 : -1);
                var foot = ((points[i] + points[i + 1]) / 2) + (right * ((street.Width / 2) + 1.1f));
                if (!IsInside(foot, 0) || IsOnRoad(foot, 0.6f) || !IsFree(foot, 3) || HasNear(_lamps, foot, 30))
                {
                    continue;
                }

                AddStreetLamp(foot, right);
            }
        }
    }

    /// <param name="right">Points away from the road.</param>
    /// <param name="size">The size against the real lamp, which is eight meters high.</param>
    private void AddStreetLamp(Vector2 foot, Vector2 right, float size = 1)
    {
        Obstacles.AddPost(foot, 0.2f);
        Scenery.Add(ThingKind.Lamp, At(foot), -right, solids =>
        {
            solids.Beam(At(foot), At(foot, 7.8f * size), 0.2f, 0.2f, s_pole, Plain(0.5f, 0.3f));
            solids.Beam(At(foot, 7.85f * size), At(foot - (right * 3.8f * size), 7.95f * size), 0.1f, 0.1f, s_pole, Plain(0.5f, 0.3f));
            solids.Beam(At(foot - (right * 3.7f * size), 7.95f * size), At(foot - (right * 4.5f * size), 7.95f * size), 0.34f, 0.14f, new Color(196, 190, 170), Plain(0.4f, 0, 0.35f));
        }, size);
        Lamps.Add(foot - (right * 4.1f * size));
    }

    /// <summary>
    /// Sets the lamps that the map knows: high ones beside a road, and low ones on the paths of the parks.
    /// </summary>
    private void AddMapLamps()
    {
        foreach (var foot in _map.Lamps.Where(foot => IsInside(foot, 0) && IsFree(foot, 1.5f) && !IsOnRoad(foot, 0.4f) && Obstacles.FindWayBack(foot, 0.4f) is null))
        {
            if (FindRoadBeside(foot, 5) is { } road)
            {
                AddStreetLamp(foot, Vector2.Normalize(foot - road));
                continue;
            }

            Obstacles.AddPost(foot, 0.15f);
            Solids.Beam(At(foot), At(foot, 0.7f), 0.3f, 0.3f, s_pole, Plain(0.5f, 0.3f));
            Solids.Beam(At(foot), At(foot, 3.9f), 0.13f, 0.13f, s_pole, Plain(0.5f, 0.3f));
            Solids.Beam(At(foot, 3.9f), At(foot, 4.4f), 0.34f, 0.34f, new Color(204, 198, 178), Plain(0.4f, 0, 0.35f));
            Solids.Beam(At(foot, 4.4f), At(foot, 4.5f), 0.46f, 0.46f, s_pole, Plain(0.5f, 0.3f));
            Lamps.Add(foot);
        }
    }

    /// <summary>
    /// Sets the benches, bins, boxes for letters and hydrants that the map knows.
    /// </summary>
    private void AddMapFurniture()
    {
        foreach (var (place, room, kind) in _map.Benches.Select(place => (place, 0.9f, 0)).Concat(_map.Bins.Select(place => (place, 0.35f, 1)))
                     .Concat(_map.Mailboxes.Select(place => (place, 0.4f, 2))).Concat(_map.Hydrants.Select(place => (place, 0.2f, 3))))
        {
            if (!IsInside(place, 0) || !IsFree(place, 1.5f) || IsOnRoad(place, 0.3f) || Obstacles.FindWayBack(place, room) is not null)
            {
                continue;
            }

            // stands straight on the grid of the city when no road is near
            var away = FindRoadBeside(place, 20) is { } road ? Vector2.Normalize(place - road) : Vector2.UnitX;
            var way = new Vector2(-away.Y, away.X);
            var ground = Pavement.Height;
            switch (kind)
            {
                case 0:
                    StreetFurniture.AddBench(Scenery, place, way, away, ground);
                    Obstacles.AddPost(place - (way * 0.6f), 0.4f);
                    Obstacles.AddPost(place + (way * 0.6f), 0.4f);
                    continue;
                case 1:
                    StreetFurniture.AddBin(Scenery, place, away, ground);
                    break;
                case 2:
                    StreetFurniture.AddMailbox(Scenery, place, way, away, ground);
                    break;
                default:
                    StreetFurniture.AddHydrant(Scenery, place, away, ground);
                    break;
            }

            Obstacles.AddPost(place, room);
        }
    }

    /// <summary>
    /// Finds the nearest point in the middle of a road, or null when its side is farther than the reach.
    /// </summary>
    private Vector2? FindRoadBeside(Vector2 place, float reach)
    {
        var near = from x in new[] { -2, -1, 0, 1, 2 }
                   from y in new[] { -2, -1, 0, 1, 2 }
                   from road in _roads[GetKey(place) + new Point(x, y)]
                   where Vector2.Distance(road.Point, place) < road.Half + reach && road.Point != place
                   orderby Vector2.Distance(road.Point, place) - road.Half
                   select (Vector2?)road.Point;
        return near.FirstOrDefault();
    }

    private static bool HasNear(ILookup<Point, Vector2> places, Vector2 place, float room)
    {
        var reach = (int)MathF.Ceiling(room / 20);
        for (var x = -reach; x <= reach; x++)
        {
            for (var y = -reach; y <= reach; y++)
            {
                if (places[GetKey(place) + new Point(x, y)].Any(other => Vector2.DistanceSquared(other, place) < room * room))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Adds the plain shape of each road under its lines, with round ends and bends, and the kerbs along what no other road covers.
    /// </summary>
    private void AddFurniture()
    {
        // takes numbers of its own, so that the rest of the city stays as it is
        var random = new Random(17);
        foreach (var street in _map.Streets.Where(street => street.Width > 7 && street.Name is not null && !street.IsBridge && !street.Name.Contains("Lake Shore", StringComparison.Ordinal)))
        {
            StreetFurniture.AddAlong(
                street, Solids, Scenery, Obstacles, (place, room) => IsInside(place, 0) && !IsOnRoad(place, 0.7f) && IsFree(place, 2) && Obstacles.FindWayBack(place, MathF.Min(room, 2)) is null, random);
        }
    }

    private void AddRoadShapes()
    {
        const int sides = 32;
        var stone = new Color(164, 161, 154);
        foreach (var street in _map.Streets)
        {
            var (points, half) = (street.Points, street.Width / 2);
            var style = new Vector4(half, 0, 0, 0);
            for (var i = 0; i < points.Length; i++)
            {
                if (i < points.Length - 1 && points[i] != points[i + 1])
                {
                    var way = Vector2.Normalize(points[i + 1] - points[i]);
                    var side = new Vector2(-way.Y, way.X) * half;
                    Roads.Quad(
                        At(points[i] - side), At(points[i] + side), At(points[i + 1] + side), At(points[i + 1] - side), Vector3.Up, Color.White, style,
                        new Vector2(-half, 0), new Vector2(half, Vector2.Distance(points[i], points[i + 1])));
                    AddKerb(points[i] + side, points[i + 1] + side);
                    AddKerb(points[i + 1] - side, points[i] - side);
                }

                var isBend = i == 0 || i == points.Length - 1
                    || MathF.Abs(MathHelper.WrapAngle(Car.GetHeading(points[i + 1] - points[i]) - Car.GetHeading(points[i] - points[i - 1]))) > 0.03f;
                for (var j = 0; j < sides && isBend; j++)
                {
                    var (a, b) = (GetRound(j), GetRound(j + 1));
                    // gives the same place across the road to every corner, so that the snow gets no tracks here
                    Roads.Quad(At(points[i]), At(a), At(b), At(points[i]), Vector3.Up, Color.White, style, new Vector2(half, 0), new Vector2(half, 0));
                    AddKerb(a, b);
                }

                Vector2 GetRound(int index)
                {
                    // goes around so that the outside is on the right of the way
                    return points[i] + (Car.GetForward(index * MathHelper.TwoPi / sides) * half);
                }
            }
        }

        for (var i = 0; i < _circuit.Count; i++)
        {
            foreach (var side in new[] { -1, 1 })
            {
                var (a, b) = (GetEdge(i), GetEdge(i + 1));
                AddKerb(side > 0 ? a : b, side > 0 ? b : a);

                Vector2 GetEdge(int index)
                {
                    return _circuit.GetCenter(index) + (_circuit.GetRight(index) * side * (_circuit.GetHalfWidth(index) + TrackMargin));
                }
            }
        }

        void AddKerb(Vector2 from, Vector2 to)
        {
            foreach (var (a, b) in Pavement.FindKerbs(from, to))
            {
                if (Vector2.DistanceSquared(a, b) < 0.0004f || IsWater((a + b) / 2))
                {
                    continue;
                }

                var way = Vector2.Normalize(b - a);
                var side = new Vector2(-way.Y, way.X);
                Kerbs.Quad(At(a), At(b), At(b, Pavement.Height), At(a, Pavement.Height), At(-side), stone, Plain(0.8f), default, new Vector2(Vector2.Distance(a, b), Pavement.Height));
                KerbTops.Quad(At(a), At(b), At(b + (side * 0.3f)), At(a + (side * 0.3f)), Vector3.Up, Color.White, Vector4.Zero);
            }
        }
    }

    private static int GetCount(Vector2 from, Vector2 to)
    {
        return Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(from, to) / 2));
    }

    private static bool IsInside(Vector2 place, float room)
    {
        return place.X > Border.Low.X - room && place.X < Border.High.X + room && place.Y > Border.Low.Y - room && place.Y < Border.High.Y + room;
    }

    // counts the outlines, because one inside another is an island
    private bool IsWater(Vector2 place)
    {
        // looks at the box first, because most outlines are far away and have hundreds of points
        return Water.Index().Count(ring => _waterBoxes[ring.Index].Contains(new Vector3(place, 0)) == ContainmentType.Contains && Polygon.Contains(ring.Item, place)) % 2 == 1;
    }

    private void AddTrees()
    {
        var places = new List<Vector2>();
        // lines the avenues first
        for (var i = 0; i < _circuit.Count; i += 4)
        {
            if (_circuit.GetStreet(i) is "Columbus Drive" or "Monroe Street" or "Congress Plaza" or "Michigan Avenue" or "Lake Shore Drive" or "Roosevelt Road")
            {
                places.AddRange(new[] { -1, 1 }.Select(side => _circuit.GetCenter(i) + (_circuit.GetRight(i) * side * (_circuit.GetHalfWidth(i) + 4.6f + _random.NextSingle()))));
            }
        }

        foreach (var park in _map.Parks.Where(park => park.Length > 3))
        {
            var (low, high) = (park.Aggregate(Vector2.Min), park.Aggregate(Vector2.Max));
            var count = Math.Min(240, (int)(MathF.Abs(Polygon.GetArea(park)) / 260));
            places.AddRange(Enumerable.Range(0, count).Select(_ => Vector2.Lerp(low, high, 0) + ((high - low) * new Vector2(_random.NextSingle(), _random.NextSingle())))
                .Where(place => Polygon.Contains(park, place)));
        }

        // plants the real trees first, and invents others only where the map has none
        var real = _map.Trees.Where(place => IsFree(place, 3)).ToArray();
        foreach (var place in real.Concat(places.Where(place => IsFree(place, 3) && !HasNear(_trees, place, 30)).Take(2200)).Where(place => !IsOnRoad(place, 1.5f) && Vector2.Distance(place, s_bean) > 24))
        {
            AddTree(place, 0.75f + (_random.NextSingle() * 0.45f), false, _random);
        }
    }

    /// <summary>
    /// Plants trees along the kerbs of the other streets, each in its square of earth.
    /// </summary>
    private void AddStreetTrees()
    {
        // takes numbers of its own, so that the rest of the city stays as it is
        var random = new Random(29);
        Vector2[] rails = [.. _map.Rails.SelectMany(rail => Lines.Resample(rail, 6, false))];
        foreach (var street in _map.Streets.Where(street => street is { Width: > 7, IsBridge: false, Name: not null } && !street.Name.Contains("Lake Shore", StringComparison.Ordinal)))
        {
            var points = Lines.Resample(street.Points, 12, false);
            // leaves the crossings open, so that the traffic lights stay in sight
            for (var i = 1; i < points.Count - 2; i++)
            {
                var way = Vector2.Normalize(points[i + 1] - points[i]);
                foreach (var side in new[] { -1, 1 })
                {
                    var (chance, size) = (random.NextSingle(), 0.62f + (random.NextSingle() * 0.3f));
                    var foot = Vector2.Lerp(points[i], points[i + 1], 0.7f) + (new Vector2(-way.Y, way.X) * side * ((street.Width / 2) + 1.5f));
                    if (chance > 0.72f || HasNear(_trees, foot, 30) || !IsInside(foot, -3) || IsOnRoad(foot, 0.9f) || Obstacles.FindWayBack(foot, 1.9f) is not null
                        || !IsFree(foot, 3.5f) || rails.Any(rail => Vector2.DistanceSquared(rail, foot) < 100))
                    {
                        continue;
                    }

                    AddTree(foot, size, true, random);
                    Solids.Beam(At(foot - (way * 0.65f), Pavement.Height + 0.05f), At(foot + (way * 0.65f), Pavement.Height + 0.05f), 1.3f, 0.2f, s_soil, Plain(0.95f));
                }
            }
        }
    }

    private bool IsOnRoad(Vector2 place, float room)
    {
        var near = from x in new[] { -1, 0, 1 }
                   from y in new[] { -1, 0, 1 }
                   from road in _roads[GetKey(place) + new Point(x, y)]
                   where Vector2.Distance(road.Point, place) < road.Half + room
                   select road;
        return near.Any();
    }

    private static Point GetKey(Vector2 place)
    {
        return new Point((int)MathF.Floor(place.X / 20), (int)MathF.Floor(place.Y / 20));
    }

    /// <param name="size">The size against a tree of ten meters.</param>
    private void AddTree(Vector2 place, float size, bool isStreet, Random random)
    {
        var (angle, chance) = (random.NextSingle() * MathHelper.TwoPi, random.NextSingle());
        Obstacles.AddPost(place, 0.3f);
        Trees.Add((place, 3 * size));
        // plants few lindens in the streets, because their wide trunks leave little room to walk
        Scenery.AddTree(chance < (isStreet ? 0.25f : 0.55f) ? ThingKind.Linden : ThingKind.Maple, place, angle, size);
    }

    private bool IsOnAvenue(Vector2 place, Vector3 normal)
    {
        return _avenue.Any(index =>
        {
            var way = _circuit.GetCenter(index) - place;
            return way.LengthSquared() < 30 * 30 && Vector2.Dot(way, new Vector2(normal.X, normal.Z)) > 0.9f * way.Length();
        });
    }

    private bool IsFree(Vector2 place, float room)
    {
        return !_houses[GetHouseKey(place)].Any(outline => Polygon.Contains(outline, place)) && _circuit.GetExcess(place) > room
            && !Water.Index().Any(ring => _waterBoxes[ring.Index].Contains(new Vector3(place, 0)) == ContainmentType.Contains && Polygon.Contains(ring.Item, place));
    }

    private static Point GetHouseKey(Vector2 place)
    {
        return new Point((int)MathF.Floor(place.X / 50), (int)MathF.Floor(place.Y / 50));
    }

    private static IEnumerable<Point> GetHouseKeys(Vector2[] outline)
    {
        var (low, high) = (GetHouseKey(outline.Aggregate(Vector2.Min)), GetHouseKey(outline.Aggregate(Vector2.Max)));
        return from x in Enumerable.Range(low.X, high.X - low.X + 1)
               from y in Enumerable.Range(low.Y, high.Y - low.Y + 1)
               select new Point(x, y);
    }
}
