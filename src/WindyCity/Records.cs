namespace WindyCity;

/// <summary>
/// The shortest time of a lap or of a race, with the car that drove it.
/// </summary>
public sealed record BestTime(float Time, string Car);

/// <summary>
/// Remembers the best times of the player on each circuit, also when the game is closed.
/// </summary>
public sealed class Records(SaveFile<Dictionary<string, BestTime>>? file = null)
{
    private readonly Dictionary<string, BestTime> _times = file?.Load() ?? [];

    public BestTime? GetLap(Track track)
    {
        return _times.GetValueOrDefault(GetKey(track));
    }

    public BestTime? GetRace(Track track, int laps)
    {
        return _times.GetValueOrDefault($"{GetKey(track)}, {laps} laps");
    }

    /// <summary>
    /// Keeps the time of a lap when it is the best one, and tells if it is.
    /// </summary>
    public bool AddLap(Track track, float time, string car)
    {
        return Add(GetKey(track), time, car);
    }

    /// <summary>
    /// Keeps the time of a whole race when it is the best one for this number of laps, and tells if it is.
    /// </summary>
    public bool AddRace(Track track, int laps, float time, string car)
    {
        return Add($"{GetKey(track)}, {laps} laps", time, car);
    }

    /// <summary>
    /// Names a circuit with its bends too, because an old time means nothing after the lap changes.
    /// </summary>
    private static string GetKey(Track track)
    {
        var shape = track.Bends.Sum(bend => (double)MathF.Abs(bend.Place.X) + (MathF.Abs(bend.Place.Y) * 3) + bend.Radius);
        return FormattableString.Invariant($"{track.Name} {track.Bends.Count}-{shape:0}");
    }

    private bool Add(string key, float time, string car)
    {
        if (_times.TryGetValue(key, out var best) && best.Time <= time)
        {
            return false;
        }

        _times[key] = new BestTime(time, car);
        file?.Save(_times);
        return true;
    }
}
