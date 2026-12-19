using Godot;
using Qhlc.Game;
using static Qhlc.Game.BattleFxPlayer;

/// <summary>地系专项回归。随机技能按实际表现编号检查，音效与图层按同一时间轴对齐。</summary>
internal static class EarthPlaybackChecks
{
    internal static void Validate(int id, int team, Vector2[] targets, double hit, PlaybackEvent[] events, BattleFxPlayer fx)
    {
        var audio = fx.Audio.Scheduled;
        static bool Near(double a, double b) => Math.Abs(a - b) < 0.0001;
        void Check(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException($"Earth {id} team={team} targets={targets.Length}: {detail}");
        }
        PlaybackEvent[] Layers(int sprite) => events.Where(e => e.Sprite == sprite).OrderBy(e => e.Start).ToArray();
        void Starts(int sprite, params double[] times)
        {
            var layers = Layers(sprite);
            Check(layers.Length == times.Length && layers.Zip(times).All(p => Near(p.First.Start, p.Second)), $"L{sprite} timing");
        }
        void Each(int sprite, double at)
        {
            var layers = Layers(sprite);
            Check(layers.Length == targets.Length && targets.All(t => layers.Any(e => e.Anchor == t && Near(e.Start, at))),
                $"L{sprite} target coverage");
        }
        void Sounds(params (string File, double At)[] expected)
        {
            Check(audio.Count == expected.Length && audio.Zip(expected).All(p =>
                p.First.File.Equals(p.Second.File + ".wav", StringComparison.OrdinalIgnoreCase) && Near(p.First.At, p.Second.At)),
                "audio file, count or timing");
        }

        switch (id)
        {
            case 10005:
            case 10013:
            case 10021: // 投石、万马、地裂剑由主回放检查专门处理。
                break;
            case 10007:
                Sounds(("WB0020", 0.8), ("WB0011", hit));
                break;
            case 10009:
            case 10010:
            case 10014:
            case 10015:
                Sounds(("WB0016", hit));
                break;
            case 10008:
                var arrivals = Layers(10052);
                Check(arrivals.Length == 10 && arrivals.All(e => audio.Any(c => Math.Abs(c.At - e.Start) <= 0.001)) &&
                    audio.All(c => c.File.Equals("WB0011.wav", StringComparison.OrdinalIgnoreCase) &&
                        arrivals.Any(e => Near(e.Start, c.At))), "volley audio must follow every landing");
                break;
            case 10012:
                Starts(10057, 0.8, 0.8, 0.8);
                Starts(10103, 0.95, 0.95);
                Starts(10121, 2.45, 2.45);
                var back = (new Vector2(136, 52) + BattleLayout.RowStep) * (team == 0 ? -1 : 1);
                var towardCaster = new Vector2(1, 0.5188f).Normalized() * (team == 0 ? 1 : -1);
                var mouths = Layers(10103);
                Check(mouths.All(m => (m.Anchor - back).Dot(towardCaster) > 35) &&
                    mouths.Select(m => m.Anchor).SequenceEqual(Layers(10121).Select(e => e.Anchor)), "craters behind back rank");
                Sounds(("WB0011", 0.8));
                break;
            case >= 10016 and <= 10019:
                var gap = id == 10019 ? 0.7 : 0.8;
                Sounds(("WA0066", 1.5), ("WA0066", 1.5 + gap), ("WA0066", 1.5 + 2 * gap));
                break;
            case 10022:
                Starts(10250, 0.5, 0.5, 1, 1, 1.5, 1.5, 2, 2);
                Check(Layers(10011).Length == 6 && Layers(10063).Length == 6, "missing debris");
                Sounds(("WB0020", 0.5), ("WB0009", 1), ("WB0009", 1.5), ("WB0009", 2));
                break;
            case 10023:
                Sounds(("WA0061", 0.8), ("WA0061", hit));
                break;
            case 10024:
                Each(10010, hit);
                var sweeps = Layers(10308);
                Check(sweeps.Length == 12, "missing sweep phase");
                Sounds(("WA0066", hit - 0.04), ("WA0066", hit), ("WA0066", sweeps[^1].Start));
                break;
            case 10025:
                Each(10259, 0.8);
                Each(10016, 0.8);
                Sounds(("WB0020", 0.8));
                break;
            case 10026:
                Each(10284, 0.8);
                Sounds(("WB0016", 0.8));
                break;
            case 10028:
                var axes = Layers(10545);
                Check(axes.Length == 7 && Layers(10438).Length == 3 && Layers(10000).Length == 3, "axe phases");
                Check(Near(axes[5].Start, Math.Max(axes[2].End, axes[3].End)) && axes[5].Start < axes[4].End,
                    "lower axe must not wait for the upper axe to return");
                Sounds(("WA0068", axes[0].Start), ("WA0068", hit), ("WA0068", axes[1].End));
                break;
            case 10029:
                Starts(team == 0 ? 10451 : 10452, 0);
                Starts(10016, hit, hit, hit);
                var side = new Vector2(67, -33);
                Vector2[] points = [targets[0], targets[0] + side, targets[0] - side];
                Check(Layers(10016).Select(e => e.Anchor).SequenceEqual(points), "shell dust pattern");
                Check(Layers(10449).Where(e => Near(e.Start, 0.4) && Near(e.End, hit)).Select(e => e.Anchor)
                    .SequenceEqual(points.Take(targets.Length)), "shell volley");
                Check(Layers(10449).Where(e => Near(e.Start, hit)).Select(e => e.Anchor).SequenceEqual(targets), "shell hits");
                Sounds(("WA0084", 0), ("WA0066", hit));
                break;
            case 10030:
                var shells = Layers(team == 0 ? 10445 : 10446);
                Check(shells.Length == 2 && Layers(team == 0 ? 10447 : 10448).Length == 4, "directional cannons");
                Each(10435, hit);
                Each(10010, hit);
                Each(10016, hit - 0.09);
                Sounds(("WA0084", shells[0].Start - 0.8), ("WA0066", hit - 0.09));
                break;
            case 10031:
                Starts(10501, 0.8, 2.6, 3.1);
                var shield = Layers(10501);
                Check(shield[1].First == 9 && shield[2].First == 18 && Near(hit, 3.1) && Near(shield[2].End, 3.4) &&
                    shield[1].Anchor == targets[0] && (shield[1].To - shield[1].From).IsEqualApprox(Vector2.Down * 100 / fx.ActorScale),
                    "shield must drop vertically onto the recipient");
                Sounds(("WA0091", hit));
                break;
            case 10032:
                Check(audio.Count == 2, "war elephant audio");
                Sounds(("WA0089", audio[0].At), ("WA0088", audio[0].At + 0.35));
                break;
            case 10033:
                Each(10546, 0.8);
                Each(10547, 0.8);
                Check(Near(hit, 1.1), "sand bind gate");
                Sounds(("WB0020", 0.8));
                break;
            case 10034:
                Starts(10171, 0.8, 0.8, 0.8);
                Starts(10503, 1.55, 1.55, 1.55);
                Starts(10504, 1.55, 1.55, 1.55);
                for (var sprite = 10493; sprite <= 10498; sprite++) Starts(sprite, 1.58);
                Sounds(("WA0065", 0.8), ("WA0066", 1.58));
                break;
            default:
                Sounds(("WB0011", hit));
                break;
        }
        if (id == 10000) Each(10040, hit);
        if (id == 10002) Starts(10016, 1.29, 1.41, 1.65);
        if (id == 10003)
        {
            Each(10021, 1.05);
            Starts(10016, 1.11, 1.29, 1.65);
            Starts(10010, 1.05, 1.29, 1.65);
            Check(Near(hit, 1.65) && Near(Layers(10016)[0].End, hit) &&
                Layers(10021)[0] is { First: 1, Last: 15, IntervalMs: 60 }, "bamboo trap gate or reused slot");
        }
        if (id == 10010) Check(Near(hit, 0.72), "boundary handoff");
        if (id == 10015) Each(10142, 1.05);
        if (id == 10027)
        {
            Check(Layers(10016).Length == 3, "missing wave trails");
            foreach (var sprite in new[] { 10439, 10090, 10008 }) Each(sprite, hit);
        }
    }
}
