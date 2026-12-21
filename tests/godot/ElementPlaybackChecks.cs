using Qhlc.Game;
using static Qhlc.Game.BattleFxPlayer;

/// <summary>检查非地系表现的朝向、切帧和多槽声音。随机施法传入本次抽中的表现编号。</summary>
internal static class ElementPlaybackChecks
{
    internal static void Validate(int id, int team, int count, double hit, PlaybackEvent[] events, BattleFxPlayer fx)
    {
        void Check(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException($"{id} team={team} n={count}: {detail}");
        }
        static bool Near(double a, double b) => Math.Abs(a - b) < 0.0001;
        var audio = fx.Audio.Scheduled;
        string[] expected = id switch
        {
            11021 => ["WA0072", "WB0002", "WB0002"],
            11022 => ["WA0072", "WA0069", "WB0002", "WB0002", "WB0002"],
            11027 => ["WA0072", "WB0002", "WB0002"],
            11028 => ["WA0060", "WA0072"],
            11033 => ["WB0015", "WB0003"],
            11034 => ["WA0072", "WB0002"],
            12031 => ["WB0021", "WB0022"],
            12032 => ["WA0081", "WA0087"],
            12034 => ["51", "WA0081"],
            13009 => ["WA0059", "WB0011"],
            13022 => ["WA0059", "WB0012"],
            13028 => ["WB0007", "WB0007"],
            13031 => ["WA0087", "WB0012"],
            14033 => ["WA0078", "WA0076"],
            20045 => ["WB0023", "WB0020"],
            21009 => ["WB0023", "WB0020", "WB0020"],
            21010 => ["WA0064", "WB0009", "WB0009"],
            21012 => ["WB0015", "WB0003"],
            21013 => ["WA0065", "WB0005"],
            21014 => ["WA0059", "WB0005", "WA0059"],
            21017 => ["WB0019", "WB0019", "WB0020", "WB0020"],
            21018 => ["WB0023", "WB0002", "WB0003"],
            21023 => ["WA0060", "WA0059", "WA0059", "WA0080"],
            21025 => ["WA0064", "WA0069", "WB0005", "WB0020", "WA0090"],
            21026 => ["WA0086", "WA0071"],
            21027 => ["WA0079", "WB0017", "WB0017", "WA0069", "WA0080"],
            21028 => ["WA0086", "WA0071", "WA0073"],
            21029 => ["WA0070", "WB0023"],
            21030 => ["WA0073", "WB0023"],
            22010 => ["WA0072", "WB0002", "WB0002"],
            22015 => ["WA0072", "WB0002"],
            23019 => ["WA0081", "WA0087"],
            _ => []
        };
        if (expected.Length > 0)
        {
            Check(audio.Select(c => c.File).SequenceEqual(expected.Select(s => s + ".WAV"), StringComparer.OrdinalIgnoreCase), "sound order");
            Check(audio.All(c => double.IsFinite(c.At) && c.At >= 0), "invalid sound time");
        }
        switch (id)
        {
            case 11001 or 11008:
                Check(Near(hit, 1) && events.Count(e => Near(e.Start, hit)) == count, "flood timing");
                break;
            case 11021 or 22010:
                Check(events.Count(e => e.Mode == 3 && Near(e.End, hit)) == 5, "disc convergence");
                Check(events.Count(e => Near(e.Start, hit)) == 10 && Near(audio[^1].At, hit), "shards");
                break;
            case 11022:
                Check(events.Any(e => e.Sprite == 10012 && e.First == 13 && e.Last == 1), "reverse ice");
                Check(Near(audio[1].At, 0.45) && Near(audio[2].At, hit), "ice timing");
                break;
            case 12032 or 23019:
                Check(events.Count(e => e.Mode == 3 && Near(e.Start, hit)) == 4 && Near(audio[1].At, hit), "eruption");
                break;
            case 14044 or 22006:
                var shield = id == 14044 ? 10537 - team : 10826 + team;
                Check(events.Count(e => e.Sprite == shield && e.Mode == 3) == count &&
                    events.Count(e => e.Sprite == shield && e.Mode == 4 && Near(e.End, hit)) == count &&
                    events.Count(e => e.Sprite == shield && e.First == 12 && e.Last == 12 && Near(e.Start, hit)) == count, "shield phases");
                break;
            case 21009:
                Check(events.Count(e => e.Sprite == 10338 + team) == 2 * count &&
                    events.Count(e => e.Sprite == 10090 && e.First > e.Last) == 2 * count, "meteor waves");
                break;
            case 21016:
                Check(events.Where(e => e.Sprite != 10417).OrderBy(e => e.Start).Select(e => e.Sprite)
                    .SequenceEqual(Enumerable.Range(10644 + team * 9, 9)), "wind facing");
                break;
            case 21018:
                var blade = events.Where(e => e.Sprite == 10678 + team).OrderBy(e => e.Start);
                Check(blade.Select(e => (e.First, e.Last)).SequenceEqual([(1, 2), (3, 4), (5, 7)]), "blade frames");
                Check(Near(audio[0].At, hit) && Near(audio[2].At, hit + 0.18), "blade sounds");
                break;
            case 21027:
                Check(Near(audio[^1].At, hit) && events.Count(e => e.First == 8 && e.Last == 1) == 3, "oath transition");
                break;
            case 23010 or 23020:
                Check(events.Count(e => Near(e.Start, 0.65) && e.Mode == 4) == 2 &&
                    events.Count(e => Near(e.Start, hit)) == 3 * count, "wheel split");
                break;
        }
    }
}
