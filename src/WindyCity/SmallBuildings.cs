using Microsoft.Xna.Framework;
using static WindyCity.MeshBuilder;

namespace WindyCity;

/// <summary>
/// Builds what is too small to be a house: kiosks, bus shelters, monuments, cabins, and the entrances and air vents of what lies under the streets.
/// </summary>
public static class SmallBuildings
{
    /// <summary>
    /// Is the size of the base of a statue, as a part of its outline on the map.
    /// </summary>
    public const float Pedestal = 0.8f;

    /// <summary>
    /// Is the height of the base, on which a model of a statue stands.
    /// </summary>
    public const float PedestalHeight = 2.05f;

    // is the size from which a monument is a ring of columns, in square meters
    private const float RingArea = 24;

    private static readonly Color s_iron = new(44, 48, 48);
    private static readonly Color s_glass = new(52, 62, 68);
    private static readonly Color s_stone = new(172, 166, 152);
    private static readonly Color s_concrete = new(148, 145, 138);
    private static readonly Color[] s_paints = [new(46, 66, 56), new(58, 56, 54), new(118, 92, 68), new(150, 146, 136), new(62, 74, 84)];

    /// <summary>
    /// Tells if a monument is the base of a statue.
    /// </summary>
    public static bool HasStatue(Building building)
    {
        return building.Kind == BuildingKind.Monument && MathF.Abs(Polygon.GetArea(building.Outline)) <= RingArea;
    }

    /// <param name="road">The place on a street that the building looks to, or null when none is near.</param>
    public static void Add(MeshBuilder solids, Scenery scenery, Building building, Vector2? road, Obstacles? obstacles = null)
    {
        // goes around the same way for each outline, so that the outside is on the right
        var outline = Polygon.GetArea(building.Outline) < 0 ? [.. building.Outline.Reverse()] : building.Outline;
        var middle = outline.Aggregate(Vector2.Zero, (sum, point) => sum + point) / outline.Length;
        var front = (road ?? middle + Vector2.UnitY) - middle;
        // keeps the same colors for a building each time the city is made
        var number = Math.Abs((int)(middle.X * 7) ^ (int)(middle.Y * 13));
        switch (building.Kind)
        {
            case BuildingKind.Shelter when BuildingKit.FindBox(outline) is { } box:
                AddShelter(solids, scenery, obstacles, box, front);
                break;
            case BuildingKind.Vent:
                AddVent(solids, outline);
                break;
            case BuildingKind.Platform:
                AddPlatform(solids, outline, building.Base, building.Height);
                break;
            case BuildingKind.Monument:
                AddMonument(solids, outline, middle);
                break;
            case BuildingKind.Entrance:
                AddGlassHouse(solids, outline, 3, 0.15f, 0.3f, s_iron, front);
                break;
            case BuildingKind.Cabin:
                AddCabin(solids, outline, MathF.Min(building.Height, 3), s_paints[number % s_paints.Length], front);
                break;
            default:
                AddGlassHouse(solids, outline, Math.Clamp(building.Height, 3.2f, 5), 0.75f, 0.8f, s_paints[number % s_paints.Length], front);
                break;
        }
    }

    /// <summary>
    /// Adds a roof that rises to a smaller flat top.
    /// </summary>
    public static void AddRoof(MeshBuilder solids, Vector2[] outline, float height, float rise, Color color)
    {
        var middle = outline.Aggregate(Vector2.Zero, (sum, point) => sum + point) / outline.Length;
        Vector2[] top = [.. outline.Select(point => Vector2.Lerp(point, middle, 0.45f))];
        for (var i = 0; i < outline.Length; i++)
        {
            var next = (i + 1) % outline.Length;
            var normal = Vector3.Normalize(At(((outline[i] + outline[next]) / 2) - middle, 1.5f));
            solids.Quad(At(outline[i], height), At(outline[next], height), At(top[next], height + rise), At(top[i], height + rise), normal, color, Plain(0.6f));
        }

        solids.Flat(top, height + rise, color, Plain(0.6f));
    }

    // is the usual kiosk or pavilion: a low wall, large windows between posts, and a flat roof that stands out
    private static void AddGlassHouse(MeshBuilder solids, Vector2[] outline, float height, float sill, float eaves, Color paint, Vector2 front)
    {
        const float roof = 0.45f;
        var top = height - roof;
        var door = FindFront(outline, front);
        for (var i = 0; i < outline.Length; i++)
        {
            var (a, b) = (outline[i], outline[(i + 1) % outline.Length]);
            var length = Vector2.Distance(a, b);
            if (length < 0.05f)
            {
                continue;
            }

            var way = (b - a) / length;
            var normal = At(new Vector2(way.Y, -way.X));
            Wall(a, b, 0, sill, paint, Plain(0.7f));
            Wall(a, b, sill, top, s_glass, Plain(0.1f));
            var panes = Math.Max(1, (int)MathF.Round(length / 1.5f));
            for (var pane = 0; pane <= panes; pane++)
            {
                var post = Vector2.Lerp(a, b, pane / (float)panes);
                solids.Beam(At(post), At(post, top), 0.12f, 0.12f, paint, Plain(0.6f, 0.2f));
            }

            if (i == door && length > 1.4f)
            {
                var (from, to) = (((a + b) / 2) - (way * 0.5f), ((a + b) / 2) + (way * 0.5f));
                var out1 = new Vector2(normal.X, normal.Z) * 0.05f;
                solids.Quad(At(from + out1), At(to + out1), At(to + out1, 2.2f), At(from + out1, 2.2f), normal, s_iron, Plain(0.35f, 0.3f));
                solids.Beam(At(to + (out1 * 1.6f) - (way * 0.16f), 0.9f), At(to + (out1 * 1.6f) - (way * 0.16f), 1.4f), 0.04f, 0.04f, new Color(180, 180, 176), Plain(0.3f, 0.8f));
            }

            void Wall(Vector2 from, Vector2 to, float low, float high, Color color, Vector4 style)
            {
                solids.Quad(At(from, low), At(to, low), At(to, high), At(from, high), normal, color, style, new(0, low), new(length, high));
            }
        }

        AddSlab(solids, Grow(outline, eaves), top, height, Color.Lerp(paint, Color.Black, 0.25f));
    }

    private static void AddShelter(MeshBuilder solids, Scenery scenery, Obstacles? obstacles, (Vector2 Center, Vector2 Along, Vector2 Across, Vector2 Size) box, Vector2 front)
    {
        var isLong = box.Size.X >= box.Size.Y;
        var (way, away) = isLong ? (box.Along, box.Across) : (box.Across, box.Along);
        away *= Vector2.Dot(away, front) > 0 ? -1 : 1;
        // brings the middle of the roof, which stands behind the place, to the middle of the outline
        StreetFurniture.AddShelter(solids, scenery, obstacles, box.Center - (away * 0.2f), way, away, Pavement.Height);
    }

    // brings air to a garage under the park, through blades between two bands of concrete
    private static void AddVent(MeshBuilder solids, Vector2[] outline)
    {
        const float height = 2.1f;
        AddBand(solids, outline, 0, 0.8f, s_concrete, Plain());
        AddBand(solids, Grow(outline, -0.25f), 0.8f, height - 0.3f, new Color(26, 28, 28), Plain());
        foreach (var blade in new[] { 0.9f, 1.12f, 1.34f, 1.56f })
        {
            AddBand(solids, Grow(outline, -0.08f), blade, blade + 0.09f, new Color(96, 100, 98), Plain(0.5f, 0.4f));
        }

        AddSlab(solids, outline, height - 0.3f, height, s_concrete);
    }

    // is the platform of an elevated station: a floor of planks with a fence of steel, under a roof on posts
    private static void AddPlatform(MeshBuilder solids, Vector2[] outline, float low, float high)
    {
        var steel = new Color(104, 80, 64);
        AddSlab(solids, outline, low - 0.7f, low + 0.5f, steel);
        AddBand(solids, Grow(outline, -0.1f), low + 0.5f, low + 1.5f, new Color(84, 92, 88), Plain(0.6f, 0.2f));
        foreach (var post in Lines.Resample(Grow(outline, -0.5f), 6, true))
        {
            solids.Beam(At(post, low + 0.5f), At(post, high - 0.4f), 0.16f, 0.16f, steel, Plain(0.6f, 0.2f));
        }

        AddSlab(solids, Grow(outline, 0.3f), high - 0.4f, high, new Color(112, 116, 112));
    }

    private static void AddMonument(MeshBuilder solids, Vector2[] outline, Vector2 middle)
    {
        if (MathF.Abs(Polygon.GetArea(outline)) > RingArea)
        {
            // draws a row of columns under a ring of stone
            AddSlab(solids, outline, 0, 0.5f, s_stone);
            foreach (var foot in Lines.Resample(outline, 2.6f, true))
            {
                solids.Beam(At(foot, 0.5f), At(foot, 5.4f), 0.55f, 0.55f, s_stone, Plain());
            }

            AddBand(solids, Grow(outline, 0.4f), 5.4f, 6.3f, s_stone, Plain());
            AddBand(solids, Grow(outline, -0.4f), 5.4f, 6.3f, s_stone, Plain());
            return;
        }

        AddSlab(solids, outline, 0, 0.35f, s_stone);
        AddSlab(solids, Shrink(Pedestal), 0.35f, 1.9f, s_stone);
        AddSlab(solids, Shrink(0.9f), 1.9f, PedestalHeight, s_stone);

        Vector2[] Shrink(float share)
        {
            return [.. outline.Select(point => Vector2.Lerp(middle, point, share))];
        }
    }

    private static void AddCabin(MeshBuilder solids, Vector2[] outline, float height, Color paint, Vector2 front)
    {
        AddBand(solids, outline, 0, height - 0.2f, paint, Plain(0.7f));
        AddSlab(solids, Grow(outline, 0.2f), height - 0.2f, height, Color.Lerp(paint, Color.Black, 0.35f));
        var door = FindFront(outline, front);
        var (a, b) = (outline[door], outline[(door + 1) % outline.Length]);
        var way = Vector2.Normalize(b - a);
        var normal = new Vector2(way.Y, -way.X);
        var half = MathF.Min(0.5f, Vector2.Distance(a, b) * 0.4f);
        var foot = ((a + b) / 2) + (normal * 0.04f);
        var top = MathF.Min(2.1f, height - 0.35f);
        solids.Quad(At(foot - (way * half)), At(foot + (way * half)), At(foot + (way * half), top), At(foot - (way * half), top), At(normal), Color.Lerp(paint, Color.Black, 0.5f), Plain(0.5f, 0.2f));
    }

    private static void AddSlab(MeshBuilder solids, Vector2[] outline, float low, float high, Color color)
    {
        AddBand(solids, outline, low, high, color, Plain(0.7f));
        solids.Flat(outline, high, color, Plain(0.8f));
        solids.Flat(outline, low, color, Plain(0.8f));
    }

    private static void AddBand(MeshBuilder solids, Vector2[] outline, float low, float high, Color color, Vector4 style)
    {
        for (var i = 0; i < outline.Length; i++)
        {
            var (a, b) = (outline[i], outline[(i + 1) % outline.Length]);
            var length = Vector2.Distance(a, b);
            if (length > 0.01f)
            {
                var way = (b - a) / length;
                solids.Quad(At(a, low), At(b, low), At(b, high), At(a, high), At(new Vector2(way.Y, -way.X)), color, style, new(0, low), new(length, high));
            }
        }
    }

    /// <summary>
    /// Finds the longest side that looks to the front.
    /// </summary>
    private static int FindFront(Vector2[] outline, Vector2 front)
    {
        return Enumerable.Range(0, outline.Length).MaxBy(i =>
        {
            var way = outline[(i + 1) % outline.Length] - outline[i];
            return Vector2.Dot(new Vector2(way.Y, -way.X), Vector2.Normalize(front));
        });
    }

    /// <summary>
    /// Moves each side out, or in when the size is negative.
    /// </summary>
    private static Vector2[] Grow(Vector2[] outline, float size)
    {
        // leaves out the double points, which have no side
        Vector2[] points = [.. outline.Where((point, i) => Vector2.Distance(point, outline[(i + 1) % outline.Length]) > 0.05f)];
        return
        [
            .. points.Select((point, i) =>
            {
                var (before, after) = (GetNormal(points[(i + points.Length - 1) % points.Length], point), GetNormal(point, points[(i + 1) % points.Length]));
                return point + ((before + after) * size / MathF.Max(1 + Vector2.Dot(before, after), 0.5f));
            })
        ];

        static Vector2 GetNormal(Vector2 from, Vector2 to)
        {
            return Vector2.Normalize(new Vector2(to.Y - from.Y, from.X - to.X));
        }
    }
}
