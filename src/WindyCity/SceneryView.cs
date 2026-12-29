using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit.Models;

namespace WindyCity;

/// <summary>
/// Draws the trees and the objects of the streets: their models in the near squares, and their simple forms in the others.
/// </summary>
public sealed class SceneryView : IDisposable
{
    // is how far a square shows the models with the fewest details, in meters
    private const float NearSquares = 60;

    // is how far a tree has all its leaves with the fewest details, in meters
    private const float NearTrees = 32;

    private readonly Dictionary<ThingKind, Model> _models;
    private readonly (BoundingBox Box, Thing[] Things, Mesh? Far, Mesh? FarTrees)[] _squares;
    private readonly Texture2D _farTrees;
    private readonly Texture2D _white;

    public SceneryView(GraphicsDevice device, string assets, Scenery scenery, Texture2D white)
    {
        _white = white;
        _farTrees = Images.Load(device, scenery.FarTreeImage!);
        _models = Enum.GetValues<ThingKind>().ToDictionary(kind => kind, kind => LoadModel(device, assets, kind));
        var (far, farTrees) = (scenery.Far.BuildSquares(device), scenery.FarTrees.BuildSquares(device));
        _squares = [.. scenery.Things.Select(square => (Scenery.GetBox(square.Key), square.Value.OrderBy(thing => thing.Kind).ToArray(), far.GetValueOrDefault(square.Key), farTrees.GetValueOrDefault(square.Key)))];
    }

    /// <summary>
    /// Gets or sets how much farther the models are seen, from 1. None is seen with 0, but only the simple forms.
    /// </summary>
    public float Reach { get; set; } = 1;

    /// <summary>
    /// Reads the parts of a model, from the most detailed form to the simplest one.
    /// </summary>
    public static ModelPart[][] ReadModel(string assets, ThingKind kind)
    {
        var (file, nodes) = kind switch
        {
            ThingKind.Linden => ("linden_tree", new[] { "near", "middle" }),
            ThingKind.Maple => ("real_tree_models", ["near", "middle"]),
            ThingKind.Lamp => ("chicago_il_street_light_3", ["near"]),
            ThingKind.Signal => ("american_traffic_light", ["near"]),
            ThingKind.Hydrant => ("fire_hydrant_low_poly", ["near"]),
            ThingKind.Mailbox => ("us_mailbox", ["near"]),
            ThingKind.Shelter => ("bus_stop_shelter", ["near"]),
            ThingKind.Bin => ("pbr_street_props_pack_game_ready", ["bin"]),
            ThingKind.Bench => ("pbr_street_props_pack_game_ready", ["bench"]),
            _ => ("pbr_street_props_pack_game_ready", ["dumpster"])
        };
        var model = GltfModel.Load(Path.Combine(assets, "Street", $"{file}.glb"));
        return [.. nodes.Select(node => model.Parts.Where(part => part.Name == node).ToArray())];
    }

    /// <summary>
    /// Draws what the simple shader of the city draws, before the leaves.
    /// </summary>
    public void DrawFar(Vector3 eye, Func<BoundingBox, bool> isSeen, Action<IEnumerable<Mesh>> draw)
    {
        draw(_squares.Where(square => square.Far is not null && !IsNear(square.Box, eye, Reach) && isSeen(square.Box)).OrderBy(square => GetDistance(square.Box, eye)).Select(square => square.Far!));
    }

    public void Draw(Effect effect, Vector3 eye, BoundingFrustum frustum)
    {
        DrawModels(effect, eye, frustum, "Prop", "Leaves", false);
        DrawFarTrees(effect, eye, frustum, "Leaves", false);
    }

    /// <summary>
    /// Draws the shadows. The wide map takes only the simple forms, because its pixels are larger than a bunch of leaves.
    /// </summary>
    public void DrawDepth(Effect effect, Vector3 focus, BoundingFrustum frustum, bool isWide)
    {
        if (!isWide)
        {
            DrawModels(effect, focus, frustum, "Depth", "LeafDepth", true);
            return;
        }

        SetWorld(effect, "Depth", Matrix.Identity);
        foreach (var square in _squares.Where(square => square.Far is not null && frustum.Intersects(square.Box)))
        {
            square.Far!.Draw();
        }

        DrawFarTrees(effect, focus, frustum, "LeafDepth", true);
    }

    /// <summary>
    /// Draws how far everything is that the player sees.
    /// </summary>
    public void DrawDistance(Effect effect, Vector3 eye, BoundingFrustum frustum)
    {
        DrawModels(effect, eye, frustum, "Depth", "LeafDepth", true);
        SetWorld(effect, "Depth", Matrix.Identity);
        foreach (var square in _squares.Where(square => square.Far is not null && !IsNear(square.Box, eye, 1) && frustum.Intersects(square.Box)))
        {
            square.Far!.Draw();
        }
    }

    public void Dispose()
    {
        foreach (var mesh in _models.Values.SelectMany(model => model.Forms).SelectMany(form => form).Select(part => part.Mesh)
                     .Concat(_squares.SelectMany(square => new[] { square.Far, square.FarTrees }).OfType<Mesh>()))
        {
            mesh.Dispose();
        }
    }

    private static void SetWorld(Effect effect, string technique, Matrix world)
    {
        effect.CurrentTechnique = effect.Techniques[technique];
        effect.Parameters["World"].SetValue(world);
        effect.CurrentTechnique.Passes[0].Apply();
    }

    private static bool IsNear(BoundingBox box, Vector3 eye, float reach)
    {
        return GetDistance(box, eye) < NearSquares * reach;
    }

    private static float GetDistance(BoundingBox box, Vector3 place)
    {
        return Vector3.Distance(Vector3.Clamp(place, box.Min, box.Max), place);
    }

    private void DrawFarTrees(Effect effect, Vector3 eye, BoundingFrustum frustum, string technique, bool hasAll)
    {
        effect.Parameters["ColorMap"].SetValue(_farTrees);
        SetWorld(effect, technique, Matrix.Identity);
        foreach (var square in _squares.Where(square => square.FarTrees is not null && (hasAll || !IsNear(square.Box, eye, Reach)) && frustum.Intersects(square.Box)).OrderBy(square => GetDistance(square.Box, eye)))
        {
            square.FarTrees!.Draw();
        }
    }

    private void DrawModels(Effect effect, Vector3 eye, BoundingFrustum frustum, string solid, string leaves, bool isShadow)
    {
        // keeps the shortest distance for the shadows, because the sharp map ends before it
        var reach = isShadow ? 1 : Reach;
        var seen = _squares.Where(square => IsNear(square.Box, eye, reach) && frustum.Intersects(square.Box)).SelectMany(square => square.Things)
            .Where(thing => frustum.Intersects(_models[thing.Kind].Bounds.Transform(thing.World)))
            // throws the shadow of the simple tree, whose leaves are fewer and larger
            .GroupBy(thing => (thing.Kind, Form: isShadow || Vector3.Distance(thing.World.Translation, eye) > NearTrees * reach ? _models[thing.Kind].Forms.Length - 1 : 0));
        foreach (var group in seen)
        {
            foreach (var part in _models[group.Key.Kind].Forms[group.Key.Form])
            {
                effect.Parameters["ColorMap"].SetValue(part.Image);
                foreach (var thing in group)
                {
                    SetWorld(effect, part.IsLeaves ? leaves : solid, thing.World);
                    part.Mesh.Draw();
                }
            }
        }
    }

    private Model LoadModel(GraphicsDevice device, string assets, ThingKind kind)
    {
        var forms = ReadModel(assets, kind);
        var bounds = BoundingSphere.CreateFromPoints(forms.SelectMany(form => form).SelectMany(part => part.Vertices).Select(vertex => vertex.Position));
        return new Model(bounds, [.. forms.Select(form => form.GroupBy(part => part.Image).Select(group =>
        {
            var builder = new MeshBuilder(1000) { Anchor = Vector3.Zero };
            var isLeaves = group.First().Material == "Leaves";
            foreach (var part in group)
            {
                if (isLeaves)
                {
                    AddLeaves(builder, part);
                }
                else
                {
                    var color = new Color(GetTone(part.Color.X), GetTone(part.Color.Y), GetTone(part.Color.Z));
                    builder.Add(part, Matrix.Identity, color, MeshBuilder.Plain(part.Roughness, part.Metallic, part.Emissive.X));
                }
            }

            return new Part(group.Key is null ? _white : Images.Load(device, group.Key), isLeaves, builder.Build(device)[0]);
        }).ToArray())]);

        static float GetTone(float light)
        {
            return MathF.Pow(light, 1 / 2.2f);
        }
    }

    /// <summary>
    /// Darkens the leaves under the tree, where the others hide the sky.
    /// </summary>
    private static void AddLeaves(MeshBuilder builder, ModelPart part)
    {
        builder.Add(part, Matrix.Identity, vertex =>
        {
            var light = Scenery.LeafLight * (0.62f + (0.38f * ((vertex.Normal.Y + 1) / 2)));
            return new Color(light, light, light);
        }, MeshBuilder.Plain());
    }

    private sealed record Part(Texture2D Image, bool IsLeaves, Mesh Mesh);

    private sealed record Model(BoundingSphere Bounds, Part[][] Forms);
}
