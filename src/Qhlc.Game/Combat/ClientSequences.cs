using Godot;
using static Qhlc.Game.FxCatalog;

namespace Qhlc.Game;

// 战场播放器按配置选择分段时序，返回供控制器使用的命中延迟。
public partial class BattleFxPlayer
{
    private double PlayClient(Program program, Vector2 caster, IReadOnlyList<Vector2> targets,
        int team, bool contact, double strikeSeconds)
    {
        var stages = program.Spawns;
        if (program.Style == "TRollStone") return PlayRollStone(stages, caster, targets, team);
        var center = targets.Aggregate(Vector2.Zero, (total, point) => total + point) / targets.Count;
        if (program.Style == "TMagmaBomb")
        {
            var seal = stages.Single(s => s.Sprite == 10078);
            AddParticle(seal, caster, 0);
            var release = 13 * seal.Interval / 1000.0;
            var shell = stages.Single(s => s.Sprite == 10529);
            var travel = FlightTime(caster, center, shell.PixelsPerMs);
            foreach (var layer in stages.Where(s => s.Sprite is 10529 or 10352))
                AddParticle(layer, center, release, caster, travel);
            var split = release + travel;
            AddParticle(stages.Single(s => s.Sprite == 10328), center, split);
            var impactAt = split + targets.Max(t => FlightTime(center, t, 1.2));
            foreach (var target in targets)
            {
                AddParticle(shell with { Mode = 3, Interval = 50, Bottom = 10 }, target, split, center, impactAt - split);
                foreach (var hit in stages.Where(s => s.Sprite is 10453 or 10530 or 10016))
                    AddParticle(hit, target, impactAt);
            }
            return impactAt;
        }
        if (program.Style == "TBoxingOfSun")
        {
            AddParticle(stages.Single(s => s.Sprite == (team == 0 ? 10550 : 10551)), caster, 0);
            foreach (var hit in stages.Where(s => s.Sprite is 10000 or 10040))
            foreach (var target in targets) AddParticle(hit, target, strikeSeconds);
            return strikeSeconds;
        }
        if (program.Style == "TBravelyTwoGradation")
        {
            // Default appearance until the actor's weapon selector is available.
            var body = stages.Single(s => s.Sprite == (team == 0 ? 10662 : 10663));
            var aura = stages.Single(s => s.Sprite == (team == 0 ? 10638 : 10639));
            var release = 6 * body.Interval / 1000.0;
            var travel = FlightTime(caster, center, 0.4);
            foreach (var layer in new[] { body, aura })
            {
                AddParticle(layer, caster, 0, hold: release);
                AddParticle(layer with { Mode = 3, First = 7 }, center, release, caster, travel);
            }
            var hit = release + travel;
            foreach (var layer in stages.Where(s => s.Sprite is 10642 or 10643 or 10409 or 10012))
            foreach (var target in targets) AddParticle(layer, target, hit + (layer.Sprite is 10409 or 10012 ? 0.4 : 0));
            return hit;
        }
        if (program.Style == "TVoodoo")
        {
            // 0x68469d waits for frame seven before launching the final cell.
            AddParticle(stages.Single(s => s.Sprite == 10812), caster, 0);
            var spirit = stages.Single(s => s.Sprite == (team == 0 ? 10813 : 10814));
            var release = 0.8 + 7 * spirit.Interval / 1000.0;
            AddParticle(spirit, caster, 0.8, hold: release - 0.8);
            var travel = targets.Max(t => FlightTime(caster, t));
            foreach (var target in targets)
                AddParticle(spirit with { Mode = 3, First = 8, Last = 8 }, target, release, caster, travel);
            return release + travel;
        }
        if (program.Style == "TPhoenixRabid")
        {
            AddParticle(stages.Single(s => s.Sprite == 10078), caster, 0);
            var bird = stages.Single(s => s.Sprite == (team == 0 ? 10167 : 10161));
            var flight = FlightTime(caster, center, bird.PixelsPerMs);
            AddParticle(bird, center, 0.8, caster, flight);
            var hit = 0.8 + flight;
            foreach (var stage in stages.Where(s => s.Sprite is 10055 or 10274))
            foreach (var target in targets) AddParticle(stage, target, hit);
            return hit;
        }
        if (program.Style == "TGoldShield")
        {
            var shield = stages.Single(s => s.Sprite == 10501);
            AddParticle(stages.Single(s => s.Sprite == 10080), caster, 0);
            AddParticle(shield, caster, 0.8, hold: 8 * shield.Interval / 1000.0);
            var launch = 0.8 + 8 * shield.Interval / 1000.0;
            var travel = FlightTime(caster, center);
            foreach (var target in targets)
            {
                AddParticle(shield with { Mode = 3, First = 9, Interval = 30 }, target, launch, caster, travel);
                AddParticle(shield with { First = 18 }, target, launch + travel);
            }
            return launch + travel;
        }
        if (program.Style == "TBeacon") return PlayBeacon(stages, caster, team);
        if (program.Style == "TDoom") return PlayDoom(stages, caster, center, targets);
        if (program.Style == "TSkill_14060") return PlayThunder(stages, caster, targets, team);
        if (program.Style == "poison")
        {
            var chargeStage = stages.SingleOrDefault(s => s.Sprite == 10079);
            if (chargeStage != null) AddParticle(chargeStage, caster, 0);
            var poison = stages.Single(s => s.Sprite == 10049);
            var onset = chargeStage == null ? strikeSeconds : 0.8;
            // 0x635918: ten slots, each with an independent frame interval and offset.
            foreach (var target in targets)
            for (var i = 0; i < 10; i++)
            {
                var stage = poison with { Interval = poison.Interval + Random.Shared.Next(100) };
                AddParticle(stage, target, onset, shift: new Vector2(Random.Shared.Next(-25, 25), -Random.Shared.Next(100)));
            }
            return onset;
        }

        // Only schedule strips referenced by this class. Inter-stage delays outside known
        // callbacks remain estimates, independent of the bitmap frame intervals.
        var charge = stages.Length > 1 && stages[0].Sprite is 10070 or 10077 or 10078 or 10079 or 10080;
        if (charge) AddParticle(stages[0], caster, 0);
        var start = charge ? 0.8 : contact ? strikeSeconds : 0.18;
        var impact = start;
        for (var i = charge ? 1 : 0; i < stages.Length; i++)
        {
            var stage = stages[i];
            var area = _textures[stage.Sprite].Texture.GetWidth() >= 320 && targets.Count > 1;
            // Grouped damage is resolved once. Make every projectile arrive together,
            // allowing the most distant target a full flight even in a two-row battle.
            var flight = stage.Mode is not (3 or 4) ? 0 : area ? FlightTime(caster, center, stage.PixelsPerMs)
                : targets.Max(target => FlightTime(caster, target, stage.PixelsPerMs));
            foreach (var target in area ? new[] { center } : targets)
            {
                var duration = flight == 0 ? 0 : FlightTime(caster, target, stage.PixelsPerMs);
                AddParticle(stage, target, start + (flight - duration), caster, duration);
            }
            if (stage.Sprite == Ice) impact = start + 9 * stage.Interval / 1000.0;
            else if (stage.Sprite == Vines) impact = start + 4 * stage.Interval / 1000.0;
            else if (flight > 0) impact = start + flight;
            start = Math.Max(impact, start + stage.Interval / 1000.0);
        }
        return impact;
    }

    // The two stone strips are opposite facings. One rolling object and its dust
    // traverse the selected column, even when the player clicked the back row.
    private double PlayRollStone(Spawn[] stages, Vector2 caster, IReadOnlyList<Vector2> targets, int team)
    {
        var seal = stages.Single(s => s.Sprite == 10080);
        var stone = stages.Single(s => s.Sprite == (team == 0 ? 10057 : 10058));
        var dust = stages.Single(s => s.Sprite == 10016);
        var axis = BattleLayout.RowStep.Normalized() * (team == 0 ? -1 : 1);
        var front = targets.MinBy(t => t.Dot(axis));
        var back = targets.MaxBy(t => t.Dot(axis));
        if (front != back) axis = (back - front).Normalized();
        var margin = _textures[stone.Sprite].Texture.GetWidth() * 0.5f;
        var start = front - axis * margin;
        var end = back + axis * margin;
        const double release = 0.8;
        var travel = FlightTime(start, end, stone.PixelsPerMs);
        AddParticle(seal, caster, 0);
        AddParticle(stone, end, release, start, travel);
        AddParticle(dust, end, release, start, travel);
        // The battle model resolves both hits once, as the stone crosses the column.
        return release + travel * 0.5;
    }

    // TDoom: slots at 0x625db5, 0x625ebd..0x626231 and 0x6262b1..0x626477.
    private double PlayDoom(Spawn[] stages, Vector2 caster, Vector2 center, IReadOnlyList<Vector2> targets)
    {
        Spawn StripFor(int id) => stages.Single(s => s.Sprite == id);
        AddParticle(StripFor(10080), caster, 0);
        const double landing = 0.8 + 0.15;
        foreach (var point in new[] { targets[0], center, targets[^1] }.Distinct())
        {
            AddParticle(StripFor(10057), point, 0.8, point + Vector2.Up * 150, 0.15);
            AddParticle(StripFor(10016), point, landing);
            AddParticle(StripFor(10008), point, landing);
        }
        const double impact = landing + 0.5 + 1;
        foreach (var point in new[] { targets[0], targets[^1] }.Distinct())
        {
            AddParticle(StripFor(10103), point, landing);
            AddParticle(StripFor(10121), point, impact, opacity: targets.Count == 1 ? 1 : 0.65f);
        }
        return impact;
    }

    // 0x68f024 uses mirrored sky strips and three independent per-target hit strips.
    private double PlayThunder(Spawn[] stages, Vector2 caster, IReadOnlyList<Vector2> targets, int team)
    {
        Spawn StripFor(int id) => stages.Single(s => s.Sprite == id);
        AddParticle(StripFor(10079), caster, 0);
        var sky = new Vector2(20, -155);
        var ground = sky + Vector2.Down * 200;
        var cloud = StripFor(team == 0 ? 10486 : 10485);
        AddParticle(cloud, sky, 0, sky + Vector2.Up * 180, 0.6);
        AddParticle(cloud with { Mode = 1, Interval = 80 }, sky, 0.6);
        AddParticle(StripFor(10502), sky + Vector2.Down * 40, 0.6);
        AddParticle(StripFor(team == 0 ? 10512 : 10513), ground, 1.4, sky, 0.5);
        AddParticle(StripFor(10016), ground, 1.9);
        foreach (var target in targets)
        foreach (var id in new[] { 10069, 10454, 10455 })
            AddParticle(StripFor(id), target, 2);
        return 2;
    }
}
