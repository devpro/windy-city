using Microsoft.Xna.Framework;
using static WindyCity.MeshBuilder;

namespace WindyCity;

/// <summary>
/// Builds the famous towers whose shape the map does not know.
/// </summary>
public static class FamousTowers
{
    /// <summary>
    /// Is the height at which the crown of the Wrigley Building begins.
    /// </summary>
    public const float WrigleyCrown = 91;

    /// <summary>
    /// Is the height at which the crown of the Tribune Tower begins.
    /// </summary>
    public const float TribuneCrown = 106;

    private static readonly Color s_white = new(200, 199, 194);
    private static readonly Color s_red = new(150, 62, 52);
    private static readonly Color s_black = new(30, 29, 30);
    private static readonly Color s_concrete = new(186, 178, 160);
    private static readonly Color[] s_cars = [new(150, 150, 152), new(44, 46, 50), new(128, 40, 36), new(46, 66, 104), new(186, 184, 178), new(92, 94, 96)];

    /// <summary>
    /// Adds an antenna of the Willis Tower, which gets thinner in steps. The map knows its widest part only.
    /// </summary>
    public static void AddWillisAntenna(MeshBuilder solids, Vector2[] outline, float top)
    {
        const float roof = 440;
        var center = GetCenter(outline);
        var low = roof;
        foreach (var (part, width) in new[] { (0.32f, 1f), (0.64f, 0.66f), (0.94f, 0.36f), (1f, 0.12f) })
        {
            var high = MathHelper.Lerp(roof, top, part);
            // glows a little, because lamps on the roof light the antennas at night
            AddDrum(solids, Scale(outline, center, width), low, high, s_white, Plain(0.6f, 0, 0.03f));
            low = high;
        }
    }

    /// <summary>
    /// Adds the Hancock tower, whose walls lean to each other. The map knows its foot only.
    /// </summary>
    public static void AddHancock(MeshBuilder solids, Vector2[] outline, float height)
    {
        const float crosses = 322;
        const int tiers = 5;
        var (least, most) = (outline.Aggregate(Vector2.Min), outline.Aggregate(Vector2.Max));
        var center = (least + most) / 2;
        var low = (most - least) / 2;
        var high = low * 0.6f;
        Vector2[] corners = [new(-1, -1), new(1, -1), new(1, 1), new(-1, 1)];
        var steel = new Color(84, 82, 82);
        for (var i = 0; i < 4; i++)
        {
            var (one, two) = (corners[i], corners[(i + 1) % 4]);
            var normal = Vector3.Normalize(Vector3.Cross(Get(two, 0) - Get(one, 0), Get(one, height) - Get(one, 0)));
            normal *= Vector3.Dot(normal, At((one + two) / 2)) < 0 ? -1 : 1;
            var bays = MathF.Round(Vector2.Distance(one * low, two * low) / 3);
            AddWall(0, crosses, s_black, new Vector4(3, 3.4f, 0.7f, 0.6f));
            // closes the floors of the machines, over which a ring of lamps shines at night
            AddWall(crosses, 336, s_black, Plain(0.6f, 0.3f));
            AddWall(336, 340, s_white, Plain(0.6f, 0, 0.12f));
            AddWall(340, height, s_black, Plain(0.6f, 0.3f));
            for (var tier = 0; tier < tiers; tier++)
            {
                var (from, to) = (tier * crosses / tiers, (tier + 1) * crosses / tiers);
                AddStrip(Get(one, from), Get(two, to), 2.2f);
                AddStrip(Get(two, from), Get(one, to), 2.2f);
                AddStrip(Get(one, to), Get(two, to), 1.8f);
            }

            AddStrip(Get(one, 0), Get(one, height), 2.4f);
            AddStrip(Get(two, 0), Get(two, height), 2.4f);

            void AddWall(float from, float to, Color color, Vector4 style)
            {
                solids.Quad(Get(one, from), Get(two, from), Get(two, to), Get(one, to), normal, color, style, new(0, from), new(bays * 3, to));
            }

            void AddStrip(Vector3 from, Vector3 to, float width)
            {
                // stands before the wall by more than the depth of a far pixel, or the two would flicker
                var out1 = normal * 0.9f;
                var side = Vector3.Normalize(Vector3.Cross(to - from, normal)) * width / 2;
                solids.Quad(from + out1 - side, from + out1 + side, to + out1 + side, to + out1 - side, normal, steel, Plain(0.5f, 0.3f));
            }
        }

        solids.Flat([.. corners.Select(corner => center + (corner * high))], height, s_black, Plain());
        foreach (var side in new[] { -12, 12 })
        {
            var foot = center + new Vector2(side, 0);
            var from = height;
            foreach (var (to, radius, color) in new[] { (height + 26, 2.9f, s_white), (height + 58, 1.7f, s_white), (height + 74, 1, s_red), (height + 88, 0.9f, s_white), (height + 101, 0.7f, s_red), (height + 113, 0.35f, s_white) })
            {
                AddDrum(solids, GetCircle(foot, radius, 10), from, to, color, Plain(0.6f, 0, 0.03f));
                from = to;
            }
        }

        Vector3 Get(Vector2 corner, float at)
        {
            return At(center + (corner * Vector2.Lerp(low, high, at / height)), at);
        }
    }

    /// <summary>
    /// Adds the upper floors of a tower of Marina City. Each one is a ring of round balconies before a wall of glass.
    /// </summary>
    /// <param name="outline">The edge of the balconies.</param>
    public static void AddMarinaFlats(MeshBuilder solids, Vector2[] outline, float low, float high)
    {
        const float floor = 2.8f;
        const float slab = 0.62f;
        var center = GetCenter(outline);
        var glass = Scale(outline, center, 0.84f);
        // fits in whole windows, two for each of the sixteen balconies
        AddWindows(solids, glass, low, high, new Color(96, 92, 84, 90), 32, new Vector2(floor, 0.74f));
        // closes the tower from below, where the eye looks up from the road
        AddRing(solids, glass, Scale(glass, center, 0.01f), low, _ => 0, Vector3.Down);
        for (var at = low; at < high - 1; at += floor)
        {
            AddBand(solids, outline, at, at + slab, s_concrete, Plain());
            AddRing(solids, outline, glass, at, _ => 0, Vector3.Down);
            AddRing(solids, outline, glass, at + slab, _ => 0, Vector3.Up);
        }

        AddDrum(solids, outline, high - 0.8f, high + 0.4f, s_concrete, Plain());
    }

    /// <summary>
    /// Adds the lower floors of a tower of Marina City: a road that turns up to the flats, with cars parked at its edge.
    /// </summary>
    public static void AddMarinaGarage(MeshBuilder solids, Vector2[] outline, float high)
    {
        const float turn = 2.75f;
        const float first = 4.6f;
        var center = GetCenter(outline);
        var count = outline.Length;
        var core = Scale(outline, center, 0.55f);
        // stands at the line that stops a car, as the columns do
        AddWindows(solids, Scale(outline, center, 0.985f), 0, first, new Color(96, 92, 84, 90), 24, new Vector2(first, 0.8f));
        AddBand(solids, core, first, high, new Color(72, 68, 62), Plain());
        var number = 0;
        for (var at = first; at < high - turn - 1; at += turn)
        {
            for (var i = 0; i < count; i++)
            {
                var (a, b) = (outline[i], outline[(i + 1) % count]);
                var (rise, next) = (at + (turn * i / count), at + (turn * (i + 1) / count));
                var normal = Vector3.Normalize(At(((a + b) / 2) - center));
                solids.Quad(At(a, rise), At(b, next), At(b, next + 0.8f), At(a, rise + 0.8f), normal, s_concrete, Plain());
            }

            AddRing(solids, outline, core, at, i => turn * i / count, Vector3.Down);
            AddRing(solids, outline, core, at + 0.3f, i => turn * i / count, Vector3.Up);
            // leaves some places free
            for (var i = 0; i < 28; i++, number++)
            {
                if (number * 7 % 11 is 0 or 5)
                {
                    continue;
                }

                var share = (i + 0.5f) / 28 * count;
                var edge = Vector2.Lerp(outline[(int)share], outline[((int)share + 1) % count], share % 1);
                var ground = at + 0.3f + (turn * share / count);
                var color = s_cars[number * 5 % 13 % s_cars.Length];
                var (tail, nose) = (Vector2.Lerp(edge, center, 0.04f), Vector2.Lerp(edge, center, 0.26f));
                solids.Beam(At(tail, ground + 0.95f), At(nose, ground + 0.95f), 1.75f, 0.7f, color, Plain(0.35f, 0.2f));
                solids.Beam(At(Vector2.Lerp(tail, nose, 0.12f), ground + 1.42f), At(Vector2.Lerp(tail, nose, 0.7f), ground + 1.42f), 1.5f, 0.5f, new Color(24, 26, 28), Plain(0.15f, 0.2f));
            }
        }

        // carries the flats
        for (var i = 0; i < 16; i++)
        {
            var share = i / 16f * count;
            var foot = Vector2.Lerp(outline[(int)share], outline[((int)share + 1) % count], share % 1);
            solids.Beam(At(foot), At(foot, high), 0.7f, 0.7f, s_concrete, Plain());
        }
    }

    /// <summary>
    /// Adds the top of the Wrigley Building: a clock on each side, then steps that end with a point.
    /// </summary>
    public static void AddWrigleyCrown(MeshBuilder solids, Vector2[] outline, float top)
    {
        // is lit from below at night
        var tile = Plain(0.45f, 0, 0.035f);
        var center = GetCenter(outline);
        var radius = Vector2.Distance(outline[0], center);
        AddDrum(solids, Scale(outline, center, 1.1f), WrigleyCrown - 0.4f, WrigleyCrown + 0.6f, s_white, tile, true);
        AddDrum(solids, outline, WrigleyCrown + 0.6f, 103, s_white, tile);
        AddDrum(solids, Scale(outline, center, 1.1f), 103, 104.1f, s_white, tile, true);
        for (var i = 0; i < 4; i++)
        {
            var (a, b) = (outline[i], outline[(i + 1) % 4]);
            AddClock((a + b) / 2, Vector2.Normalize(b - a), Vector2.Normalize(((a + b) / 2) - center));
            // sets a small spire on each corner
            var corner = Vector2.Lerp(a, center, 0.06f);
            AddDrum(solids, GetCircle(corner, 0.8f, 8), 104.1f, 107, s_white, tile);
            AddCone(solids, GetCircle(corner, 0.95f, 8), 107, 109.5f, s_white, tile);
        }

        var second = Scale(outline, center, 0.7f);
        AddWindows(solids, second, 104.1f, 114, new Color(s_white, 90), 16, new Vector2(9.9f, 0.72f), 0.42f);
        AddDrum(solids, Scale(outline, center, 0.78f), 114, 114.9f, s_white, tile, true);
        // stands on open columns
        var inner = GetCircle(center, radius * 0.3f, 12);
        AddDrum(solids, inner, 114.9f, 122, new Color(120, 118, 112), Plain());
        foreach (var foot in GetCircle(center, radius * 0.45f, 8))
        {
            solids.Beam(At(foot, 114.9f), At(foot, 122), 0.7f, 0.7f, s_white, tile);
        }

        AddDrum(solids, GetCircle(center, radius * 0.54f, 12), 122, 122.9f, s_white, tile, true);
        AddCone(solids, GetCircle(center, radius * 0.46f, 12), 122.9f, 129, s_white, tile);
        AddCone(solids, GetCircle(center, 0.5f, 8), 128, top, s_white, tile);

        void AddClock(Vector2 place, Vector2 way, Vector2 outside)
        {
            const float middle = 97.3f;
            var (dark, face) = (new Color(40, 38, 36), new Color(214, 206, 182));
            AddDisc(solids, At(place + (outside * 0.3f), middle), At(way), 3.5f, dark, Plain(0.5f));
            AddDisc(solids, At(place + (outside * 0.55f), middle), At(way), 3, face, Plain(0.5f, 0, 0.1f));
            foreach (var (angle, length, width) in new[] { (0.9f, 1.8f, 0.4f), (-1.05f, 2.6f, 0.28f) })
            {
                var hand = (At(way) * MathF.Sin(angle)) + (Vector3.Up * MathF.Cos(angle));
                var side = Vector3.Cross(hand, At(outside)) * width / 2;
                var from = At(place + (outside * 0.8f), middle);
                solids.Quad(from - side, from + side, from + (hand * length) + side, from + (hand * length) - side, At(outside), dark, Plain(0.5f));
            }
        }
    }

    /// <summary>
    /// Adds the stone ribs of the Tribune Tower, and its crown: a tower with eight sides, held by arches that stand free around it.
    /// </summary>
    public static void AddTribuneCrown(MeshBuilder solids, Vector2[] outline, float bay, float top)
    {
        var stone = new Color(172, 164, 146);
        // is lit from below at night
        var lit = Plain(0.8f, 0, 0.03f);
        var center = GetMiddle(outline);
        for (var i = 0; i < outline.Length; i++)
        {
            var (a, b) = (outline[i], outline[(i + 1) % outline.Length]);
            var count = Math.Max(1, (int)MathF.Round(Vector2.Distance(a, b) / bay));
            for (var j = 0; j < count; j++)
            {
                // starts over the low house around the tower
                var foot = Vector2.Lerp(a, b, j / (float)count);
                solids.Beam(At(foot, 25), At(foot, TribuneCrown + 2.5f), 0.8f, 0.8f, stone, Plain());
            }
        }

        const float inner = 9.2f;
        const float outer = 13.4f;
        var ring = GetCircle(center, inner, 8, 0.5f);
        AddWindows(solids, ring, TribuneCrown - 1, 131, new Color(stone, 90), 24, new Vector2(12.5f, 0.84f), 0.4f);
        AddDrum(solids, GetCircle(center, inner + 0.5f, 8, 0.5f), 131, 133.5f, stone, lit, true);
        AddDrum(solids, GetCircle(center, inner - 2.6f, 8, 0.5f), 133.5f, 137, stone, lit);
        var piers = GetCircle(center, outer, 8, 0.5f);
        for (var i = 0; i < 8; i++)
        {
            var (pier, wall) = (piers[i], ring[i]);
            solids.Beam(At(pier, TribuneCrown - 1), At(pier, 121), 1.5f, 1.5f, stone, lit);
            AddCone(solids, GetCircle(pier, 1, 4, 0.5f), 121, 126, stone, lit);
            // bends up to the wall, as a half arch
            var last = At(pier, 116);
            for (var j = 1; j <= 5; j++)
            {
                var share = j / 5f;
                var next = At(Vector2.Lerp(pier, wall, share), 116 + (10 * MathF.Sin(share * MathHelper.PiOver2)));
                solids.Beam(last, next, 0.8f, 1.5f, stone, lit);
                last = next;
            }

            solids.Beam(At(wall, TribuneCrown - 1), At(wall, 134.5f), 1.1f, 1.1f, stone, lit);
            AddCone(solids, GetCircle(wall, 0.8f, 4, 0.5f), 134.5f, top, stone, lit);
        }
    }

    /// <summary>
    /// Adds a tower of the St. Regis, whose walls lean out and in again. Two towers side by side go opposite ways, and so fit together.
    /// </summary>
    /// <param name="way">Is 1 for a tower that starts by growing, and -1 for its neighbour.</param>
    public static void AddStRegis(MeshBuilder solids, Vector2[] outline, float height, int way)
    {
        const float floor = 3.2f;
        const float half = floor * 7;
        const float depth = 0.07f;
        // is the floor that is empty, so that the wind goes through the highest tower
        const float gap = half * 13;
        var center = GetMiddle(outline);
        var glass = new Color(96, 130, 138, 90);
        var low = 0f;
        for (var next = half; low < height; next += half * 2)
        {
            var high = MathF.Min(next, height);
            var (from, to) = (Scale(outline, center, GetSize(low)), Scale(outline, center, GetSize(high)));
            // shows the shops on the lowest floor only
            AddWindows(solids, from, low, high, low == 0 ? new Color(glass, 200) : glass, 56, new Vector2(floor, 0.84f), 0.92f, to);
            low = high;
            if (MathF.Abs(low - gap) < 0.1f && height > 300)
            {
                AddRing(solids, to, Scale(to, center, 0.7f), low, _ => 0, Vector3.Up);
                AddBand(solids, Scale(to, center, 0.7f), low, low + (floor * 2), new Color(40, 44, 46), Plain());
                foreach (var corner in to.Where((_, i) => i % 2 == 0))
                {
                    var foot = Vector2.Lerp(corner, center, 0.06f);
                    solids.Beam(At(foot, low), At(foot, low + (floor * 2)), 1, 1, s_concrete, Plain());
                }

                low += floor * 2;
                AddRing(solids, Scale(outline, center, GetSize(low)), Scale(to, center, 0.7f), low, _ => 0, Vector3.Down);
            }
        }

        solids.Flat(Scale(outline, center, GetSize(height)), height, new Color(120, 128, 130), Plain());

        // goes from the outline of the map at the ground to its widest and its narrowest form in turn
        float GetSize(float at)
        {
            var share = at / half;
            var turn = (share + 1) % 4;
            return 1 + (depth * way * (turn < 2 ? turn - 1 : 3 - turn));
        }
    }

    /// <summary>
    /// Adds the spire of the Trump Tower, which ends in a point.
    /// </summary>
    public static void AddTrumpSpire(MeshBuilder solids, Vector2[] outline, float roof, float top)
    {
        var center = GetMiddle(outline);
        var steel = new Color(176, 182, 188);
        AddDrum(solids, GetCircle(center, 3.6f, 12), roof - 1, roof + 5, steel, Plain(0.35f, 0.6f));
        AddCone(solids, GetCircle(center, 2.1f, 12), roof + 5, top, steel, Plain(0.35f, 0.6f, 0.03f));
    }

    /// <summary>
    /// Adds the ring of light at the top of the Aon Center.
    /// </summary>
    public static void AddAonCrown(MeshBuilder solids, Vector2[] outline, float height)
    {
        AddBand(solids, Scale(outline, GetMiddle(outline), 1.004f), height - 4.6f, height - 1, s_white, Plain(0.5f, 0, 0.09f));
    }

    // finds the middle of a house whose corners stand closer to each other on one side
    private static Vector2 GetMiddle(Vector2[] outline)
    {
        return (outline.Aggregate(Vector2.Min) + outline.Aggregate(Vector2.Max)) / 2;
    }

    private static Vector2 GetCenter(Vector2[] outline)
    {
        return outline.Aggregate(Vector2.Zero, (sum, point) => sum + point) / outline.Length;
    }

    private static Vector2[] Scale(Vector2[] outline, Vector2 center, float size)
    {
        return [.. outline.Select(point => center + ((point - center) * size))];
    }

    private static Vector2[] GetCircle(Vector2 center, float radius, int sides, float turn = 0)
    {
        return [.. Enumerable.Range(0, sides).Select(i => center + (radius * new Vector2(MathF.Cos((i + turn) * MathHelper.TwoPi / sides), MathF.Sin((i + turn) * MathHelper.TwoPi / sides))))];
    }

    private static void AddBand(MeshBuilder solids, Vector2[] ring, float low, float high, Color color, Vector4 style)
    {
        var center = GetCenter(ring);
        for (var i = 0; i < ring.Length; i++)
        {
            var (a, b) = (ring[i], ring[(i + 1) % ring.Length]);
            solids.Quad(At(a, low), At(b, low), At(b, high), At(a, high), GetNormal(a, b, center), color, style, new(0, low), new(Vector2.Distance(a, b), high));
        }
    }

    /// <summary>
    /// Adds a round wall with windows, which are as wide as needed to make a whole number of them.
    /// </summary>
    /// <param name="floor">The height of a floor, then the share of it that is glass.</param>
    /// <param name="width">The share of glass along the wall.</param>
    /// <param name="upper">The ring at the top, for a wall that leans.</param>
    private static void AddWindows(MeshBuilder solids, Vector2[] ring, float low, float high, Color color, int count, Vector2 floor, float width = 0.86f, Vector2[]? upper = null)
    {
        var center = GetCenter(ring);
        var length = ring.Select((point, i) => Vector2.Distance(point, ring[(i + 1) % ring.Length])).Sum();
        var walked = 0f;
        for (var i = 0; i < ring.Length; i++)
        {
            var (a, b) = (ring[i], ring[(i + 1) % ring.Length]);
            var next = walked + Vector2.Distance(a, b);
            // counts the height from the foot of the wall, so that no floor is cut
            var (topA, topB) = upper is null ? (a, b) : (upper[i], upper[(i + 1) % ring.Length]);
            // leans the normal with the wall, because the glass then mirrors another part of the sky
            var lean = Vector2.Dot(((topA + topB) - (a + b)) / 2, Vector2.Normalize(((a + b) / 2) - center)) / (high - low);
            var normal = Vector3.Normalize(GetNormal(a, b, center) - (Vector3.Up * lean));
            solids.Quad(At(a, low), At(b, low), At(topB, high), At(topA, high), normal, color, new Vector4(length / count, floor.X, width, floor.Y), new(walked, 0), new(next, high - low));
            walked = next;
        }
    }

    private static void AddDrum(MeshBuilder solids, Vector2[] ring, float low, float high, Color color, Vector4 style, bool hasFloor = false)
    {
        AddBand(solids, ring, low, high, color, style);
        solids.Flat(ring, high, color, style);
        if (hasFloor)
        {
            solids.Flat(ring, low, color, style);
        }
    }

    private static void AddCone(MeshBuilder solids, Vector2[] ring, float low, float high, Color color, Vector4 style)
    {
        var center = GetCenter(ring);
        for (var i = 0; i < ring.Length; i++)
        {
            var (a, b) = (ring[i], ring[(i + 1) % ring.Length]);
            var normal = Vector3.Normalize(GetNormal(a, b, center) + (Vector3.Up * Vector2.Distance(a, center) / (high - low)));
            solids.Quad(At(a, low), At(b, low), At(center, high), At(center, high), normal, color, style);
        }
    }

    /// <summary>
    /// Adds a floor between two rings with as many points.
    /// </summary>
    private static void AddRing(MeshBuilder solids, Vector2[] outside, Vector2[] inside, float height, Func<int, float> getRise, Vector3 normal)
    {
        for (var i = 0; i < outside.Length; i++)
        {
            var next = (i + 1) % outside.Length;
            var (low, high) = (height + getRise(i), height + getRise(i + 1));
            solids.Quad(At(outside[i], low), At(outside[next], high), At(inside[next], high), At(inside[i], low), normal, s_concrete, Plain());
        }
    }

    private static void AddDisc(MeshBuilder solids, Vector3 center, Vector3 right, float radius, Color color, Vector4 style)
    {
        const int sides = 20;
        var normal = Vector3.Cross(right, Vector3.Up);
        for (var i = 0; i < sides; i++)
        {
            solids.Quad(center, Get(i), Get(i + 1), Get(i + 1), normal, color, style);
        }

        Vector3 Get(int index)
        {
            var angle = index * MathHelper.TwoPi / sides;
            return center + (radius * ((right * MathF.Cos(angle)) + (Vector3.Up * MathF.Sin(angle))));
        }
    }

    private static Vector3 GetNormal(Vector2 a, Vector2 b, Vector2 center)
    {
        var way = b - a;
        var normal = way.LengthSquared() < 0.0001f ? a - center : new Vector2(way.Y, -way.X);
        return Vector3.Normalize(At(Vector2.Dot(normal, a - center) < 0 ? -normal : normal));
    }
}
