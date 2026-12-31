using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// Finds the large places where the map shows nothing, which are parking lots in most of the city.
/// </summary>
public static class EmptyLots
{
    // is the size of a square of the grid, in meters
    private const float Cell = 3;

    // is the free border around a lot, in squares, which keeps it away from the walls
    private const int Border = 1;

    /// <summary>
    /// Finds rectangles along the axes of the map, which its streets follow too.
    /// </summary>
    /// <param name="outlines">Closed outlines that are taken: houses, parks and water.</param>
    /// <param name="roads">Points along the roads, each with the distance to keep from it.</param>
    /// <param name="smallest">The smallest size of a lot, in meters.</param>
    /// <param name="largest">The largest size of a lot, in meters.</param>
    public static List<(Vector2 Low, Vector2 High)> Find(
        Vector2 low, Vector2 high, IEnumerable<IReadOnlyList<Vector2>> outlines, IEnumerable<(Vector2 Point, float Room)> roads, Vector2 smallest, Vector2 largest)
    {
        var (width, height) = ((int)((high.X - low.X) / Cell), (int)((high.Y - low.Y) / Cell));
        var taken = new bool[width * height];
        foreach (var outline in outlines)
        {
            Fill(outline);
        }

        foreach (var (point, room) in roads)
        {
            var (first, last) = ((point - low - new Vector2(room)) / Cell, (point - low + new Vector2(room)) / Cell);
            for (var y = Math.Max(0, (int)first.Y); y <= Math.Min(height - 1, (int)last.Y); y++)
            {
                for (var x = Math.Max(0, (int)first.X); x <= Math.Min(width - 1, (int)last.X); x++)
                {
                    taken[(y * width) + x] |= Vector2.Distance(low + (new Vector2(x + 0.5f, y + 0.5f) * Cell), point) < room;
                }
            }
        }

        var (least, most) = (GetSize(smallest), GetSize(largest));
        var lots = new List<(Vector2 Low, Vector2 High)>();
        for (var y = 0; y + least.Y <= height; y++)
        {
            for (var x = 0; x + least.X <= width; x++)
            {
                if (!IsFree(x, y, least.X, least.Y))
                {
                    continue;
                }

                var (wide, deep) = (least.X, least.Y);
                while (wide < most.X && x + wide < width && IsFree(x + wide, y, 1, deep))
                {
                    wide++;
                }

                while (deep < most.Y && y + deep < height && IsFree(x, y + deep, wide, 1))
                {
                    deep++;
                }

                for (var i = 0; i < wide * deep; i++)
                {
                    taken[((y + (i / wide)) * width) + x + (i % wide)] = true;
                }

                lots.Add((low + (new Vector2(x + Border, y + Border) * Cell), low + (new Vector2(x + wide - Border, y + deep - Border) * Cell)));
            }
        }

        return lots;

        static Point GetSize(Vector2 size)
        {
            return new Point((int)MathF.Ceiling(size.X / Cell) + (2 * Border), (int)MathF.Ceiling(size.Y / Cell) + (2 * Border));
        }

        bool IsFree(int left, int top, int wide, int deep)
        {
            for (var y = top; y < top + deep; y++)
            {
                if (taken.AsSpan((y * width) + left, wide).Contains(true))
                {
                    return false;
                }
            }

            return true;
        }

        void Fill(IReadOnlyList<Vector2> outline)
        {
            var from = Math.Max(0, (int)((outline.Min(point => point.Y) - low.Y) / Cell));
            var to = Math.Min(height - 1, (int)((outline.Max(point => point.Y) - low.Y) / Cell));
            for (var y = from; y <= to; y++)
            {
                var line = low.Y + ((y + 0.5f) * Cell);
                var cuts = new List<float>();
                for (var i = 0; i < outline.Count; i++)
                {
                    var (a, b) = (outline[i], outline[(i + 1) % outline.Count]);
                    if (a.Y > line != b.Y > line)
                    {
                        cuts.Add(((b.X - a.X) * (line - a.Y) / (b.Y - a.Y)) + a.X);
                    }
                }

                cuts.Sort();
                for (var i = 0; i + 1 < cuts.Count; i += 2)
                {
                    // takes each square that the outline touches on this line
                    var (first, last) = (Math.Max(0, (int)((cuts[i] - low.X) / Cell)), Math.Min(width - 1, (int)((cuts[i + 1] - low.X) / Cell)));
                    for (var x = first; x <= last; x++)
                    {
                        taken[(y * width) + x] = true;
                    }
                }
            }
        }
    }
}
