namespace WindyCity;

/// <summary>
/// Says how much work the picture may cost. The first values are the best ones, for a strong graphics card.
/// </summary>
public sealed record VideoSettings
{
    public static readonly VideoSettings Beautiful = new();

    public static readonly VideoSettings Balanced = new() { Picture = 100, Shadows = 2048, Details = 150, Mirrors = 1 };

    public static readonly VideoSettings Light = new() { Picture = 67, Edges = 2, Shadows = 1024, Details = 100, Mirrors = 0, HasSoftShade = false };

    // is the height from which a screen is fine enough, so that no more pixels are drawn than it has
    private const int FineHeight = 1800;

    private static readonly int[] s_pictures = [50, 67, 80, 100, 150];
    private static readonly int[] s_edges = [0, 2, 4];
    private static readonly int[] s_shadows = [1024, 2048, 4096];
    private static readonly int[] s_details = [100, 150, 250];
    private static readonly int[] s_mirrors = [0, 1, 2];
    private static readonly VideoSettings[] s_levels = [Light, Balanced, Beautiful];

    /// <summary>
    /// Gets the resolution of the player, or zero to follow the screen.
    /// </summary>
    public int Width { get; init; }

    public int Height { get; init; }

    public bool IsFullScreen { get; init; }

    /// <summary>
    /// Gets how many lines are drawn for a hundred lines of the resolution.
    /// </summary>
    public int Picture { get; init; } = 150;

    /// <summary>
    /// Gets how many samples smooth the edges of a shape, or zero.
    /// </summary>
    public int Edges { get; init; } = 4;

    /// <summary>
    /// Gets the size of a shadow map, in pixels.
    /// </summary>
    public int Shadows { get; init; } = 4096;

    /// <summary>
    /// Gets how far the trees and the objects of the streets are real models, in percent of the shortest distance.
    /// </summary>
    public int Details { get; init; } = 250;

    /// <summary>
    /// Gets what shiny things mirror: only the sky, then the houses around, then also the picture itself on a wet road.
    /// </summary>
    public int Mirrors { get; init; } = 2;

    /// <summary>
    /// Gets if the corners and the gaps between things lose a part of the light.
    /// </summary>
    public bool HasSoftShade { get; init; } = true;

    /// <summary>
    /// Gets if the number of pictures per second is shown.
    /// </summary>
    public bool ShowsRate { get; init; }

    public string GetLevel()
    {
        return FindLevel() switch { 0 => "Light", 1 => "Balanced", 2 => "Beautiful", _ => "Own choice" };
    }

    /// <summary>
    /// Finds the resolutions of a screen that have its shape, from the smallest to its own.
    /// </summary>
    public static IReadOnlyList<(int Width, int Height)> FindResolutions(IEnumerable<(int Width, int Height)> modes, (int Width, int Height) screen)
    {
        const int lowest = 720;
        var shape = (float)screen.Width / screen.Height;
        // allows a small difference, because 1366x768 is not exactly as wide as 1920x1080
        return
        [
            .. modes.Where(mode => mode.Height >= lowest && mode.Height < screen.Height && mode.Width < screen.Width && MathF.Abs(((float)mode.Width / mode.Height) - shape) < 0.02f)
                .Append(screen).Distinct().OrderBy(mode => mode.Height).ThenBy(mode => mode.Width)
        ];
    }

    /// <summary>
    /// Goes to the next resolution of the screen. The automatic one stands before the smallest.
    /// </summary>
    public VideoSettings TurnResolution(int step, IReadOnlyList<(int Width, int Height)> resolutions)
    {
        // takes a resolution of another screen as the automatic one, which is minus one here
        var index = resolutions.Index().Where(entry => entry.Item == (Width, Height)).Select(entry => entry.Index).DefaultIfEmpty(-1).First();
        var count = resolutions.Count + 1;
        var next = ((index + 1 + step + count) % count) - 1;
        var (width, height) = next < 0 ? (0, 0) : resolutions[next];
        return this with { Width = width, Height = height };
    }

    /// <summary>
    /// Gets the size at which the city is drawn, before it is brought to the size of the screen.
    /// </summary>
    public (int Width, int Height) GetSize(int screenWidth, int screenHeight)
    {
        if (Height > 0 && Height < screenHeight)
        {
            // keeps the shape of the screen, because the player may have moved to another one
            (screenWidth, screenHeight) = (screenWidth * Height / screenHeight, Height);
        }

        var picture = screenHeight < FineHeight ? Picture : Math.Min(Picture, 100);
        return (Math.Max(1, screenWidth * picture / 100), Math.Max(1, screenHeight * picture / 100));
    }

    /// <summary>
    /// Goes to the next level, and starts again after the last one. An own choice goes to one of both ends.
    /// </summary>
    public VideoSettings TurnLevel(int step)
    {
        var level = FindLevel();
        var next = level < 0 ? (step > 0 ? 0 : s_levels.Length - 1) : (level + step + s_levels.Length) % s_levels.Length;
        // keeps what the player chose for the screen, because a level says only how much is drawn
        return s_levels[next] with { Width = Width, Height = Height, IsFullScreen = IsFullScreen, ShowsRate = ShowsRate };
    }

    public VideoSettings TurnPicture(int step)
    {
        return this with { Picture = Turn(s_pictures, Picture, step) };
    }

    public VideoSettings TurnEdges(int step)
    {
        return this with { Edges = Turn(s_edges, Edges, step) };
    }

    public VideoSettings TurnShadows(int step)
    {
        return this with { Shadows = Turn(s_shadows, Shadows, step) };
    }

    public VideoSettings TurnDetails(int step)
    {
        return this with { Details = Turn(s_details, Details, step) };
    }

    public VideoSettings TurnMirrors(int step)
    {
        return this with { Mirrors = Turn(s_mirrors, Mirrors, step) };
    }

    /// <summary>
    /// Replaces each value that the game does not know, because a file can be changed by hand.
    /// </summary>
    public VideoSettings Repair()
    {
        // leaves out a tiny or broken resolution, with which no menu could be read
        var hasSize = Width is >= 640 and <= 16384 && Height is >= 480 and <= 16384;
        return this with
        {
            Width = hasSize ? Width : 0,
            Height = hasSize ? Height : 0,
            Picture = s_pictures.Contains(Picture) ? Picture : Beautiful.Picture,
            Edges = s_edges.Contains(Edges) ? Edges : Beautiful.Edges,
            Shadows = s_shadows.Contains(Shadows) ? Shadows : Beautiful.Shadows,
            Details = s_details.Contains(Details) ? Details : Beautiful.Details,
            Mirrors = s_mirrors.Contains(Mirrors) ? Mirrors : Beautiful.Mirrors
        };
    }

    private static int Turn(int[] values, int value, int step)
    {
        return values[(Array.IndexOf(values, value) + step + values.Length) % values.Length];
    }

    private int FindLevel()
    {
        return Array.IndexOf(s_levels, this with { Width = 0, Height = 0, IsFullScreen = false, ShowsRate = false });
    }
}
