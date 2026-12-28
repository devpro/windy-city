using System.Globalization;
using System.Text;
using Microsoft.Xna.Framework;
using static WindyCity.MeshBuilder;

namespace WindyCity;

/// <summary>
/// Writes the names of the streets and of the shops on boards, with the letters of the road signs of the country.
/// </summary>
public sealed class Signs(PropBuilder props, byte[] letters)
{
    // are the sizes of the image and of the cell of a letter, in pixels, as the image was made
    private const float ImageWidth = 1024;
    private const float ImageHeight = 480;
    private const int CellWidth = 64;
    private const int CellHeight = 80;
    private const int Row = 16;
    private const float Left = 7;
    private const float Baseline = 58;
    private const float Capital = 43;

    // cuts the foot of a cell, into which the highest letters of the next row reach
    private const float Below = 8;

    // is how far each letter moves the next one, in pixels, from the space to the tilde
    private static readonly int[] s_widths =
    [
        14, 17, 27, 43, 36, 51, 44, 15, 23, 21, 33, 36, 16, 23, 15, 34, 38, 20, 36, 35, 39, 36, 37, 33, 37, 37, 15, 16, 36, 36, 36, 32,
        50, 44, 41, 39, 42, 38, 36, 40, 42, 16, 32, 44, 36, 47, 41, 43, 40, 43, 41, 37, 37, 41, 42, 52, 41, 43, 38, 24, 33, 21, 37, 34,
        3, 33, 35, 33, 33, 34, 24, 33, 34, 16, 16, 35, 16, 51, 34, 34, 35, 33, 27, 30, 24, 34, 35, 46, 36, 35, 32, 24, 16, 24, 36
    ];

    private static readonly (string Long, string Short)[] s_words =
    [
        ("North ", "N "), ("South ", "S "), ("East ", "E "), ("West ", "W "), (" Street", " St"), (" Avenue", " Ave"), (" Drive", " Dr"), (" Boulevard", " Blvd"), (" Place", " Pl"),
        (" Parkway", " Pkwy"), (" Court", " Ct"), (" Road", " Rd"), ("Upper ", ""), ("Lower ", "")
    ];

    /// <summary>
    /// Shortens the name of a street, as its sign does.
    /// </summary>
    public static string Shorten(string street)
    {
        return s_words.Aggregate(street, (name, word) => name.Replace(word.Long, word.Short, StringComparison.Ordinal));
    }

    /// <summary>
    /// Tells if two names are the same street, which is North on one side of Madison Street and South on the other.
    /// </summary>
    public static bool IsSameStreet(string? one, string? other)
    {
        return one is not null && other is not null && GetBareName(one) == GetBareName(other);

        static string GetBareName(string name)
        {
            var words = Shorten(name).Split(' ');
            return string.Join(' ', words[0] is "N" or "S" or "E" or "W" ? words[1..] : words);
        }
    }

    /// <summary>
    /// Takes the accents off a text, and leaves out what the image has no letter for.
    /// </summary>
    public static string Simplify(string text)
    {
        var simple = text.Replace('’', '\'').Replace('‘', '\'').Replace('–', '-').Normalize(NormalizationForm.FormD);
        return string.Concat(simple.Where(letter => letter is >= ' ' and <= '~' && CharUnicodeInfo.GetUnicodeCategory(letter) != UnicodeCategory.NonSpacingMark)).Trim();
    }

    /// <summary>
    /// Measures a text, in meters.
    /// </summary>
    /// <param name="size">The height of a capital letter, in meters.</param>
    public static float Measure(string text, float size)
    {
        return text.Sum(letter => s_widths[letter - ' ']) * size / Capital;
    }

    /// <summary>
    /// Adds a board with a text in its middle.
    /// </summary>
    /// <param name="middle">The middle of the front of the board.</param>
    /// <param name="right">The way in which the text goes on.</param>
    /// <param name="size">The height of a capital letter, in meters.</param>
    public void Add(string text, Vector3 middle, Vector2 right, float size, Color board, Color ink, float glow)
    {
        var (side, front) = (At(right), At(new Vector2(-right.Y, right.X)));
        var (half, high) = ((Measure(text, size) / 2) + (size * 0.5f), size * 0.95f);
        var style = Plain(0.55f, 0, glow);
        props.AddBox(middle - (front * 0.04f), side * half, new Vector3(0, high, 0), front * 0.04f, board, style);
        var place = middle + (front * 0.015f) - (side * (half - (size * 0.5f))) - new Vector3(0, size / 2, 0);
        var pixel = size / Capital;
        foreach (var letter in text)
        {
            var number = letter - ' ';
            var width = s_widths[number];
            if (letter != ' ')
            {
                var (x, y) = (((number % Row) * CellWidth) + Left, number / Row * CellHeight);
                var (low, up) = (new Vector3(0, (Baseline - CellHeight + Below) * pixel, 0), new Vector3(0, (Baseline - 2) * pixel, 0));
                props.AddQuad(
                    "letters", letters, place + low, place + low + (side * width * pixel), place + up + (side * width * pixel), place + up, front, ink, style,
                    new Vector2(x / ImageWidth, (y + CellHeight - Below) / ImageHeight), new Vector2((x + width) / ImageWidth, (y + 2) / ImageHeight));
            }

            place += side * width * pixel;
        }
    }
}
