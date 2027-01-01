using Godot;
using ProjectEngawa.Simulation;

namespace ProjectEngawa.Game;

/// <summary>Cosmetic only. The clock drives sky colour; a separate pause-aware
/// time keeps grass and rain from jittering at eight times game speed.</summary>
internal sealed class SeasideLight
{
    private readonly CanvasModulate tint = new();
    private readonly ShaderMaterial foliage = Material("breeze"), sea = Material("sea"), air = Material("air"), puddles = Material("puddle");
    private readonly List<(Sprite2D Person, Sprite2D Shade)> feet = [];
    private readonly List<(Sprite2D Shade, float Length)> shade = [];
    private readonly List<(Sprite2D Roof, Node2D Windows)> houses = [];
    private readonly Node2D scene;
    private readonly Texture2D halo;
    private readonly Texture2D shadow;
    private readonly ColorRect sky;
    private double seconds;
    private static ShaderMaterial Material(string id) => new() { Shader = GD.Load<Shader>($"res://world/{id}.gdshader") };

    public SeasideLight(Node2D root, CoastalMap map, IEnumerable<(House House, Sprite2D Roof, Sprite2D Floor)> roofs, params Sprite2D[] people)
    {
        scene = root;
        root.AddChild(tint);
        var gradient = new Gradient { Colors = [Colors.White, new Color(1,1,1,.45f), new Color(1,1,1,0)], Offsets = [0,.39f,1] };
        halo = new GradientTexture2D { Gradient = gradient, Width = 96, Height = 96, Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new(.5f,.5f), FillTo = new(.5f,0) };
        shadow = new GradientTexture2D { Gradient = new Gradient { Colors = [Colors.White, Colors.White, new Color(1,1,1,0)], Offsets = [0,.62f,1] },
            Width = 32, Height = 32, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(.5f,.5f), FillTo = new(.5f,0) };
        foreach (var person in people) feet.Add((person, Shadow(Vector2.Zero, 1, .27f, 0)));
        foreach (var item in map.Layout.OutdoorObjects ?? [])
        {
            var foot = new Vector2(item.Position.X + item.Width * .5f, item.Position.Y + item.Height - .15f);
            var length = item.Template is "wardrobe" or "cupboard" or "partition" ? 16 : 7;
            shade.Add((Shadow(foot * MovementSandbox.TileSize, item.Width + .12f, .32f, -5), length));
        }
        var town = root.GetNode<Node2D>("Town");
        town.GetNode<TileMapLayer>("Sea").Material = sea;
        var plants = town.GetChildren().Concat(town.GetNode("Ornaments").GetChildren());
        foreach (var plant in plants.OfType<Sprite2D>().Where(s => s.Visible && s.RegionEnabled && !s.IsQueuedForDeletion()))
        {
            var row = (int)(plant.RegionRect.Position.Y / plant.RegionRect.Size.Y);
            var ornament = plant.Texture.ResourcePath.EndsWith("ornaments.png");
            if (ornament ? row == 2 || row == 1 && plant.RegionRect.Position.X >= 192 :
                plant.Texture.ResourcePath.EndsWith("garden.png") && row >= 3) continue;
            plant.Material = foliage;
            if (row == 0 && (!ornament || plant.RegionRect.Position.X < 192))
            {
                var foot = plant.GlobalPosition + new Vector2(64,144);
                shade.Add((Shadow(foot, 2.75f, 1.1f, -5), 48));
            }
        }
        foreach (var (home, roof, _) in roofs)
        {
            var origin = roof.Position;
            var windows = new Node2D { ZIndex = roof.ZIndex };
            scene.AddChild(windows);
            houses.Add((roof,windows));
            var additive = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add, LightMode = CanvasItemMaterial.LightModeEnum.Unshaded };
            var cedar = roof.Texture.ResourcePath.EndsWith("cottage_cedar.png");
            // The mix-and-match fronts share the harbour shell's window band.
            var harbour = roof.Texture.ResourcePath.EndsWith("cottage_harbour.png") ||
                roof.Texture.ResourcePath.StartsWith("res://assets/original/locales/facade_kit_", StringComparison.Ordinal);
            var original = roof.Texture.ResourcePath.EndsWith("/seaside/cottage.png") || roof.Texture.ResourcePath.EndsWith("/seaside/neighbour.png");
            // Localised light pools, plus glass only where this particular facade
            // actually has panes. Don't paint a bright grid over custom artwork.
            var doorX = (home.Door.X - home.Origin.X + 1) * 16;
            var depthOffset = (home.Room.Height - 6) * MovementSandbox.TileSize;
            // Generated fronts may have solid bays instead of windows. Only
            // light the entrance unless we know where the panes are.
            var modular = string.IsNullOrEmpty(roof.Texture.ResourcePath) ||
                home.Room.Width != 8 || home.Room.Height != 6 || doorX != 80;
            foreach (var x in modular ? new[] { doorX } : new[] {37, 80, 120})
            {
                var window = x != doorX;
                var p = origin + new Vector2(x * 2, depthOffset + (window ? 214 : 230));
                var glow = new Sprite2D { Position = p, Texture = halo, Material = additive, Scale = window ? new(1.75f,1.45f) : new(1.25f,1.95f), Modulate = new Color("ff8c3d8a") };
                windows.AddChild(glow);
            }
            if (cedar || harbour || original)
            {
                var image = roof.Texture.GetImage();
                var panes = Image.CreateEmpty(image.GetWidth(),image.GetHeight(),false,Image.Format.Rgba8);
                for (var y = original ? 90 : 94; y < (original ? 114 : 126); y++)
                for (var x = 18; x < 157; x++)
                {
                    var glass = image.GetPixel(x,y);
                    if (glass.B > glass.R + .08f && glass.G > glass.R + .08f ||
                        cedar && x is >= 26 and <= 56 && y is >= 103 and <= 119 && glass.R > .65f)
                        panes.SetPixel(x,y,new Color(1,.61f,.21f,.8f));
                }
                windows.AddChild(new Sprite2D { Texture = ImageTexture.CreateFromImage(panes), Centered = false,
                    Position = origin, Scale = new(2,2), Material = additive });
            }
            var centreX = roof.Texture.GetWidth(); // Half of the displayed 2x width.
            shade.Add((Shadow(origin + new Vector2(centreX,278 + depthOffset), centreX / 16f, 1.25f, -6), 28));
        }
        for (int y=0;y<map.Height;y++)
        for (int x=1;x<map.Width-1;x++)
        {
            var seed = ((x*73856093) ^ (y*19349663)) & int.MaxValue;
            if (map.Layout.Ground[y][x] != 'R' || seed % 17 != 0) continue;
            var pool = new ColorRect { Name = "RainPool", Material = puddles, Position = new(x*32-12,y*32+5+seed%7), Size = new(49+seed%53,12+seed%11),
                ZIndex = -6, MouseFilter = Control.MouseFilterEnum.Ignore };
            root.AddChild(pool);
        }
        var atmosphere = new CanvasLayer { Layer = 0 };
        sky = new ColorRect { Name = "SeaMist", Material = air, Size = new(960,540), MouseFilter = Control.MouseFilterEnum.Ignore };
        atmosphere.AddChild(sky);
        root.AddChild(atmosphere);
    }

    private Sprite2D Shadow(Vector2 pos, float width, float height, int depth)
    {
        var s = new Sprite2D { Position = pos, Texture = shadow, Scale = new(width,height), Modulate = new Color("17173372"), ZIndex = depth };
        scene.AddChild(s);
        return s;
    }

    public void Update(SimulationClock clock, Camera2D camera, double delta, int weather, bool inside)
    {
        if (!clock.IsPaused) seconds += delta;
        var hour = clock.Current.MinuteOfDay / 60f;
        var day = Mathf.SmoothStep(4.8f,7.6f,hour) * (1-Mathf.SmoothStep(16.7f,19.9f,hour));
        var warm = Mathf.Clamp(1 - Math.Abs(hour-17.9f)/2,0,1) + Mathf.Clamp(1-Math.Abs(hour-6.5f)/1.8f,0,1);
        var rain = weather == 2 || weather == 0 && hour is >= 14 and < 15;
        var fog = weather == 3 ? 1 : weather != 0 ? 0 : Mathf.SmoothStep(4,6,hour) * (1 - Mathf.SmoothStep(6,9.4f,hour));
        var wet = rain ? 1 : weather == 0 && hour >= 15 ? 1 - Mathf.SmoothStep(15,17,hour) : 0;
        var daylight = new Color("525581").Lerp(new Color(1.05f,1,.98f),day).Lerp(new Color(1.12f,.78f,.63f), warm*.76f);
        tint.Color = inside ? new Color("fff2dc") : rain ? daylight.Lerp(new Color("74839c"),.5f) : daylight;
        foreach (var (roof,windows) in houses)
        {
            windows.Visible = roof.Visible;
            windows.Modulate = new Color(1,1,1,Math.Max(1-day,warm*.8f));
        }
        foreach (var (s,length) in shade) s.Offset = new((12-hour)*length*.18f/s.Scale.X, .24f*length/s.Scale.Y);
        foreach (var (person,s) in feet) { s.Position = person.Position; s.Visible = person.Visible; s.ZIndex = Math.Max(-1,person.ZIndex-1); }
        // Every person receives a foot shadow. The breeze shader only knows the
        // three original uniforms, so later residents are shadowed but do not
        // push foliage until that shader grows matching slots.
        Vector2 VisibleAt(int index) => index < feet.Count && feet[index].Person.Visible
            ? feet[index].Person.Position : new Vector2(-500,-500);
        foliage.SetShaderParameter("traveller", feet.Count > 0 ? feet[0].Person.Position : new Vector2(-500,-500));
        foliage.SetShaderParameter("aki", VisibleAt(1));
        foliage.SetShaderParameter("mio", VisibleAt(2));
        foliage.SetShaderParameter("clock",seconds);
        sea.SetShaderParameter("clock",seconds);
        puddles.SetShaderParameter("clock",seconds);
        puddles.SetShaderParameter("wet",wet);
        sky.Visible = !inside;
        air.SetShaderParameter("clock",seconds);
        air.SetShaderParameter("mist",rain ? .55 : fog);
        air.SetShaderParameter("rain",rain ? 1.0 : 0.0);
        air.SetShaderParameter("amber",warm);
        air.SetShaderParameter("zoom",camera.Zoom.X);
        air.SetShaderParameter("corner",camera.GetScreenCenterPosition() - new Vector2(480,270)/camera.Zoom.X);
    }
}
