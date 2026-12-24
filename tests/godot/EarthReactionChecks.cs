using Godot;
using Qhlc.Combat.Public;
using Qhlc.Game;

/// <summary>用真实角色验证受击轨迹和反弹。独立于图层快照，可发现只播粒子而没有身体动作的退化。</summary>
internal static class EarthReactionChecks
{
    internal static void Run(Node parent, string root, BattleFxPlayer fx, Battle battle)
    {
        foreach (var team in new[] { 0, 1 })
        {
            var rockyIds = new[] { 10016, 10017, 10018, 10019 };
            var caster = BattleUnit.Create(3, "caster", 1 - team, agi: 100, maxSp: 5000, skills: rockyIds,
                skillRanks: new Dictionary<int, int> { [10016] = 10 });
            var rocky = new Battle([caster], [BattleUnit.Create(1, "front", team, 1, hp: 1000),
                BattleUnit.Create(2, "back", team, 8, hp: 1000)], rockyIds.Select(id => battle.Skills[id].Row).ToArray());
            BattleActorView Actor(BattleUnit unit)
            {
                var view = new BattleActorView(root, new(2000, 0, new Dictionary<int, int>(), team == 0 ? 0 : 1156), unit, fx);
                parent.AddChild(view);
                view.SetHome(BattleLayout.Home(unit, 10, true));
                view.Tick(0, 0);
                return view;
            }
            var front = Actor(rocky.Units[1]);
            var back = Actor(rocky.Units[2]);
            var actors = new Dictionary<int, BattleActorView> { [1] = front, [2] = back };
            foreach (var id in new[] { 10012, 10034, 10016, 10017, 10018, 10019, 10021, 10022, 10023, 10032 })
            {
                var count = id is 10021 or 10022 ? 1 : 2;
                BattleActorView[] views = count == 1 ? [front] : [front, back];
                var hits = 0;
                var isRocky = rockyIds.Contains(id);
                if (isRocky) rocky.BeginInteractiveRound();
                // 两人分居不同排且不相邻，基础岩怪需满阶才能同时命中。
                var skill = isRocky ? rocky.Skills[id].For(rocky.Units[0]) : battle.Skills[id];
                if (isRocky && rocky.PreviewSkillTargets(new(3, BattleActionKind.Skill, id, [1])).Count != views.Length)
                    throw new InvalidOperationException($"岩怪预览与受击人数不符 {id}");
                var hit = fx.Play(skill, -front.Home, views.Select(v => v.Home).ToArray(), 1 - team, false,
                    0.2, () =>
                    {
                        hits++;
                        // 固定种子让前排眩晕、后排仅受伤，真实结算结果驱动同一组角色节点。
                        if (isRocky)
                            fx.PresentResults(rocky.ExecuteAction(new(3, BattleActionKind.Skill, id, [1]), new Random(1)).Hits, actors);
                        else fx.PresentResults([new(1, 10), new(2, 10)], actors);
                    }, views: views);
                var time = 0.0;
                void Tick(double at)
                {
                    var delta = at - time;
                    time = at;
                    fx._Process(delta);
                    foreach (var view in views)
                    {
                        view.Tick(time, delta);
                        view.GetNode<BattleStatusView>("Statuses")._Process(delta);
                    }
                }
                void Check(bool ok, string message)
                {
                    if (!ok) throw new InvalidOperationException($"Earth {id} team={team} t={time}: {message}");
                }
                if (id is 10012 or 10034)
                {
                    Tick(hit + (id == 10012 ? 0.51 : 0.41));
                    Check(front.Knockdown is { } a && back.Knockdown is { } b && a.FaceRight != b.FaceRight &&
                        front.SkillMotion.Position.Dot(back.SkillMotion.Position) < -3400 && front.SkillMotion.Scale.Y < 0.9,
                        "expected opposite falls and landing compression");
                }
                else if (id is 10023 or 10032)
                {
                    // 后排比前排晚约 0.17 秒起飞，待两人均落地后量相对冲锋线的有符号距离。
                    Tick(hit + 0.68);
                    var along = new Vector2(1, 0.5188f).Normalized();
                    var first = along.Cross(front.SkillMotion.Position);
                    var last = along.Cross(back.SkillMotion.Position);
                    Check(first < -60 && last > 60 && views.All(v => v.Knockdown != null),
                        $"charge did not scatter ranks: {first}, {last}");
                }
                else if (isRocky)
                {
                    Tick(hit + 0.18);
                    var ring = front.SkillMotion.GetNode<Sprite2D>("DizzyStars");
                    Check(ring.Visible && ring.Texture != null && ring.Vframes == 6 && ring.Position.Y < 0 &&
                        views.All(v => v.Knockdown != null) && back.SkillMotion.GetNodeOrNull<Sprite2D>("DizzyStars")?.Visible != true,
                        "stars must distinguish stun from knockdown");
                    Tick(hit + 5);
                    Check(!fx.IsPlaying() && front.Knockdown == null && ring.Visible, "stun ended with summon");
                    var frames = new HashSet<int>();
                    for (var i = 1; i <= 30; i++)
                    {
                        Tick(hit + 5 + i / 30.0);
                        frames.Add(ring.Frame);
                    }
                    Check(frames.Count == 6, "stars stopped after recovery");
                    var rng = new Random(0);
                    var turns = id == 10016 ? 5 : BattleStatus.Duration(BattleStatus.Stun);
                    for (var round = 1; round <= turns; round++)
                    {
                        if (round > 1) rocky.BeginInteractiveRound();
                        while (rocky.CurrentActor is { } actor)
                            rocky.ExecuteAction(new(actor.Uid, BattleActionKind.Defend), rng);
                        Tick(hit + 6 + round * 0.1);
                        Check(ring.Visible == rocky.Units[1].CannotAct, "stun and stars expired separately");
                    }
                }
                else
                {
                    double[] times = id == 10021 ? [0.03, 0.11, 0.34] : [0.12, 0.62, 1.12, 1.72];
                    foreach (var offset in times)
                    {
                        Tick(hit + offset);
                        Check(front.SkillMotion.Position.Length() > 7, "missing strike reaction");
                    }
                }
                Tick(hit + 8);
                Check(!fx.IsPlaying() && hits == 1 && views.All(v => v.Position == v.Home && v.Knockdown == null &&
                    v.SkillMotion.Transform == Transform2D.Identity && v.SkillMotion.GetNodeOrNull<Sprite2D>("DizzyStars")?.Visible != true),
                    "state leaked or repeated resolution");
            }
            // 普通攻击不一定有活动时间轴；技能反弹还须保留原时间轴的后续声音。
            BattleHit reflect = new(2, 7, Kind: HitKind.Reflect) { MirrorOwnerId = 1 };
            fx.PresentResults([reflect], actors);
            var mirror = fx.Snapshot().Single();
            if (mirror.Sprite != 10142 || mirror.First != 5 || mirror.Last != 5 || mirror.Anchor != front.Home ||
                Math.Abs(mirror.End - 0.3) > 0.001 || fx.Audio.Scheduled.Single().File != "WB0014.wav" || fx.Audio.Played != 1)
                throw new InvalidOperationException("Earth: mirror did not reflect on its owner");
            fx._Process(0.31);
            var arrival = fx.Play(battle.Skills[10022], back.Home, [front.Home], 1 - team, false, 0.2,
                () => fx.PresentResults([reflect], actors), views: [front]);
            fx._Process(arrival + 0.1);
            if (fx.Audio.Scheduled.Single(c => c.File == "WB0014.wav").At != arrival)
                throw new InvalidOperationException("Earth: reflection sound not synchronized with impact");
            if (front.SkillMotion.Position != Vector2.Zero || !fx.IsForming(10142, front.Home))
                throw new InvalidOperationException("Earth: reflected attack moved mirror owner");
            fx._Process(5);
            if (fx.IsPlaying() || fx.Audio.Played != 5) throw new InvalidOperationException("Earth: mirror dropped queued sound");
            var rollHit = fx.Play(battle.Skills[10007], back.Home, [front.Home], 1 - team, false, 0.2,
                () => fx.PresentResults([reflect], actors), views: [front]);
            fx._Process(rollHit + 0.1);
            if (!fx.Audio.Scheduled.Select(c => c.File).SequenceEqual(["WB0020.wav", "WB0014.wav"], StringComparer.OrdinalIgnoreCase) ||
                fx.Audio.Played != 2)
                throw new InvalidOperationException("Earth: reflection should replace only the impact sound");
            fx._Process(5);
            front.Free();
            back.Free();
        }
        GD.Print("Earth reactions: PASS");
    }
}
