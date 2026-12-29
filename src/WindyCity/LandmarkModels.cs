using Microsoft.Xna.Framework;
using SampleKit.Models;
using static WindyCity.MeshBuilder;

namespace WindyCity;

/// <summary>
/// Puts the models of real places on the map. Each file already has the size and the direction of the real one.
/// </summary>
public static class LandmarkModels
{
    private static readonly string[] s_houses = ["Harold Washington Library Center", "Kluczynski Federal Building", "Chicago Loop Post Office"];

    /// <summary>
    /// Tells if a model stands in the place of a building.
    /// </summary>
    public static bool Has(Building building)
    {
        return s_houses.Contains(building.Name);
    }

    public static void Build(PropBuilder props, Obstacles obstacles, string folder)
    {
        // turns a little, because the streets of the real city are not quite straight on the map
        var library = Matrix.CreateRotationY(0.012f) * Matrix.CreateTranslation(-101.1f, Pavement.Height, 297.9f);
        Add(props, folder, "harold_washington_library_center", library, part => part.Material == "glass" ? 0.6f : 0.012f);

        // lights the offices at night: only their windows are bright enough on the image to show it
        var plaza = Matrix.CreateTranslation(-252.6f, Pavement.Height - 0.05f, 22.2f);
        var parts = Add(props, folder, "kluczynski_federal_building", plaza, part => part.Material switch { "offices" => 0.5f, "lobby" or "hall" => 0.12f, _ => 0 });
        // stops a car at what stands on the open plaza: the Flamingo and the pole of the flag
        foreach (var (from, to) in parts.GetOutline(0.8f).Where(line => line.From is { X: > -238, Y: < 40 }))
        {
            obstacles.AddWall(from, to);
        }

        foreach (var south in new[] { -80f, -44 })
        {
            Add(props, folder, "chicago_lions_art_institute", Matrix.CreateTranslation(238.5f, Pavement.Height, south), _ => 0);
            obstacles.AddRing([new(236.2f, south - 1), new(240.7f, south - 1), new(240.7f, south + 1), new(236.2f, south + 1)]);
        }
    }

    /// <summary>
    /// Makes a car of the elevated train. It looks along Z, and stands on its rails at zero.
    /// </summary>
    public static PropBuilder CreateTrainCar(string folder)
    {
        var props = new PropBuilder();
        Add(props, folder, "cta_5000", Matrix.Identity, part => part.Material == "glass" ? 0.6f : 0);
        return props;
    }

    private static string GetGroup(GltfModel model, ModelPart part)
    {
        return part.Image is null ? "" : $"{model.Parts.First(other => other.Image is not null && other.Image.AsSpan().SequenceEqual(part.Image)).Node}";
    }

    private static MeshBuilder Add(PropBuilder props, string folder, string file, Matrix world, Func<ModelPart, float> getGlow)
    {
        var model = GltfModel.Load(Path.Combine(folder, $"{file}.glb"));
        var shape = new MeshBuilder();
        foreach (var part in model.Parts)
        {
            var place = model.RestMatrices[part.Node] * world;
            var roughness = part.Material switch { "glass" => 0.1f, "offices" => 0.35f, "body" => 0.4f, "lion" => 0.55f, _ => 0.8f };
            // joins the parts that share an image, because each group costs a draw for every car of a train
            props.Add(file, part with { Material = GetGroup(model, part) }, false, place, part.Color, Plain(roughness, part.Material == "body" ? 0.4f : 0, getGlow(part)));
            shape.Add(part, place, Color.White, Plain());
        }

        return shape;
    }
}
