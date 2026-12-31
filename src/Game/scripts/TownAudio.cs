using Godot;
using ProjectEngawa.Simulation;

namespace ProjectEngawa.Game;

/// <summary>
/// Owns Engawa's soundscape: quiet music with rests of silence, four crossfaded
/// ambience layers, material-aware spatial footsteps, sounds for committed
/// actions, UI cues, and a small persisted mixer in the HUD. Every WAV is
/// optional; a missing file simply results in silence for that voice.
/// </summary>
internal partial class TownAudio : Node
{
    private const int TileSize = MovementSandbox.TileSize;
    private const float SilentDb = -80f;
    private const float SilentGain = 0.01f;

    // Buses created at runtime (Master already exists).
    private const string MusicBus = "Music";
    private const string AmbienceBus = "Ambience";
    private const string SfxBus = "SFX";

    // Base gains are measured at 100% on the matching bus slider. The slider
    // defaults below are deliberately conservative.
    private const float MusicBaseDb = -8f;
    private const float FootstepBaseDb = -7f;
    private const float NpcFootstepTrimDb = -1f;
    private const float ActionBaseDb = -7f;
    private const float DoorBaseDb = -9f;
    private const float UiBaseDb = -8f;

    private const float MusicFadeInSeconds = 2.5f;
    private const float MusicSilenceSeconds = 20f;
    private const float AmbienceFadeSeconds = 2.5f;

    private const int FootstepVoices = 8;
    private const int EventVoices = 8;
    private const int UiVoices = 6;

    // Footsteps accumulate walked tiles; a first step arrives after about
    // 65% of a stride so starting to walk feels immediate.
    private const double StepLength = 1.35;
    private const double FirstStepFraction = 0.35;
    private const double DoorCueSpacing = 0.4;

    // Spatial falloff around the camera centre, in world pixels. Full volume
    // inside NearDistance, silence at FarDistance.
    private const float NearDistance = 72f;
    private const float FarDistance = 760f;
    private const float FalloffExponent = 1.6f;

    // Coastal ambience blends in as the camera approaches sand or water.
    private const float CoastFullDistance = 1.5f;
    private const float CoastGoneDistance = 6.5f;

    private const string MixSection = "mixer";
    private const int DefaultMasterPercent = 80;
    private const int DefaultMusicPercent = 60;
    private const int DefaultAmbiencePercent = 70;
    private const int DefaultSfxPercent = 75;

    private enum AmbienceKind { Coastal, Indoor, GardenDay, GardenNight }
    private enum MixerChannel { Master, Music, Ambience, Sfx }

    private static readonly string[] UiStems =
        ["back", "confirm", "focus", "pause", "resume", "select", "speed_change", "unavailable"];

    private static readonly string[] ActionStems =
    [
        "cup_pour_small", "cup_pour", "cup_set_down", "cup_store", "cup_take",
        "cupboard_close", "cupboard_open", "door_close", "door_open", "drink",
        "hand_switch", "hat_off", "hat_on", "item_take", "onigiri_bite", "sink_empty", "sink_fill",
    ];

    private static readonly string[] FootstepMaterials = ["grass", "path", "road", "sand", "wood"];
    private static readonly string[] FootstepVariants = ["01", "02", "03", "04", "05"];

    private static readonly (AmbienceKind Kind, string NodeName, string File, float BaseDb)[] AmbienceDefinitions =
    [
        (AmbienceKind.Coastal, "CoastalAmbience", "ambience/beach_waves", -2f),
        (AmbienceKind.Indoor, "IndoorAmbience", "ambience/cottage_room", 4f),
        (AmbienceKind.GardenDay, "GardenDayAmbience", "ambience/garden_day", 1f),
        (AmbienceKind.GardenNight, "GardenNightAmbience", "ambience/garden_night", 2f),
    ];

    private static readonly (int Dx, int Dy)[] NeighbourSteps = [(1, 0), (-1, 0), (0, 1), (0, -1)];

    private readonly RandomNumberGenerator random = new();
    private readonly Dictionary<string, AudioStream> uiStreams = new(StringComparer.Ordinal);
    private readonly Dictionary<string, AudioStream> actionStreams = new(StringComparer.Ordinal);
    private readonly Dictionary<string, AudioStream[]> footstepStreams = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> lastFootstep = new(StringComparer.Ordinal);
    private readonly List<(AmbienceKind Kind, string NodeName, float BaseDb, AudioStream Stream)> ambienceSources = [];
    private readonly List<AmbienceLayer> ambienceLayers = [];
    private readonly List<AudioStreamPlayer2D> footstepPool = [];
    private readonly List<AudioStreamPlayer2D> eventPool = [];
    private readonly List<AudioStreamPlayer> uiPool = [];
    private readonly List<WalkerState> walkers = [];
    private readonly List<Person> neighbours = [];

    private CanvasLayer? hud;
    private CoastalMap? map;
    private PhysicalWorld? world;
    private SimulationClock? clock;
    private Person? player;
    private Control? actionMenu;
    private bool started;

    private AudioStream? musicStream;
    private AudioStreamPlayer? musicPlayer;
    private bool musicActive;
    private float musicGain;
    private double musicGapRemaining;

    private float[,] coastDistance = new float[0, 0];
    private bool hasCoast;
    private bool firstAmbienceUpdate = true;
    private Vector2 listenerCentre;
    private double now;
    private int footstepNext;
    private int eventNext;
    private int uiNext;

    private Button? audioButton;
    private PanelContainer? audioPanel;
    private HSlider? masterSlider;
    private HSlider? musicSlider;
    private HSlider? ambienceSlider;
    private HSlider? sfxSlider;
    private Label? masterValue;
    private Label? musicValue;
    private Label? ambienceValue;
    private Label? sfxValue;
    private bool audioPanelOpen;
    private bool anyAudioLoaded;
    private bool mixerLoaded;
    private bool syncingMixer;
    private int masterVolume = DefaultMasterPercent;
    private int musicVolume = DefaultMusicPercent;
    private int ambienceVolume = DefaultAmbiencePercent;
    private int sfxVolume = DefaultSfxPercent;

    public TownAudio()
    {
        Name = "TownAudio";
        random.Randomize();
    }

    /// <summary>Wires the soundscape to the sandbox. Safe to call again; the previous
    /// wiring, HUD controls and players are replaced. Every audio asset is optional.</summary>
    public void Start(CanvasLayer hud, CoastalMap map, PhysicalWorld world, SimulationClock clock, Person player, Person[] neighbours)
    {
        ArgumentNullException.ThrowIfNull(hud);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(neighbours);

        Detach();
        this.hud = hud;
        this.map = map;
        this.world = world;
        this.clock = clock;
        this.player = player;
        var knownIds = new HashSet<string>(StringComparer.Ordinal) { player.Id };
        foreach (var neighbour in neighbours)
            if (neighbour is not null && knownIds.Add(neighbour.Id)) this.neighbours.Add(neighbour);

        EnsureBuses();
        if (!mixerLoaded) LoadMix();
        ApplyBusMix();
        BuildCoastDistance();
        LoadStreams();
        BuildAudioNodes();
        BuildWalkers();
        listenerCentre = TileCentre(player.Body);
        BuildHud(hud);

        world.Committed += OnCommitted;
        started = true;
        StartMusic();
    }

    /// <summary>Called once per frame by the sandbox. cameraCentre is the audio listener
    /// in world pixels; modal hides the mixer controls while another overlay is up.</summary>
    public void Update(double delta, Vector2 cameraCentre, bool modal)
    {
        if (!started) return;
        var dt = double.IsFinite(delta) && delta > 0 ? delta : 0;
        now += dt;
        listenerCentre = cameraCentre;
        AdvanceMusic(dt);
        AdvanceAmbience(dt);
        AdvanceWalkerSounds(cameraCentre);
        UpdateHudVisibility(modal);
    }

    /// <summary>Plays one of the non-spatial UI clips: back, confirm, focus, pause,
    /// resume, select, speed_change or unavailable. Unknown or missing stems are ignored.</summary>
    public void Cue(string name)
    {
        if (!started || uiPool.Count == 0 || string.IsNullOrWhiteSpace(name)) return;
        var stem = NormalizeUiStem(name);
        if (stem is null || !uiStreams.TryGetValue(stem, out var stream)) return;
        var voice = NextUiVoice();
        voice.Stop();
        voice.Stream = stream;
        voice.PitchScale = 1f;
        voice.VolumeDb = UiBaseDb;
        voice.Play();
    }

    public override void _ExitTree()
    {
        if (world is not null)
        {
            world.Committed -= OnCommitted;
            world = null;
        }
        if (musicPlayer is not null && GodotObject.IsInstanceValid(musicPlayer))
            musicPlayer.Finished -= OnMusicFinished;
        if (started && anyAudioLoaded) SaveMix();
        started = false;
        ReleaseVoices();
    }

    // Stop and unload every stream. The audio server removes stopped playbacks on
    // its mix thread; the Dummy driver used by headless runs never advances that
    // thread, so give it a moment to let go before the process exits.
    private void ReleaseVoices()
    {
        if (musicPlayer is not null && GodotObject.IsInstanceValid(musicPlayer))
        {
            musicPlayer.Stop();
            musicPlayer.Stream = null;
        }
        foreach (var layer in ambienceLayers)
            if (GodotObject.IsInstanceValid(layer.Player))
            {
                layer.Player.Stop();
                layer.Player.Stream = null;
            }
        foreach (var voice in footstepPool)
            if (GodotObject.IsInstanceValid(voice))
            {
                voice.Stop();
                voice.Stream = null;
            }
        foreach (var voice in eventPool)
            if (GodotObject.IsInstanceValid(voice))
            {
                voice.Stop();
                voice.Stream = null;
            }
        foreach (var voice in uiPool)
            if (GodotObject.IsInstanceValid(voice))
            {
                voice.Stop();
                voice.Stream = null;
            }
        musicStream = null;
        uiStreams.Clear();
        actionStreams.Clear();
        footstepStreams.Clear();
        ambienceSources.Clear();
        if (anyAudioLoaded && AudioServer.GetDriverName() == "Dummy") OS.DelayMsec(120);
    }

    // ---- Lifecycle and buses -------------------------------------------------

    private void Detach()
    {
        started = false;
        if (world is not null) world.Committed -= OnCommitted;
        ReleaseVoices();
        if (musicPlayer is not null && GodotObject.IsInstanceValid(musicPlayer))
        {
            musicPlayer.Finished -= OnMusicFinished;
            musicPlayer.Stop();
            RemoveAndFree(musicPlayer);
        }
        musicPlayer = null;
        foreach (var layer in ambienceLayers)
        {
            layer.Player.Stop();
            RemoveAndFree(layer.Player);
        }
        ambienceLayers.Clear();
        foreach (var voice in footstepPool)
        {
            voice.Stop();
            RemoveAndFree(voice);
        }
        footstepPool.Clear();
        foreach (var voice in eventPool)
        {
            voice.Stop();
            RemoveAndFree(voice);
        }
        eventPool.Clear();
        foreach (var voice in uiPool)
        {
            voice.Stop();
            RemoveAndFree(voice);
        }
        uiPool.Clear();

        RemoveAndFree(audioButton);
        audioButton = null;
        RemoveAndFree(audioPanel);
        audioPanel = null;
        masterSlider = null;
        musicSlider = null;
        ambienceSlider = null;
        sfxSlider = null;
        masterValue = null;
        musicValue = null;
        ambienceValue = null;
        sfxValue = null;
        actionMenu = null;

        uiStreams.Clear();
        actionStreams.Clear();
        footstepStreams.Clear();
        lastFootstep.Clear();
        ambienceSources.Clear();
        walkers.Clear();
        neighbours.Clear();
        musicStream = null;
        coastDistance = new float[0, 0];
        hasCoast = false;
        firstAmbienceUpdate = true;
        musicActive = false;
        musicGain = 0f;
        musicGapRemaining = 0;
        footstepNext = 0;
        eventNext = 0;
        uiNext = 0;
        now = 0;
        audioPanelOpen = false;
        anyAudioLoaded = false;
        hud = null;
        map = null;
        world = null;
        clock = null;
        player = null;
    }

    private static void RemoveAndFree(Node? node)
    {
        if (node is null || !GodotObject.IsInstanceValid(node)) return;
        node.GetParent()?.RemoveChild(node);
        node.QueueFree();
    }

    private static void EnsureBuses()
    {
        foreach (var bus in new[] { MusicBus, AmbienceBus, SfxBus })
        {
            if (AudioServer.GetBusIndex(bus) >= 0) continue;
            AudioServer.AddBus();
            var index = AudioServer.GetBusCount() - 1;
            AudioServer.SetBusName(index, bus);
            AudioServer.SetBusSend(index, "Master");
        }
    }

    private static void SetBusLinear(string bus, float linear)
    {
        var index = AudioServer.GetBusIndex(bus);
        if (index >= 0) AudioServer.SetBusVolumeDb(index, ToDb(linear));
    }

    private static float ToDb(float linear) => linear <= 0.0001f ? SilentDb : Mathf.LinearToDb(linear);

    // ---- Persisted mixer -----------------------------------------------------

    private static string MixerPath()
    {
        var args = OS.GetCmdlineUserArgs();
        return args.Contains("--check-bindings") || args.Contains("--check-audio")
            ? $"user://test-audio-{OS.GetProcessId()}.cfg" : "user://audio.cfg";
    }

    private void LoadMix()
    {
        mixerLoaded = true;
        masterVolume = DefaultMasterPercent;
        musicVolume = DefaultMusicPercent;
        ambienceVolume = DefaultAmbiencePercent;
        sfxVolume = DefaultSfxPercent;
        var config = new ConfigFile();
        if (config.Load(MixerPath()) != Error.Ok) return;
        masterVolume = ReadPercent(config, "master", DefaultMasterPercent);
        musicVolume = ReadPercent(config, "music", DefaultMusicPercent);
        ambienceVolume = ReadPercent(config, "ambience", DefaultAmbiencePercent);
        sfxVolume = ReadPercent(config, "sfx", DefaultSfxPercent);
    }

    private static int ReadPercent(ConfigFile config, string key, int fallback)
    {
        if (!config.HasSectionKey(MixSection, key)) return fallback;
        var raw = config.GetValue(MixSection, key, fallback);
        if (raw.VariantType is not (Variant.Type.Int or Variant.Type.Float)) return fallback;
        var value = raw.AsDouble();
        return double.IsFinite(value) ? Math.Clamp((int)Math.Round(value), 0, 100) : fallback;
    }

    private void SaveMix()
    {
        if (!mixerLoaded) return;
        var config = new ConfigFile();
        config.SetValue(MixSection, "master", masterVolume);
        config.SetValue(MixSection, "music", musicVolume);
        config.SetValue(MixSection, "ambience", ambienceVolume);
        config.SetValue(MixSection, "sfx", sfxVolume);
        var error = config.Save(MixerPath());
        if (error != Error.Ok) GD.PushWarning($"Sound settings changed for this session but could not be saved ({error}).");
    }

    private void ApplyBusMix()
    {
        SetBusLinear("Master", masterVolume / 100f);
        SetBusLinear(MusicBus, musicVolume / 100f);
        SetBusLinear(AmbienceBus, ambienceVolume / 100f);
        SetBusLinear(SfxBus, sfxVolume / 100f);
    }

    // ---- Assets --------------------------------------------------------------

    private static AudioStream? LoadWav(string relativePath)
    {
        var path = $"res://assets/original/audio/{relativePath}.wav";
        return ResourceLoader.Exists(path) ? GD.Load<AudioStream>(path) : null;
    }

    private static AudioStream LoopStream(AudioStream stream)
    {
        if (stream is AudioStreamWav wav)
        {
            wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
            wav.LoopBegin = 0;
            var frames = (int)Math.Round(wav.GetLength() * wav.MixRate);
            if (frames > 0) wav.LoopEnd = frames - 1;
        }
        return stream;
    }

    private static AudioStream PlayOnce(AudioStream stream)
    {
        // The WAV files carry smpl loop markers, so Godot's importer loops the
        // music by default. Clear that so the track can end into its silence.
        if (stream is AudioStreamWav wav) wav.LoopMode = AudioStreamWav.LoopModeEnum.Disabled;
        return stream;
    }

    private void LoadStreams()
    {
        anyAudioLoaded = false;
        musicStream = LoadWav("music/salt_on_the_windowsill") is { } track ? PlayOnce(track) : null;
        if (musicStream is not null) anyAudioLoaded = true;

        foreach (var stem in UiStems)
            if (LoadWav($"ui/{stem}") is { } stream)
            {
                uiStreams[stem] = stream;
                anyAudioLoaded = true;
            }

        foreach (var stem in ActionStems)
            if (LoadWav($"interactions/{stem}") is { } stream)
            {
                actionStreams[stem] = stream;
                anyAudioLoaded = true;
            }

        foreach (var material in FootstepMaterials)
        {
            List<AudioStream> clips = [];
            foreach (var variant in FootstepVariants)
                if (LoadWav($"footsteps/{material}_{variant}") is { } clip) clips.Add(clip);
            if (clips.Count == 0) continue;
            footstepStreams[material] = clips.ToArray();
            anyAudioLoaded = true;
        }

        foreach (var (kind, nodeName, file, baseDb) in AmbienceDefinitions)
            if (LoadWav(file) is { } stream)
            {
                ambienceSources.Add((kind, nodeName, baseDb, LoopStream(stream)));
                anyAudioLoaded = true;
            }
    }

    private void BuildAudioNodes()
    {
        if (musicStream is not null)
        {
            musicPlayer = new AudioStreamPlayer
            {
                Name = "Music", Bus = MusicBus, Stream = musicStream, VolumeDb = SilentDb
            };
            AddChild(musicPlayer);
            musicPlayer.Finished += OnMusicFinished;
        }

        foreach (var (kind, nodeName, baseDb, stream) in ambienceSources)
        {
            var layerPlayer = new AudioStreamPlayer
            {
                Name = nodeName, Bus = AmbienceBus, Stream = stream, VolumeDb = SilentDb
            };
            AddChild(layerPlayer);
            ambienceLayers.Add(new AmbienceLayer(kind, layerPlayer, baseDb));
        }

        for (var i = 0; i < FootstepVoices; i++) footstepPool.Add(CreateSpatialVoice($"FootstepVoice{i + 1}"));
        for (var i = 0; i < EventVoices; i++) eventPool.Add(CreateSpatialVoice($"EventVoice{i + 1}"));
        for (var i = 0; i < UiVoices; i++)
        {
            var voice = new AudioStreamPlayer { Name = $"UiVoice{i + 1}", Bus = SfxBus, VolumeDb = SilentDb };
            AddChild(voice);
            uiPool.Add(voice);
        }
    }

    private AudioStreamPlayer2D CreateSpatialVoice(string name)
    {
        // Panning comes from AudioStreamPlayer2D; distance gain is applied by hand
        // below so on-screen sounds stay full and clear, then fade predictably.
        var voice = new AudioStreamPlayer2D
        {
            Name = name, Bus = SfxBus, MaxDistance = 100_000f, Attenuation = 1f,
            PanningStrength = 1f, VolumeDb = SilentDb
        };
        AddChild(voice);
        return voice;
    }

    // ---- Music ---------------------------------------------------------------

    private void StartMusic()
    {
        musicActive = false;
        musicGain = 0f;
        musicGapRemaining = 0;
        if (musicPlayer is null || musicStream is null) return;
        musicPlayer.Stop();
        musicPlayer.VolumeDb = SilentDb;
        musicPlayer.Play();
        musicActive = true;
    }

    private void OnMusicFinished()
    {
        if (!started) return;
        musicActive = false;
        musicGain = 0f;
        musicGapRemaining = MusicSilenceSeconds;
        if (musicPlayer is not null && GodotObject.IsInstanceValid(musicPlayer)) musicPlayer.VolumeDb = SilentDb;
    }

    private void AdvanceMusic(double dt)
    {
        if (musicPlayer is null) return;
        if (musicActive)
        {
            musicGain = Mathf.MoveToward(musicGain, 1f, (float)(dt / MusicFadeInSeconds));
            musicPlayer.VolumeDb = MusicBaseDb + ToDb(musicGain);
            return;
        }
        musicGapRemaining -= dt;
        if (musicGapRemaining > 0) return;
        musicGapRemaining = 0;
        musicGain = 0f;
        musicActive = true;
        musicPlayer.VolumeDb = SilentDb;
        musicPlayer.Play();
    }

    // ---- Ambience zones ------------------------------------------------------

    private void BuildCoastDistance()
    {
        var width = map!.Width;
        var height = map.Height;
        var distance = new int[width, height];
        var queue = new Queue<GridPosition>();
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            var ground = map.Layout.Ground[y][x];
            if (ground is 'S' or 'W')
            {
                distance[x, y] = 0;
                queue.Enqueue(new GridPosition(x, y));
            }
            else distance[x, y] = -1;
        }

        hasCoast = queue.Count > 0;
        if (hasCoast)
        {
            while (queue.Count > 0)
            {
                var tile = queue.Dequeue();
                var next = distance[tile.X, tile.Y] + 1;
                foreach (var (dx, dy) in NeighbourSteps)
                {
                    var x = tile.X + dx;
                    var y = tile.Y + dy;
                    if (x < 0 || y < 0 || x >= width || y >= height || distance[x, y] >= 0) continue;
                    distance[x, y] = next;
                    queue.Enqueue(new GridPosition(x, y));
                }
            }
        }

        coastDistance = new float[width, height];
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
            coastDistance[x, y] = hasCoast && distance[x, y] >= 0 ? distance[x, y] : 9999f;
    }

    private float SampleCoastDistance(float tileX, float tileY)
    {
        if (map is null || coastDistance.Length == 0) return 9999f;
        var x = Mathf.Clamp(tileX - 0.5f, 0f, map.Width - 1f);
        var y = Mathf.Clamp(tileY - 0.5f, 0f, map.Height - 1f);
        var x0 = (int)MathF.Floor(x);
        var y0 = (int)MathF.Floor(y);
        var x1 = Math.Min(x0 + 1, map.Width - 1);
        var y1 = Math.Min(y0 + 1, map.Height - 1);
        var tx = x - x0;
        var ty = y - y0;
        var top = Mathf.Lerp(coastDistance[x0, y0], coastDistance[x1, y0], tx);
        var bottom = Mathf.Lerp(coastDistance[x0, y1], coastDistance[x1, y1], tx);
        return Mathf.Lerp(top, bottom, ty);
    }

    private static float Smooth01(float value)
    {
        var t = Mathf.Clamp(value, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    private static float Daylight(int minuteOfDay)
    {
        const int dawn = 5 * 60;
        const int dayStart = 7 * 60;
        const int dayEnd = 18 * 60;
        const int duskEnd = 20 * 60;
        if (minuteOfDay <= dawn || minuteOfDay >= duskEnd) return 0f;
        if (minuteOfDay < dayStart) return Smooth01((minuteOfDay - dawn) / (float)(dayStart - dawn));
        if (minuteOfDay <= dayEnd) return 1f;
        return 1f - Smooth01((minuteOfDay - dayEnd) / (float)(duskEnd - dayEnd));
    }

    private (float Coastal, float Indoor, float GardenDay, float GardenNight) AmbienceTargets()
    {
        // Ambience belongs to the listener's feet, not the camera. Cameras clamp
        // at the map edges, which can leave their centre outside the first cottage
        // or back up the road while the player stands on the sand.
        if (player is null) return (0f, 0f, 1f, 0f);
        var body = player.Body;
        if (IsIndoors(body.Tile)) return (0f, 1f, 0f, 0f);

        var coastTiles = SampleCoastDistance((float)body.X, (float)body.Y);
        var coastal = 1f - Smooth01((coastTiles - CoastFullDistance) / (CoastGoneDistance - CoastFullDistance));
        var daylight = clock is null ? 1f : Daylight(clock.Current.MinuteOfDay);
        var garden = 1f - coastal;
        return (coastal, 0f, garden * daylight, garden * (1f - daylight));
    }

    private void AdvanceAmbience(double dt)
    {
        var targets = AmbienceTargets();
        var snap = firstAmbienceUpdate;
        var step = (float)(dt / AmbienceFadeSeconds);
        foreach (var layer in ambienceLayers)
        {
            layer.Target = layer.Kind switch
            {
                AmbienceKind.Coastal => targets.Coastal,
                AmbienceKind.Indoor => targets.Indoor,
                AmbienceKind.GardenDay => targets.GardenDay,
                _ => targets.GardenNight,
            };
            layer.Gain = snap ? layer.Target : Mathf.MoveToward(layer.Gain, layer.Target, step);
            if (layer.Gain > 0.0005f)
            {
                if (!layer.Player.Playing)
                {
                    layer.Player.VolumeDb = SilentDb;
                    layer.Player.Play();
                }
                layer.Player.VolumeDb = layer.BaseDb + ToDb(layer.Gain);
            }
            else
            {
                layer.Gain = 0f;
                layer.Player.VolumeDb = SilentDb;
                if (layer.Player.Playing) layer.Player.Stop();
            }
        }
        firstAmbienceUpdate = false;
    }

    private bool IsIndoors(GridPosition tile)
    {
        if (map is null) return false;
        foreach (var house in map.Houses)
            if (house.Contains(tile)) return true;
        return false;
    }

    // ---- Footsteps and door transitions --------------------------------------

    private void BuildWalkers()
    {
        walkers.Clear();
        if (player is not null) walkers.Add(NewWalkerState(player, true));
        foreach (var neighbour in neighbours) walkers.Add(NewWalkerState(neighbour, false));
    }

    private WalkerState NewWalkerState(Person person, bool isPlayer)
    {
        var body = person.Body;
        return new WalkerState
        {
            Person = person, IsPlayer = isPlayer, LastDistance = body.DistanceTravelled,
            Indoors = IsIndoors(body.Tile), LastStepAt = double.NegativeInfinity, LastDoorAt = double.NegativeInfinity
        };
    }

    private void AdvanceWalkerSounds(Vector2 cameraCentre)
    {
        foreach (var state in walkers)
        {
            var body = state.Person.Body;
            var moved = body.DistanceTravelled - state.LastDistance;
            state.LastDistance = body.DistanceTravelled;
            if (moved < 0)
            {
                moved = 0;
                state.Progress = 0;
                state.Moving = false;
            }

            var source = TileCentre(body);
            if (moved > 1e-7)
            {
                if (!state.Moving) state.Progress = StepLength * FirstStepFraction;
                state.Moving = true;
                state.Progress += moved;
                if (state.Progress >= StepLength)
                {
                    while (state.Progress >= StepLength) state.Progress -= StepLength;
                    // At 4x/8x a neighbour covers several tiles per frame. Cap the
                    // cadence at their normal walking speed instead of buzzing.
                    var cadence = StepLength / Math.Max(0.1, body.Speed);
                    if (now - state.LastStepAt >= cadence - 0.001) PlayFootstep(state, source, cameraCentre);
                }
            }
            else
            {
                state.Moving = false;
                state.Progress = 0;
            }

            var indoors = IsIndoors(body.Tile);
            if (indoors != state.Indoors)
            {
                if (now - state.LastDoorAt >= DoorCueSpacing)
                {
                    PlayDoor(source, indoors, cameraCentre);
                    state.LastDoorAt = now;
                }
                state.Indoors = indoors;
            }
        }
    }

    private void PlayFootstep(WalkerState state, Vector2 source, Vector2 listener)
    {
        if (footstepPool.Count == 0) return;
        var material = FootstepMaterialAt(state.Person.Body.Tile);
        if (!footstepStreams.TryGetValue(material, out var clips) || clips.Length == 0) return;
        var gain = SpatialGain(source, listener);
        if (gain <= SilentGain) return;

        var voice = NextSpatialVoice(footstepPool, ref footstepNext);
        voice.Stop();
        voice.Stream = PickFootstep(material, clips);
        voice.Position = source;
        voice.PitchScale = random.RandfRange(0.94f, 1.06f);
        voice.VolumeDb = FootstepBaseDb + (state.IsPlayer ? 0f : NpcFootstepTrimDb) + ToDb(gain);
        voice.Play();
        state.LastStepAt = now;
    }

    private AudioStream PickFootstep(string material, AudioStream[] clips)
    {
        var index = random.RandiRange(0, clips.Length - 1);
        if (clips.Length > 1 && lastFootstep.TryGetValue(material, out var last) && index == last)
            index = (index + 1) % clips.Length;
        lastFootstep[material] = index;
        return clips[index];
    }

    private string FootstepMaterialAt(GridPosition tile)
    {
        if (IsIndoors(tile)) return "wood";
        if (map is null || tile.X < 0 || tile.Y < 0 || tile.X >= map.Width || tile.Y >= map.Height) return "grass";
        return map.Layout.Ground[tile.Y][tile.X] switch
        {
            'G' => "grass",
            'P' => "path",
            'R' => "road",
            'S' or 'W' => "sand",
            'D' => "wood",
            _ => "grass",
        };
    }

    private void PlayDoor(Vector2 source, bool entering, Vector2 listener)
    {
        var stem = entering ? "door_open" : "door_close";
        if (!actionStreams.TryGetValue(stem, out var stream)) return;
        PlaySpatialStream(stream, source, listener, DoorBaseDb, 1f);
    }

    // ---- Committed actions ---------------------------------------------------

    private void OnCommitted(Person actor, Command command, PhysicalItem? item)
    {
        if (!started) return;
        var stem = ActionStemFor(command, item);
        if (stem is null) return;
        if (!actionStreams.TryGetValue(stem, out var stream))
        {
            // A cup is still a portable item if only the generic take clip exists.
            var fallback = stem switch { "cup_take" => "item_take", "item_take" => "cup_take", _ => null };
            if (fallback is null || !actionStreams.TryGetValue(fallback, out stream)) return;
        }
        PlaySpatialStream(stream, TileCentre(actor.Body), listenerCentre, ActionBaseDb, 1f);
    }

    private static string? ActionStemFor(Command command, PhysicalItem? item)
    {
        switch (command.Verb)
        {
            case Verb.Take: return item?.Contents is not null ? "cup_take" : "item_take";
            case Verb.Place: return item?.Contents != null ? "cup_set_down" : "item_take";
            case Verb.Store: return item?.Contents != null ? "cup_store" : "item_take";
            case Verb.Open: return "cupboard_open";
            case Verb.Close: return "cupboard_close";
            case Verb.SwitchHand: return "hand_switch";
            case Verb.Fill: return "sink_fill";
            case Verb.Drink: return "drink";
            case Verb.Empty: return "sink_empty";
            case Verb.Pour:
                var amount = command.AmountMl;
                if (item?.Contents is { } vessel) amount = Math.Min(amount, vessel.VolumeMl);
                return amount <= 50 ? "cup_pour_small" : "cup_pour";
            case Verb.Eat: return "onigiri_bite";
            case Verb.Wear: return "hat_on";
            case Verb.Remove: return "hat_off";
            default: return null;
        }
    }

    private void PlaySpatialStream(AudioStream stream, Vector2 source, Vector2 listener, float baseDb, float pitch)
    {
        if (eventPool.Count == 0) return;
        var gain = SpatialGain(source, listener);
        if (gain <= SilentGain) return;
        var voice = NextSpatialVoice(eventPool, ref eventNext);
        voice.Stop();
        voice.Stream = stream;
        voice.Position = source;
        voice.PitchScale = pitch;
        voice.VolumeDb = baseDb + ToDb(gain);
        voice.Play();
    }

    private static float SpatialGain(Vector2 source, Vector2 listener)
    {
        var distance = source.DistanceTo(listener);
        if (distance <= NearDistance) return 1f;
        if (distance >= FarDistance) return 0f;
        var t = (distance - NearDistance) / (FarDistance - NearDistance);
        return MathF.Pow(1f - t, FalloffExponent);
    }

    private static Vector2 TileCentre(FreeWalker body) => new Vector2((float)body.X, (float)body.Y) * TileSize;

    private static AudioStreamPlayer2D NextSpatialVoice(List<AudioStreamPlayer2D> pool, ref int next)
    {
        for (var i = 0; i < pool.Count; i++)
        {
            var index = (next + i) % pool.Count;
            if (pool[index].Playing) continue;
            next = (index + 1) % pool.Count;
            return pool[index];
        }
        var chosen = pool[next];
        next = (next + 1) % pool.Count;
        return chosen;
    }

    private AudioStreamPlayer NextUiVoice()
    {
        for (var i = 0; i < uiPool.Count; i++)
        {
            var index = (uiNext + i) % uiPool.Count;
            if (uiPool[index].Playing) continue;
            uiNext = (index + 1) % uiPool.Count;
            return uiPool[index];
        }
        var chosen = uiPool[uiNext];
        uiNext = (uiNext + 1) % uiPool.Count;
        return chosen;
    }

    private static string? NormalizeUiStem(string name)
    {
        var stem = name.Trim().ToLowerInvariant();
        if (stem.EndsWith(".wav", StringComparison.Ordinal)) stem = stem[..^4];
        var separator = Math.Max(stem.LastIndexOf('/'), stem.LastIndexOf('\\'));
        if (separator >= 0) stem = stem[(separator + 1)..];
        return stem.Length == 0 ? null : stem;
    }

    // ---- HUD mixer -----------------------------------------------------------

    private void BuildHud(CanvasLayer target)
    {
        audioButton = new Button
        {
            Name = "AudioButton", Text = "Sound", Position = new Vector2(660, 16),
            CustomMinimumSize = new Vector2(76, 34), FocusMode = Control.FocusModeEnum.None,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand,
            TooltipText = "Music, ambience and sound effects", Visible = anyAudioLoaded
        };
        StyleHudButton(audioButton);
        audioButton.Pressed += OnAudioButtonPressed;
        target.AddChild(audioButton);

        audioPanel = new PanelContainer
        {
            Name = "AudioSettings", Visible = false, Position = new Vector2(436, 64),
            CustomMinimumSize = new Vector2(300, 0), MouseFilter = Control.MouseFilterEnum.Stop
        };
        audioPanel.AddThemeStyleboxOverride("panel",
            MakeBox(new Color("0f1c2cf7"), new Color("2c5964"), 10, 14f, 12f, 10));
        target.AddChild(audioPanel);

        var layout = new VBoxContainer { Name = "Mixer" };
        layout.AddThemeConstantOverride("separation", 8);
        audioPanel.AddChild(layout);

        var titleRow = new HBoxContainer();
        titleRow.AddThemeConstantOverride("separation", 8);
        var title = new Label
        {
            Text = "Sound", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, VerticalAlignment = VerticalAlignment.Center
        };
        title.AddThemeFontSizeOverride("font_size", 16);
        title.AddThemeColorOverride("font_color", new Color("ffdf99"));
        titleRow.AddChild(title);
        var done = new Button
        {
            Name = "AudioDoneButton", Text = "Done", CustomMinimumSize = new Vector2(54, 24),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, TooltipText = "Close sound settings"
        };
        StylePanelButton(done, true, 13);
        done.Pressed += OnAudioDonePressed;
        titleRow.AddChild(done);
        layout.AddChild(titleRow);

        masterSlider = MixerRow(layout, "Master", "MasterSlider", out masterValue);
        masterSlider.ValueChanged += value => SetMixerValue(MixerChannel.Master, (int)Math.Round(value));
        masterSlider.DragStarted += OnMixerDragStarted;
        musicSlider = MixerRow(layout, "Music", "MusicSlider", out musicValue);
        musicSlider.ValueChanged += value => SetMixerValue(MixerChannel.Music, (int)Math.Round(value));
        musicSlider.DragStarted += OnMixerDragStarted;
        ambienceSlider = MixerRow(layout, "Ambience", "AmbienceSlider", out ambienceValue);
        ambienceSlider.ValueChanged += value => SetMixerValue(MixerChannel.Ambience, (int)Math.Round(value));
        ambienceSlider.DragStarted += OnMixerDragStarted;
        sfxSlider = MixerRow(layout, "Effects", "SfxSlider", out sfxValue);
        sfxSlider.ValueChanged += value => SetMixerValue(MixerChannel.Sfx, (int)Math.Round(value));
        sfxSlider.DragStarted += OnMixerDragStarted;

        var footer = new HBoxContainer();
        footer.AddThemeConstantOverride("separation", 8);
        var reset = new Button
        {
            Name = "AudioResetButton", Text = "Reset defaults", CustomMinimumSize = new Vector2(128, 26),
            TooltipText = "Restore the balanced default volumes"
        };
        StylePanelButton(reset, false, 13);
        reset.Pressed += ResetMixer;
        footer.AddChild(reset);
        var saved = new Label
        {
            Text = "Saved automatically", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center
        };
        saved.AddThemeFontSizeOverride("font_size", 11);
        saved.AddThemeColorOverride("font_color", new Color("8ea5b3"));
        footer.AddChild(saved);
        layout.AddChild(footer);

        SyncMixerSliders();
        RefreshMixerLabels();
        audioPanel.ResetSize();
        actionMenu = target.FindChild("ActionMenu", true, false) as Control;
    }

    private static HSlider MixerRow(VBoxContainer layout, string labelText, string sliderName, out Label valueLabel)
    {
        var row = new HBoxContainer { Name = labelText + "Row" };
        row.AddThemeConstantOverride("separation", 8);
        var label = new Label
        {
            Text = labelText, CustomMinimumSize = new Vector2(68, 0), VerticalAlignment = VerticalAlignment.Center
        };
        label.AddThemeFontSizeOverride("font_size", 14);
        label.AddThemeColorOverride("font_color", new Color("e4f2ed"));
        row.AddChild(label);

        var slider = new HSlider
        {
            Name = sliderName, MinValue = 0, MaxValue = 100, Step = 1, Value = 0,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            CustomMinimumSize = new Vector2(136, 20), FocusMode = Control.FocusModeEnum.None,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand, TooltipText = $"{labelText} volume"
        };
        row.AddChild(slider);

        valueLabel = new Label
        {
            Name = sliderName.Replace("Slider", "Value", StringComparison.Ordinal),
            Text = "0%", CustomMinimumSize = new Vector2(38, 0), HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center
        };
        valueLabel.AddThemeFontSizeOverride("font_size", 13);
        valueLabel.AddThemeColorOverride("font_color", new Color("a9d8ce"));
        row.AddChild(valueLabel);
        layout.AddChild(row);
        return slider;
    }

    private static StyleBoxFlat MakeBox(Color background, Color border, int radius, float horizontal, float vertical, int shadowSize = 0)
    {
        var box = new StyleBoxFlat
        {
            BgColor = background, BorderColor = border,
            ContentMarginLeft = horizontal, ContentMarginRight = horizontal,
            ContentMarginTop = vertical, ContentMarginBottom = vertical
        };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(radius);
        if (shadowSize > 0)
        {
            box.ShadowSize = shadowSize;
            box.ShadowColor = new Color(0f, 0f, 0f, 0.38f);
            box.ShadowOffset = new Vector2(0f, 4f);
        }
        return box;
    }

    private static void StyleHudButton(Button button)
    {
        button.AddThemeStyleboxOverride("normal", MakeBox(new Color("132835ee"), new Color("729b90"), 8, 12f, 6f));
        button.AddThemeStyleboxOverride("hover", MakeBox(new Color("1c3b48f5"), new Color("a9d8ce"), 8, 12f, 6f));
        button.AddThemeStyleboxOverride("pressed", MakeBox(new Color("0d1e2bee"), new Color("ffdf99"), 8, 12f, 6f));
        button.AddThemeStyleboxOverride("focus", MakeBox(new Color("132835ee"), new Color("729b90"), 8, 12f, 6f));
        button.AddThemeColorOverride("font_color", new Color("ffdf99"));
        button.AddThemeColorOverride("font_hover_color", new Color("fff4cc"));
        button.AddThemeColorOverride("font_pressed_color", new Color("ffdf99"));
        button.AddThemeFontSizeOverride("font_size", 14);
    }

    private static void StylePanelButton(Button button, bool primary, int fontSize)
    {
        button.FocusMode = Control.FocusModeEnum.None;
        button.MouseFilter = Control.MouseFilterEnum.Stop;
        button.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
        var normal = primary ? new Color("54c7bb") : new Color("192c40");
        var hover = primary ? new Color("6ed9ce") : new Color("224158");
        var pressed = primary ? new Color("3faea4") : new Color("132334");
        var normalBorder = primary ? new Color("7ee2d8") : new Color("36566a");
        var hoverBorder = primary ? new Color("a0f0e8") : new Color("6fd6ce");
        var pressedBorder = primary ? new Color("5ec6bd") : new Color("4bb8b1");
        var text = primary ? new Color("0b1b29") : new Color("f4e8d2");
        var horizontal = primary ? 12f : 10f;
        button.AddThemeStyleboxOverride("normal", MakeBox(normal, normalBorder, 7, horizontal, 4f));
        button.AddThemeStyleboxOverride("hover", MakeBox(hover, hoverBorder, 7, horizontal, 4f));
        button.AddThemeStyleboxOverride("pressed", MakeBox(pressed, pressedBorder, 7, horizontal, 4f));
        button.AddThemeStyleboxOverride("focus", MakeBox(normal, normalBorder, 7, horizontal, 4f));
        button.AddThemeColorOverride("font_color", text);
        button.AddThemeColorOverride("font_hover_color", text);
        button.AddThemeColorOverride("font_pressed_color", text);
        button.AddThemeColorOverride("font_hover_pressed_color", text);
        button.AddThemeColorOverride("font_focus_color", text);
        button.AddThemeFontSizeOverride("font_size", fontSize);
    }

    private void OnAudioButtonPressed() => SetAudioPanelOpen(!audioPanelOpen, true);

    private void OnAudioDonePressed() => SetAudioPanelOpen(false, true);

    private void OnMixerDragStarted() => Cue("focus");

    private void SetAudioPanelOpen(bool open, bool withCue)
    {
        if (open && !anyAudioLoaded) return;
        if (audioPanelOpen == open) return;
        audioPanelOpen = open;
        if (audioPanel is not null)
            audioPanel.Visible = open && audioButton is not null && audioButton.Visible;
        if (withCue) Cue(open ? "select" : "back");
    }

    private void SetMixerValue(MixerChannel channel, int percent)
    {
        if (syncingMixer) return;
        percent = Math.Clamp(percent, 0, 100);
        switch (channel)
        {
            case MixerChannel.Master: masterVolume = percent; break;
            case MixerChannel.Music: musicVolume = percent; break;
            case MixerChannel.Ambience: ambienceVolume = percent; break;
            default: sfxVolume = percent; break;
        }
        ApplyBusMix();
        RefreshMixerLabels();
        SaveMix();
    }

    private void ResetMixer()
    {
        if (syncingMixer) return;
        syncingMixer = true;
        masterVolume = DefaultMasterPercent;
        musicVolume = DefaultMusicPercent;
        ambienceVolume = DefaultAmbiencePercent;
        sfxVolume = DefaultSfxPercent;
        SyncMixerSliders();
        syncingMixer = false;
        ApplyBusMix();
        RefreshMixerLabels();
        SaveMix();
        Cue("confirm");
    }

    private void SyncMixerSliders()
    {
        masterSlider?.SetValueNoSignal(masterVolume);
        musicSlider?.SetValueNoSignal(musicVolume);
        ambienceSlider?.SetValueNoSignal(ambienceVolume);
        sfxSlider?.SetValueNoSignal(sfxVolume);
    }

    private void RefreshMixerLabels()
    {
        if (masterValue is not null) masterValue.Text = $"{masterVolume}%";
        if (musicValue is not null) musicValue.Text = $"{musicVolume}%";
        if (ambienceValue is not null) ambienceValue.Text = $"{ambienceVolume}%";
        if (sfxValue is not null) sfxValue.Text = $"{sfxVolume}%";
    }

    private void UpdateHudVisibility(bool modal)
    {
        if (actionMenu is null && hud is not null)
            actionMenu = hud.FindChild("ActionMenu", true, false) as Control;
        var actionMenuOpen = actionMenu is not null && actionMenu.IsVisibleInTree();
        var available = anyAudioLoaded && !modal && !actionMenuOpen;
        if (!available && audioPanelOpen) SetAudioPanelOpen(false, false);
        if (audioButton is not null) audioButton.Visible = available;
        if (audioPanel is not null) audioPanel.Visible = available && audioPanelOpen;
    }

    private sealed class AmbienceLayer(AmbienceKind kind, AudioStreamPlayer layerPlayer, float baseDb)
    {
        public AmbienceKind Kind { get; } = kind;
        public AudioStreamPlayer Player { get; } = layerPlayer;
        public float BaseDb { get; } = baseDb;
        public float Gain { get; set; }
        public float Target { get; set; }
    }

    private sealed class WalkerState
    {
        public Person Person { get; init; } = null!;
        public bool IsPlayer { get; init; }
        public double LastDistance { get; set; }
        public double Progress { get; set; }
        public bool Moving { get; set; }
        public bool Indoors { get; set; }
        public double LastStepAt { get; set; }
        public double LastDoorAt { get; set; }
    }
}
