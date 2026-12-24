using static Qhlc.Game.FxCatalog;
using Godot;
using Qhlc.Combat.Public;
using Qhlc.Core.Nts;

namespace Qhlc.Game;

/// <summary>战场特效节点。持有纹理和音效缓存，逐帧推进当前技能及其临时图层。</summary>
public partial class BattleFxPlayer : Node2D
{
    internal const int Ice = 10012, Wall = 10018, Vines = 10023, Boundary = 10007;
    internal const int Whirlwind = 10017, GoldShield = 10501;
    internal Material LightMaterial => _additive.Material;
    internal float ActorScale => 1f;
    private sealed record Strip(Texture2D Texture, bool Solid, int DetectedFrames);

    private sealed record Particle(int Sprite, Vector2 Anchor, Strip Strip, Vector2 From, Vector2 To, double Start,
        double Life, int Frames, int First, int Last, int Mode, float Opacity,
        double Cycle, double FadeIn, Vector2 SizeScale, double FadeOut);

    private readonly IReadOnlyDictionary<int, FxCatalog.Program> _programs;
    private readonly List<NtsArchive> _archives = new();
    private readonly HashSet<int> _autoFrames = new();
    private readonly Dictionary<int, Strip> _textures = new();
    private readonly Dictionary<int, AtlasTexture> _statusFrames = new();
    private readonly Dictionary<int, Spawn> _statusStrips = new();
    private readonly Node2D _additive = new() { Name = "AdditiveSprites" };
    private Sprite2D? _landingShadow;
    private readonly Dictionary<string, Texture2D> _namedTextures = new();

    internal Texture2D? NamedTexture(string name)
    {
        if (_namedTextures.TryGetValue(name, out var texture)) return texture;
        foreach (var archive in _archives)
        {
            if (!archive.TryReadEntry(name, out var bytes)) continue;
            var raster = NtsBmp.Decode(bytes, NtsBmpKey.PureGreen);
            using var image = Image.CreateFromData(raster.Width, raster.Height, false, Image.Format.Rgba8, raster.Rgba);
            return _namedTextures[name] = ImageTexture.CreateFromImage(image);
        }
        GD.PushWarning($"Missing battle texture: {name}");
        return null;
    }

    internal Sprite2D? LandingShadow(Vector2 anchor)
    {
        if (_landingShadow == null && NamedTexture("Shadow2.bmp") is { } texture)
        {
            _landingShadow = new Sprite2D { Name = "ThroughShadow", Texture = texture, ZIndex = -2, Visible = false };
            AddChild(_landingShadow);
        }
        if (_landingShadow != null)
        {
            _landingShadow.Scale = Vector2.One / ActorScale;
            _landingShadow.Position = anchor + Vector2.Down * (35 - _landingShadow.Texture.GetHeight() * 0.5f) / ActorScale;
        }
        return _landingShadow;
    }
    // 待播放或播放中的临时图层，常驻状态另由人物节点管理。
    private readonly List<Particle> _particles = new();
    private readonly SkillPlaybackFactory _factory;
    internal BattleAudio Audio { get; }
    // 当前指令的播放对象；全部图层结束后释放，不能跨施法复用。
    private SkillPlayback? _active;
#if DEBUG
    internal string ActivePlayback { get; private set; } = "none";
    internal string ResolvedPlayback => _active?.GetType().Name ?? "none";
    internal string ActiveBehavior => _active is StripPlayback ? nameof(StripPlayback) : ResolvedPlayback;
    internal string ActiveStyle { get; private set; } = "";
#endif
    private double _clock;

    internal BattleFxPlayer(string assetsRoot)
    {
        Name = "BattleFxPlayer";
        ZIndex = 1;
        TextureFilter = TextureFilterEnum.Nearest;
        _factory = new SkillPlaybackFactory(assetsRoot);
        Audio = new BattleAudio(this, assetsRoot);
        _additive.Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
        _additive.Draw += () => DrawParticles(_additive, false);
        AddChild(_additive);
        _programs = new FxCatalog(assetsRoot).Programs;
        var pic = NtsPaths.PicDirectory(assetsRoot);
        if (Directory.Exists(pic))
            foreach (var path in Directory.EnumerateFiles(pic, "Images*.BMg", new EnumerationOptions { MatchCasing = MatchCasing.CaseInsensitive }).Order(StringComparer.OrdinalIgnoreCase))
            {
                try { _archives.Add(NtsArchive.Open(path, directoryOnly: true)); }
                catch (InvalidDataException ex) { GD.PushWarning(ex.Message); }
            }
        foreach (var spawn in _programs.Values.SelectMany(program => program.Spawns))
            if (spawn.Frames == 0) _autoFrames.Add(spawn.Sprite);
        RegisterStatus(11014, Ice);
        RegisterStatus(BattleStatus.IceWallSkill, Wall);
        RegisterStatus(10004, Vines);
        RegisterStatus(BattleStatus.BoundarySkill, Boundary);
        RegisterStatus(BattleStatus.GoldShieldSkill, GoldShield);
        RegisterStatus(13002, Whirlwind);
        LoadSprites(_statusStrips.Values);
    }

    // Transient hits can use the same bitmap with a different offset or frame range.
    /// <summary>单独记录常驻状态的图条范围，避免与同图的瞬时命中特效混用。</summary>
    private void RegisterStatus(int skill, int sprite)
    {
        if (!_programs.TryGetValue(skill, out var program)) return;
        var stage = program.Spawns.FirstOrDefault(s => s.Sprite == sprite && s.Frames > 0);
        if (stage != null) _statusStrips.Add(sprite, sprite == GoldShield ? Skill10031.Landed(stage) : stage);
    }

    /// <summary>动作或临时图层仍在播放时，控制器延后归位。</summary>
    public bool IsPlaying() => _particles.Count != 0 || _active != null;
    internal string LastSource { get; set; } = "none";
    internal int LastVisualId { get; private set; }
    internal IEnumerable<FxCatalog.Spawn> StagesFor(int visualId) =>
        _programs.TryGetValue(visualId, out var program) ? program.Spawns : Array.Empty<FxCatalog.Spawn>();

    // Snapshot before the next process tick, so a headless replay can inspect the
    // same queue the renderer consumes without keeping a history during gameplay.
    internal readonly record struct PlaybackEvent(int Sprite, Vector2 Anchor, Vector2 From, Vector2 To,
        double Start, double End, int First, int Last, int Frames, int Mode, int IntervalMs);

    /// <summary>回放测试读取当前队列，时间以采样瞬间为零点。</summary>
    internal PlaybackEvent[] Snapshot() => _particles.Select(p => new PlaybackEvent(p.Sprite, p.Anchor,
        p.From, p.To, p.Start - _clock, p.Start - _clock + p.Life, p.First + 1, p.Last + 1, p.Frames, p.Mode,
        (int)Math.Round(1000 * p.Cycle / (Math.Abs(p.Last - p.First) + 1)))).ToArray();

    internal double? FirstFlightStart() => _particles.Where(p => p.Mode is 3 or 4 && p.From != p.To)
        .Min(p => (double?)(p.Start - _clock));

    /// <summary>仅在结算完成后派发反应。普攻也走这里，不另开施法或清空正在播放的音效。</summary>
    internal void PresentResults(IReadOnlyList<BattleHit> hits, IReadOnlyDictionary<int, BattleActorView> actors)
    {
        _active?.ResolveHits(hits, actors);
        var reflected = false;
        foreach (var hit in hits)
        {
            if (hit.MirrorOwnerId is not int uid || !actors.TryGetValue(uid, out var owner)) continue;
            // 0x6c6d34/0x6c6d9b：受击时防守者的镜面固定在第 5 帧，保留 300 毫秒。
            reflected = true;
            if (StagesFor(10015).FirstOrDefault(s => s.Sprite == 10142) is not { } strip) continue;
            var mirror = MirrorPlayback.Face(strip, owner.Team);
            if (LoadSprites([mirror])) AddParticle(mirror with { First = 5, Last = 5, Interval = 300 }, owner.Position, 0);
        }
        if (reflected)
        {
            if (_active == null) Audio.Reset();
            Audio.Reflect(_active?.HitAt ?? 0, !hits.Any(h => h.Kind == HitKind.Damage));
        }
    }

    /// <summary>以表现编号加载图层，连接命中回调并同步音效，返回命中延迟秒数。</summary>
    internal double Play(BattleSkill skill, Vector2 caster, IReadOnlyList<Vector2> targets, int team, bool contact, double strikeSeconds,
        Action? onImpact = null, Vector2? home = null, int targetRow = 0, IReadOnlyList<BattleActorView>? views = null,
        BattleActorView? actor = null)
    {
        if (IsPlaying()) throw new InvalidOperationException("Previous skill is still playing");
        LastVisualId = skill.PresentationId;
        _programs.TryGetValue(skill.PresentationId, out var program);
        if (targets.Count == 0 || program == null || !LoadSprites(program.Spawns))
        {
            LastSource = targets.Count == 0 ? "no-target" : program == null ? "unresolved" : "missing-strip";
            if (targets.Count > 0) GD.PushWarning($"Skill {LastVisualId}: {LastSource}; playing actor animation only");
            program = new FxCatalog.Program("actor-only", []);
        }
        else LastSource = program.Estimated ? "estimated" : program.Source;
        var context = new SkillContext(this, program, skill, caster, home ?? caster, targets, team, targetRow,
            contact, strikeSeconds, views ?? [], actor);
        var entry = _factory.Create(context);
        _active = entry is RandomSkillPlayback random ? random.Resolve(_factory)
            : skill.PresentationId != skill.Row.Id ? _factory.CreateSkill(context, skill.PresentationId) : entry;
#if DEBUG
        ActivePlayback = entry.GetType().Name;
        ActiveStyle = program.Style;
#endif
        _active.Impact += onImpact;
        var hit = _active.Start();
        if (targets.Count == 0) Audio.Reset();
        else Audio.Begin(LastVisualId, hit, _active);
        return hit;
    }

    internal double ScheduleStrips(FxCatalog.Program program, BattleSkill skill, Vector2 caster,
        IReadOnlyList<Vector2> targets, int team, bool contact, double strikeSeconds)
    {
        if (program.Style == "actor-only") return strikeSeconds;
        if (program.Style == "volley") return PlayVolleys(program.Spawns, caster, targets[0], team);
        if (program.Style == "bolt")
        {
            var bolt = program.Spawns.Single(s => s.Sprite == (team == 0 ? 10072 : 10073));
            var spark = program.Spawns.Single(s => s.Sprite == 10000);
            var landing = targets.Max(t => FlightTime(caster, t, bolt.PixelsPerMs));
            foreach (var target in targets)
            {
                var travel = FlightTime(caster, target, bolt.PixelsPerMs);
                AddParticle(bolt, target, landing - travel, caster, travel);
                AddParticle(spark, target, landing);
            }
            return landing;
        }
        if (program.Style == "wheel") return PlayFireWheel(program.Spawns, caster, targets[0], team);
        if (program.Style == "cast-burst")
        {
            var release = program.ImpactMs!.Value / 1000.0;
            foreach (var stage in program.Spawns)
            {
                if (stage.Sprite is 10070 or 10077 or 10078 or 10080) AddParticle(stage, caster, 0);
                else foreach (var target in targets) AddParticle(stage, target, release);
            }
            return release;
        }
        if (program.Source == "client-strips" || program.Style == "poison") return PlayClient(program, caster, targets, team, contact, strikeSeconds);
        if (program.Style == "arrow") return PlayArrows(program.Spawns, caster, targets);
        var broadcast = program.Style is "aura" or "beam" || program.Spawns.Length < targets.Count
            || skill.Effect is SkillEffect.Freeze or SkillEffect.Status;
        var opacity = program.Estimated ? Math.Clamp(1.25f / MathF.Sqrt(program.Spawns.Length), 0.25f, 0.85f) : 1f;
        var impact = program.ImpactMs / 1000.0;
        for (var i = 0; i < program.Spawns.Length; i++)
        {
            var spawn = program.Spawns[i];
            for (var j = 0; j < (broadcast ? targets.Count : 1); j++)
            {
                var target = targets[broadcast ? j : i % targets.Count];
                var flight = spawn.Mode is 3 or 4 ? FlightTime(caster, target, spawn.PixelsPerMs) : 0;
                var life = AddParticle(spawn, target, spawn.At / 1000.0, caster, flight,
                    program.Style == "wall" ? WallShift(team) : default, opacity);
                impact ??= spawn.At / 1000.0 + (flight > 0 ? flight : life * 0.5);
            }
        }
        return impact ?? 0;
    }

    // Travel is measured on the long axis of the battlefield, before viewport zoom.
    internal double FlightTime(Vector2 from, Vector2 to, double? pixelsPerMs = null)
    {
        var distance = Math.Max(Math.Abs(from.X - to.X), Math.Abs(from.Y - to.Y)) * ActorScale;
        return Math.Max(0.05, distance / (1000 * (pixelsPerMs ?? 0.36)));
    }

    // 0x62fd24 launches the second volley only after all five stones arrive.
    // Keep the spread in field pixels even when the actor layer is scaled down.
    internal double PlayVolleys(Spawn[] stages, Vector2 caster, Vector2 primary, int team, List<double>? landings = null)
    {
        var scale = 1f / ActorScale;
        var along = new Vector2(-60, 30).Normalized() * (75 * scale);
        var across = new Vector2(136, 52).Normalized() * (75 * scale);
        Vector2[] points = [primary, primary - along, primary + along, primary - across, primary + across];
        var incoming = (team == 0 ? new Vector2(1, -1.32352f) : new Vector2(-1, -1.42105f)).Normalized();
        var facing = team == 0 ? 2 : 1;
        var projectiles = stages.Where(s => s.Mode == 3).ToArray();
        var impacts = stages.Where(s => s.Mode != 3 && s.Sprite != 10070).ToArray();
        var charge = stages.SingleOrDefault(s => s.Sprite == 10070);
        var start = 0.0;
        if (charge != null)
        {
            AddParticle(charge, caster, 0);
            start = 1.0;
        }
        var impact = 0.0;
        for (var volley = 0; volley < 2; volley++)
        {
            var lastLanding = start;
            for (var i = 0; i < points.Length; i++)
            {
                var distance = 350 + 50 * i + Random.Shared.Next(60);
                var from = points[i] + (incoming * distance).Round() * scale;
                var speed = (36 + Random.Shared.Next(36)) / 100.0;
                var rock = projectiles[Random.Shared.Next(projectiles.Length)] with { First = facing, Last = facing };
                var travel = FlightTime(from, points[i], speed);
                var arrival = start + travel;
                landings?.Add(arrival);
                AddParticle(rock, points[i], start, from, travel, scale: scale);
                foreach (var layer in impacts) AddParticle(layer, points[i], arrival, scale: scale);
                // The battle model resolves this skill once, on the primary hit.
                if (volley == 0 && i == 0) impact = arrival;
                lastLanding = Math.Max(lastLanding, arrival);
            }
            start = lastLanding;
        }
        return impact;
    }

    private double PlayArrows(Spawn[] stages, Vector2 caster, IReadOnlyList<Vector2> targets)
    {
        AddParticle(stages[0], caster, 0);
        // Battle resolves all targets together, so the arrows share one landing time.
        var flight = targets.Max(target => FlightTime(caster, target, stages[target.X < caster.X ? 1 : 2].PixelsPerMs));
        var release = stages[1].At / 1000.0;
        foreach (var target in targets)
        {
            var arrow = stages[target.X < caster.X ? 1 : 2];
            var duration = FlightTime(caster, target, arrow.PixelsPerMs);
            AddParticle(arrow, target, release + flight - duration, caster, duration);
            AddParticle(stages[3], target, release + flight);
        }
        return release + flight;
    }

    internal static Vector2 WallShift(int team) => team == 0 ? new(-15, 25) : new(15, 55);

    private static Vector2 Offset(Spawn spawn, int height) => new(spawn.X, spawn.Y + (spawn.Bottom - height * 0.5f ?? -36));

    internal double AddParticle(Spawn spawn, Vector2 target, double start, Vector2 caster = default, double flight = 0,
        Vector2 shift = default, float opacity = 1, double hold = 0, double fadeIn = 0, float scale = 1, double fadeOut = 0)
    {
        var strip = _textures[spawn.Sprite];
        var frames = spawn.Frames > 0 ? spawn.Frames : strip.DetectedFrames;
        var first = Math.Clamp(spawn.First, 1, frames);
        var last = spawn.Last == 0 ? frames : Math.Clamp(spawn.Last, 1, frames);
        var cycle = (Math.Abs(last - first) + 1) * spawn.Interval / 1000.0;
        var life = flight > 0 ? flight : hold > 0 ? hold : cycle;
        var height = strip.Texture.GetHeight() / frames;
        var offset = Offset(spawn, height) * scale + shift;
        _particles.Add(new Particle(spawn.Sprite, target, strip, caster + offset, target + offset, _clock + start,
            life, frames, first - 1, last - 1, spawn.Mode, strip.Solid ? 1 : opacity,
            cycle, fadeIn, Vector2.One * scale, fadeOut));
        return life;
    }


    public override void _Process(double delta)
    {
        _clock += delta;
        if (!IsPlaying()) return;
        _particles.RemoveAll(p => _clock >= p.Start + p.Life);
        if (_active != null && _active.Advance(delta) && _particles.Count == 0)
        {
            _active.Cleanup();
            _active = null;
        }
        Audio.Advance(delta);
        QueueRedraw();
        _additive.QueueRedraw();
    }

    public override void _ExitTree()
    {
        Audio.Reset();
        _active?.Cleanup();
        _active = null;
        _particles.Clear();
    }

    public override void _Draw()
    {
        DrawParticles(this, true);
    }

    private void DrawParticles(Node2D layer, bool solid)
    {
        foreach (var p in _particles)
        {
            if (p.Strip.Solid != solid) continue;
            var age = _clock - p.Start;
            if (age < 0 || age > p.Life) continue;
            var progress = (float)(age / p.Life);
            var position = p.Mode is 3 or 4 ? p.From.Lerp(p.To, progress) : p.To;
            if (p.Mode == 4)
            {
                position.Y -= ArcHeight(progress) * p.SizeScale.Y;
            }
            var texture = p.Strip.Texture;
            var frameH = texture.GetHeight() / p.Frames;
            var span = Math.Abs(p.Last - p.First);
            var frame = p.First + Math.Sign(p.Last - p.First) * Math.Min(span, (int)(age % p.Cycle / p.Cycle * (span + 1)));
            var size = new Vector2(texture.GetWidth(), frameH);
            var drawn = size * p.SizeScale;
            var alpha = p.FadeIn > 0 ? (float)Math.Min(1, age / p.FadeIn) : 1f;
            if (p.FadeOut > 0) alpha *= (float)Math.Clamp((p.Life - age) / p.FadeOut, 0, 1);
            layer.DrawTextureRectRegion(texture, new Rect2((position - drawn * 0.5f).Round(), drawn),
                new Rect2(new Vector2(0, frame * frameH), size), new Color(Colors.White, p.Opacity * alpha));
        }
    }

    internal static float ArcHeight(float progress)
    {
        var u = 360 * Math.Min(progress, 1 - progress);
        return u - 0.003f * u * u;
    }

    private bool LoadSprites(IEnumerable<Spawn> spawns)
    {
        var needed = spawns.Select(s => s.Sprite).Where(id => !_textures.ContainsKey(id)).ToHashSet();
        if (needed.Count == 0) return true;
        foreach (var archive in _archives)
        {
            foreach (var id in needed)
            {
                try
                {
                    if (_textures.ContainsKey(id) || !archive.TryReadEntry($"L{id}.bmp", out var bytes)) continue;
                    // Green-keyed sprites use ordinary alpha. Most dark strips emit light.
                    var raster = NtsBmp.Decode(bytes, NtsBmpKey.PureGreen);
                    var pixels = raster.Rgba;
                    var keyed = pixels[3] == 0 && pixels[^1] == 0;
                    var frames = _autoFrames.Contains(id) ? raster.Height / NtsBmp.DetectFrameHeight(raster) : 1;
                    if (!keyed || id == Ice)
                    {
                        for (var i = 0; i < pixels.Length; i += 4)
                        {
                            if (pixels[i + 3] == 0) continue;
                            var brightness = pixels[i] + pixels[i + 1] + pixels[i + 2];
                            // Keep the facets visible without painting over the face inside the ice.
                            if (id == Ice) pixels[i + 3] = IceAlpha(i / 4, raster.Width, brightness);
                            else if (id == Wall) pixels[i + 3] = (byte)Math.Clamp((brightness - 12) * 2, 0, 215);
                            else if (id == 10019) pixels[i + 3] = (byte)Math.Clamp(brightness - 12, 0, 120);
                            else if (brightness <= 12) pixels[i + 3] = 0;
                            else if (id == Boundary) pixels[i + 3] = (byte)Math.Min(255, (brightness - 12) * 6);
                        }
                    }
                    using var image = Image.CreateFromData(raster.Width, raster.Height, false, Image.Format.Rgba8, raster.Rgba);
                    _textures[id] = new Strip(ImageTexture.CreateFromImage(image), keyed || id is Ice or Wall, frames);
                }
                catch (InvalidDataException ex) { GD.PushWarning($"L{id}: {ex.Message}"); }
            }
            if (needed.All(_textures.ContainsKey)) return true;
        }
        return false;
    }

    // L10012 is a vertical strip of square frames. Fade the core, keep the outer edges crisp.
    private static byte IceAlpha(int pixel, int width, int brightness)
    {
        var x = (pixel % width - width / 2f) / (width * 0.18f);
        var y = (pixel / width % width - width / 2f) / (width * 0.24f);
        var rim = Mathf.SmoothStep(0.4f, 1f, x * x + y * y);
        return (byte)Math.Clamp((brightness - 12) * (0.16f + 0.24f * rim), 0, 205);
    }

    internal bool IsForming(int id, Vector2 anchor) => _particles.Any(p => p.Sprite == id && p.Anchor == anchor);

    /// <summary>给常驻风圈绑定完整图条，返回每帧秒数。各目标独立选帧，不占用施法队列。</summary>
    internal double BindWhirlwind(Sprite2D sprite)
    {
        if (!_textures.TryGetValue(Whirlwind, out var strip) || !_statusStrips.TryGetValue(Whirlwind, out var spawn))
            return 0;
        sprite.Texture = strip.Texture;
        sprite.Vframes = spawn.Frames;
        sprite.Position = Offset(spawn, strip.Texture.GetHeight() / spawn.Frames);
        if (!strip.Solid) sprite.Material = LightMaterial;
        return spawn.Interval / 1000.0;
    }

    internal (Texture2D? Texture, Vector2 Offset) StatusFrame(int id, int team)
    {
        if (!_textures.TryGetValue(id, out var strip) || !_statusStrips.TryGetValue(id, out var spawn)) return default;
        var texture = strip.Texture;
        var height = texture.GetHeight() / spawn.Frames;
        if (!_statusFrames.TryGetValue(id, out var frame))
        {
            var last = spawn.Last == 0 ? spawn.Frames : Math.Clamp(spawn.Last, 1, spawn.Frames);
            frame = new AtlasTexture { Atlas = texture, Region = new Rect2(0, height * (last - 1), texture.GetWidth(), height) };
            _statusFrames.Add(id, frame);
        }
        var shift = id == Wall ? WallShift(team) : id == Boundary && team == 0 ? new Vector2(5, 0) : Vector2.Zero;
        return (frame, Offset(spawn, height) + shift);
    }
}
