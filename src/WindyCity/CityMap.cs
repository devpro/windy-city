using System.Text.Json;
using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// What a building is. All the others than a house are small, and have their own shape.
/// </summary>
public enum BuildingKind
{
    House,
    Kiosk,
    Shelter,
    Vent,
    Monument,
    Entrance,
    Cabin,
    Platform,
    Bridgehouse
}

/// <summary>
/// A building, or a part of one. The heights are in meters from the street.
/// </summary>
public sealed record Building(string? Name, float Height, float Base, string? Color, string? Material, Vector2[] Outline, BuildingKind Kind = BuildingKind.House);

/// <summary>
/// A shop or a restaurant, at the place where the map names it, which is often inside its house.
/// </summary>
public sealed record Shop(string Name, Vector2 Place);

/// <summary>
/// A street, or a part of one. The points of a street with one way follow its cars.
/// </summary>
public sealed record Street(string? Name, float Width, bool IsBridge, Vector2[] Points, bool IsOneWay = false);

/// <summary>
/// The center of Chicago, as the contributors of OpenStreetMap drew it. X goes east and Y goes south, in meters.
/// </summary>
public sealed record CityMap(
    IReadOnlyList<Building> Buildings, IReadOnlyList<Street> Streets, IReadOnlyList<Vector2[]> Rails, IReadOnlyList<Vector2[]> Water, IReadOnlyList<Vector2[]> Parks)
{
    /// <summary>
    /// Gets the outlines of the parking lots.
    /// </summary>
    public IReadOnlyList<Vector2[]> Lots { get; init; } = [];

    public IReadOnlyList<Vector2> Trees { get; init; } = [];

    public IReadOnlyList<Vector2> Lamps { get; init; } = [];

    public IReadOnlyList<Vector2> Benches { get; init; } = [];

    public IReadOnlyList<Vector2> Bins { get; init; } = [];

    public IReadOnlyList<Vector2> Mailboxes { get; init; } = [];

    public IReadOnlyList<Vector2> Hydrants { get; init; } = [];

    public IReadOnlyList<Shop> Shops { get; init; } = [];

    public static CityMap Load(string path)
    {
        using var document = JsonDocument.Parse(File.ReadAllBytes(path));
        var root = document.RootElement;
        return new CityMap(
            [.. root.GetProperty("buildings").EnumerateArray().Select(ReadBuilding).Where(building => building.Outline.Length > 2 && building.Height > building.Base), .. NavyPier.Buildings],
            [
                .. root.GetProperty("streets").EnumerateArray().Select(street => new Street(
                    ReadText(street, "name"), street.GetProperty("width").GetSingle(), street.TryGetProperty("bridge", out _), ReadPoints(street.GetProperty("points")),
                    street.TryGetProperty("oneWay", out _))),
                .. NavyPier.Streets
            ],
            ReadLines(root, "rails"), ReadLines(root, "water"), [.. ReadLines(root, "parks"), .. NavyPier.Parks])
        {
            Lots = ReadLines(root, "lots"),
            Trees = ReadPoints(root.GetProperty("trees")),
            Lamps = ReadPoints(root.GetProperty("lamps")),
            Benches = ReadPoints(root.GetProperty("benches")),
            Bins = ReadPoints(root.GetProperty("bins")),
            Mailboxes = ReadPoints(root.GetProperty("mailboxes")),
            Hydrants = ReadPoints(root.GetProperty("hydrants")),
            Shops = [.. root.GetProperty("shops").EnumerateArray().Select(shop => new Shop(shop.GetProperty("name").GetString()!, ReadPoints(shop.GetProperty("place"))[0]))]
        };
    }

    private static Building ReadBuilding(JsonElement element)
    {
        return new Building(
            ReadText(element, "name"), element.GetProperty("height").GetSingle(), element.TryGetProperty("base", out var start) ? start.GetSingle() : 0,
            ReadText(element, "color"), ReadText(element, "material"), ReadPoints(element.GetProperty("ring")),
            Enum.Parse<BuildingKind>(ReadText(element, "kind") ?? nameof(BuildingKind.House), ignoreCase: true));
    }

    private static string? ReadText(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) ? value.GetString() : null;
    }

    private static Vector2[][] ReadLines(JsonElement root, string name)
    {
        return [.. root.GetProperty(name).EnumerateArray().Select(ReadPoints)];
    }

    private static Vector2[] ReadPoints(JsonElement element)
    {
        return [.. element.EnumerateArray().Select(number => number.GetSingle()).Chunk(2).Select(pair => new Vector2(pair[0], pair[1]))];
    }
}
