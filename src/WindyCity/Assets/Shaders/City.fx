// Light of the city: a soft sun with shadows, the sky all around, and what shiny surfaces reflect of it.
// The result is compiled into City.mgfxo, see the README of the sample.

#define PI 3.14159265

float4x4 World;
float4x4 ViewProjection;
float3 Eye;

// is taken away from every place before the picture is made, because a depth far from zero is too coarse for thin panels
float3 Origin;
float3 SunDirection;
float3 SunColor;
float Time;
// describe the weather and the hour, see Weather.cs
float3 SunGlow;
float3 SkyLow;
float3 SkyHigh;
float3 CloudColor;
float CloudCover;
float3 AmbientLow;
float3 AmbientHigh;
float Fog;
float Daylight;
float Wetness;
float SnowCover;
// is 1 at night, when the lamps, the windows and the cars give the light
float Night;
// is the low corner of the map of the lamps, and one over its size
float4 LampArea;
// is the place from which the surroundings were seen, and how much of them is mirrored, from 0 to 1
float3 MirrorPlace;
float MirrorShare;
// tell if the soft shade of the corners and the last picture may be read, which only the view of the player has
float HasOcclusion;
float HasScreen;
// are what gives the side, the height and the distance of a place on this picture and on the last one
// stay apart from each other, because a matrix with a row that is never read shifts all that follows it in OpenGL
float4 ScreenSide;
float4 ScreenHeight;
float4 ScreenAway;
float4 PastSide;
float4 PastHeight;
float4 PastAway;
// are the near and the far end of the view
float2 Range;
// is how much the view widens for each meter, to both sides and up
float2 Lens;
// is the size of a pixel of the image that is read
float2 Texel;
float Exposure;
float GlowShare;
float Saturation;
// place a point of the world on the two shadow maps: a sharp one around the car, and a wide one for the street
float4x4 NearShadow;
float4x4 FarShadow;

// describe the surface of the car
float4 BaseColor;
float Metallic;
float Roughness;
float Coat;
float3 Glow;
float HasMap;
// tells if an image gives the metal and the roughness of each place of the car
float HasShine;
// is the size of the image of the ground, in meters
float Tile;
float3 Tint;
// is the size of the slabs of the pavement, in meters, or 0 for a ground without them
float Slab;
// are the place of the car and the way it looks, for the soft shade under it
float3 CarPlaces[4];
float3 CarForwards[4];

// are the bones of somebody who walks
float4x3 Bones[31];
// stay apart from each other: a table with a place that is never read shifts all that follows it in OpenGL
float3 TopDye;
float3 LegsDye;
float3 HairDye;
float3 SkinDye;

Texture2D ColorMap;
Texture2D NormalMap;
Texture2D RoughMap;
Texture2D NearMap;
Texture2D FarMap;
Texture2D LampMap;
Texture2D OcclusionMap;
Texture2D DepthMap;
Texture2D ScreenMap;
Texture2D GlowMap;
TextureCube MirrorMap;

sampler2D ColorSampler = sampler_state { Texture = <ColorMap>; MinFilter = Anisotropic; MagFilter = Linear; MipFilter = Linear; MaxAnisotropy = 8; AddressU = Wrap; AddressV = Wrap; };
sampler2D NormalSampler = sampler_state { Texture = <NormalMap>; MinFilter = Anisotropic; MagFilter = Linear; MipFilter = Linear; MaxAnisotropy = 8; AddressU = Wrap; AddressV = Wrap; };
sampler2D RoughSampler = sampler_state { Texture = <RoughMap>; MinFilter = Linear; MagFilter = Linear; MipFilter = Linear; AddressU = Wrap; AddressV = Wrap; };
sampler2D NearSampler = sampler_state { Texture = <NearMap>; MinFilter = Point; MagFilter = Point; MipFilter = Point; AddressU = Clamp; AddressV = Clamp; };
sampler2D FarSampler = sampler_state { Texture = <FarMap>; MinFilter = Point; MagFilter = Point; MipFilter = Point; AddressU = Clamp; AddressV = Clamp; };

sampler2D LampSampler = sampler_state { Texture = <LampMap>; MinFilter = Linear; MagFilter = Linear; MipFilter = Point; AddressU = Clamp; AddressV = Clamp; };

sampler2D OcclusionSampler = sampler_state { Texture = <OcclusionMap>; MinFilter = Linear; MagFilter = Linear; MipFilter = Point; AddressU = Clamp; AddressV = Clamp; };
sampler2D DepthSampler = sampler_state { Texture = <DepthMap>; MinFilter = Point; MagFilter = Point; MipFilter = Point; AddressU = Clamp; AddressV = Clamp; };
sampler2D ScreenSampler = sampler_state { Texture = <ScreenMap>; MinFilter = Linear; MagFilter = Linear; MipFilter = Point; AddressU = Clamp; AddressV = Clamp; };
sampler2D GlowSampler = sampler_state { Texture = <GlowMap>; MinFilter = Linear; MagFilter = Linear; MipFilter = Point; AddressU = Clamp; AddressV = Clamp; };
samplerCUBE MirrorSampler = sampler_state { Texture = <MirrorMap>; MinFilter = Linear; MagFilter = Linear; MipFilter = Linear; AddressU = Clamp; AddressV = Clamp; };

// is the width of a shadow map, in pixels
float ShadowSize;

struct CityInput
{
    float4 Position : POSITION0;
    float3 Normal : NORMAL0;
    float2 Uv : TEXCOORD0;
    float4 Color : COLOR0;
    // is the width of a bay, the height of a floor, then the share of glass in both, for a wall with windows
    // is 0, metal, roughness and glow for a plain surface
    float4 Style : TEXCOORD1;
};

struct CityPixel
{
    float4 Position : SV_POSITION;
    float4 Color : COLOR0;
    float2 Uv : TEXCOORD0;
    float3 Place : TEXCOORD1;
    float3 Normal : TEXCOORD2;
    float4 Style : TEXCOORD3;
    // is the place on the picture
    float4 Screen : TEXCOORD4;
};

struct CarInput
{
    float4 Position : POSITION0;
    float3 Normal : NORMAL0;
    float2 Uv : TEXCOORD0;
};

struct PersonInput
{
    float4 Position : POSITION0;
    float3 Normal : NORMAL0;
    // holds in its last part which of the dyes to take, or 0 for the color itself
    float4 Color : COLOR0;
    int4 Joints : BLENDINDICES0;
    float4 Weights : BLENDWEIGHT0;
};

struct DepthPixel
{
    float4 Position : SV_POSITION;
    float2 Depth : TEXCOORD0;
    float2 Uv : TEXCOORD1;
};

float4 Project(float4 place)
{
    return mul(float4(place.xyz - Origin, 1), ViewProjection);
}

CityPixel PlaceCity(CityInput input)
{
    CityPixel output;
    float4 place = mul(input.Position, World);
    output.Position = Project(place);
    output.Screen = output.Position;
    output.Place = place.xyz;
    output.Normal = mul(input.Normal, (float3x3)World);
    output.Color = input.Color;
    output.Uv = input.Uv;
    output.Style = input.Style;
    return output;
}

CityPixel PlaceCar(CarInput input)
{
    CityPixel output;
    float4 place = mul(input.Position, World);
    output.Position = Project(place);
    output.Screen = output.Position;
    output.Place = place.xyz;
    output.Normal = mul(input.Normal, (float3x3)World);
    output.Color = 1;
    output.Uv = input.Uv;
    output.Style = 0;
    return output;
}

DepthPixel PlaceDepth(CarInput input)
{
    DepthPixel output;
    output.Position = Project(mul(input.Position, World));
    output.Depth = output.Position.zw;
    output.Uv = input.Uv;
    return output;
}

float4x3 GetBones(PersonInput input)
{
    return Bones[input.Joints.x] * input.Weights.x + Bones[input.Joints.y] * input.Weights.y + Bones[input.Joints.z] * input.Weights.z + Bones[input.Joints.w] * input.Weights.w;
}

CityPixel PlacePerson(PersonInput input)
{
    CityPixel output;
    float4x3 bones = GetBones(input);
    float4 place = mul(float4(mul(input.Position, bones), 1), World);
    output.Position = Project(place);
    output.Screen = output.Position;
    output.Place = place.xyz;
    output.Normal = mul(mul(input.Normal, (float3x3)bones), (float3x3)World);
    float dye = floor(input.Color.a * 5.1 + 0.5);
    float3 color = lerp(pow(abs(input.Color.rgb), 2.2), TopDye, dye == 1);
    color = lerp(color, LegsDye, dye == 2);
    color = lerp(color, HairDye, dye == 3);
    output.Color = float4(lerp(color, SkinDye, dye == 4), 1);
    output.Uv = 0;
    output.Style = 0;
    return output;
}

DepthPixel PlacePersonDepth(PersonInput input)
{
    DepthPixel output;
    output.Position = Project(mul(float4(mul(input.Position, GetBones(input)), 1), World));
    output.Depth = output.Position.zw;
    output.Uv = 0;
    return output;
}

float4 WriteDepth(DepthPixel input) : COLOR0
{
    return float4(input.Depth.x / input.Depth.y, 0, 0, 1);
}

float4 WriteLeafDepth(DepthPixel input) : COLOR0
{
    clip(tex2D(ColorSampler, input.Uv).a - 0.5);
    return float4(input.Depth.x / input.Depth.y, 0, 0, 1);
}

float3 ToLinear(float3 color)
{
    return pow(abs(color), 2.2);
}

// Keeps the light as it is, because the whole picture is brought to the screen at once at the end.
// Limits it, so that one bright spot does not cover the picture with its glow.
float3 Emit(float3 light)
{
    return clamp(light, 0, 16);
}

// Rounds down to a whole number. The compiler makes "floor" from "frac", which is a little wrong under zero,
// and the random numbers below make a jump out of that, so that single pixels flicker.
float2 GetCell(float2 place)
{
    // stretches the number a little, because the compiler takes a plain second rounding away
    return floor(floor(place) * 1.00001 + 0.4);
}

float Hash(float2 cell)
{
    float3 p = frac(float3(cell.xyx) * 0.1031);
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}

float Noise(float2 place)
{
    float2 cell = GetCell(place);
    float2 f = place - cell;
    f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x), lerp(Hash(cell + float2(0, 1)), Hash(cell + float2(1, 1)), f.x), f.y);
}

// Gives the color of the sky. The sun is only a soft glow, without a disc that would dazzle.
float3 GetSky(float3 direction)
{
    float height = saturate(direction.y);
    float3 sky = lerp(SkyLow, SkyHigh, pow(height, 0.55));
    float sun = saturate(dot(direction, SunDirection));
    return sky + SunGlow * pow(sun, 12);
}

// Gives what a surface reflects: the sky, and a dark band of houses near the ground, because a street is never open.
float3 GetReflection(float3 direction, float roughness)
{
    float blur = 0.04 + roughness * 0.5;
    // adds the lit windows and lamps of the houses at night
    float3 houses = AmbientLow + float3(0.045, 0.033, 0.020) * Night;
    float3 street = houses * 0.55;
    float3 low = lerp(street, houses, smoothstep(-blur, blur, direction.y));
    return lerp(low, GetSky(direction), smoothstep(-blur, blur, direction.y - 0.22));
}

// Mirrors the real surroundings near the player, and the simple ones far away.
float3 GetSurroundings(float3 direction, float roughness, float3 place)
{
    float3 simple = GetReflection(direction, roughness);
    [branch]
    if (MirrorShare > 0)
    {
        float share = MirrorShare * (1 - smoothstep(60, 180, distance(place, MirrorPlace)));
        // leaves out what is rough, because the smallest images of the mirror are only a few blocks of color
        share *= 1 - smoothstep(0.6, 0.85, roughness);
        simple = lerp(simple, texCUBElod(MirrorSampler, float4(direction, roughness * 7)).rgb, share);
    }
    return simple;
}

float2 GetSpot(float4 position)
{
    return position.xy / position.w * float2(0.5, -0.5) + 0.5;
}

// Tells how much of the soft light reaches a place, which corners and the gaps between things lose.
float GetOcclusion(float4 screen)
{
    float light = 1;
    [branch]
    if (HasOcclusion > 0)
    {
        light = tex2Dlod(OcclusionSampler, float4(GetSpot(screen), 0, 0)).r;
    }
    return light;
}

float GetDistance(float depth)
{
    return Range.x * Range.y / (Range.y - depth * (Range.y - Range.x));
}

float4 PlaceOnScreen(float3 place)
{
    float4 position = float4(place, 1);
    return float4(dot(position, ScreenSide), dot(position, ScreenHeight), 0, dot(position, ScreenAway));
}

// Follows a mirrored look over the picture, until it goes behind something. Gives its color, and how sure the hit is.
float4 GetScreen(float3 place, float3 direction, float blur)
{
    float along = 0.35;
    float last = 0;
    float hit = 0;
    [unroll]
    for (int i = 0; i < 18; i++)
    {
        float4 position = PlaceOnScreen(place + direction * along);
        float behind = position.w - GetDistance(tex2Dlod(DepthSampler, float4(GetSpot(position), 0, 0)).r);
        // leaves out what the look passes far behind, such as a car beside it
        float isHit = step(0, behind) * step(behind, 0.5 + (along - last) * 2) * step(0.3, position.w);
        hit = max(hit, isHit);
        float next = along * 1.34;
        last = lerp(along, last, hit);
        along = lerp(next, along, hit);
    }
    // halves the last step some times, which finds the edge of what was hit
    [unroll]
    for (int j = 0; j < 5; j++)
    {
        float middle = (last + along) * 0.5;
        float4 position = PlaceOnScreen(place + direction * middle);
        float isBehind = step(GetDistance(tex2Dlod(DepthSampler, float4(GetSpot(position), 0, 0)).r), position.w);
        along = lerp(along, middle, isBehind);
        last = lerp(middle, last, isBehind);
    }
    float3 found = place + direction * along;
    float2 now = GetSpot(PlaceOnScreen(found));
    float2 spot = GetSpot(float4(dot(float4(found, 1), PastSide), dot(float4(found, 1), PastHeight), 0, dot(float4(found, 1), PastAway)));
    // keeps the place on this picture for a car of the race, because it moves with the eye
    float isCar = 0;
    [unroll]
    for (int c = 0; c < 4; c++)
    {
        isCar = max(isCar, step(distance(found, CarPlaces[c]), 2.7));
    }
    spot = lerp(spot, now, isCar);
    float2 border = abs(now * 2 - 1);
    float share = hit * (1 - smoothstep(0.55, 1, max(border.x, border.y))) * (1 - smoothstep(35, 60, along));
    // smears the picture up and down, as a rough wet road does
    float smear = blur * min(along, 12) * 0.012;
    float3 color = 0;
    [unroll]
    for (int k = -2; k <= 2; k++)
    {
        color += min(tex2Dlod(ScreenSampler, float4(spot + float2(0, k * smear), 0, 0)).rgb, 6);
    }
    return float4(color / 5, share);
}

float3 GetAmbient(float3 normal)
{
    return lerp(AmbientLow, AmbientHigh, normal.y * 0.5 + 0.5);
}

float ReadShadow(sampler2D map, float4x4 projection, float3 place, float bias, out float inside)
{
    float4 position = mul(float4(place, 1), projection);
    float2 uv = position.xy * float2(0.5, -0.5) + 0.5;
    float2 border = abs(position.xy);
    inside = 1 - smoothstep(0.88, 0.98, max(border.x, border.y));
    float2 pixel = uv * ShadowSize - 0.5;
    float2 start = GetCell(pixel);
    float2 share = pixel - start;
    float depth = position.z - bias;
    float4 rows = 0;
    // reads sixteen places and mixes them, so that the border of a shadow is soft and does not crawl
    [unroll]
    for (int y = 0; y < 4; y++)
    {
        float4 row;
        row.x = tex2Dlod(map, float4((start + float2(-1, y - 1) + 0.5) / ShadowSize, 0, 0)).r;
        row.y = tex2Dlod(map, float4((start + float2(0, y - 1) + 0.5) / ShadowSize, 0, 0)).r;
        row.z = tex2Dlod(map, float4((start + float2(1, y - 1) + 0.5) / ShadowSize, 0, 0)).r;
        row.w = tex2Dlod(map, float4((start + float2(2, y - 1) + 0.5) / ShadowSize, 0, 0)).r;
        float4 lit = step(depth, row);
        rows[y] = dot(lit, float4(1 - share.x, 1, 1, share.x)) / 3;
    }
    return dot(rows, float4(1 - share.y, 1, 1, share.y)) / 3;
}

float GetSun(float3 place, float3 normal)
{
    float slope = 1 - saturate(dot(normal, SunDirection));
    float nearInside;
    float farInside;
    float close = ReadShadow(NearSampler, NearShadow, place + normal * 0.03, 0.00004 + 0.00008 * slope, nearInside);
    float wide = ReadShadow(FarSampler, FarShadow, place + normal * 0.25, 0.0002 + 0.0005 * slope, farInside);
    wide = lerp(1, wide, farInside);
    return min(lerp(1, close, nearInside), wide);
}

float3 AddFog(float3 light, float3 place)
{
    float3 way = place - Eye;
    float distance = length(way);
    float fog = 1 - exp(-pow(abs(distance * Fog), 1.4));
    return lerp(light, GetSky(float3(way.x, max(way.y, 0) * 0.5, way.z) / distance) * 0.95, fog);
}

// Gives the light of the street lamps, which hang nine meters high, and of the cars.
float3 GetNightLight(float3 place, float3 normal)
{
    float3 light = 0;
    [branch]
    if (Night > 0)
    {
        float lamp = tex2Dlod(LampSampler, float4((place.xz - LampArea.xy) * LampArea.zw, 0, 0)).r;
        light = float3(0.62, 0.45, 0.27) * lamp * (0.55 + 0.45 * normal.y) * (1 - smoothstep(5, 15, place.y));
        [unroll]
        for (int i = 0; i < 4; i++)
        {
            float3 away = place - CarPlaces[i] - CarForwards[i] * 1.9 - float3(0, 0.65, 0);
            float ahead = dot(away, CarForwards[i]);
            float reach = max(ahead, 0.1);
            float3 aside = away - CarForwards[i] * ahead;
            // makes the beam wide and flat, so that it lights the road and not the upper floors
            float cone = length(float2(length(aside.xz), aside.y * 2.2)) / (reach + 1.2);
            float beam = (1 - smoothstep(0.12, 0.5, cone)) * smoothstep(0, 1.5, ahead) / (1 + ahead * ahead * 0.0035);
            // keeps a flat road bright enough, although the light only grazes it
            light += float3(0.80, 0.77, 0.69) * beam * (0.45 + 0.55 * saturate(-dot(normal, away) / max(length(away), 0.1)));
        }
    }
    return light;
}

// Lays snow on what looks up.
float3 AddSnow(float3 color, float3 normal, float amount)
{
    return lerp(color, float3(0.50, 0.53, 0.58), SnowCover * amount * smoothstep(0.35, 0.8, normal.y));
}

// Adds the sun and the sky on a surface, with the usual formula of games (GGX).
// The screen is what the surface mirrors of the picture itself, with its share in the last part.
float3 Shade(float3 place, float3 normal, float3 color, float metallic, float roughness, float coat, float sun, float open, float4 screen)
{
    float3 eye = normalize(Eye - place);
    normal = dot(normal, eye) < 0 ? normalize(normal - eye * dot(normal, eye) * 1.02) : normal;
    float3 halfway = normalize(eye + SunDirection);
    float normalEye = max(dot(normal, eye), 0.001);
    float normalSun = saturate(dot(normal, SunDirection));
    float normalHalf = saturate(dot(normal, halfway));
    float3 mirror = lerp(0.04, color, metallic);
    float3 diffuse = color * (1 - metallic);
    float alpha = max(roughness * roughness, 0.02);
    float spread = normalHalf * normalHalf * (alpha * alpha - 1) + 1;
    // limits the highlight of the sun, which would sparkle on small shiny parts
    float highlight = min(alpha * alpha / (PI * spread * spread) * 0.25 / max(normalEye * 0.5 + normalSun * 0.5, 0.05), 24);
    float3 light = SunColor * normalSun * sun;
    float edge = pow(1 - normalEye, 5);
    float3 fresnel = mirror + (max(1 - roughness, mirror) - mirror) * edge;
    float3 result = (diffuse / PI + mirror * highlight) * light * PI * 0.6;
    result += diffuse * (GetAmbient(normal) * open + GetNightLight(place, normal) * (0.4 + 0.6 * open));
    float3 look = reflect(-eye, normal);
    // a rough surface mirrors less at a flat angle, because its own bumps stand in the way
    result += fresnel * lerp(GetSurroundings(look, roughness, place), screen.rgb, screen.a) * lerp(open, 1, 0.3) * (1 - 0.45 * roughness);
    // adds the varnish, a second smooth layer over the paint
    float varnish = coat * (0.04 + 0.96 * edge);
    float gleam = pow(normalHalf, 900) * 14 * normalSun;
    return result * (1 - varnish) + varnish * GetSurroundings(look, 0.02, place) * lerp(open, 1, 0.3) + coat * gleam * light;
}

// Tells how much of a pixel is in a band in the middle of a cell, so that far windows melt into a color instead of flickering.
float GetCover(float place, float width, float share)
{
    float part = share * 0.5 - abs(place - 0.5);
    return lerp(saturate(part / width + 0.5), share, saturate(width * 1.6 - 0.4));
}

// Draws what is behind a window: a room with a ceiling, walls and a floor, found where the look of the eye meets them.
float3 GetRoom(float2 place, float3 look, float2 size, float depth, float chance, float light, float isShop)
{
    float3 way = float3(look.xy, max(look.z, 0.02));
    // moves a level look a little up, or it would never meet the ceiling nor the floor
    way.xy = abs(way.xy) < 0.0005 ? 0.0005 : way.xy;
    float2 side = (step(0, way.xy) * size - place) / way.xy;
    float back = depth / way.z;
    float reach = min(back, min(side.x, side.y));
    float3 hit = float3(place, 0) + way * reach;
    float3 wall = lerp(float3(0.30, 0.27, 0.23), float3(0.22, 0.25, 0.28), chance);
    float3 color = wall * 0.8;
    // stands for the furniture and the people in front of the far wall
    float things = Noise(hit.xy * float2(1.7, 1.1) + chance * 50) * step(hit.y, size.y * 0.6);
    color = lerp(color, color * 0.35, smoothstep(0.45, 0.6, things));
    // fills the shelves of a shop with goods of dull colors, which are nearly the same on one shelf
    [branch]
    if (isShop > 0.5)
    {
        float2 shelf = hit.xy * float2(4.3, 2.4);
        float2 box = GetCell(shelf) + floor(chance * 40);
        float family = Hash(float2(box.y, floor(box.x * 0.25)));
        float3 goods = lerp(float3(0.30, 0.20, 0.12), float3(0.16, 0.21, 0.24), step(0.5, family)) * (0.45 + 0.9 * Hash(box));
        goods = lerp(goods, float3(0.34, 0.32, 0.28), step(0.8, Hash(box + 17)));
        goods *= step(0.12, shelf.y - floor(shelf.y)) * step(0.06, shelf.x - floor(shelf.x));
        color = lerp(color, goods, step(hit.y, size.y * 0.66) * step(0.12, Hash(box + 71)));
    }
    // keeps a margin, because the two are equal on the far wall and rounding would mix it with the ceiling
    color = reach < back - 0.002 ? (side.y < side.x ? (way.y > 0 ? float3(0.42, 0.40, 0.37) : float3(0.10, 0.09, 0.08)) : wall * 0.65) : color;
    // gets darker away from the window when no lamp is on
    return color * lerp(0.30 * exp(-hit.z * 0.45) * Daylight, 0.85, light);
}

float4 DrawCity(CityPixel input) : COLOR0
{
    float3 normal = normalize(input.Normal);
    float3 color = ToLinear(input.Color.rgb);
    float3 face = normal;
    float isWall = step(0.01, input.Style.x);
    // is the way along the wall, in which the first coordinate grows
    float3 along = float3(-normal.z, 0, normal.x);
    float2 image = input.Uv / Tile;
    float3 detail = ToLinear(tex2D(ColorSampler, image).rgb) * Tint;
    float3 bump = tex2D(NormalSampler, image).xyz * 2 - 1;
    // keeps the image on walls only, because the coordinates of a roof are not in meters along it
    float isUpright = HasMap * step(abs(normal.y), 0.3);
    normal = normalize(lerp(normal, along * bump.x + float3(0, bump.y, 0) + normal * bump.z, isUpright));
    // adds the dirt that the rain leaves, in long stains
    float dirt = 0.80 + 0.28 * Noise(input.Uv * float2(0.9, 0.09)) + 0.10 * Noise(input.Uv * 0.31);
    color *= lerp(1, detail * dirt, isUpright);
    color = lerp(AddSnow(color, face, 0.95), color, isWall);
    float sun = GetSun(input.Place, normal);
    float open = GetOcclusion(input.Screen);

    // plain surface
    float metallic = input.Style.y * (1 - isWall);
    float roughness = lerp(input.Style.z, lerp(0.42, tex2D(RoughSampler, image).r, HasMap), isWall);
    float3 plain = Shade(input.Place, normal, color * (0.9 + 0.2 * Noise(input.Uv * 0.7)), metallic, roughness, 0, sun, open, 0);
    plain += color * input.Style.w * (1 - isWall) * (1 + 9 * Night);

    // wall with windows
    float2 size = float2(max(input.Style.x, 0.1), max(input.Style.y, 0.1));
    // gives the ground floor its shop windows
    float isShop = step(input.Uv.y, 4.6) * step(0.5, input.Color.a);
    float2 share = lerp(input.Style.zw, float2(0.86, 0.72), isShop);
    size = lerp(size, float2(5.5, 4.6), isShop);
    float2 place = input.Uv / size;
    float2 width = max(fwidth(input.Uv / float2(max(input.Style.x, 0.1), max(input.Style.y, 0.1))), 0.0001);
    float2 cell = GetCell(place);
    float2 inner = place - cell;
    float2 cover = float2(GetCover(inner.x, width.x, share.x), GetCover(inner.y, width.y, share.y));
    float opening = cover.x * cover.y * isWall;
    // shows the depth only close to the eye, and melts it into the flat window before it could flicker
    float fade = saturate(1.6 - max(width.x, width.y) * 5);
    // rounds the number of the house, because a tiny difference between two pixels would give grain
    float number = floor(input.Color.a * 255 + 0.5);
    float chance = lerp(0.5, Hash(cell + number), fade);
    float other = lerp(0.5, Hash(cell + 31 + number * 2), fade);

    float3 eye = normalize(Eye - input.Place);
    // is the look of the eye, along the wall, up, and into it
    float3 look = float3(dot(-eye, along), -eye.y, max(dot(eye, face), 0.02));
    // sets the glass back into the wall, which gives the sides of the opening their thickness
    float recess = lerp(0.05, 0.24, HasMap) * fade;
    float2 behind = inner + look.xy / look.z * recess / size;
    float2 edge = share * 0.5 - abs(behind - 0.5);
    float2 blur = max(width, 0.0001);
    float onGlass = saturate(edge.x / blur.x + 0.5) * saturate(edge.y / blur.y + 0.5);
    onGlass = lerp(1, onGlass, fade);
    float3 sideNormal = edge.x * size.x < edge.y * size.y ? along * -sign(behind.x - 0.5) : float3(0, -sign(behind.y - 0.5), 0);
    float sideSun = sun * saturate(dot(sideNormal, SunDirection)) * 0.5;
    float3 lamps = GetNightLight(input.Place, face);
    float3 reveal = color * (GetAmbient(sideNormal) * 0.62 + SunColor * sideSun + lamps * 0.6);

    // finds if the wall above and beside the glass hides the sun
    float3 rays = float3(dot(SunDirection, along), SunDirection.y, max(dot(SunDirection, face), 0.02));
    float2 lit = share * 0.5 - abs(behind + rays.xy / rays.z * recess / size - 0.5);
    float glassSun = sun * step(0, min(lit.x, lit.y)) * saturate(dot(face, SunDirection));

    // draws the frame, and the bar where the two halves of an old window meet
    float2 metres = edge * size;
    float frameWidth = lerp(0.045, 0.075, HasMap);
    float frame = 1 - saturate((min(metres.x, metres.y) - frameWidth) / max(blur.y * size.y, 0.001) + 0.5);
    float bar = GetCover(behind.y, blur.y, 0.07 / size.y) * (1 - isShop) * HasMap;
    float post = GetCover(behind.x, blur.x, 0.07 / size.x) * step(2.0, share.x * size.x);
    frame = saturate(max(frame, max(bar, post))) * fade;
    float3 frameColor = lerp(float3(0.045, 0.045, 0.045), float3(0.34, 0.33, 0.30), step(0.62, frac(number * 0.1618)) * HasMap);
    float3 frameLight = frameColor * (GetAmbient(face) + SunColor * glassSun * 0.6 + lamps);

    // tilts each window a little, because no two panes reflect the same piece of sky
    float3 pane = normalize(face + (chance - 0.5) * 0.035 * float3(face.z, 0.6, -face.x));
    float strength = 0.05 + 0.95 * pow(1 - saturate(dot(pane, eye)), 5);
    // makes the glass of the towers a mirror, and leaves the shops clear
    strength = saturate(strength + lerp(lerp(0.34, 0.16, HasMap), 0.03, isShop));
    // switches more lamps on at night
    float lamp = smoothstep(lerp(lerp(0.90, 0.30, isShop), lerp(0.66, 0.05, isShop), Night), lerp(1, 0.75, Night), chance) * fade;
    float2 start = clamp((behind - 0.5 + share * 0.5) / share, 0.001, 0.999);
    float3 room = GetRoom(start * size * share, look, size * share, lerp(4.5, 3.6, isShop), other, lamp, isShop);
    // melts the lit rooms of a far house into soft patches, because single windows would sparkle there
    float glow = smoothstep(0.35, 0.8, Noise(input.Uv * float2(0.06, 0.10) + number * 3.7)) * Night;
    room *= lerp(1, float3(2.6, 1.95, 1.2), Night);
    room = lerp(float3(0.05, 0.052, 0.055) * Daylight + float3(0.24, 0.17, 0.095) * glow, room, fade);
    // pulls down some blinds, each to its own height
    float blind = step(1 - (other - 0.35) * 1.1, start.y) * step(0.35, other) * (1 - isShop) * fade;
    room = lerp(room, float3(0.42, 0.40, 0.36) * (GetAmbient(face) * 0.75 + SunColor * glassSun * 0.7 + lamp * Night * float3(0.32, 0.24, 0.14)), blind);
    float3 window = lerp(room * float3(0.86, 0.94, 0.92), GetSurroundings(reflect(-eye, pane), 0.05, input.Place) * float3(0.86, 0.93, 1.0), strength);
    window = lerp(window, frameLight, frame);
    // hangs a sign over most shops, one color for two windows
    float shop = Hash(float2(floor(cell.x * 0.5 + 0.01), number + 5));
    float3 board = lerp(float3(0.030, 0.030, 0.032), float3(0.018, 0.060, 0.042), step(0.42, shop));
    board = lerp(board, float3(0.140, 0.022, 0.024), step(0.58, shop));
    board = lerp(board, float3(0.022, 0.040, 0.090), step(0.72, shop));
    board = lerp(board, float3(0.300, 0.270, 0.210), step(0.88, shop));
    float height = behind.y * size.y;
    float onBoard = saturate((height - 3.25) / max(blur.y * size.y, 0.001) + 0.5) * isShop * step(0.2, shop) * fade;
    // leaves a light line around the board
    float rim = saturate((0.05 - min(abs(height - 3.32), abs(height - 3.86))) / max(blur.y * size.y, 0.001) + 0.5);
    board = lerp(board, 0.42, rim * 0.7);
    window = lerp(window, board * (GetAmbient(face) + SunColor * glassSun * 0.6 + lamps + float3(0.55, 0.45, 0.32) * Night), onBoard);
    // darkens the glass near the top of the opening, where less sky is seen
    window *= lerp(1, 0.72 + 0.28 * saturate(metres.y / 0.5 + step(behind.y, 0.5)), fade);
    window = lerp(reveal, window, onGlass);
    // sets a lighter stone over and under each window of an old wall, and a line of shade between some floors
    float trim = GetCover(inner.x, width.x, min(share.x + 0.09, 1)) * saturate(GetCover(inner.y, width.y, share.y + 0.11) - cover.y) * HasMap * isWall * (1 - isShop);
    float up = place.y + 0.5;
    float belt = GetCover(up - floor(up), width.y, 0.05) * step(0.5, frac(number * 0.382)) * isWall * (1 - isShop);
    plain *= (1 + 0.42 * trim) * (1 - 0.32 * belt);
    // darkens the foot of a wall, where the ground hides half of the sky
    plain *= lerp(1, 0.72 + 0.28 * saturate(input.Place.y / 2.5), isUpright);
    return float4(Emit(AddFog(lerp(plain, window, opening), input.Place)), 1);
}

float GetStripe(float place, float center, float half, float width)
{
    return saturate((half - abs(place - center)) / width + 0.5) * saturate(half * 2 / width);
}

float4 DrawGround(CityPixel input) : COLOR0
{
    float2 uv = input.Place.xz / Tile;
    float3 color = ToLinear(tex2D(ColorSampler, uv).rgb);
    // mixes a second size of the image, which hides that it repeats
    color = lerp(color, ToLinear(tex2D(ColorSampler, uv * 0.23 + 0.37).rgb), 0.45) * Tint;
    color *= 0.82 + 0.36 * Noise(input.Place.xz * 0.11);
    float roughness = tex2D(RoughSampler, uv).r;

    // lays the slabs of the pavement, each with its own tone, with a joint around it and old spots on it
    float isPaved = step(0.01, Slab);
    float2 slab = input.Place.xz / max(Slab, 0.01);
    float2 slabWidth = max(fwidth(slab), 0.0001);
    float2 slabCell = GetCell(slab);
    float2 toJoint = 0.5 - abs(slab - slabCell - 0.5);
    float2 joints = saturate((0.009 - toJoint) / slabWidth + 0.5) * saturate(0.018 / slabWidth);
    float isClose = saturate(1.5 - max(slabWidth.x, slabWidth.y) * 3);
    [branch]
    if (isPaved > 0.5)
    {
        float tone = 0.86 + 0.24 * lerp(0.5, Hash(slabCell), isClose) - 0.16 * smoothstep(0.62, 0.85, Noise(input.Place.xz * 2.7)) * isClose;
        color *= tone * (1 - 0.55 * max(joints.x, joints.y));
    }

    // mends the asphalt with darker squares, and sets iron lids into it
    float isAsphalt = step(0.1, input.Style.x);
    float2 patch = input.Place.xz / float2(5.3, 7.9);
    float2 patchWidth = max(fwidth(patch), 0.0001);
    float lidWidth = max(fwidth(input.Place.x) + fwidth(input.Place.z), 0.001);
    [branch]
    if (isAsphalt > 0.5)
    {
        float2 patchCell = GetCell(patch);
        float2 patchSize = 0.16 + 0.26 * float2(Hash(patchCell + 3), Hash(patchCell + 19));
        float2 onPatch = saturate((patchSize - abs(patch - patchCell - 0.5)) / patchWidth + 0.5);
        color *= 1 - 0.26 * onPatch.x * onPatch.y * step(0.80, Hash(patchCell));
        float2 lid = input.Place.xz / 17;
        float2 lidCell = GetCell(lid);
        float toLid = length((lid - lidCell - 0.3 - 0.4 * float2(Hash(lidCell + 5), Hash(lidCell + 29))) * 17);
        float isLid = saturate((0.36 - toLid) / lidWidth + 0.5) * step(0.45, Hash(lidCell)) * saturate(1.4 - lidWidth * 2);
        color = lerp(color, 0.035 + 0.03 * step(0.3, toLid), isLid);
    }

    float3 bump = tex2D(NormalSampler, uv).xyz * 2 - 1;
    float3 normal = normalize(float3(bump.x, bump.z * 1.4, -bump.y));

    // paints the lines: X is the distance from the middle of the road and Y the way along it
    float across = abs(input.Uv.x);
    float width = max(fwidth(input.Uv.x), 0.001);
    float dash = saturate((0.25 - abs(frac(input.Uv.y / 12) - 0.5)) * 12 / max(fwidth(input.Uv.y), 0.001) + 0.5);
    dash = lerp(dash, 0.5, saturate(fwidth(input.Uv.y) / 6));
    float isStreet = step(0.5, input.Style.y) * step(input.Style.y, 1.5);
    float isTrack = step(1.5, input.Style.y) * step(input.Style.y, 2.5);
    float isPaint = step(2.5, input.Style.y);
    float wear = 0.55 + 0.35 * Noise(input.Place.xz * 1.7);
    float yellow = GetStripe(across, 0.18, 0.06, width) * isStreet;
    // draws a line between each two lanes, and none on the kerbs. A street with one way has no yellow middle
    float lane = input.Uv.x / 3.4 + input.Style.z * 0.5;
    float border = floor(lane + 0.5);
    float isBorder = step(0.5, border) * step(border, input.Style.z - 0.5) * step(0.2, abs(border - input.Style.z * 0.5) + input.Style.w);
    yellow *= 1 - input.Style.w;
    float white = GetStripe((lane - border) * 3.4, 0, 0.07, width) * isBorder * dash * isStreet + GetStripe(across, input.Style.x - 1.1, 0.09, width) * isTrack;
    white += GetStripe(across, 0, 0.07, width) * dash * isTrack;
    color = lerp(color, float3(0.55, 0.36, 0.05), saturate(yellow) * wear);
    color = lerp(color, float3(0.58, 0.58, 0.56), saturate(white + isPaint) * wear);
    // leaves the oil of the engines in the middle of each lane
    float fromLane = abs(lane - floor(lane) - 0.5);
    color *= 1 - 0.20 * isStreet * smoothstep(0.17, 0, fromLane) * (0.4 + 0.6 * Noise(input.Uv * float2(0.9, 0.12)));
    // darkens the way of the tyres
    color *= 1 - 0.22 * isTrack * smoothstep(3.2, 0.5, abs(across - 2.2)) * (0.6 + 0.4 * Noise(input.Uv * float2(1.2, 0.05)));

    // darkens a wet road, and lets the water stand in flat places, which mirror the sky
    float pool = smoothstep(0.52, 0.72, Noise(input.Place.xz * 0.16) * 0.7 + Noise(input.Place.xz * 0.9) * 0.3) * Wetness;
    color *= 1 - 0.55 * Wetness - 0.15 * pool;
    // keeps a dry road dull, because the real houses mirrored in it look like water
    roughness = lerp(max(roughness, 0.86), lerp(0.24, 0.05, pool), Wetness);
    normal = normalize(lerp(normal, float3(0, 1, 0), 0.55 * Wetness + 0.43 * pool));
    // leaves dark tracks in the snow where the cars drive
    float isRoad = step(0.1, input.Style.x) + isPaint;
    float track = max(smoothstep(0.75, 0.3, abs(across - 1.3)), smoothstep(0.75, 0.3, abs(across - 4.6)));
    float patches = Noise(input.Place.xz * 0.5) * 0.6 + Noise(input.Place.xz * 2.3) * 0.25 + Noise(input.Place.xz * 11) * 0.15;
    float cover = lerp(0.96, smoothstep(0.1, 0.75, 0.36 + patches * 0.6 - track * 0.42), saturate(isRoad)) * SnowCover;
    color = lerp(color, float3(0.50, 0.53, 0.58) * (0.9 + 0.2 * patches), cover);
    roughness = lerp(roughness, 0.85, cover);
    normal = normalize(lerp(normal, float3(0, 1, 0), cover * 0.6));

    // hides the sky under the car, or it would seem to fly
    float gap = 10;
    for (int i = 0; i < 4; i++)
    {
        float3 away = input.Place - CarPlaces[i];
        float2 box = abs(float2(dot(away, CarForwards[i]), dot(away.xz, float2(-CarForwards[i].z, CarForwards[i].x)))) - float2(1.9, 0.75);
        gap = min(gap, length(max(box, 0)) + min(max(box.x, box.y), 0));
    }

    float shade = lerp(0.16, 1, smoothstep(-0.25, 0.75, gap));
    // darkens the ground beside a house or under a tree, which hides a part of the sky
    shade *= lerp(0.42, 1, tex2Dlod(LampSampler, float4((input.Place.xz - LampArea.xy) * LampArea.zw, 0, 0)).g);
    float sun = GetSun(input.Place, float3(0, 1, 0));
    float3 look = normalize(input.Place - Eye);
    float3 mirror = reflect(look, normalize(lerp(normal, float3(0, 1, 0), 0.7)));
    float4 screen = 0;
    [branch]
    if (HasScreen * Wetness > 0)
    {
        screen = GetScreen(input.Place, mirror, 1 - 0.8 * pool);
    }
    float3 light = Shade(input.Place, normal, color, 0, roughness, 0, sun, GetOcclusion(input.Screen), screen);
    // mirrors the street lamps in a wet road: follows the look up to their height, and finds them on their map
    float2 there = input.Place.xz + mirror.xz * 8.6 / max(mirror.y, 0.06);
    float lamp = tex2Dlod(LampSampler, float4((there - LampArea.xy) * LampArea.zw, 0, 0)).r;
    float graze = 0.06 + 0.94 * pow(1 - saturate(mirror.y), 5);
    light += float3(0.75, 0.56, 0.34) * pow(abs(lamp), 3) * graze * (0.7 + 0.6 * pool) * Wetness * Night * smoothstep(0.02, 0.08, mirror.y) * 2.6 * (1 - screen.a);
    return float4(Emit(AddFog(light * shade, input.Place)), 1);
}

// Draws a parked car or a modelled house, whose image already holds all its colors.
float4 DrawProp(CityPixel input) : COLOR0
{
    float4 image = tex2D(ColorSampler, input.Uv);
    clip(image.a - 0.4);
    float3 normal = normalize(input.Normal);
    float3 color = ToLinear(image.rgb) * ToLinear(input.Color.rgb);
    color = AddSnow(color, normal, 0.85);
    float3 light = Shade(input.Place, normal, color, input.Style.y, input.Style.z, 0, GetSun(input.Place, normal), GetOcclusion(input.Screen), 0);
    light *= 0.7 + 0.3 * saturate(input.Place.y / 1.5);
    light += color * input.Style.w * (1 + 9 * Night);
    return float4(Emit(AddFog(light, input.Place)), 1);
}

float4 DrawPerson(CityPixel input) : COLOR0
{
    float3 normal = normalize(input.Normal);
    float3 light = Shade(input.Place, normal, input.Color.rgb, 0, 0.85, 0, GetSun(input.Place, normal), GetOcclusion(input.Screen), 0);
    return float4(Emit(AddFog(light, input.Place)), 1);
}

float4 DrawCar(CityPixel input) : COLOR0
{
    float3 normal = normalize(input.Normal);
    float3 color = BaseColor.rgb;
    float4 image = tex2D(ColorSampler, input.Uv);
    color *= lerp(1, ToLinear(image.rgb), HasMap);
    float2 shine = lerp(1, tex2D(RoughSampler, input.Uv).bg, HasShine);
    float3 light = Shade(input.Place, normal, color, Metallic * shine.x, max(Roughness * shine.y, 0.05), Coat, GetSun(input.Place, normal), GetOcclusion(input.Screen), 0) + Glow * 3 * lerp(1, 0.35 + 0.65 * image.rgb, HasMap);
    // shows more of what glass reflects on its edges, where less goes through
    float edge = pow(1 - saturate(abs(dot(normal, normalize(Eye - input.Place)))), 4);
    // follows the holes of a badge or a number plate
    float opacity = BaseColor.a * lerp(1, image.a, HasMap);
    float alpha = lerp(opacity, 1, edge * step(BaseColor.a, 0.99));
    return float4(Emit(AddFog(light, input.Place)) * alpha, alpha);
}

// Draws a pane of clear glass, whose color holds in its last part how much it hides.
float4 DrawGlass(CityPixel input) : COLOR0
{
    float3 eye = normalize(Eye - input.Place);
    float3 normal = normalize(input.Normal);
    normal *= dot(normal, eye) < 0 ? -1 : 1;
    // mirrors on both faces of the pane
    float mirror = saturate(0.08 + 0.92 * pow(1 - saturate(dot(normal, eye)), 5));
    float3 body = ToLinear(input.Color.rgb) * (GetAmbient(normal) + SunColor * GetSun(input.Place, normal) * 0.35 + GetNightLight(input.Place, normal));
    float hidden = input.Color.a * (1 - mirror);
    float3 light = body * hidden + GetSurroundings(reflect(-eye, normal), 0.05, input.Place) * mirror;
    float alpha = hidden + mirror;
    return float4(Emit(AddFog(light / alpha, input.Place)), 1) * alpha;
}

// Draws a fence of wire. Far away the wires melt into a light veil, because they are thinner than a pixel.
// Tells how much of a pixel a thin wire fills. A wire thinner than the pixel gets weaker instead of jumping from one pixel to the next.
float GetWire(float place, float width, float share)
{
    float cover = clamp((share * 0.5 + width * 0.5 - abs(place - 0.5)) / width, 0, min(1, share / width));
    return lerp(cover, share, saturate(width * 2.5 - 0.5));
}

float4 DrawFence(CityPixel input) : COLOR0
{
    float2 wire = float2(input.Uv.x + input.Uv.y, input.Uv.x - input.Uv.y) / 0.085;
    float2 width = max(fwidth(wire), 0.0001);
    float cover = max(GetWire(frac(wire.x), width.x, 0.07), GetWire(frac(wire.y), width.y, 0.07));
    float3 color = ToLinear(input.Color.rgb) * (GetAmbient(float3(0, 0.3, 0)) + SunColor * GetSun(input.Place, float3(0, 1, 0)) * 0.4 + GetNightLight(input.Place, float3(0, 0.3, 0)));
    return float4(Emit(AddFog(color, input.Place)), 1) * cover;
}

float4 DrawLeaves(CityPixel input) : COLOR0
{
    float4 leaf = tex2D(ColorSampler, input.Uv);
    clip(leaf.a - 0.5);
    float3 normal = normalize(input.Normal);
    // leaves some green under the snow
    float3 color = lerp(ToLinear(input.Color.rgb) * leaf.rgb, float3(0.42, 0.45, 0.49) * (0.6 + 0.4 * leaf.g), SnowCover * (0.55 + 0.3 * saturate(normal.y)));
    float sun = GetSun(input.Place, normal);
    // lets a part of the sun go through, as leaves do
    float3 light = color * (GetAmbient(normal) * GetOcclusion(input.Screen) + SunColor * sun * (0.25 + 0.45 * saturate(dot(normal, SunDirection))) + GetNightLight(input.Place, normal));
    return float4(Emit(AddFog(light, input.Place)), 1);
}

float4 DrawWater(CityPixel input) : COLOR0
{
    float2 place = input.Place.xz;
    float far = saturate(length(Eye - input.Place) / 900);
    float2 slope = float2(Noise(place * 0.35 + Time * 0.35), Noise(place * 0.35 + float2(40, 7) - Time * 0.3)) - 0.5;
    slope += (float2(Noise(place * 1.3 - Time * 0.7), Noise(place * 1.3 + float2(9, 71) + Time * 0.6)) - 0.5) * 0.5 * (1 - far);
    float3 normal = normalize(float3(slope.x * 0.16 * (1 - far * 0.8), 1, slope.y * 0.16 * (1 - far * 0.8)));
    float3 eye = normalize(Eye - input.Place);
    float edge = 0.03 + 0.97 * pow(1 - saturate(dot(normal, eye)), 5);
    // mirrors less at night than a street does, because no lit house stands right beside open water
    float3 mirrored = GetSurroundings(reflect(-eye, normal), 0.12, input.Place) * (1 - 0.6 * Night);
    float3 light = lerp(ToLinear(input.Color.rgb) * Daylight, mirrored, edge);
    return float4(Emit(AddFog(light, input.Place)), 1);
}

float4 DrawSky(CityPixel input) : COLOR0
{
    float3 direction = normalize(input.Place - Eye);
    float3 sky = GetSky(direction);
    float2 place = direction.xz / (max(direction.y, 0.001) + 0.14) * 1.6 + Time * 0.002;
    float cloud = Noise(place) * 0.5 + Noise(place * 2.1 + 7) * 0.27 + Noise(place * 4.3 + 3) * 0.15 + Noise(place * 8.9) * 0.08;
    float single = smoothstep(0.46, 0.78, cloud) * smoothstep(0.02, 0.25, direction.y) * 0.8;
    // shows the moon as a small soft disc, behind the clouds
    sky += float3(0.34, 0.35, 0.36) * smoothstep(0.99985, 0.99992, dot(direction, SunDirection)) * Night * (1 - CloudCover);
    // closes the sky with a gray that changes slowly
    float3 closed = lerp(sky, CloudColor * (0.78 + 0.44 * cloud), smoothstep(0, 0.3, direction.y));
    return float4(Emit(lerp(lerp(sky, CloudColor, single), closed, CloudCover)), 1);
}

float4 DrawMask(CityPixel input) : COLOR0
{
    return 0;
}

struct ScreenPixel
{
    float4 Position : SV_POSITION;
    float2 Uv : TEXCOORD0;
};

ScreenPixel PlaceScreen(float4 position : POSITION0, float2 uv : TEXCOORD0)
{
    ScreenPixel output;
    output.Position = position;
    output.Uv = uv;
    return output;
}

// Finds a point of the picture in front of the eye, with its distance in the last part.
float3 GetPoint(float2 uv)
{
    float distance = GetDistance(tex2Dlod(DepthSampler, float4(uv, 0, 0)).r);
    return float3((uv * 2 - 1) * float2(1, -1) * Lens * distance, distance);
}

float3 GetShorter(float3 one, float3 other)
{
    return abs(one.z) < abs(other.z) ? one : other;
}

// Looks around each point for things that stand before it, and darkens it for each one.
float4 DrawOcclusion(ScreenPixel input) : COLOR0
{
    float3 place = GetPoint(input.Uv);
    float2 right = float2(Texel.x, 0);
    float2 down = float2(0, Texel.y);
    // takes the side without a jump, because the edge of a thing has no slope
    float3 across = GetShorter(GetPoint(input.Uv + right) - place, place - GetPoint(input.Uv - right));
    float3 along = GetShorter(GetPoint(input.Uv + down) - place, place - GetPoint(input.Uv - down));
    float3 normal = normalize(cross(across, along));
    normal *= -sign(dot(normal, place));
    float2 pixel = floor(input.Uv / Texel);
    float turn = frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715)))) * 6.2831853;
    const float reach = 1.7;
    float2 size = min(reach / (place.z * Lens * 2), 0.16);
    float sum = 0;
    [unroll]
    for (int i = 0; i < 14; i++)
    {
        float share = (i + 0.5) / 14;
        float angle = turn + i * 2.3999632;
        float3 away = GetPoint(input.Uv + float2(cos(angle), sin(angle)) * size * share) - place;
        float far = dot(away, away);
        sum += max(dot(away, normal) - 0.012 - place.z * 0.0022, 0) / (far + 0.06) * saturate(1.4 - far / (reach * reach));
    }
    float light = saturate(1 - sum * 0.17);
    return float4(lerp(pow(light, 1.5), 1, smoothstep(90, 170, place.z)), 0, 0, 1);
}

// Smooths the grain of the shade, but not over the edge of a thing.
float4 DrawSmoothOcclusion(ScreenPixel input) : COLOR0
{
    float here = GetDistance(tex2Dlod(DepthSampler, float4(input.Uv, 0, 0)).r);
    float sum = 0;
    float total = 0.0001;
    [unroll]
    for (int y = -2; y <= 2; y++)
    {
        [unroll]
        for (int x = -2; x <= 2; x++)
        {
            float2 uv = input.Uv + float2(x, y) * Texel;
            float share = saturate(1.05 - abs(GetDistance(tex2Dlod(DepthSampler, float4(uv, 0, 0)).r) - here) / (0.05 + here * 0.03));
            sum += tex2Dlod(OcclusionSampler, float4(uv, 0, 0)).r * share;
            total += share;
        }
    }
    return float4(sum / total, 0, 0, 1);
}

// Halves the picture. Weighs a bright point less, or the glow of a tiny lamp would flicker.
float4 DrawShrink(ScreenPixel input) : COLOR0
{
    float3 sum = 0;
    float total = 0;
    [unroll]
    for (int i = 0; i < 4; i++)
    {
        float3 color = tex2Dlod(ScreenSampler, float4(input.Uv + Texel * (float2(i % 2, floor(i / 2.0)) * 2 - 1), 0, 0)).rgb;
        float share = 1 / (1 + max(color.r, max(color.g, color.b)));
        sum += color * share;
        total += share;
    }
    return float4(sum / total, 1);
}

float4 DrawGrow(ScreenPixel input) : COLOR0
{
    float3 sum = tex2Dlod(ScreenSampler, float4(input.Uv, 0, 0)).rgb * 4;
    sum += (tex2Dlod(ScreenSampler, float4(input.Uv + Texel * float2(1, 0), 0, 0)).rgb + tex2Dlod(ScreenSampler, float4(input.Uv - Texel * float2(1, 0), 0, 0)).rgb) * 2;
    sum += (tex2Dlod(ScreenSampler, float4(input.Uv + Texel * float2(0, 1), 0, 0)).rgb + tex2Dlod(ScreenSampler, float4(input.Uv - Texel * float2(0, 1), 0, 0)).rgb) * 2;
    sum += tex2Dlod(ScreenSampler, float4(input.Uv + Texel, 0, 0)).rgb + tex2Dlod(ScreenSampler, float4(input.Uv - Texel, 0, 0)).rgb;
    sum += tex2Dlod(ScreenSampler, float4(input.Uv + Texel * float2(1, -1), 0, 0)).rgb + tex2Dlod(ScreenSampler, float4(input.Uv + Texel * float2(-1, 1), 0, 0)).rgb;
    // is added to the larger picture with half its strength
    return float4(sum / 16, 0.5);
}

// Brings the light to what a screen can show, as a film does: the bright tones bend softly under white, so that nothing dazzles.
float4 DrawFinish(ScreenPixel input) : COLOR0
{
    float3 light = lerp(tex2D(ScreenSampler, input.Uv).rgb, tex2D(GlowSampler, input.Uv).rgb, GlowShare) * Exposure;
    float3 tone = saturate(light * (2.51 * light + 0.03) / (light * (2.43 * light + 0.59) + 0.14));
    tone = pow(tone, 1 / 2.2);
    float gray = dot(tone, float3(0.3, 0.59, 0.11));
    tone = lerp(gray, tone, Saturation);
    // cools the shadows and warms the lights a little
    tone += lerp(float3(-0.010, 0.000, 0.016), float3(0.014, 0.004, -0.014), gray);
    float2 corner = input.Uv * 2 - 1;
    tone *= 0.97 * (1 - 0.20 * pow(saturate(dot(corner, corner) * 0.5), 1.5));
    // hides the steps between the tones of the sky
    tone += (frac(52.9829189 * frac(dot(floor(input.Uv / Texel), float2(0.06711056, 0.00583715)))) - 0.5) / 255;
    return float4(tone, 1);
}

#define TECHNIQUE(name, vertex, pixel) technique name { pass { VertexShader = compile vs_3_0 vertex(); PixelShader = compile ps_3_0 pixel(); } }

TECHNIQUE(City, PlaceCity, DrawCity)
TECHNIQUE(Ground, PlaceCity, DrawGround)
TECHNIQUE(Prop, PlaceCity, DrawProp)
TECHNIQUE(Car, PlaceCar, DrawCar)
TECHNIQUE(Person, PlacePerson, DrawPerson)
TECHNIQUE(PersonDepth, PlacePersonDepth, WriteDepth)
TECHNIQUE(Glass, PlaceCity, DrawGlass)
TECHNIQUE(Fence, PlaceCity, DrawFence)
TECHNIQUE(Leaves, PlaceCity, DrawLeaves)
TECHNIQUE(Water, PlaceCity, DrawWater)
TECHNIQUE(Sky, PlaceCity, DrawSky)
TECHNIQUE(Mask, PlaceCity, DrawMask)
TECHNIQUE(Depth, PlaceDepth, WriteDepth)
TECHNIQUE(LeafDepth, PlaceDepth, WriteLeafDepth)
TECHNIQUE(Occlusion, PlaceScreen, DrawOcclusion)
TECHNIQUE(SmoothOcclusion, PlaceScreen, DrawSmoothOcclusion)
TECHNIQUE(Shrink, PlaceScreen, DrawShrink)
TECHNIQUE(Grow, PlaceScreen, DrawGrow)
TECHNIQUE(Finish, PlaceScreen, DrawFinish)
