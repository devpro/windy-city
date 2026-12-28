using Microsoft.Xna.Framework;
using SampleKit.Models;

namespace WindyCity;

/// <summary>
/// Holds the modelled houses, and puts one on a house of the map that has nearly the same shape.
/// </summary>
public sealed class BuildingKit
{
    // is how much a side of a model may be stretched against the two others, before its windows look wrong
    private const float LargestStretch = 1.42f;

    // are how much a model may shrink or grow, because its doors and floors must stay as high as a person needs
    private const float SmallestScale = 0.75f;
    private const float LargestScale = 1.4f;

    // is the least distance between two houses of the same model, so that nobody sees both at once, in meters
    private const float Apart = 90;

    private static readonly string[] s_names = ["Building", "Downtown", "Brownstone", "MidCity", "Residential", "Corner"];

    private readonly List<House> _houses = [];
    private readonly Dictionary<House, List<Vector2>> _uses = [];

    /// <summary>
    /// Gets the name of the model that was placed last.
    /// </summary>
    public string? LastModel { get; private set; }

    public BuildingKit(string folder)
    {
        AddSet(Path.Combine(folder, "downtown_buildings_set_-_low_poly_model.glb"));
        AddSet(Path.Combine(folder, "brownstone_building_set_-_low_poly_model.glb"));
        AddSet(Path.Combine(folder, "midcity_buildings_set_-_low_poly_model.glb"));
        AddSet(Path.Combine(folder, "chicago_buildings.glb"));
        AddSet(Path.Combine(folder, "realistic_chicago_buildings.glb"));
        AddSet(Path.Combine(folder, "low_poly_residential_buildings.glb"));
        AddSet(Path.Combine(folder, "brooklyn_street_twin_buildings_low_poly.glb"));
    }

    /// <summary>
    /// Puts the model that fits best on the place of a house. Its front looks to the road.
    /// </summary>
    /// <returns>False when no model has a similar shape.</returns>
    public bool TryPlace(PropBuilder props, Building building, Vector2 road)
    {
        if (Find(building, road) is not { } fit)
        {
            return false;
        }

        var found = fit.House;
        _uses[found] = [.. _uses.GetValueOrDefault(found, []), fit.Center];
        LastModel = $"{found.File} {found.Parts[0].Name}";
        // the front of a model looks to +Z
        var world = Matrix.CreateTranslation(-found.Foot) * Matrix.CreateScale(fit.Scale)
            * Matrix.CreateRotationY(MathF.Atan2(fit.Front.X, fit.Front.Y)) * Matrix.CreateTranslation(MeshBuilder.At(fit.Center));
        foreach (var part in found.Parts)
        {
            props.Add(found.File, part, false, found.Model.RestMatrices[part.Node] * world, part.Color * 0.92f, MeshBuilder.Plain(0.75f));
        }

        return true;
    }

    /// <summary>
    /// Finds how much the model for a house is stretched on each axis, or null when no model has a similar shape and size.
    /// </summary>
    public Vector3? FindScale(Building building, Vector2 road)
    {
        return Find(building, road)?.Scale;
    }

    private Fit? Find(Building building, Vector2 road)
    {
        if (building.Kind != BuildingKind.House || IsInPark(building) || building.Base > 0 || building.Height is < 5 or > 112 || FindBox(building.Outline) is not { } box)
        {
            return null;
        }

        // finds the side of the box that looks to the road
        var toRoad = road - box.Center;
        var isAlong = MathF.Abs(Vector2.Dot(toRoad, box.Along)) / box.Size.X > MathF.Abs(Vector2.Dot(toRoad, box.Across)) / box.Size.Y;
        var front = isAlong ? box.Along : box.Across;
        front *= Vector2.Dot(toRoad, front) < 0 ? -1 : 1;
        var (width, depth) = isAlong ? (box.Size.Y, box.Size.X) : (box.Size.X, box.Size.Y);
        var wished = new Vector3(width, building.Height, depth);
        // takes another model rather than the same one again, unless it fits much worse
        var best = _houses.Select(house => (House: house, Scale: wished / house.Size, Stretch: GetStretch(wished / house.Size)))
            .Where(choice => choice.Stretch < LargestStretch && IsNearRealSize(choice.Scale) && GetUses(choice.House).TrueForAll(place => Vector2.Distance(place, box.Center) > Apart)).OrderBy(choice => choice.Stretch + (0.07f * GetUses(choice.House).Count)).FirstOrDefault();
        return best.House is null ? null : new Fit(best.House, best.Scale, front, box.Center);
    }

    /// <summary>
    /// Tells if a building stands in Millennium Park or Grant Park, where only museums and small shops are, and no houses.
    /// </summary>
    public static bool IsInPark(Building building)
    {
        return building.Outline[0] is { X: > 236, Y: > -580 };
    }

    /// <summary>
    /// Finds the smallest box around an outline, or null when the outline does not fill it.
    /// </summary>
    public static (Vector2 Center, Vector2 Along, Vector2 Across, Vector2 Size)? FindBox(IReadOnlyList<Vector2> outline)
    {
        (Vector2 Center, Vector2 Along, Vector2 Across, Vector2 Size)? best = null;
        var smallest = MathF.Abs(Polygon.GetArea(outline)) / 0.84f;
        for (var i = 0; i < outline.Count; i++)
        {
            var way = outline[(i + 1) % outline.Count] - outline[i];
            if (way.Length() < 3)
            {
                continue;
            }

            var along = Vector2.Normalize(way);
            var across = new Vector2(-along.Y, along.X);
            var turned = outline.Select(point => new Vector2(Vector2.Dot(point, along), Vector2.Dot(point, across))).ToList();
            var (low, high) = (turned.Aggregate(Vector2.Min), turned.Aggregate(Vector2.Max));
            var size = high - low;
            if (size.X * size.Y < smallest)
            {
                smallest = size.X * size.Y;
                var middle = (low + high) / 2;
                best = ((along * middle.X) + (across * middle.Y), along, across, size);
            }
        }

        return best;
    }

    private List<Vector2> GetUses(House house)
    {
        return _uses.GetValueOrDefault(house, []);
    }

    private static float GetStretch(Vector3 scale)
    {
        return MathF.Max(scale.X, MathF.Max(scale.Y, scale.Z)) / MathF.Min(scale.X, MathF.Min(scale.Y, scale.Z));
    }

    private static bool IsNearRealSize(Vector3 scale)
    {
        return MathF.Min(scale.X, MathF.Min(scale.Y, scale.Z)) >= SmallestScale && MathF.Max(scale.X, MathF.Max(scale.Y, scale.Z)) <= LargestScale;
    }

    private void AddSet(string path)
    {
        var model = GltfModel.Load(path);
        foreach (var group in model.Parts.GroupBy(part => FindRoot(model, part.Node)))
        {
            // leaves out the pavement and the lamps, which belong to no house
            var name = model.Nodes[group.Key].Name;
            if (!s_names.Any(start => name.StartsWith(start, StringComparison.Ordinal)))
            {
                continue;
            }

            var corners = group.SelectMany(part => part.Vertices.Select(vertex => Vector3.Transform(vertex.Position, model.RestMatrices[part.Node])));
            var box = BoundingBox.CreateFromPoints(corners);
            _houses.Add(new House(Path.GetFileName(path), model, [.. group], box.Max - box.Min, new Vector3((box.Min.X + box.Max.X) / 2, box.Min.Y, (box.Min.Z + box.Max.Z) / 2)));
        }
    }

    // finds the node of the whole house, which is the fourth one from the top in the large files, and the only one in the others
    private static int FindRoot(GltfModel model, int node)
    {
        var line = new List<int>();
        for (var current = node; current >= 0; current = model.Nodes[current].Parent)
        {
            line.Insert(0, current);
        }

        return line[Math.Min(3, line.Count - 1)];
    }

    private sealed record Fit(House House, Vector3 Scale, Vector2 Front, Vector2 Center);

    private sealed record House(string File, GltfModel Model, ModelPart[] Parts, Vector3 Size, Vector3 Foot);
}
