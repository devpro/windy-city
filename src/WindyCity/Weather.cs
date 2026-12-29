using Microsoft.Xna.Framework;

namespace WindyCity;

public enum Sky
{
    Sun,
    Clouds,
    Rain,
    Snow
}

/// <summary>
/// Chooses the light, the air and the road from the sky and the time of the day. The colors are amounts of light.
/// </summary>
public sealed record Weather(Sky Sky, bool IsNight, bool IsEvening = false)
{
    // shines nearly along the streets that go north, so that it reaches the road between the towers
    private static readonly Vector3 s_sun = Vector3.Normalize(new Vector3(-0.17f, 0.72f, 0.62f));

    // is low over the west, where the streets that cross the city let it through
    private static readonly Vector3 s_low = Vector3.Normalize(new Vector3(-0.9f, 0.27f, 0.07f));

    /// <summary>
    /// Gets the way to the sun, or to the moon.
    /// </summary>
    public Vector3 Sun => IsEvening ? s_low : s_sun;

    /// <summary>
    /// Gets how long the picture takes the light, as the eye that gets used to the dark.
    /// </summary>
    public float Exposure => IsNight ? 2.4f : IsEvening ? 1.45f : Sky switch { Sky.Sun => 1.35f, Sky.Rain => 1.7f, _ => 1.3f };

    /// <summary>
    /// Gets the share of the soft glow around what is bright.
    /// </summary>
    public float Glow => IsNight ? 0.10f : IsEvening ? 0.08f : 0.05f;

    /// <summary>
    /// Gets how many of the lamps in the streets and in the houses are on.
    /// </summary>
    public float Lamps => IsNight ? 1 : IsEvening ? 0.6f : 0;

    public string TimeName => IsNight ? "Night" : IsEvening ? "Evening" : "Day";

    /// <summary>
    /// Goes to the next time of the day.
    /// </summary>
    public Weather TurnTime(int step)
    {
        var time = ((IsNight ? 2 : IsEvening ? 1 : 0) + step + 3) % 3;
        return this with { IsNight = time == 2, IsEvening = time == 1 };
    }

    /// <summary>
    /// Gets the part of the grip that is left on the road.
    /// </summary>
    public float Grip => Sky switch { Sky.Rain => 0.76f, Sky.Snow => 0.52f, _ => 1 };

    public float Wetness => Sky == Sky.Rain ? 1 : 0;

    public float SnowCover => Sky == Sky.Snow ? 1 : 0;

    /// <summary>
    /// Gets if the cars drive with their lamps on.
    /// </summary>
    public bool HasLights => IsNight || IsEvening || Sky is Sky.Rain or Sky.Snow;

    /// <summary>
    /// Gets if things throw a shadow. The moon is too weak for one, and leaving it out saves time.
    /// </summary>
    public bool HasShadows => Sky == Sky.Sun && !IsNight;

    /// <summary>
    /// Gets the light of the sun, or of the moon.
    /// </summary>
    public Vector3 SunColor => Sky != Sky.Sun ? Vector3.Zero : IsNight ? new(0.03f, 0.04f, 0.06f) : IsEvening ? new(4.6f, 2.0f, 0.65f) : new(3.1f, 2.65f, 2.05f);

    /// <summary>
    /// Gets the soft glow of the sky around the sun or the moon.
    /// </summary>
    public Vector3 SunGlow => Sky != Sky.Sun ? Vector3.Zero : IsNight ? new(0.02f, 0.025f, 0.035f) : IsEvening ? new(1.5f, 0.62f, 0.18f) : new(0.55f, 0.42f, 0.26f);

    /// <summary>
    /// Gets the sky just over the houses. A cloudy night takes the warm light of the city.
    /// </summary>
    public Vector3 SkyLow => IsEvening ? (Sky == Sky.Sun ? new(0.95f, 0.43f, 0.20f) : new(0.24f, 0.22f, 0.25f)) : (Sky, IsNight) switch
    {
        (Sky.Sun, false) => new(0.62f, 0.72f, 0.84f),
        (Sky.Clouds, false) => new(0.44f, 0.46f, 0.49f),
        (Sky.Rain, false) => new(0.29f, 0.32f, 0.35f),
        (Sky.Snow, false) => new(0.46f, 0.48f, 0.51f),
        (Sky.Sun, true) => new(0.040f, 0.046f, 0.070f),
        (Sky.Snow, true) => new(0.090f, 0.080f, 0.076f),
        _ => new(0.058f, 0.053f, 0.054f)
    };

    public Vector3 SkyHigh => IsEvening && Sky == Sky.Sun ? new(0.10f, 0.13f, 0.34f) : (Sky, IsNight) switch
    {
        (Sky.Sun, false) => new(0.10f, 0.25f, 0.62f),
        (Sky.Sun, true) => new(0.006f, 0.010f, 0.026f),
        (_, false) => SkyLow * 0.8f,
        _ => SkyLow * 0.6f
    };

    public Vector3 CloudColor => IsEvening && Sky == Sky.Sun ? new(1.25f, 0.50f, 0.27f) : (Sky, IsNight) switch
    {
        (Sky.Sun, false) => new(1.05f, 1.04f, 1.02f),
        (Sky.Sun, true) => new(0.030f, 0.034f, 0.046f),
        _ => SkyLow * 0.92f
    };

    /// <summary>
    /// Gets how much of the sky is closed, from single clouds to a full cover.
    /// </summary>
    public float CloudCover => Sky == Sky.Sun ? 0 : 1;

    /// <summary>
    /// Gets the light that comes from the ground and the houses.
    /// </summary>
    public Vector3 AmbientLow => IsEvening ? (Sky == Sky.Sun ? new(0.17f, 0.115f, 0.09f) : new(0.075f, 0.07f, 0.075f)) : (Sky, IsNight) switch
    {
        (Sky.Sun, false) => new(0.20f, 0.19f, 0.18f),
        (Sky.Rain, false) => new(0.125f, 0.13f, 0.135f),
        (Sky.Snow, false) => new(0.21f, 0.215f, 0.225f),
        (_, false) => new(0.17f, 0.17f, 0.17f),
        (Sky.Snow, true) => new(0.040f, 0.038f, 0.040f),
        _ => new(0.024f, 0.023f, 0.026f)
    };

    /// <summary>
    /// Gets the light that comes from above.
    /// </summary>
    public Vector3 AmbientHigh => IsEvening ? (Sky == Sky.Sun ? new(0.20f, 0.23f, 0.40f) : new(0.15f, 0.155f, 0.19f)) : (Sky, IsNight) switch
    {
        (Sky.Sun, false) => new(0.47f, 0.53f, 0.64f),
        (Sky.Clouds, false) => new(0.60f, 0.62f, 0.66f),
        (Sky.Rain, false) => new(0.42f, 0.45f, 0.49f),
        (Sky.Snow, false) => new(0.56f, 0.58f, 0.62f),
        (Sky.Snow, true) => new(0.062f, 0.060f, 0.068f),
        _ => new(0.036f, 0.040f, 0.056f)
    };

    /// <summary>
    /// Gets how thick the air is, for each meter.
    /// </summary>
    public float Fog => Sky switch { Sky.Sun => 0.00042f, Sky.Clouds => 0.0006f, Sky.Rain => 0.0015f, _ => 0.0026f };

    /// <summary>
    /// Gets the light of the day in the rooms, and on what is drawn without the light of the city.
    /// </summary>
    public float Daylight => IsNight ? 0.12f : IsEvening ? 0.42f : Sky switch { Sky.Sun => 1, Sky.Rain => 0.6f, _ => 0.8f };
}
