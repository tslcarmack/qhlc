using Godot;
using Qhlc.Core.Nts;
using System.Text.Json;

namespace Qhlc.Game;

// Audio belongs to the battlefield: tails can overlap the next action but not the next battle.
/// <summary>战场共享的技能音效队列。声音可延续到下个动作，退出战场时随节点释放。</summary>
internal sealed class BattleAudio
{
    private sealed record Sounds(string? Impact, string? Release, string? Follow, string? Second, string? Third,
        bool Default, string? Reflect);
    internal readonly record struct Cue(double At, string File);
    private readonly Dictionary<int, Sounds> _sounds;
    private readonly Dictionary<string, AudioStreamWav?> _cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly string _directory;
    private readonly List<AudioStreamPlayer> _voices = new();
    private readonly Node _owner;
    // 本次施法的播放提示，时间相对施法开始，以秒计。
    private readonly List<Cue> _queue = new();
    private int _next, _oldest;
    private double _elapsed;
    internal IReadOnlyList<Cue> Scheduled => _queue;
    internal int Played { get; private set; }

    internal BattleAudio(Node owner, string root)
    {
        _owner = owner;
        _directory = NtsPaths.SoundDirectory(root);
        var json = Godot.FileAccess.GetFileAsString("res://assets/data/combat/battle_audio.json");
        _sounds = JsonSerializer.Deserialize<Dictionary<int, Sounds>>(json) ?? throw new InvalidDataException("Invalid battle audio table");
        // 生成表仅含技能选择器。施放、滚动与实际状态反应单列，避免重新导表覆盖。
        var feedback = Godot.FileAccess.GetFileAsString("res://assets/data/combat/battle_feedback_audio.json");
        foreach (var pair in JsonSerializer.Deserialize<Dictionary<int, Sounds>>(feedback)!) _sounds[pair.Key] = pair.Value;
    }

    /// <summary>按实际播放编号取得声音，将动作各阶段的提示合并到同一时间轴。</summary>
    internal void Begin(int visual, double impact, SkillPlayback playback)
    {
        Reset();
        if (!_sounds.TryGetValue(visual, out var sounds)) return;
        void Add(double at, string? file)
        {
            if (file == null || _queue.Any(c => c.File.Equals(file, StringComparison.OrdinalIgnoreCase) && Math.Abs(at - c.At) < 0.001)) return;
            _queue.Add(new Cue(at, file));
            Load(file);
        }
        if (playback.ReleaseSound is double release) Add(release, sounds.Release ?? sounds.Impact);
        foreach (var at in playback.RepeatedSounds) Add(at, sounds.Release ?? sounds.Impact);
        foreach (var at in playback.ImpactSounds) Add(at, sounds.Impact);
        foreach (var at in playback.FollowSounds) Add(at, sounds.Follow ?? sounds.Impact);
        foreach (var cue in playback.ExtraSounds) Add(cue.At, cue.File);
        if (playback.SecondSound is double second) Add(second, sounds.Second ?? sounds.Impact);
        if (playback.ThirdSound is double third) Add(third, sounds.Third ?? sounds.Impact);
        if (playback.FollowSound is double follow) Add(follow, sounds.Follow ?? sounds.Impact);
        else if (playback.PlayImpactSound) Add(impact, sounds.Impact);
        _queue.Sort((a, b) => a.At.CompareTo(b.At));
        Advance(0);
    }

    private void Load(string file)
    {
        if (_cache.ContainsKey(file)) return;
        var path = Path.Combine(_directory, file);
        var stream = File.Exists(path) ? AudioStreamWav.LoadFromFile(path) : null;
        if (stream != null) stream.LoopMode = AudioStreamWav.LoopModeEnum.Disabled;
        else GD.PushWarning($"Battle audio: cannot load {file}");
        _cache.Add(file, stream);
    }

    /// <summary>0x6c6108 的镜状态分支。按实际命中时间插入反弹声，保留其他阶段的声音。</summary>
    internal void Reflect(double at, bool replaceImpact)
    {
        if (!_sounds.TryGetValue(10015, out var mirror) || mirror.Reflect is not { } file) return;
        Load(file);
        if (replaceImpact)
        {
            var index = _queue.FindIndex(_next, c => Math.Abs(c.At - at) < 0.001 &&
                c.File.Equals("WB0011.wav", StringComparison.OrdinalIgnoreCase));
            if (index >= 0) _queue.RemoveAt(index);
        }
        var next = _queue.FindIndex(_next, c => c.At > at);
        _queue.Insert(next < 0 ? _queue.Count : next, new Cue(at, file));
        if (at <= _elapsed) Advance(0);
    }

    /// <summary>播放已到时的声音，复用战场中的播放器。</summary>
    internal void Advance(double delta)
    {
        _elapsed += delta;
        while (_next < _queue.Count && _queue[_next].At <= _elapsed)
        {
            var stream = _cache[_queue[_next++].File];
            if (stream == null) continue;
            var voice = _voices.FirstOrDefault(v => !v.Playing);
            if (voice == null && _voices.Count < 8)
            {
                voice = new AudioStreamPlayer { Name = $"SkillSound{_voices.Count}" };
                _owner.AddChild(voice);
                _voices.Add(voice);
            }
            voice ??= _voices[_oldest++ % _voices.Count];
            voice.Stream = stream;
            voice.Play();
            Played++;
        }
    }

    internal void Reset()
    {
        _queue.Clear();
        _elapsed = 0;
        _next = Played = 0;
    }
}
