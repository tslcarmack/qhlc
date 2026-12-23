using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;

namespace Qhlc.Game;

/// <summary>把特效配置和图条参数整理成按技能编号查找的播放方案。</summary>
internal sealed class FxCatalog
{
    /// <summary>一条图层指令。At 和 Interval 使用毫秒，First 和 Last 指向图条帧。</summary>
    internal sealed record Spawn(int Sprite, int Frames, int At, int Interval = 45,
        int First = 1, int Last = 0, int? Bottom = null, int Mode = 2, int X = 0, int Y = 0,
        double? PixelsPerMs = null, string? Call = null, bool SharedFrames = false);
    /// <summary>一个表现方案，包含播放方式、图层和可选的命中时间。</summary>
    internal sealed record Program(string Style, Spawn[] Spawns, int? ImpactMs = null, bool Estimated = false, string Source = "scripted");
    private sealed record ClientEffect(int[] Skills, Spawn[] Strips);
    private sealed record ClassInfo(int[] Effects, int[] Sprites, Phase[] Phases);
    private sealed record Phase([property: JsonPropertyName("phase")] int PhaseId, PhaseSpawn[] Spawns);
    private sealed record PhaseSpawn(int Sprite, JsonElement[] Args);
    // Speed is a little-endian double split across two stack arguments. Register
    // placeholders are not numbers; a missing word means the speed is unknown.
    private static double? ReadSpeed(JsonElement[] args)
    {
        if (args[^2].ValueKind != JsonValueKind.Number || args[^3].ValueKind != JsonValueKind.Number ||
            !args[^2].TryGetInt64(out var low) || !args[^3].TryGetInt64(out var high)) return null;
        var speed = BitConverter.Int64BitsToDouble((high << 32) | (uint)low);
        return speed is >= 0.01 and <= 10 ? speed : null;
    }
    private readonly Dictionary<int, Program> _programs = new();
    public IReadOnlyDictionary<int, Program> Programs => _programs;
    public FxCatalog(string root)
    {
        LoadPrograms(root);
        var text = Godot.FileAccess.GetFileAsString("res://assets/data/combat/client_fx.json");
        var effects = JsonSerializer.Deserialize<Dictionary<string, ClientEffect>>(text) ?? throw new InvalidDataException("Missing client FX");
        // TTurtlePoison has only a dynamic-interval call (0x64cf0a), so it has
        // no constant strip entry. Register it from the appendix class below.
        foreach (var (name, effect) in effects)
            foreach (var id in effect.Skills)
            {
                if (SkillPlaybackFactory.HasBehavior(name))
                {
                    Spawn[] layers = name switch
                    {
                        "TShootingStarShell" => [.. effect.Strips, new(10016, 15, 0, 60, Last: 15, Bottom: 25,
                        X: -10, Y: 40, Call: "0x664288")],
                        "TDisPoision" => [.. effect.Strips, new(10049, 3, 0, 50, Last: 3, Bottom: 50, Mode: 4, PixelsPerMs: 0.16, Call: "0x635c41")],
                        "TToothedBall" => [.. effect.Strips, new(10435, 5, 0, 50, Last: 5, Bottom: 50, Call: "0x65fc49")],
                        "TLandslip" => effect.Strips.Select(s => s.Sprite == 10016 ? s with { X = -10, Y = 20 } : s).ToArray(),
                        "TFallStone" or "TFallWood" or "TBambooTrap" or "TClump" =>
                            [new(10080, 21, 0, 50, Last: 21, Bottom: 80, X: 6), .. effect.Strips],
                        "TIceBound" or "TIceWall" => [new(10070, 32, 0, 50, Last: 32, Bottom: 50, X: 7), .. effect.Strips],
                        "TIceSword" => [new(10070, 32, 0, 50, Last: 32, Bottom: 50, X: 7),
                        new(10013, 3, 0, 30, Last: 3, Mode: 1, Bottom: 40),
                        new(10014, 3, 0, 30, Last: 3, Mode: 1, Bottom: 40), .. effect.Strips],
                        "TAblaze" or "TBlazeFlame" => [new(10078, 20, 0, 50, Last: 20, Bottom: 80, X: 5), .. effect.Strips],
                        "TShrink" => [new(10077, 21, 0, 50, Last: 21, Bottom: 80, X: 5), .. effect.Strips],
                        "TTrance" or "TPoision" => [new(10079, 22, 0, 50, Last: 22, Bottom: 113, X: 5), .. effect.Strips],
                        "TLoudShout" => [new(10079, 22, 0, 50, Last: 22, Bottom: 113, X: 5, Call: "0x630a99"), .. effect.Strips],
                        "TThreeFire" => [new(10078, 20, 0, 50, Last: 20, Bottom: 80, X: 5, Call: "0x631ed1"), .. effect.Strips],
                        "TMirror" => [new(10080, 21, 0, 50, Last: 21, Bottom: 80, X: 6, Call: "0x632a82"), .. effect.Strips],
                        "TDriveWind" or "TCrazyWind" or "TGale" => [new(10077, 21, 0, 50, Last: 21, Bottom: 80, X: 5,
                        Call: name switch { "TDriveWind" => "0x62aae5", "TCrazyWind" => "0x6270a5", _ => "0x633f71" }), .. effect.Strips],
                        _ => effect.Strips
                    };
                    _programs[id] = new Program(name, layers);
                    continue;
                }
                if (name is "THailStone" or "TThrowSkull" or "TFlySand")
                {
                    _programs[id] = new Program("volley", effect.Strips);
                    continue;
                }
                if (name is "TDisBoundary" or "TDisMirror" or "TGodWater" or "TSuperDissolve" or "TVitality")
                {
                    _programs[id] = new Program("cast-burst", effect.Strips, ImpactMs: 800);
                    continue;
                }
                if (name == "TFireWheel")
                {
                    // The two directional flames are passed through a register at 0x626d6b.
                    _programs[id] = new Program("wheel", [new(10078, 20, 0, 50, Last: 20, Bottom: 80, X: 5), .. effect.Strips,
                    new(10088, 5, 0, 150, Last: 5, Bottom: 0, Mode: 1),
                    new(10089, 5, 0, 150, Last: 5, Bottom: 0, Mode: 1)]);
                    continue;
                }
                if (name is "TRepeatBoltCar" or "TGodArrowTower")
                {
                    // The tower passes the direction-dependent strip in a register.
                    _programs[id] = new Program("bolt", [.. effect.Strips,
                    new(10072, 6, 0, First: 3, Last: 3, Bottom: 120, Mode: 4, PixelsPerMs: 0.36),
                    new(10073, 6, 0, First: 3, Last: 3, Bottom: 120, Mode: 4, PixelsPerMs: 0.36)]);
                    continue;
                }
                if (name == "TSuperPoision")
                {
                    _programs[id] = new Program("poison", [.. effect.Strips.Where(s => s.Sprite == 10079),
                    new(10049, 3, 0, 50, Last: 3, Bottom: 50, Mode: 1)]);
                    continue;
                }
                if (name == "TBravelyTwoGradation" && _programs.TryGetValue(id, out var variants))
                {
                    // Only one of the three appearance pairs is active for a cast.
                    var forms = variants.Spawns.Where(s => s.Sprite is 10662 or 10663 or 10640 or 10641 or 10700 or 10701)
                        .Select(s => new Spawn(s.Sprite, 7, 0, 100, Last: 7, Bottom: 55, Mode: 1));
                    _programs[id] = new Program(name, [.. effect.Strips, .. forms], Source: "client-strips");
                    continue;
                }
                if (name is "TVoodoo" or "TPhoenixRabid" or "TMagmaBomb" or "TBoxingOfSun")
                {
                    _programs[id] = new Program(name, effect.Strips, Source: "client-strips");
                    continue;
                }
                if (_programs.TryGetValue(id, out var existing) && !existing.Estimated && name != "TDoom") continue;
                var strips = effect.Strips;
                if (existing != null && name != "TDoom" && existing.Spawns.Any(s => !strips.Any(t => t.Sprite == s.Sprite)))
                {
                    // A partial index must not discard known timings, or remove any of the
                    // class's other sprites. Retain the appendix order for unresolved stages.
                    var bySprite = strips.ToDictionary(s => s.Sprite);
                    var merged = existing.Spawns.Select(s => bySprite.TryGetValue(s.Sprite, out var known)
                        ? known with { At = s.At } : s).ToArray();
                    _programs[id] = existing with { Spawns = merged };
                    continue;
                }
                _programs[id] = new Program(name, strips, Source: "client-strips");
            }
        // 辅助例程动态传入的图号不在主方法的常量表中，须在预加载前补齐。
        AppendLayers(11021, new Spawn(10286, 7, 0, 100, Bottom: 60, Call: "0x6514ad"));
        AppendLayers(22010, new Spawn(10908, 7, 0, 100, Bottom: 60, Call: "0x68a7f1"));
        AppendLayers(21009, new(10338, 9, 0, 40, Last: 6, Mode: 3, Bottom: 0, Call: "0x6765ff"),
            new(10339, 9, 0, 40, Last: 6, Mode: 3, Bottom: 0, Call: "0x6765ff"),
            new(10250, 6, 0, 100, Bottom: 30, Call: "0x67674a"), new(10090, 12, 0, 30, First: 11, Last: 1, Bottom: 85, Call: "0x676793"));
        // A bitmap has a fixed cell height. Infer only its slicing, never its timing,
        // and only if all known uses of this exact bitmap agree on the frame count.
        var counts = effects.Values.SelectMany(e => e.Strips).Concat(_programs.Values.SelectMany(p => p.Spawns))
            .Where(s => s.Frames > 0).GroupBy(s => s.Sprite)
            .Where(g => g.All(s => s.Frames == g.First().Frames)).ToDictionary(g => g.Key, g => g.First().Frames);
        foreach (var program in _programs.Values.Where(p => p.Estimated))
        {
            for (var i = 0; i < program.Spawns.Length; i++)
            {
                var stage = program.Spawns[i];
                if (stage.Frames == 0 && counts.TryGetValue(stage.Sprite, out var frames))
                    program.Spawns[i] = stage with { Frames = frames, SharedFrames = true };
            }
        }
    }

    private void AppendLayers(int id, params Spawn[] extra)
    {
        if (_programs.TryGetValue(id, out var program))
            _programs[id] = program with { Spawns = [.. program.Spawns, .. extra.Where(s => program.Spawns.All(p => p.Sprite != s.Sprite))] };
    }

    // TFireArrow selects its sprite in 0x62e014 before each 0x6231bc call.
    private static Program ArrowProgram(int charge, int left, int right, int hit) => new("arrow",
        [new(charge, 20, 0, 50, Bottom: 80, X: 5), new(left, 6, 800, Bottom: 0, Mode: 4),
         new(right, 6, 800, Bottom: 0, Mode: 4), new(hit, 10, 0, 50, Bottom: 110)]);

    private void LoadPrograms(string root)
    {
        var path = Path.Combine(root, "assets", "tsdocs", "99_附录_源码", "src", "game", "fx_programs.json");
        if (!File.Exists(path))
            path = ProjectSettings.GlobalizePath("res://assets/tsdocs/99_附录_源码/src/game/fx_programs.json");
        if (!File.Exists(path)) return;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            var rootElement = doc.RootElement;
            var skillMap = rootElement.GetProperty("skillMap");
            var classes = rootElement.GetProperty("classes");
            var classByEffect = new Dictionary<int, (string Name, ClassInfo Info)>();
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            foreach (var property in classes.EnumerateObject())
            {
                var info = property.Value.Deserialize<ClassInfo>(options);
                if (info is null) continue;
                foreach (var effect in info.Effects) classByEffect.TryAdd(effect, (property.Name, info));
            }

            foreach (var mapping in skillMap.EnumerateObject())
            {
                if (!int.TryParse(mapping.Name, out var skillId) || !classByEffect.TryGetValue(mapping.Value.GetInt32(), out var entry)) continue;
                if (SkillPlaybackFactory.HasBehavior(entry.Name)) continue;
                if (entry.Name == "TTurtlePoison")
                {
                    _programs[skillId] = new Program("poison", [new(10049, 3, 0, 50, Last: 3, Bottom: 50, Mode: 1, Call: "0x64cf0a")]);
                    continue;
                }
                if (entry.Name == "TFireArrow")
                {
                    _programs[skillId] = mapping.Value.GetInt32() switch
                    {
                        83 => ArrowProgram(10078, 10053, 10054, 10101),
                        259 => ArrowProgram(10796, 10794, 10795, 10797),
                        273 => ArrowProgram(10800, 10798, 10799, 10801),
                        295 => ArrowProgram(10950, 10948, 10949, 10951),
                        _ => throw new InvalidDataException("Unknown arrow effect"),
                    };
                    continue;
                }
                var spawns = new List<Spawn>();
                int? impactMs = null;
                foreach (var phase in entry.Info.Phases)
                    foreach (var item in phase.Spawns)
                    {
                        if (item.Args.Length != 15) continue;
                        // 0x629a5e selects one of two orientations, both writing slot 9.
                        if (entry.Name == "TBoundary" && spawns.Count > 0) continue;
                        // The appendix stores the arguments in reverse order.
                        int At(int index, int fallback) => index < item.Args.Length
                            && item.Args[^(index + 1)].ValueKind == JsonValueKind.Number
                            && item.Args[^(index + 1)].TryGetInt32(out var n) ? n : fallback;
                        var delay = phase.PhaseId >= 90 ? 380 : phase.PhaseId * 240;
                        spawns.Add(new Spawn(item.Sprite, Math.Clamp(At(11, 0), 0, 64), delay,
                            Math.Clamp(At(14, 45), 1, 500), At(13, 1), At(12, 0), At(5, 0), At(10, 1), 0, 0,
                            At(10, 1) is 3 or 4 ? ReadSpeed(item.Args) : null));
                    }
                var estimated = spawns.Count == 0;
                if (estimated)
                    for (var i = 0; i < entry.Info.Sprites.Length; i++)
                        spawns.Add(new Spawn(entry.Info.Sprites[i], 0, 180 + i * 150));
                if (spawns.Count == 0) continue;
                if (entry.Name == "TBoundary") impactMs = spawns[0].At + 23 * spawns[0].Interval;
                var style = entry.Name == "TIceWall" ? "wall" : entry.Name.Contains("Heal") || entry.Name.Contains("AddSp") || entry.Name.Contains("Revive")
                    ? "aura" : entry.Name.Contains("Thunder") || entry.Name.Contains("Light") ? "beam" : "target";
                _programs[skillId] = new Program(style, spawns.OrderBy(s => s.At).ToArray(), impactMs, estimated);
            }
        }
        catch (Exception ex) { GD.PrintErr($"Battle FX program load failed: {ex.Message}"); }
    }

}
