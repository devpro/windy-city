using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace WindyCity;

/// <summary>
/// Draws the city, its train and its water, with the shadows of a soft sun.
/// </summary>
public sealed class CityRenderer : IDisposable
{
    private static readonly VertexPositionTexture[] s_corners =
        [new(new(-1, 1, 0), new(0, 0)), new(new(1, 1, 0), new(1, 0)), new(new(-1, -1, 0), new(0, 1)), new(new(1, -1, 0), new(1, 1))];

    // are the marks of a pixel: the water seen through the road, the road seen through the pavement, and the water seen through the pavement
    private const int LowWater = 1;
    private const int Road = 2;
    private const int HighWater = 4;

    // paints each layer of the ground over the last one, without a depth: two flat layers at the same height would flicker
    private static readonly DepthStencilState s_paintRoad = CreateGround(Road, Road | LowWater, false);
    private static readonly DepthStencilState s_paintPavement = CreateGround(0, Road | HighWater, false);
    private static readonly DepthStencilState s_road = CreateGround(Road, Road | LowWater, true);
    private static readonly DepthStencilState s_pavement = CreateGround(0, Road | HighWater, true);

    // turns the mark over for each triangle of a fan, which leaves the inside of any outline marked
    private static readonly DepthStencilState s_markLowWater = CreateMark(LowWater, StencilOperation.Invert);
    private static readonly DepthStencilState s_markHighWater = CreateMark(HighWater, StencilOperation.Invert);
    private static readonly DepthStencilState s_markRoad = CreateMark(Road, StencilOperation.Replace);
    private static readonly Matrix s_up = Matrix.CreateTranslation(0, Pavement.Height, 0);

    private static readonly BlendState s_nothing = new() { ColorWriteChannels = ColorWriteChannels.None };
    private static readonly RasterizerState s_deck = new() { CullMode = CullMode.None, DepthBias = -0.00002f };

    /// <summary>
    /// Is the number of cars under which the shader darkens the road.
    /// </summary>
    public const int MostCars = 4;

    private readonly GraphicsDevice _device;
    private readonly Effect _effect;
    private readonly TextureCube _noMirror;
    private RenderTarget2D? _nearMap;
    private RenderTarget2D? _farMap;
    private RenderTarget2D? _scene;

    // is the last picture, which a wet road mirrors
    private RenderTarget2D? _past;
    private RenderTarget2D? _distance;
    private RenderTarget2D? _grain;
    private RenderTarget2D? _occlusion;
    private RenderTargetCube? _mirror;
    private RenderTarget2D[] _glows = [];
    private int _face;
    private Vector3 _mirrorPlace = new(float.MaxValue);
    private Matrix _pastProjection;
    private Vector3 _pastEye = new(float.MaxValue);
    private (int Width, int Height, int Edges, int Mirrors, bool HasSoftShade) _wish;
    private readonly Dictionary<string, Texture2D> _images = [];
    private readonly Dictionary<string, Vector3> _balances = [];
    private readonly List<Mesh> _solids;
    private readonly Dictionary<WallMaterial, List<Mesh>> _walls;
    private readonly SceneryView _scenery;
    private readonly List<Mesh> _fences;
    private readonly List<Mesh> _glass;
    private readonly List<Mesh> _barriers;
    private readonly List<Mesh> _barrierParts;
    private readonly List<(Texture2D Image, List<Mesh> Meshes)> _props;
    private readonly List<Mesh> _grass;
    private readonly List<Mesh> _lots;
    private readonly List<Mesh> _roads;
    private readonly List<Mesh> _track;
    private readonly List<Mesh> _decks;
    private readonly List<Mesh> _kerbs;
    private readonly List<Mesh> _kerbTops;
    private readonly List<(Texture2D Image, List<Mesh> Meshes)> _trainCar;
    private readonly List<Mesh> _wheel;
    private readonly List<Mesh> _cabin;
    private readonly List<Mesh> _plane;
    private readonly List<Mesh> _water;
    private readonly List<Mesh> _pools;
    private readonly List<Mesh> _holes;
    private readonly List<Mesh> _sky;
    private readonly Vector2[] _trainWay;
    private Matrix[] _train = [];

    public CityRenderer(GraphicsDevice device, string assets, CityBuilder city)
    {
        _device = device;
        _effect = new Effect(device, File.ReadAllBytes(Path.Combine(assets, "Shaders/City.mgfxo")));
        _noMirror = new TextureCube(device, 1, false, SurfaceFormat.Color);
        foreach (var file in Directory.GetFiles(Path.Combine(assets, "Ground"), "*.jpg"))
        {
            var name = Path.GetFileNameWithoutExtension(file);
            _images[name] = Images.Load(device, file);
            if (name.EndsWith("_color", StringComparison.Ordinal))
            {
                _balances[name[..^"_color".Length]] = Images.GetBalance(_images[name]);
            }
        }

        _images["lamps"] = Images.PaintLamps(device, city.Lamps, city.Houses, city.Trees, CityBuilder.Border.Low, CityBuilder.Border.High);
        (_solids, _grass) = (city.Solids.Build(device), city.Grass.Build(device));
        _lots = city.Lots.Build(device);
        (_roads, _track, _decks) = (city.Roads.Build(device), city.Track.Build(device), city.Decks.Build(device));
        (_kerbs, _kerbTops) = (city.Kerbs.Build(device), city.KerbTops.Build(device));
        _fences = city.Fences.Build(device);
        _glass = city.Scenery.Glass.Build(device);
        (_barriers, _barrierParts) = (city.Barriers.Build(device), city.BarrierParts.Build(device));
        var white = new Texture2D(device, 1, 1);
        white.SetData([Color.White]);
        _images["white"] = white;
        _scenery = new SceneryView(device, assets, city.Scenery, white);
        _props = LoadProps(city.Props, "prop");
        _walls = city.Walls.ToDictionary(wall => wall.Key, wall => wall.Value.Build(device));
        _trainCar = LoadProps(LandmarkModels.CreateTrainCar(Path.Combine(assets, "Landmarks")), "train");
        (_wheel, _cabin) = (NavyPier.CreateWheel().Build(device), NavyPier.CreateCabin().Build(device));
        Vector2[] land = [new(-3200, -3600), new(4200, -3600), new(4200, 3600), new(-3200, 3600)];
        _plane = Flat(land, 0, Color.White);
        _water = Flat(land, CityBuilder.WaterLevel, new Color(44, 66, 62));
        _pools = city.Pools.Build(device);
        _holes = [.. city.Water.Select(CreateFan)];
        _sky = CreateSky();
        // follows the four sides of the Loop, on the outer track
        _trainWay = [.. Lines.Resample(Lines.Round([new(78.5f, 223), new(63, -754), new(-575.5f, -754), new(-559, 240.5f)], _ => 28, true), 1, true)];
        MoveTrain(0);
    }

    public Weather Weather { get; set; } = new(Sky.Sun, false);

    public VideoSettings Video { get; set; } = VideoSettings.Beautiful;

    /// <summary>
    /// Gets or sets if the walls of the race stand beside the circuit.
    /// </summary>
    public bool HasBarriers { get; set; } = true;

    /// <summary>
    /// Gets the places of the cars of the elevated trains.
    /// </summary>
    public IEnumerable<Vector2> Train => _train.Select(car => new Vector2(car.Translation.X, car.Translation.Z));

    /// <summary>
    /// Moves the elevated trains along the Loop, which follow each other at the same distance.
    /// </summary>
    public void MoveTrain(float time)
    {
        const float speed = 8;
        const int trains = 4;
        const int cars = 6;
        _train =
        [
            .. Enumerable.Range(0, trains * cars).Select(car =>
            {
                var place = 2150 + (time * speed) + (car / cars * _trainWay.Length / (float)trains) - (car % cars * 14.9f);
                var (front, back) = (GetWay(place), GetWay(place - 10));
                return Matrix.CreateRotationY(Car.GetHeading(front - back)) * Matrix.CreateTranslation(MeshBuilder.At((front + back) / 2, CityBuilder.DeckHeight + 0.16f));
            })
        ];

        Vector2 GetWay(float place)
        {
            var index = (int)MathF.Floor(place);
            return Vector2.Lerp(_trainWay[index % _trainWay.Length], _trainWay[(index + 1) % _trainWay.Length], place - index);
        }
    }

    /// <summary>
    /// Draws the city on a picture of its own size. What is drawn next goes on the same picture, until <see cref="Finish"/>.
    /// </summary>
    public void Draw(Matrix view, Matrix projection, Vector3 eye, Vector3 focus, Vector3 forward, IReadOnlyList<(CarView View, CarPose Pose)> cars, float time, LifeView? lifeView = null, CityLife? life = null)
    {
        var (nearMap, farMap, scene) = PrepareTargets();
        var near = CreateShadow(focus, 26, nearMap.Width);
        var far = CreateShadow(focus + (forward * 170), 300, farMap.Width);
        DrawShadows(nearMap, near, cars, new Vector2(focus.X, focus.Z), lifeView, life);
        DrawShadows(farMap, far, []);
        _effect.Parameters["SunDirection"].SetValue(Weather.Sun);
        _effect.Parameters["SunColor"].SetValue(Weather.SunColor);
        SetWeather();
        _effect.Parameters["Time"].SetValue(time);
        _effect.Parameters["NearShadow"].SetValue(near);
        _effect.Parameters["FarShadow"].SetValue(far);
        _effect.Parameters["NearMap"].SetValue(nearMap);
        _effect.Parameters["FarMap"].SetValue(farMap);
        _effect.Parameters["ShadowSize"].SetValue((float)nearMap.Width);
        _effect.Parameters["HasOcclusion"].SetValue(0f);
        _effect.Parameters["HasScreen"].SetValue(0f);
        _effect.Parameters["MirrorShare"].SetValue(0f);
        _effect.Parameters["MirrorMap"].SetValue(_noMirror);
        // puts the missing cars far away, because the shader always reads four
        _effect.Parameters["CarPlaces"].SetValue([.. Enumerable.Range(0, MostCars).Select(i => i < cars.Count ? cars[i].Pose.Place : new Vector3(90_000))]);
        _effect.Parameters["CarForwards"].SetValue([.. Enumerable.Range(0, MostCars).Select(i => i < cars.Count ? cars[i].Pose.Forward : Vector3.Forward)]);
        if (_mirror is not null)
        {
            DrawMirror(_mirror, focus + new Vector3(0, 1.3f, 0), time);
        }

        // turns around the eye only, and lets the shader move the city to it
        var turned = (view with { Translation = Vector3.Zero }) * projection;
        if (_distance is not null)
        {
            DrawDistance(turned, projection, eye, new BoundingFrustum(view * projection), cars, lifeView, life);
        }

        // forgets the last picture after a jump, because it shows another place
        if (_past is not null && Vector3.Distance(eye, _pastEye) < 20)
        {
            _effect.Parameters["HasScreen"].SetValue(1f);
            _effect.Parameters["ScreenMap"].SetValue(_past);
            SetScreen("Screen", view * projection);
            SetScreen("Past", _pastProjection);
        }

        (_pastProjection, _pastEye) = (view * projection, eye);
        if (_mirror is not null)
        {
            _effect.Parameters["MirrorShare"].SetValue(1f);
            _effect.Parameters["MirrorMap"].SetValue(_mirror);
            _effect.Parameters["MirrorPlace"].SetValue(_mirrorPlace);
        }

        _scenery.Reach = Video.Details / 100f;
        _device.SetRenderTarget(scene);
        var frustum = new BoundingFrustum(view * projection);
        DrawCity(turned, eye, frustum, time);
        var ground = new Vector2(eye.X, eye.Z);
        if (life is not null)
        {
            lifeView?.Draw(_effect, life, ground, frustum, _images["white"]);
        }

        _scenery.Draw(_effect, eye, frustum);
        // draws the fence after what is seen through it
        _device.BlendState = BlendState.AlphaBlend;
        _device.DepthStencilState = DepthStencilState.DepthRead;
        if (HasBarriers)
        {
            Draw("Fence", See(_fences, frustum, eye), Matrix.Identity);
        }

        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        if (life is not null)
        {
            lifeView?.DrawNear(_effect, life, ground, frustum, Weather.HasLights);
        }

        // starts with the far cars, which are seen through the windows of the near ones
        foreach (var (car, pose) in cars.Where(car => frustum.Intersects(GetBounds(car.Pose))).OrderByDescending(car => Vector3.DistanceSquared(car.Pose.Place, eye)))
        {
            car.Draw(_effect, pose, Weather.HasLights);
        }

        // draws the glass after the people and the cars, because it keeps no depth, and they would paint over it
        _device.BlendState = BlendState.AlphaBlend;
        _device.DepthStencilState = DepthStencilState.DepthRead;
        _device.RasterizerState = RasterizerState.CullNone;
        Draw("Glass", See(_glass, frustum, eye), Matrix.Identity);
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
    }

    /// <summary>
    /// Draws the ground, the houses and all that stands still, from the player or from the place of the mirror. The mirror leaves out what is too small in it.
    /// </summary>
    private void DrawCity(Matrix turned, Vector3 eye, BoundingFrustum frustum, float time, bool isMirror = false)
    {
        _device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer | ClearOptions.Stencil, Color.Gray, 1, 0);
        _effect.Parameters["ViewProjection"].SetValue(turned);
        _effect.Parameters["Origin"].SetValue(eye);
        _effect.Parameters["Eye"].SetValue(eye);
        _device.RasterizerState = RasterizerState.CullNone;
        _device.BlendState = BlendState.Opaque;

        _device.DepthStencilState = DepthStencilState.None;
        // brings the sky nearer for the mirror, which would cut it because it does not look far
        Draw("Sky", _sky, Matrix.CreateScale(isMirror ? 0.4f : 1) * Matrix.CreateTranslation(eye));

        _device.BlendState = s_nothing;
        _device.DepthStencilState = s_markLowWater;
        Draw("Mask", _holes, Matrix.Identity);
        _device.DepthStencilState = s_markHighWater;
        Draw("Mask", _holes, s_up);
        // cuts the roads out of the pavement at its own height, so that the eye looks down into them
        _device.DepthStencilState = s_markRoad;
        Draw("Mask", _roads.Concat(_track), s_up);

        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = s_paintPavement;
        SetGround("concrete_pavement", 3.2f, new Vector3(0.82f, 0.83f, 0.83f), 1.55f);
        Draw("Ground", _plane, s_up);
        SetGround("leafy_grass", 3, new Vector3(0.34f, 0.5f, 0.24f));
        Draw("Ground", _grass, s_up);
        SetGround("asphalt_02", 3, new Vector3(0.7f));
        Draw("Ground", _lots, s_up);
        SetGround("concrete_pavement", 3.2f, new Vector3(1.25f, 1.23f, 1.18f));
        Draw("Ground", _kerbTops, s_up);
        _device.DepthStencilState = s_paintRoad;
        // darkens any gap under the kerbs without the cost of a real surface
        Draw("Mask", _plane, Matrix.Identity);
        SetGround("asphalt_02", 3.4f, new Vector3(0.62f));
        Draw("Ground", _roads, Matrix.Identity);
        SetGround("asphalt_02", 2.6f, new Vector3(0.46f));
        Draw("Ground", _track, Matrix.Identity);
        // paints the kerbs with the road, without a depth, because their edges flicker against the two levels of the ground
        if (!isMirror)
        {
            SetWall(WallMaterial.Metal);
            Draw("City", See(_kerbs, frustum, eye), Matrix.Identity);
        }

        // gives the ground its depth at once, now that it is painted
        _device.BlendState = s_nothing;
        _device.DepthStencilState = s_road;
        Draw("Mask", _plane, Matrix.Identity);
        _device.DepthStencilState = s_pavement;
        Draw("Mask", _plane, s_up);

        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        Draw("Water", _water, Matrix.Identity);
        Draw("Water", See(_pools, frustum, eye), Matrix.Identity);
        _device.RasterizerState = s_deck;
        SetGround("asphalt_02", 3.4f, new Vector3(0.62f));
        Draw("Ground", _decks, Matrix.Identity);
        _device.RasterizerState = RasterizerState.CullNone;

        // draws the simple models first and near things before far ones, because the windows and the leaves cost much for a pixel that is hidden later
        var props = (isMirror ? [] : _props).SelectMany(prop => See(prop.Meshes, frustum, eye).Select(mesh => (prop.Image, Mesh: mesh, Ring: (int)(GetDistance(mesh.Bounds, eye) / 150))));
        foreach (var group in props.GroupBy(prop => (prop.Ring, prop.Image)).OrderBy(group => group.Key.Ring))
        {
            _effect.Parameters["ColorMap"].SetValue(group.Key.Image);
            Draw("Prop", group.Select(prop => prop.Mesh), Matrix.Identity);
        }

        foreach (var (material, meshes) in _walls)
        {
            SetWall(material);
            Draw("City", See(meshes, frustum, eye), Matrix.Identity);
        }

        if (HasBarriers)
        {
            SetWall(WallMaterial.Concrete);
            Draw("City", See(_barriers, frustum, eye), Matrix.Identity);
        }

        SetWall(WallMaterial.Metal);
        if (HasBarriers && !isMirror)
        {
            Draw("City", See(_barrierParts, frustum, eye), Matrix.Identity);
        }

        Draw("City", See(_solids, frustum, eye), Matrix.Identity);
        _scenery.DrawFar(eye, box => frustum.Intersects(box), meshes => Draw("City", meshes, Matrix.Identity));
        foreach (var (image, meshes) in _trainCar)
        {
            _effect.Parameters["ColorMap"].SetValue(image);
            foreach (var world in _train.Where(world => frustum.Intersects(new BoundingSphere(world.Translation, 10))))
            {
                Draw("Prop", meshes, world);
            }
        }

        SetWall(WallMaterial.Metal);

        if (frustum.Intersects(new BoundingSphere(NavyPier.Axle, 32)))
        {
            Draw("City", _wheel, NavyPier.GetWheel(time));
            foreach (var cabin in NavyPier.GetCabins(time))
            {
                Draw("City", _cabin, cabin);
            }
        }
    }

    private List<(Texture2D Image, List<Mesh> Meshes)> LoadProps(PropBuilder props, string name)
    {
        return [.. props.Groups.Select((group, i) =>
        {
            var image = group.Image is null ? _images["white"] : _images[$"{name} {i}"] = Images.Load(_device, group.Image);
            return (image, group.Mesh.Build(_device));
        })];
    }

    /// <summary>
    /// Finds the squares that are seen, the near ones first.
    /// </summary>
    private static IEnumerable<Mesh> See(IEnumerable<Mesh> meshes, BoundingFrustum frustum, Vector3 eye)
    {
        return meshes.Where(mesh => frustum.Intersects(mesh.Bounds)).OrderBy(mesh => Vector3.DistanceSquared(Vector3.Clamp(eye, mesh.Bounds.Min, mesh.Bounds.Max), eye));
    }

    /// <summary>
    /// Looks from the car to the six sides, for all that shines. Draws a few sides only each time, because each one costs a small picture.
    /// </summary>
    private void DrawMirror(RenderTargetCube mirror, Vector3 place, float time)
    {
        const int sides = 6;
        var isNew = Vector3.Distance(place, _mirrorPlace) > 40;
        _mirrorPlace = place;
        _scenery.Reach = 0;
        for (var i = 0; i < (isNew ? sides : Video.Mirrors); i++)
        {
            _face = (_face + 1) % sides;
            var (forward, up) = (CubeMapFace)_face switch
            {
                CubeMapFace.PositiveX => (Vector3.UnitX, Vector3.UnitY),
                CubeMapFace.NegativeX => (-Vector3.UnitX, Vector3.UnitY),
                CubeMapFace.PositiveY => (Vector3.UnitY, -Vector3.UnitZ),
                CubeMapFace.NegativeY => (-Vector3.UnitY, Vector3.UnitZ),
                CubeMapFace.PositiveZ => (Vector3.UnitZ, Vector3.UnitY),
                _ => (-Vector3.UnitZ, Vector3.UnitY)
            };
            // turns left and right over, because the sides of a cube map are seen from outside
            var projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver2, 1, 0.3f, 700) * Matrix.CreateScale(-1, 1, 1);
            var view = Matrix.CreateLookAt(Vector3.Zero, forward, up);
            var frustum = new BoundingFrustum(Matrix.CreateTranslation(-place) * view * projection);
            _device.SetRenderTarget(mirror, (CubeMapFace)_face);
            DrawCity(view * projection, place, frustum, time, true);
            _scenery.Draw(_effect, place, frustum);
        }
    }

    /// <summary>
    /// Draws how far each thing is, from which the soft shade and the mirrors of the road are made.
    /// </summary>
    private void DrawDistance(
        Matrix turned, Matrix projection, Vector3 eye, BoundingFrustum frustum, IReadOnlyList<(CarView View, CarPose Pose)> cars, LifeView? lifeView, CityLife? life)
    {
        _device.SetRenderTarget(_distance);
        _device.Clear(Color.White);
        _effect.Parameters["ViewProjection"].SetValue(turned);
        _effect.Parameters["Origin"].SetValue(eye);
        DrawSolids(frustum, cars, new Vector2(eye.X, eye.Z), lifeView, life);
        Draw("Depth", _plane.Concat(_decks), Matrix.Identity);
        _scenery.DrawDistance(_effect, eye, frustum);
        // reads both ends of the view back from its projection
        var near = projection.M43 / projection.M33;
        var far = projection.M43 / (projection.M33 + 1);
        _effect.Parameters["Range"].SetValue(new Vector2(near, far));
        _effect.Parameters["Lens"].SetValue(new Vector2(1 / projection.M11, 1 / projection.M22));
        _effect.Parameters["DepthMap"].SetValue(_distance);
        if (_grain is null || _occlusion is null)
        {
            return;
        }

        Copy("Occlusion", _distance!, _grain);
        _effect.Parameters["OcclusionMap"].SetValue(_grain);
        Copy("SmoothOcclusion", _distance!, _occlusion);
        _effect.Parameters["OcclusionMap"].SetValue(_occlusion);
        _effect.Parameters["HasOcclusion"].SetValue(1f);
    }

    /// <summary>
    /// Makes one image out of another.
    /// </summary>
    private void Copy(string technique, Texture2D from, RenderTarget2D? to, BlendState? blend = null)
    {
        _device.SetRenderTarget(to);
        _device.BlendState = blend ?? BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.None;
        _device.RasterizerState = RasterizerState.CullNone;
        _effect.CurrentTechnique = _effect.Techniques[technique];
        _effect.Parameters["Texel"].SetValue(new Vector2(1f / from.Width, 1f / from.Height));
        _effect.CurrentTechnique.Passes[0].Apply();
        _device.DrawUserPrimitives(PrimitiveType.TriangleStrip, s_corners, 0, 2);
    }

    /// <summary>
    /// Adds the glow, and brings the light and the size of the picture to the screen, where the texts are drawn next.
    /// </summary>
    public void Finish()
    {
        var from = _scene!;
        foreach (var glow in _glows)
        {
            _effect.Parameters["ScreenMap"].SetValue(from);
            Copy("Shrink", from, glow);
            from = glow;
        }

        // goes back up, so that a lamp has a bright and small glow, and a weak and wide one
        for (var i = _glows.Length - 1; i > 0; i--)
        {
            _effect.Parameters["ScreenMap"].SetValue(_glows[i]);
            Copy("Grow", _glows[i], _glows[i - 1], BlendState.AlphaBlend);
        }

        _effect.Parameters["ScreenMap"].SetValue(_scene);
        _effect.Parameters["GlowMap"].SetValue(_glows[0]);
        _effect.Parameters["Exposure"].SetValue(Weather.Exposure);
        _effect.Parameters["GlowShare"].SetValue(Weather.Glow);
        _effect.Parameters["Saturation"].SetValue(1.12f);
        Copy("Finish", _scene!, null);
        if (_past is not null)
        {
            // keeps this picture for the next one
            (_scene, _past) = (_past, _scene);
        }
    }

    public void Dispose()
    {
        foreach (var mesh in new[] { _solids, _fences, _glass, _barriers, _barrierParts, _grass, _lots, _roads, _track, _decks, _kerbs, _kerbTops, _wheel, _cabin, _plane, _water, _pools, _holes, _sky }.Concat(_walls.Values).Concat(_props.Concat(_trainCar).Select(prop => prop.Meshes)).SelectMany(list => list))
        {
            mesh.Dispose();
        }

        _scenery.Dispose();
        // leaves the images of the models, because the cars of the player go on with them in another city
        foreach (var image in _images.Values.Where(image => !Images.IsShared(image)))
        {
            image.Dispose();
        }

        _nearMap?.Dispose();
        _farMap?.Dispose();
        _noMirror.Dispose();
        ReleaseTargets();
        _effect.Dispose();
    }

    /// <summary>
    /// Makes the shadow maps and the picture again when the settings or the size of the screen change.
    /// </summary>
    private (RenderTarget2D Near, RenderTarget2D Far, RenderTarget2D Scene) PrepareTargets()
    {
        if (_nearMap is null || _farMap is null || _nearMap.Width != Video.Shadows)
        {
            _nearMap?.Dispose();
            _farMap?.Dispose();
            (_nearMap, _farMap) = (CreateMap(), CreateMap());
        }

        var (width, height) = Video.GetSize(_device.PresentationParameters.BackBufferWidth, _device.PresentationParameters.BackBufferHeight);
        // compares with the wish, because a graphics card may give fewer samples than asked for
        var wish = (width, height, Video.Edges, Video.Mirrors, Video.HasSoftShade);
        if (_scene is null || _wish != wish)
        {
            ReleaseTargets();
            _wish = wish;
            _scene = CreatePicture();
            _past = Video.Mirrors > 1 ? CreatePicture() : null;
            var (halfWidth, halfHeight) = (Math.Max(1, width / 2), Math.Max(1, height / 2));
            _distance = Video.Mirrors > 1 || Video.HasSoftShade ? new RenderTarget2D(_device, halfWidth, halfHeight, false, SurfaceFormat.Single, DepthFormat.Depth24) : null;
            (_grain, _occlusion) = Video.HasSoftShade ? (CreatePlain(halfWidth, halfHeight, SurfaceFormat.Color), CreatePlain(halfWidth, halfHeight, SurfaceFormat.Color)) : (null, null);
            _mirror = Video.Mirrors > 0 ? new RenderTargetCube(_device, Video.Mirrors > 1 ? 512 : 256, true, SurfaceFormat.HalfVector4, DepthFormat.Depth24Stencil8) : null;
            _mirrorPlace = _pastEye = new Vector3(float.MaxValue);
            _glows = [.. Enumerable.Range(1, 6).Select(i => CreatePlain(Math.Max(1, width >> i), Math.Max(1, height >> i), SurfaceFormat.HalfVector4))];
        }

        return (_nearMap, _farMap, _scene);

        RenderTarget2D CreatePicture()
        {
            // has a stencil, with which the river and the roads are cut out of the ground
            return new RenderTarget2D(_device, width, height, false, SurfaceFormat.HalfVector4, DepthFormat.Depth24Stencil8, Video.Edges, RenderTargetUsage.DiscardContents);
        }

        // keeps what was drawn before, because a glow is added to it
        RenderTarget2D CreatePlain(int wide, int high, SurfaceFormat format)
        {
            return new RenderTarget2D(_device, wide, high, false, format, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        }

        RenderTarget2D CreateMap()
        {
            return new RenderTarget2D(_device, Video.Shadows, Video.Shadows, false, SurfaceFormat.Single, DepthFormat.Depth24);
        }
    }

    private void ReleaseTargets()
    {
        foreach (var target in new Texture?[] { _scene, _past, _distance, _grain, _occlusion, _mirror }.Concat(_glows))
        {
            target?.Dispose();
        }

        (_scene, _past, _distance, _grain, _occlusion, _mirror, _glows) = (null, null, null, null, null, null, []);
    }

    /// <summary>
    /// Lets a part of the ground draw only where the picture has the right marks.
    /// </summary>
    private static DepthStencilState CreateGround(int marks, int mask, bool hasDepth)
    {
        return new DepthStencilState
        {
            DepthBufferEnable = hasDepth,
            DepthBufferWriteEnable = hasDepth,
            StencilEnable = true,
            StencilFunction = CompareFunction.Equal,
            ReferenceStencil = marks,
            StencilMask = mask
        };
    }

    private static DepthStencilState CreateMark(int mark, StencilOperation operation)
    {
        return new DepthStencilState
        {
            DepthBufferEnable = false,
            DepthBufferWriteEnable = false,
            StencilEnable = true,
            StencilPass = operation,
            ReferenceStencil = mark,
            StencilWriteMask = mark
        };
    }

    private static BoundingSphere GetBounds(CarPose pose)
    {
        return new BoundingSphere(pose.Place + Vector3.Up, 3);
    }

    /// <summary>
    /// Looks at a place from the sun.
    /// </summary>
    private Matrix CreateShadow(Vector3 focus, float radius, int size)
    {
        var turn = Matrix.CreateLookAt(Vector3.Zero, -Weather.Sun, Vector3.Up);
        var place = Vector3.Transform(focus, turn);
        // moves by whole pixels of the map, or the shadows would tremble while the car drives
        var pixel = 2 * radius / size;
        place = new Vector3(MathF.Floor(place.X / pixel) * pixel, MathF.Floor(place.Y / pixel) * pixel, place.Z);
        return turn * Matrix.CreateOrthographicOffCenter(
            place.X - radius, place.X + radius, place.Y - radius, place.Y + radius, -place.Z - 900, -place.Z + 600);
    }

    private void DrawShadows(RenderTarget2D map, Matrix projection, IReadOnlyList<(CarView View, CarPose Pose)> cars, Vector2 focus = default, LifeView? lifeView = null, CityLife? life = null)
    {
        _device.SetRenderTarget(map);
        _device.Clear(Color.White);
        if (!Weather.HasShadows)
        {
            // leaves the map empty, because a closed sky throws no shadow
            return;
        }

        _effect.Parameters["ViewProjection"].SetValue(projection);
        _effect.Parameters["Origin"].SetValue(Vector3.Zero);
        var frustum = new BoundingFrustum(projection);
        DrawSolids(frustum, cars, focus, lifeView, life);
        _scenery.DrawDepth(_effect, new Vector3(focus.X, 0, focus.Y), frustum, map == _farMap);
    }

    /// <summary>
    /// Draws the depth of all but the ground and the scenery, for a shadow or for the eye.
    /// </summary>
    private void DrawSolids(BoundingFrustum frustum, IReadOnlyList<(CarView View, CarPose Pose)> cars, Vector2 focus, LifeView? lifeView, CityLife? life)
    {
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullNone;
        Draw("Depth", _walls.Values.SelectMany(meshes => meshes).Where(mesh => frustum.Intersects(mesh.Bounds)), Matrix.Identity);
        Draw("Depth", _props.SelectMany(prop => prop.Meshes).Where(mesh => frustum.Intersects(mesh.Bounds)), Matrix.Identity);
        if (HasBarriers)
        {
            Draw("Depth", _barriers.Concat(_barrierParts).Where(mesh => frustum.Intersects(mesh.Bounds)), Matrix.Identity);
        }

        Draw("Depth", _solids.Concat(_pools).Where(mesh => frustum.Intersects(mesh.Bounds)), Matrix.Identity);
        foreach (var world in _train.Where(world => frustum.Intersects(new BoundingSphere(world.Translation, 10))))
        {
            Draw("Depth", _trainCar.SelectMany(part => part.Meshes), world);
        }

        foreach (var (car, pose) in cars.Where(car => frustum.Intersects(GetBounds(car.Pose))))
        {
            car.DrawDepth(_effect, pose);
        }

        if (life is not null)
        {
            lifeView?.DrawDepth(_effect, life, focus, frustum);
        }
    }

    private static float GetDistance(BoundingBox box, Vector3 place)
    {
        return Vector3.Distance(Vector3.Clamp(place, box.Min, box.Max), place);
    }

    private void Draw(string technique, IEnumerable<Mesh> meshes, Matrix world)
    {
        _effect.CurrentTechnique = _effect.Techniques[technique];
        _effect.Parameters["World"].SetValue(world);
        _effect.CurrentTechnique.Passes[0].Apply();
        foreach (var mesh in meshes)
        {
            mesh.Draw();
        }
    }

    private void SetScreen(string name, Matrix camera)
    {
        _effect.Parameters[$"{name}Side"].SetValue(new Vector4(camera.M11, camera.M21, camera.M31, camera.M41));
        _effect.Parameters[$"{name}Height"].SetValue(new Vector4(camera.M12, camera.M22, camera.M32, camera.M42));
        _effect.Parameters[$"{name}Away"].SetValue(new Vector4(camera.M14, camera.M24, camera.M34, camera.M44));
    }

    private void SetWeather()
    {
        _effect.Parameters["SunGlow"].SetValue(Weather.SunGlow);
        _effect.Parameters["SkyLow"].SetValue(Weather.SkyLow);
        _effect.Parameters["SkyHigh"].SetValue(Weather.SkyHigh);
        _effect.Parameters["CloudColor"].SetValue(Weather.CloudColor);
        _effect.Parameters["CloudCover"].SetValue(Weather.CloudCover);
        _effect.Parameters["AmbientLow"].SetValue(Weather.AmbientLow);
        _effect.Parameters["AmbientHigh"].SetValue(Weather.AmbientHigh);
        _effect.Parameters["Fog"].SetValue(Weather.Fog);
        _effect.Parameters["Daylight"].SetValue(Weather.Daylight);
        _effect.Parameters["Wetness"].SetValue(Weather.Wetness);
        _effect.Parameters["SnowCover"].SetValue(Weather.SnowCover);
        _effect.Parameters["Night"].SetValue(Weather.Lamps);
        var (low, high) = CityBuilder.Border;
        _effect.Parameters["LampArea"].SetValue(new Vector4(low.X, low.Y, 1 / (high.X - low.X), 1 / (high.Y - low.Y)));
        _effect.Parameters["LampMap"].SetValue(_images["lamps"]);
    }

    /// <summary>
    /// Takes the images of a material. Metal has none, because it is smooth.
    /// </summary>
    private void SetWall(WallMaterial material)
    {
        // gives the real size of each image, in meters
        var (image, size) = material switch
        {
            WallMaterial.Brick => ("brick_wall_11", 4f),
            WallMaterial.Stone => ("sandstone_blocks_08", 3f),
            WallMaterial.Granite => ("granite_tile_04", 2f),
            WallMaterial.Concrete => ("concrete_wall_008", 2.7f),
            _ => ("", 1f)
        };
        if (image.Length > 0)
        {
            SetGround(image, size, _balances[image]);
        }

        _effect.Parameters["HasMap"].SetValue(image.Length > 0 ? 1f : 0f);
    }

    /// <param name="slab">The size of the slabs of a pavement, in meters, or 0 for none.</param>
    private void SetGround(string image, float size, Vector3 tint, float slab = 0)
    {
        _effect.Parameters["Slab"].SetValue(slab);
        _effect.Parameters["ColorMap"].SetValue(_images[$"{image}_color"]);
        _effect.Parameters["NormalMap"].SetValue(_images[$"{image}_normal"]);
        _effect.Parameters["RoughMap"].SetValue(_images[$"{image}_rough"]);
        _effect.Parameters["Tile"].SetValue(size);
        _effect.Parameters["Tint"].SetValue(tint);
    }

    private List<Mesh> Flat(IReadOnlyList<Vector2> outline, float height, Color color)
    {
        var builder = new MeshBuilder(100_000);
        builder.Quad(
            MeshBuilder.At(outline[0], height), MeshBuilder.At(outline[1], height), MeshBuilder.At(outline[2], height), MeshBuilder.At(outline[3], height),
            Vector3.Up, color, Vector4.Zero);
        return builder.Build(_device);
    }

    private Mesh CreateFan(Vector2[] ring)
    {
        CityVertex[] corners = [.. ring.Select(point => new CityVertex(MeshBuilder.At(point), Vector3.Up, point, Color.White, Vector4.Zero))];
        int[] fan = [.. Enumerable.Range(1, ring.Length - 2).SelectMany(i => new[] { 0, i, i + 1 })];
        var vertices = new VertexBuffer(_device, typeof(CityVertex), corners.Length, BufferUsage.WriteOnly);
        var indices = new IndexBuffer(_device, IndexElementSize.ThirtyTwoBits, fan.Length, BufferUsage.WriteOnly);
        vertices.SetData(corners);
        indices.SetData(fan);
        return new Mesh(vertices, indices, default);
    }

    private List<Mesh> CreateSky()
    {
        const float size = 1000;
        var builder = new MeshBuilder(100_000);
        foreach (var axis in new[] { Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitX, -Vector3.UnitY, -Vector3.UnitZ })
        {
            var right = new Vector3(axis.Y, axis.Z, axis.X);
            var up = Vector3.Cross(axis, right);
            builder.Quad((axis - right - up) * size, (axis + right - up) * size, (axis + right + up) * size, (axis - right + up) * size, axis, Color.White, Vector4.Zero);
        }

        return builder.Build(_device);
    }
}
