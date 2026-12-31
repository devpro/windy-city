using Microsoft.Xna.Framework;
using SampleKit.Models;

namespace WindyCity;

/// <summary>
/// Names what stands many times in the city with the same model.
/// </summary>
public enum ThingKind
{
    Linden,
    Maple,
    Lamp,
    Signal,
    Hydrant,
    Mailbox,
    Bin,
    Bench,
    Dumpster
}

/// <summary>
/// One tree, lamp or other object of the streets, with its place in the world.
/// </summary>
public readonly record struct Thing(ThingKind Kind, Matrix World);

/// <summary>
/// Holds the trees and the objects of the streets. A near square of the city shows their models, and a far one a simple form of each.
/// </summary>
/// <param name="assets">The folder with the models, or null for a city without them.</param>
public sealed class Scenery(string? assets)
{
    /// <summary>
    /// Is the size of a square, in meters.
    /// </summary>
    public const float Square = 80;

    /// <summary>
    /// Is how bright the leaves of a model are drawn, because their images are saved brighter, which keeps more shades of a dark green.
    /// </summary>
    public const float LeafLight = 0.59f;

    private readonly Dictionary<Point, List<Thing>> _things = [];
    private readonly GltfModel? _farTrees = assets is null ? null : GltfModel.Load(Path.Combine(assets, "Street/far_trees.glb"));

    /// <summary>
    /// Gets the simple forms of the objects.
    /// </summary>
    public MeshBuilder Far { get; } = new(Square);

    /// <summary>
    /// Gets the simple forms of the trees, two crossed pictures of each.
    /// </summary>
    public MeshBuilder FarTrees { get; } = new(Square);

    /// <summary>
    /// Gets the panes of clear glass, which are drawn after all that is seen through them.
    /// </summary>
    public MeshBuilder Glass { get; } = new();

    /// <summary>
    /// Gets the image of the far trees.
    /// </summary>
    public byte[]? FarTreeImage => _farTrees?.Parts[0].Image;

    /// <summary>
    /// Gets what stands in each square.
    /// </summary>
    public IReadOnlyDictionary<Point, List<Thing>> Things => _things;

    /// <summary>
    /// Finds the box around a square, up to the top of the trees.
    /// </summary>
    public static BoundingBox GetBox(Point square)
    {
        return new BoundingBox(new Vector3(square.X * Square, 0, square.Y * Square), new Vector3((square.X + 1) * Square, 13, (square.Y + 1) * Square));
    }

    /// <summary>
    /// Adds an object.
    /// </summary>
    /// <param name="front">The way to which its front looks.</param>
    /// <param name="addFar">Adds its simple form.</param>
    public void Add(ThingKind kind, Vector3 place, Vector2 front, Action<MeshBuilder> addFar, float size = 1)
    {
        Place(kind, place, MathF.Atan2(front.X, front.Y), size);
        // keeps the two forms in the same square, or one of them would show without the other
        Far.Anchor = place;
        addFar(Far);
    }

    public void AddTree(ThingKind kind, Vector2 place, float angle, float size)
    {
        var world = Place(kind, MeshBuilder.At(place), angle, size);
        if (_farTrees is not null)
        {
            FarTrees.Anchor = MeshBuilder.At(place);
            var part = _farTrees.Parts.First(part => part.Name == (kind == ThingKind.Linden ? "linden_tree" : "real_tree_models"));
            FarTrees.Add(part, world, new Color(LeafLight, LeafLight, LeafLight), MeshBuilder.Plain());
        }
    }

    private Matrix Place(ThingKind kind, Vector3 place, float angle, float size)
    {
        var world = Matrix.CreateScale(size) * Matrix.CreateRotationY(angle) * Matrix.CreateTranslation(place);
        var square = MeshBuilder.GetSquare(place, Square);
        if (!_things.TryGetValue(square, out var things))
        {
            _things[square] = things = [];
        }

        things.Add(new Thing(kind, world));
        return world;
    }
}
