using Microsoft.Xna.Framework;
using static WindyCity.MeshBuilder;

namespace WindyCity;

/// <summary>
/// A piece of a jet of water, with the way in which it flies.
/// </summary>
public readonly record struct Splash(Vector3 Place, Vector3 Speed, float Size, float Strength);

/// <summary>
/// The Buckingham Fountain: its basins of pink marble, its sea horses and its water.
/// </summary>
public static class Fountain
{
    private const float Gravity = 9.8f;

    // is where the water of the pool stands, over the ground
    private const float PoolLevel = 0.62f;

    private static readonly Color s_marble = new(186, 158, 146);
    private static readonly Color s_water = new(46, 76, 78);
    private static readonly Color s_bronze = new(70, 104, 92);

    /// <summary>
    /// Gets the middle of the fountain on the map.
    /// </summary>
    public static Vector2 Center { get; } = new(665.4f, 355.9f);

    /// <summary>
    /// Finds the pool on the map, which is no water of the city, because it lies over the ground.
    /// </summary>
    public static Vector2[]? FindPool(CityMap map)
    {
        return map.Water.FirstOrDefault(ring => Polygon.Contains(ring, Center) && MathF.Abs(Polygon.GetArea(ring)) is > 4000 and < 12_000);
    }

    public static void Build(MeshBuilder solids, MeshBuilder water, Vector2[] pool)
    {
        const float rim = 0.9f;
        Vector2[] inside = [.. pool.Select(point => Vector2.Lerp(point, Center, 0.012f))];
        for (var i = 0; i < pool.Length; i++)
        {
            var next = (i + 1) % pool.Length;
            var out1 = At(Vector2.Normalize(((pool[i] + pool[next]) / 2) - Center));
            solids.Quad(At(pool[i]), At(pool[next]), At(pool[next], rim), At(pool[i], rim), out1, s_marble, Plain(0.6f));
            solids.Quad(At(pool[i], rim), At(pool[next], rim), At(inside[next], rim), At(inside[i], rim), Vector3.Up, s_marble, Plain(0.6f));
            solids.Quad(At(inside[i]), At(inside[next]), At(inside[next], rim), At(inside[i], rim), -out1, s_marble, Plain(0.6f));
        }

        water.Flat(inside, PoolLevel, s_water, Plain(0.06f));

        // turns each basin around the middle: a foot that opens into a bowl, with a round edge
        AddTurned(solids, water, [(15.2f, 0), (15.2f, 2.3f), (15.9f, 2.6f), (15.9f, 3), (15.2f, 3)], 2.8f);
        AddTurned(solids, water, [(4.6f, 2.8f), (4.6f, 3.6f), (6.2f, 4.5f), (9, 5), (9.2f, 5.5f), (8.7f, 5.5f)], 5.3f);
        AddTurned(solids, water, [(1.9f, 5.3f), (1.9f, 6), (2.5f, 6.6f), (3.6f, 7), (3.7f, 7.5f), (3.3f, 7.5f)], 7.35f);
        for (var i = 0; i < 8; i++)
        {
            AddSeaHorse(solids, GetSeaHorse(i));
        }
    }

    /// <summary>
    /// Finds the outlines of what stands in the pool.
    /// </summary>
    public static IEnumerable<Vector2[]> GetFeet()
    {
        yield return [.. Enumerable.Range(0, 40).Select(i => Center + (Car.GetForward(i * MathHelper.TwoPi / 40) * 15.2f))];
        for (var i = 0; i < 8; i++)
        {
            var place = GetSeaHorse(i);
            yield return [place + new Vector2(-1.3f, -1.3f), place + new Vector2(1.3f, -1.3f), place + new Vector2(1.3f, 1.3f), place + new Vector2(-1.3f, 1.3f)];
        }
    }

    /// <summary>
    /// Finds all the water in the air at a time.
    /// </summary>
    public static IEnumerable<Splash> GetSplashes(float time)
    {
        // rises and sinks slowly, as the show of the real one does
        var high = 24 + (13 * MathF.Sin(time * 0.21f));
        foreach (var splash in Throw(At(Center, 7.4f), Vector3.Up * MathF.Sqrt(2 * Gravity * high), 46, 7.4f, 0.8f, time, 0.034f))
        {
            yield return splash;
        }

        for (var i = 0; i < 8; i++)
        {
            // throws the water from the pool into the lowest basin
            var mouth = GetSeaHorse(i);
            var way = Vector2.Normalize(Center - mouth);
            const float up = 9.4f;
            var from = At(mouth + (way * 1.3f), 2.7f);
            var flight = 2 * up / Gravity;
            foreach (var splash in Throw(from, At(way * (Vector2.Distance(mouth, Center) - 12.5f) / flight) + (Vector3.Up * up), 13, 2.9f, 0.3f, time + (i * 0.37f), 0.012f))
            {
                yield return splash;
            }
        }

        for (var i = 0; i < 20; i++)
        {
            // lets small jets fall from the middle basin around it
            var way = Car.GetForward((i + 0.5f) * MathHelper.TwoPi / 20);
            foreach (var splash in Throw(At(Center + (way * 8.4f), 5.5f), At(way * 1.9f) + (Vector3.Up * 6.2f), 7, 2.9f, 0.22f, time + (i * 0.21f), 0.012f))
            {
                yield return splash;
            }
        }
    }

    private static IEnumerable<Splash> Throw(Vector3 from, Vector3 speed, int count, float low, float size, float time, float spread)
    {
        // is how long the water flies before it falls into a basin
        var flight = (speed.Y + MathF.Sqrt((speed.Y * speed.Y) + (2 * Gravity * MathF.Max(0, from.Y - low)))) / Gravity;
        for (var i = 0; i < count; i++)
        {
            var share = ((time / flight) + (i / (float)count)) % 1;
            share = share < 0 ? share + 1 : share;
            var age = share * flight;
            var angle = i * 2.4f;
            // opens the jet while it falls
            var aside = new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle)) * speed.Y * spread * age;
            var place = from + (speed * age) + aside - (Vector3.Up * Gravity * age * age / 2);
            yield return new Splash(place, speed - (Vector3.Up * Gravity * age), size * (0.5f + share), (1 - (share * 0.65f)) * MathF.Min(1, (1 - share) * 8));
        }
    }

    private static Vector2 GetSeaHorse(int number)
    {
        // stands in pairs, one for each state around the lake
        return Center + (Car.GetForward((((number / 2) + 0.5f) * MathHelper.PiOver2) + (number % 2 == 0 ? -0.2f : 0.2f)) * 25);
    }

    private static void AddSeaHorse(MeshBuilder solids, Vector2 place)
    {
        var way = Vector2.Normalize(Center - place);
        solids.Beam(At(place, 0), At(place, 0.9f), 2.6f, 2.6f, s_marble, Plain(0.6f));
        // goes from the tail over the chest to the mouth
        (float Along, float Height, float Width)[] line = [(-3.4f, 1.7f, 0.3f), (-2.7f, 1.35f, 0.5f), (-1.5f, 1.4f, 0.8f), (-0.4f, 1.45f, 1.05f), (0.2f, 2, 1), (0.35f, 2.8f, 0.65f), (0.75f, 3.1f, 0.55f), (1.35f, 2.75f, 0.35f)];
        for (var i = 0; i < line.Length - 1; i++)
        {
            var (one, two) = (line[i], line[i + 1]);
            solids.Beam(At(place + (way * one.Along), one.Height + (one.Width / 2)), At(place + (way * two.Along), two.Height + (two.Width / 2)), (one.Width + two.Width) / 2, (one.Width + two.Width) / 2, s_bronze, Plain(0.45f, 0.5f));
        }
    }

    private static void AddTurned(MeshBuilder solids, MeshBuilder water, (float Radius, float Height)[] line, float level)
    {
        const int sides = 40;
        for (var i = 0; i < sides; i++)
        {
            var (a, b) = (Car.GetForward(i * MathHelper.TwoPi / sides), Car.GetForward((i + 1) * MathHelper.TwoPi / sides));
            for (var j = 0; j < line.Length - 1; j++)
            {
                var (one, two) = (line[j], line[j + 1]);
                var slope = new Vector2(two.Height - one.Height, one.Radius - two.Radius);
                var normal = Vector3.Normalize((At(Vector2.Normalize(a + b)) * slope.X) + (Vector3.Up * slope.Y));
                solids.Quad(
                    At(Center + (a * one.Radius), one.Height), At(Center + (b * one.Radius), one.Height), At(Center + (b * two.Radius), two.Height), At(Center + (a * two.Radius), two.Height),
                    normal, s_marble, Plain(0.6f));
            }
        }

        water.Flat([.. Enumerable.Range(0, sides).Select(i => Center + (Car.GetForward(i * MathHelper.TwoPi / sides) * line[^1].Radius))], level, s_water, Plain(0.06f));
    }
}
