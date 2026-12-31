namespace WindyCity;

/// <summary>
/// Keeps the names of the sights that were found, so that a visit goes on another day.
/// </summary>
public sealed class TourFile(SaveFile<string[]> file)
{
    public TourFile(string path)
        : this(new SaveFile<string[]>(path))
    {
    }

    /// <summary>
    /// Gets the file of the current user.
    /// </summary>
    public static TourFile CreateDefault()
    {
        return new TourFile(SaveFile<string[]>.CreateDefault("windy-city"));
    }

    /// <summary>
    /// Reads the names, or gives none when there is no file or when it is damaged.
    /// </summary>
    public string[] Load()
    {
        return file.Load() ?? [];
    }

    /// <summary>
    /// Writes the names, and tells if it is done. A full disk must not stop the game.
    /// </summary>
    public bool Save(IEnumerable<string> names)
    {
        return file.Save([.. names]);
    }
}
