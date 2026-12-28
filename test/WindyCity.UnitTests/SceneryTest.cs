using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public class SceneryTest
{
    private static readonly string s_assets = Path.Combine(AppContext.BaseDirectory, "Assets");

    [Theory]
    [InlineData(ThingKind.Linden, 9, 11)]
    [InlineData(ThingKind.Maple, 9, 11)]
    [InlineData(ThingKind.Lamp, 7.5f, 9)]
    [InlineData(ThingKind.Hydrant, 0.7f, 1)]
    [InlineData(ThingKind.Mailbox, 1.1f, 1.4f)]
    [InlineData(ThingKind.Bin, 0.8f, 1.1f)]
    [InlineData(ThingKind.Bench, 0.8f, 1.3f)]
    [InlineData(ThingKind.Shelter, 2.4f, 3)]
    [InlineData(ThingKind.Dumpster, 1.2f, 1.6f)]
    public void Model_HasItsRealHeight(ThingKind kind, float lowest, float highest)
    {
        foreach (var form in SceneryView.ReadModel(s_assets, kind))
        {
            var box = GetBox(form);
            box.Max.Y.Should().BeInRange(lowest, highest);
            // stands on the ground, or has its roots in it
            box.Min.Y.Should().BeInRange(-1.6f, 0.05f);
        }
    }

    [Fact]
    public void Tree_IsLight()
    {
        foreach (var kind in new[] { ThingKind.Linden, ThingKind.Maple })
        {
            var forms = SceneryView.ReadModel(s_assets, kind);
            forms[0].Sum(part => part.Indices.Length / 3).Should().BeLessThan(6500);
            forms[1].Sum(part => part.Indices.Length / 3).Should().BeLessThan(1200, "a park shows many trees at once");
        }
    }

    [Fact]
    public void Signal_HasItsLampsWhereTheyShine()
    {
        // compares with the places at which the light of each color is drawn
        var lenses = SceneryView.ReadModel(s_assets, ThingKind.Signal)[0].Where(part => part.Material.StartsWith("Lens", StringComparison.Ordinal)).Select(part => GetBox([part])).OrderByDescending(box => box.Max.Y).ToArray();
        lenses.Should().HaveCount(3);
        for (var i = 0; i < 3; i++)
        {
            ((lenses[i].Min.Y + lenses[i].Max.Y) / 2).Should().BeApproximately(-0.37f * i, 0.02f);
            ((lenses[i].Min.X + lenses[i].Max.X) / 2).Should().BeApproximately(0, 0.02f);
            lenses[i].Max.Z.Should().BeInRange(-0.02f, 0.015f);
        }
    }

    [Fact]
    public void BothForms_AreInTheSameSquare()
    {
        var scenery = new Scenery(s_assets);
        // stands right beside the border of a square, over which its form reaches
        StreetFurniture.AddBench(scenery, new(79.9f, 10), Vector2.UnitX, Vector2.UnitY, 0);
        scenery.AddTree(ThingKind.Maple, new(159.9f, 10), 1, 1);
        scenery.Things.Keys.Should().BeEquivalentTo([new Point(0, 0), new Point(1, 0)]);
        scenery.Far.Squares.Should().Equal(new Point(0, 0));
        scenery.FarTrees.Squares.Should().Equal(new Point(1, 0));
    }

    private static BoundingBox GetBox(IEnumerable<SampleKit.Models.ModelPart> parts)
    {
        return BoundingBox.CreateFromPoints(parts.SelectMany(part => part.Vertices).Select(vertex => vertex.Position));
    }
}
