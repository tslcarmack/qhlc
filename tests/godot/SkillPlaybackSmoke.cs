using Godot;
using Qhlc.Combat.Public;
using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;
using Qhlc.Game;
using System.Globalization;
using static Qhlc.Game.BattleFxPlayer;

public partial class SkillPlaybackSmoke : Node
{
    private static string Ms(double value) => (value * 1000).ToString("F1", CultureInfo.InvariantCulture);

    private static void Validate(int id, int team, Vector2 caster, Vector2[] targets, float scale,
        double impact, PlaybackEvent[] events)
    {
        const double epsilon = 0.0001;
        if (id == 14053)
        {
            var legs = events.Where(e => e.Sprite is 10049 or 10050 or 10051 or 10066)
                .GroupBy(e => e.Start).OrderBy(g => g.Key).ToArray();
            if (legs.Length != 4 || legs.Any(g => g.Select(e => e.Sprite).Distinct().Count() != 4 ||
                g.Any(e => Math.Abs(e.End - g.Key - 0.8) > epsilon ||
                    (e.Anchor - targets[0]).Length() > 80.01)) || Math.Abs(impact - 4.32) > epsilon ||
                Math.Abs(legs[^1].Max(e => e.End) - impact) > epsilon)
                throw new InvalidOperationException("Holy spirit orbit must finish around the target regardless of cast distance");
        }
        void Require(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException($"{id} team={team} n={targets.Length}: {reason}");
        }
        PlaybackEvent One(int sprite)
        {
            var found = events.Where(e => e.Sprite == sprite).ToArray();
            Require(found.Length == 1, $"expected one L{sprite}, got {found.Length}");
            return found[0];
        }
        void Each(int sprite, double at)
        {
            var hits = events.Where(e => e.Sprite == sprite).ToArray();
            Require(hits.Length == targets.Length && targets.All(t => hits.Count(e => e.Anchor == t &&
                Math.Abs(e.Start - at) < epsilon) == 1), $"L{sprite} target or timing mismatch");
        }
        foreach (var e in events)
        {
            Require(e.From.IsFinite() && e.To.IsFinite() && e.Anchor.IsFinite(), $"L{e.Sprite} invalid position");
            Require(e.Start >= -epsilon && e.End > e.Start && e.End <= 20, $"L{e.Sprite} invalid time span");
            Require(e.First >= 1 && e.Last >= 1 && Math.Max(e.First, e.Last) <= e.Frames, $"L{e.Sprite} invalid frame range");
        }
        var expectedSeal = id switch
        {
            10001 or 10002 or 10003 or 10004 => (10080, 1.05),
            11002 or 11003 or 11014 => (10070, 1.6),
            12001 or 12008 or 12010 => (10078, 1.0),
            13011 => (10077, 1.05),
            14008 or 14015 => (10079, 1.1),
            _ => (0, 0.0)
        };
        if (expectedSeal.Item1 != 0)
        {
            var opening = One(expectedSeal.Item1);
            Require(opening.Anchor == caster && Math.Abs(opening.Start) < epsilon && Math.Abs(opening.End - expectedSeal.Item2) < epsilon,
                "wrong opening seal, anchor or timer");
            if (id is not (13011 or 12008))
                Require(events.Where(e => e.Sprite != expectedSeal.Item1).All(e => e.Start + epsilon >= opening.End), "premature target layer");
        }
        if (id == 12001)
        {
            var shot = One(team == 0 ? 10134 : 10135);
            Require(events.Count(e => e.Sprite is 10134 or 10135) == 1 && shot.Mode == 4 && Math.Abs(shot.End - impact) < epsilon,
                "expected one directional projectile and landing hit");
            Each(10133, impact);
        }
        if (id == 14008)
        {
            Require(events.Count(e => e.Sprite is 10059 or 10060) == 1 && Math.Abs(impact - 2.06) < epsilon, "sleep facing or frame gate");
            Each(10016, impact);
        }
        if (id is 10001 or 10004 or 11014)
        {
            var hit = id == 10001 ? 1.45 : id == 10004 ? 1.33 : 2.05;
            Require(Math.Abs(impact - hit) < epsilon, "wrong frame relative to seal completion");
            Each(id == 11014 ? 10019 : 10016, hit);
        }
        if (id == 11002)
        {
            var wall = events.Where(e => e.Sprite == 10018).OrderBy(e => e.Start).ToArray();
            var shards = One(10019);
            Require(wall.Length == 2 && Math.Abs(wall[0].Start - 1.6) < epsilon &&
                Math.Abs(shards.Start - wall[0].Start) < epsilon && Math.Abs(wall[0].End - wall[1].Start) < epsilon &&
                wall[1].First == 8 && Math.Abs(wall[1].End - impact) < epsilon && Math.Abs(impact - 1.81) < epsilon &&
                Math.Abs(shards.To.X - targets[0].X - (team == 0 ? -15 : 15)) < epsilon,
                "wall and shards must form together and hand off to the persistent wall");
        }
        if (id == 12021)
        {
            var lights = events.Where(e => e.Sprite == 10277).GroupBy(e => e.Start).OrderBy(g => g.Key);
            var beams = events.Where(e => e.Sprite == 10278).OrderBy(e => e.Start).ToArray();
            var bursts = events.Where(e => e.Sprite == 10096).OrderBy(e => e.Start).ToArray();
            Require(lights.Select(g => g.Count()).SequenceEqual(new[] { 1, 2, 3, 4, 4 }) &&
                beams.Length == 4 && bursts.Length == 4 && Math.Abs(impact - beams[0].End) < epsilon &&
                beams.Zip(bursts).All(pair => Math.Abs(pair.First.End - pair.Second.Start) < epsilon) &&
                events.Count(e => e.Sprite == (team == 0 ? 10114 : 10113)) == 3,
                "sunlight sword lost a charge phase, directional slash or impact");
        }
        if (id == 11003)
        {
            var chain = events.Where(e => e.Sprite is 10013 or 10014).OrderBy(e => e.Start).ToArray();
            Require(chain.Length >= 1 && chain[^1].Anchor == targets[0] && Math.Abs(chain[^1].Start - impact) < epsilon, "missing sword tip");
            for (var i = 1; i < chain.Length; i++)
                Require(chain[i].Sprite != chain[i - 1].Sprite && Math.Abs(chain[i].Start - chain[i - 1].Start - 0.03) < epsilon, "sword sequence broken");
        }
        if (id == 12009)
        {
            var flashes = events.Where(e => e.Sprite == 10092).OrderBy(e => e.Start).ToArray();
            var bursts = events.Where(e => e.Sprite == 10133).OrderBy(e => e.Start).ToArray();
            var first = One(team == 0 ? 10149 : 10148);
            var second = One(team == 0 ? 10148 : 10149);
            Require(events.Length == 7 && flashes.Length == 3 && bursts.Length == 2, "missing fly-fire stages");
            Require(flashes[0].Anchor == caster && Math.Abs(flashes[0].Start) < epsilon &&
                Math.Abs(flashes[1].Start - 0.5) < epsilon, "wrong opening position or timer");
            var far = (flashes[1].Anchor - targets[0]) * scale;
            var near = (flashes[2].Anchor - targets[0]) * scale;
            Require((far + near).Length() < 0.01 && (far - new Vector2(53, 28) * (team == 0 ? -1 : 1)).Length() < 0.01,
                "wrong side or distance for fly-fire strikes");
            Require(flashes[1].Start < impact && Math.Abs(first.Start - impact) < epsilon &&
                flashes[2].Start + epsilon >= first.End && flashes[2].Start < second.Start, "incorrect strike order");
            foreach (var blade in new[] { first, second })
            {
                Require(Math.Abs((blade.To.X - targets[0].X) * scale - (blade.Sprite == 10149 ? -60 : 30)) < 0.01 &&
                    bursts.Any(e => e.Anchor == targets[0] && Math.Abs(e.Start - blade.Start) < epsilon), "blade or burst off target");
            }
        }
        if (id == 12010)
        {
            Require(events.Count(e => e.Sprite == 10069) == 3 && events.Count(e => e.Sprite == 10068) == 3, "missing flame wave");
            Each(10133, 1.56);
        }
        if (id == 12012)
        {
            var shots = events.Where(e => e.Mode == 3).OrderBy(e => e.Start).ToArray();
            var bursts = events.Where(e => e.Sprite == 10133).ToArray();
            Require(shots.Length == 6 && bursts.Length == 6 && shots.All(e => e.Sprite == (team == 0 ? 10114 : 10113)), "slash slots or facing");
            Require(targets.All(t => bursts.Any(e => e.Anchor == t)), "slash skipped a target");
            for (var i = 0; i < shots.Length; i++)
            {
                Require(Math.Abs(shots[i].Start - (0.8 + i * 0.1)) < epsilon, "slash cadence");
                Require(bursts[i].Start + epsilon >= shots[i].End && bursts[i].Start + epsilon >= shots[^1].Start, "early slash burst");
                var offset = (shots[i].Anchor - bursts[i].Anchor) * scale;
                Require(Math.Abs(offset.X - (team == 0 ? -100 : 100)) < 0.01, "slash stopped before passing target");
            }
            Require(Math.Abs(impact - bursts[0].Start) < epsilon, "incorrect first hit");
        }
        if (id == 13024)
        {
            Require(events.Length == 6, "three paired strikes expected");
            var target = targets[0];
            foreach (var e in events)
            {
                var centre = (e.To - target) * scale;
                Require(e.Anchor == target && centre.X >= -epsilon && centre.X < 30 &&
                    centre.Y >= -100 && centre.Y <= -25, $"L{e.Sprite} drawn outside victim: {centre}");
            }
            Vector2 At(double age) => (ShadowComboPlayback.PositionAt(caster, target, team, 1 / scale,
                impact + age, impact) - target) * scale;
            var near = At(0);
            Require(near.X * (team == 0 ? 1 : -1) > 0 && Math.Abs(near.Length() - 60) < 1, "wrong contact side");
            Require((At(0.25) + near).Length() < 0.01 && (At(0.75) - near).Length() < 0.01, "caster did not cross and return");
            Require((At(1.001) - new Vector2(20, -120)).Length() < 2 && At(1.25).Length() < 0.01, "missing overhead strike");
            for (var i = 0; i < 3; i++)
            {
                var pair = events.Where(e => Math.Abs(e.Start - impact - i * 0.5) < epsilon).Select(e => e.Sprite).ToHashSet();
                Require(pair.SetEquals(new[] { 10301, 10302, 10303 }.Where(s => s != 10303 - i)), "wrong strike pair or cadence");
            }
        }
        if (id == 13027)
        {
            var ball = One(10049);
            Require(One(10077).Anchor == caster && One(10137).Anchor == caster && ball.Mode == 3 &&
                Math.Abs(ball.Start - 0.6) < epsilon && Math.Abs(ball.End - impact) < epsilon, "storm ball launch or arrival");
            Each(10346, impact);
            Each(10417, impact);
            Each(10019, impact + 0.5);
            Each(10414, impact + 0.5);
        }
        if (id == 14036)
        {
            Each(10320, 0);
            Each(10329, 0.9);
            Each(10330, 0.9);
            Each(10295, 0.9);
            Each(team == 0 ? 10335 : 10336, 0.9);
            Require(events.Count(e => e.Sprite is 10335 or 10336) == targets.Length, "duplicate directional arrow");
        }
        if (id == 14046)
        {
            Each(10434, 0);
            Each(team == 0 ? 10523 : 10522, 0);
            Require(events.Length == 2 * targets.Length && events.All(e => Math.Abs(e.End - 0.8) < epsilon), "shield overlap or duration");
        }
        if (id is 20011 or 20012)
        {
            var flights = events.Where(e => e.Mode == 4).ToArray();
            Require(flights.Length == targets.Length && Math.Abs(flights.Min(e => e.End) - impact) < epsilon, "siege projectile count or hit");
            foreach (var target in targets)
            {
                var shot = flights.Single(e => e.Anchor == target);
                Require(events.Any(e => e.Anchor == target && e.Sprite == (id == 20011 ? 10040 : 10016) &&
                    Math.Abs(e.Start - shot.End) < epsilon), "siege burst missed its own landing");
            }
        }
        if (id == 10007)
        {
            var rock = One(team == 0 ? 10057 : 10058);
            var dust = One(10016);
            Require(events.Length == 3 && One(10080).Anchor == caster, "expected one rolling stone after charge");
            var path = rock.To - rock.From;
            Require(path.X * (team == 0 ? -1 : 1) > 0 && rock.Start < impact && impact < rock.End,
                "stone must roll from front to back during impact");
            Require((dust.To - dust.From).Normalized().IsEqualApprox(path.Normalized()) && dust.Start == rock.Start &&
                dust.Anchor == targets[0] && Math.Abs(dust.End - impact) < epsilon && rock.End > dust.End,
                "dust and stone desynchronized");
            var origin = rock.Anchor - path;
            foreach (var target in targets)
            {
                var offset = target - origin;
                Require(Math.Abs(offset.Cross(path.Normalized())) < 0.01 && offset.Dot(path) > 0 &&
                    offset.Dot(path) < path.LengthSquared(), "stone did not traverse occupied cell");
            }
        }
        if (id == 10005)
        {
            Require(One(10080).Anchor == caster, "missing throw seal");
            var stones = events.Where(e => e.Sprite == 10011).ToArray();
            var dust = events.Where(e => e.Sprite == 10016).ToArray();
            Require(stones.Length == 3 && stones.Select(e => e.Anchor).Distinct().Count() == 3, "expected three separate landings");
            Require(stones.Select(e => e.From).Distinct().Count() == 1 && stones.All(e => e.Mode == 4 &&
                e.Start > 0.8 && Math.Abs(e.Start - stones[0].Start) < epsilon && Math.Abs(e.End - impact) < epsilon), "throw not synchronized");
            Require(targets.All(t => stones.Any(e => e.Anchor == t)), "stone missed an occupied cell");
            Require(dust.Length == 3 && stones.All(stone => dust.Any(e => e.Anchor == stone.Anchor &&
                Math.Abs(e.Start - impact) < epsilon && e.First == 1 && e.Last == 15 && Math.Abs(e.End - impact - 0.9) < epsilon)), "dust timing mismatch");
        }
        if (id is 20036 or 20039)
        {
            Each(10000, impact);
            var bolts = events.Where(e => e.Mode == 4).ToArray();
            Require(bolts.Length == targets.Length && bolts.All(e => e.First == 3 && e.Last == 3 &&
                e.Sprite == (team == 0 ? 10072 : 10073) && Math.Abs(e.End - impact) < epsilon), "incorrect bolt or late spark");
        }
        if (id is 20023 or 20047)
        {
            if (id == 20047) Require(One(10079).Anchor == caster && Math.Abs(impact - 0.8) < epsilon, "missing poison seal");
            Require(targets.All(t => events.Any(e => e.Sprite == 10049 && e.Anchor == t && Math.Abs(e.Start - impact) < epsilon)), "poison missed a target");
        }
        if (id == 12028)
        {
            var split = One(10328).Start;
            Require(split > 0 && split < impact && Math.Abs(One(10352).End - split) < epsilon, "magma split timing");
            foreach (var sprite in new[] { 10453, 10530, 10016 }) Each(sprite, impact);
        }
        if (id == 21010)
        {
            Require(One(team == 0 ? 10550 : 10551).Anchor == caster, "missing punch windup");
            Each(10000, impact);
        }
        if (id == 21015)
        {
            Require(events.Count(e => e.Mode == 3 && Math.Abs(e.End - impact) < epsilon) == 2, "strike layers desynchronized");
            Each(10642, impact);
            Each(10012, impact + 0.4);
            Require(events.Where(e => e.Sprite == 10012).All(e => e.First > e.Last), "ice must play backwards");
        }
        if (id == 12002)
        {
            var ignition = One(10037);
            Require(ignition.Anchor == targets[0] && ignition.Start > 0 && Math.Abs(ignition.End - impact) < epsilon,
                "ignition must be replaced at impact");
            Each(10055, impact);
        }
        if (id == 12006)
        {
            Each(10000, impact);
            var spark = One(10000);
            Require(spark.First == 1 && spark.Last == 4 && spark.IntervalMs == 40 && impact > 0.2,
                "critical strike needs an approach and one four-frame spark");
        }
        if (id is 12004 or 12007)
        {
            Require(One(10078).Anchor == caster && impact > 0.8, "fireball skipped charge or flight");
            var bursts = events.Where(e => e.Sprite == (id == 12007 ? 10104 : 10096)).ToArray();
            Require(bursts.Length == 5 && bursts.Select(e => e.Start).Distinct().Count() == 5 &&
                Math.Abs(bursts[0].Start - impact) < epsilon && bursts.All(e => e.Anchor == targets[0]),
                "fireball must burst five times on the same target");
        }
        if (id == 12005)
        {
            var wheel = One(10041);
            var flame = One(10040);
            Require((wheel.First, wheel.Last) == (team == 0 ? (1, 16) : (16, 32)) &&
                wheel.Mode == 3 && flame.Mode == 3 && wheel.Anchor == flame.Anchor &&
                Math.Abs(wheel.End - impact) < epsilon && Math.Abs(flame.End - impact) < epsilon &&
                Math.Abs(flame.From.X - wheel.From.X - (team == 0 ? 40 : -40)) < epsilon,
                "fire wheel facing, tail offset or arrival mismatch");
            Each(10098, impact);
        }
        if (id == 13014)
        {
            Require(One(10077).Anchor == caster, "charge is not at caster");
            Each(10001, impact);
        }
        if (id == 12008)
        {
            var wheels = events.Where(e => e.Mode == 3 && e.Sprite == 10087).ToArray();
            Require(wheels.Select(e => Math.Round(e.Start, 3)).SequenceEqual(new[] { 1.2, 1.3, 1.4 }), "wheel launch gates");
            Require(wheels.Length == 3 && events.Count(e => e.Sprite == 10104) == 3, "missing wheel or burst");
            foreach (var wheel in wheels)
            {
                Require(events.Any(e => e.Sprite == (team == 0 ? 10088 : 10089) && e.Mode == 3 && e.From == wheel.From && e.To == wheel.To && e.End == wheel.End), "wheel lost flame overlay");
                Require(events.Any(e => e.Sprite == 10104 && Math.Abs(e.Start - wheel.End) < epsilon), "wheel burst before landing");
            }
        }
        if (id is 23004 or 23018 or 21011 or 10031)
        {
            var flights = events.Where(e => e.Mode == 3).ToArray();
            Require(flights.Length > 0 && flights.All(e => Math.Abs(e.End - impact) < epsilon), "missing flight or mistimed landing");
            if (id == 21011) { Each(10055, impact); Each(10274, impact); }
            if (id is 23004 or 23018) Require(One(10812).Anchor == caster && flights.All(e => e.First == 8 && e.Last == 8), "voodoo missing release");
        }
        if (id is 10009 or 10014 or 11030 or 11031)
        {
            Require(One(id < 11000 ? 10080 : 10070).Anchor == caster && Math.Abs(impact - 0.8) < epsilon, "missing caster charge");
            int[] layers = id switch { 10009 => [10127, 10045], 10014 => [10131, 10045], 11030 => [10420, 10404], _ => [10094, 10401, 10022, 10404] };
            foreach (var layer in layers) Each(layer, impact);
        }
        if (id is 10008 or 11011 or 23006)
        {
            var hail = id == 11011;
            var skull = id == 23006;
            var initial = hail ? 1.0 : 0.0;
            var baseSprite = hail ? 10042 : skull ? 10804 : 10061;
            if (hail) Require(One(10070).Anchor == caster, "missing hail charge");
            var rocks = events.Where(e => e.Mode == 3).OrderBy(e => e.Start).ToArray();
            Require(rocks.Length == 10 && events.Length == (hail ? 31 : 30), "expected two five-projectile volleys with paired landing effects");
            var first = rocks.Take(5).ToArray();
            var second = rocks.Skip(5).ToArray();
            Require(first.All(e => Math.Abs(e.Start - initial) < epsilon) && second.All(e => Math.Abs(e.Start - first.Max(p => p.End)) < epsilon), "overlapping volleys");
            Require(first.Any(e => e.Anchor == targets[0] && Math.Abs(e.End - impact) < epsilon), "damage missed the primary landing");
            foreach (var wave in new[] { first, second })
            {
                Require(wave.Select(e => e.Anchor).Distinct().Count() == 5, "duplicate landing");
                foreach (var rock in wave)
                {
                    var delta = (rock.To - rock.From) * scale;
                    Require(rock.Sprite >= baseSprite && rock.Sprite < baseSprite + 3 && rock.First == rock.Last && rock.First == 2 - team, "wrong projectile frame");
                    Require(delta.Y > 0 && (team == 0 ? delta.X < 0 : delta.X > 0), "wrong flight direction");
                    Require(rock.Anchor == targets[0] || Math.Abs(rock.Anchor.DistanceTo(targets[0]) * scale - 75) < 0.01, "incorrect spread");
                    var landing = events.Where(e => e.Anchor == rock.Anchor && Math.Abs(e.Start - rock.End) < epsilon).ToArray();
                    Require(landing.Any(e => e.Sprite == (hail ? 10045 : skull ? 10802 : 10008) && e.First == (hail ? 14 : 10) && e.Last == (hail ? 26 : 15)), "missing debris");
                    Require(landing.Any(e => e.Sprite == (skull ? 10803 : 10052) && e.Frames == 10 && Math.Abs(e.End - e.Start - 0.25) < epsilon), "missing sand");
                }
            }
        }
        if (id == 10011)
        {
            var seal = One(10080);
            var fall = events.Single(e => e.Sprite == 10015 && e.Mode == 3);
            var rest = events.Single(e => e.Sprite == 10015 && e.Mode == 1);
            var dust = One(10016);
            Require(seal.Anchor == caster && Math.Abs(seal.End - fall.Start) < epsilon &&
                ((fall.To - fall.From) * scale).IsEqualApprox(Vector2.Down * 200), "incorrect drop");
            Require(Math.Abs(fall.End - impact) < epsilon && Math.Abs(rest.Start - impact) < epsilon &&
                Math.Abs(dust.Start - impact) < epsilon && Math.Abs(rest.End - dust.End) < epsilon, "incorrect landing");
        }
        if (id == 10013)
        {
            Require(One(10080).Anchor == caster && impact > 0.8 && events.Max(e => e.End) > impact, "charge or crossing missing");
            Require(events.Where(e => e.Sprite == 10016).Select(e => e.First).Distinct().Order().SequenceEqual(new[] { 3, 5, 7 }), "missing hoof trail");
        }
        if (id == 11005)
        {
            var water = One(10046);
            Require(events.Length == 1 && water.Anchor == targets[0] && water.Mode == 2 &&
                ((water.To - targets[0]) * scale - new Vector2(0, -85)).Length() < 0.01,
                "water column must grow from the target's feet");
            Require(water.First == 1 && water.Last == 13 && water.IntervalMs == 80 &&
                Math.Abs(water.Start - impact) < epsilon && Math.Abs(water.End - impact - 1.04) < epsilon,
                "fountain strip or timing mismatch");
        }
        if (id is 10006 or 10021)
        {
            var cracks = events.Where(e => e.Sprite == 10010).OrderBy(e => e.Start).ToArray();
            Require(cracks.Length == 3 && events.All(e => e.Anchor == targets[0]), "expected three ground cracks at victim");
            var xs = cracks.Select(e => (int)Math.Round((e.To.X - targets[0].X) * scale)).ToArray();
            Require(xs.Order().SequenceEqual(new[] { -25, 10, 30 }), "overlapping or misplaced cracks");
            if (id == 10006)
                Require(events.Length == 5 && events.All(e => Math.Abs(e.Start - impact) < epsilon) &&
                    Math.Abs((One(10085).To.X - One(10086).To.X) * scale - 10) < 0.01, "ground teeth out of sync");
            else
            {
                Require(events.Length == 9 && xs.SequenceEqual(new[] { -25, 30, 10 }), "earth sword order");
                for (var i = 0; i < 3; i++)
                {
                    var wave = events.Where(e => Math.Abs(e.Start - impact - 0.08 * i) < epsilon).ToArray();
                    Require(wave.Length == 3 && wave.Any(e => e.Sprite == 10267) &&
                        wave.Any(e => e.Sprite == 10008 && e.First == (i == 1 ? 7 : 6)), "wrong earth sword wave or debris frames");
                }
            }
        }
        if (id == 12015)
        {
            var light = events.Where(e => e.Sprite == 10110).OrderBy(e => e.Start).ToArray();
            Require(light.Length == 3 && light[0].Anchor == caster && light[0].Mode == 2 && light[1].Mode == 4 &&
                light[2].Mode == 2 && light[2].Anchor == targets[0] && light[0].To.IsEqualApprox(light[1].From) &&
                light[1].To.IsEqualApprox(light[2].To) && Math.Abs(light[1].Start - 0.1) < epsilon &&
                Math.Abs(light[1].End - impact) < epsilon && Math.Abs(light[2].Start - impact) < epsilon, "through lost a stage");
        }
        if (id is >= 10016 and <= 10019)
        {
            var swings = events.Where(e => e.First == 4 && e.Last == 1).OrderBy(e => e.Start).ToArray();
            Require(swings.Length == 3, "expected three rocky slams");
            for (var i = 0; i < swings.Length; i++)
            {
                var at = swings[i].Start;
                var first = 1 + i * (id == 10019 ? 2 : 1);
                Require(Math.Abs(at - impact - i * (id == 10019 ? 0.7 : 0.8)) < epsilon &&
                    events.Count(e => e.Sprite == 10171 && e.First == first && e.Last == first + 1 &&
                        Math.Abs(e.Start - at) < epsilon) == (id == 10016 ? 1 : 2) &&
                    events.Count(e => e.Sprite == 10016 && Math.Abs(e.Start - at) < epsilon) ==
                        (id == 10016 ? 1 : id == 10019 ? 3 : 2), "rocky swing or ground layer missing");
            }
        }
        if (id is >= 11016 and <= 11019 or >= 23011 and <= 23014)
        {
            Require(Math.Abs(impact - 3.92) < epsilon && events.Count(e => e.Mode == 1 && e.End > impact + 2) == 1,
                "tide charge or sustained body missing");
            Each(id < 20000 ? 10094 : 10882, impact);
        }
        if (id is 13015 or 13018)
        {
            var end = id == 13015 ? (team == 0 ? 10214 : 10192) : (team == 0 ? 10207 : 10184);
            var tail = events.Where(e => e.Sprite == end).TakeLast(3).Select(e => e.End - e.Start).ToArray();
            Require(tail.Length == 3 && tail[0] > tail[1] && tail[1] > tail[2] && Math.Abs(One(10020).Start - impact) < epsilon,
                "dragon tail lost acceleration");
        }
        if (id is 13016 or 13017)
        {
            var parts = events.Where(e => e.Sprite is >= 10193 and <= 10200 or >= 10215 and <= 10221).ToArray();
            int[] expected = team == 0 ? [10215, 10216, 10217, 10218, 10219, 10220, 10221, 10221, 10221, 10221]
                : [10193, 10194, 10195, 10196, 10197, 10198, 10199, 10200, 10200, 10200];
            Require(parts.Select(e => e.Sprite).SequenceEqual(expected), "dragon facing or closing sequence");
            Require(One(10027) is { First: 24, Last: 1 } && Math.Abs(parts[0].Start - 0.45) < epsilon,
                "dragon portal timing");
            Require(parts.Zip(parts.Skip(1)).All(p => Math.Abs(p.First.End - p.Second.Start) < epsilon), "dragon segments overlap");
            Require(Math.Abs(parts[6].Start - impact) < epsilon && Math.Abs(One(10020).Start - impact) < epsilon,
                "dragon lift mismatch");
        }
        if (id is 12017 or 12018 or 22012 or 22013)
        {
            var tiger = id >= 22012;
            var sprites = events.Where(e => e.Sprite is 10166 or 10168 or 10900 or 10901).ToArray();
            var expected = tiger ? (team == 0 ? 10901 : 10900) : (team == 0 ? 10168 : 10166);
            Require(sprites.Length == (tiger ? 3 : 2) && sprites.All(e => e.Sprite == expected), "summon facing");
            var flight = sprites[^1];
            Require(flight.Start > 2.7 && flight.Start < impact && Math.Abs(sprites[^2].End - flight.Start) < epsilon,
                "summon skipped windup");
            if (tiger) Require(sprites[0].Last == 1 && sprites[1].Last == 5 && flight is { First: 6, Last: 14, Mode: 4 }
                && impact >= flight.End && flight.Anchor == targets[0], "tiger leap");
            else Require(flight is { First: 1, Last: 1, Mode: 3 } && Math.Abs(impact - flight.Start - 0.888) < epsilon,
                "phoenix sweep");
            var trail = events.Where(e => e.Sprite == (tiger ? 10896 : 10171)).ToArray();
            Require(trail.Length == 6 && trail[0].Anchor != trail[1].Anchor && trail[0].Start < trail[2].Start &&
                trail[2].Start < trail[4].Start && Math.Abs(trail[4].Start - impact) < epsilon &&
                trail.TakeLast(2).All(e => e.Anchor.IsEqualApprox(targets[0])), "paired waves do not converge");
            Each(tiger ? 10899 : 10133, trail[2].Start);
        }
        if (id is 12016 or 12019 or 22011 or 22014)
        {
            var tiger = id >= 22011;
            var pair = id switch { 12016 => (10161, 10167), 12019 => (10160, 10176), 22011 => (10894, 10895), _ => (10902, 10903) };
            var birds = events.Where(e => e.Sprite == pair.Item1 || e.Sprite == pair.Item2).OrderBy(e => e.Start).ToArray();
            Require(birds.Length == (tiger ? 3 : 2) && birds.All(e => e.Sprite == (team == 0 ? pair.Item2 : pair.Item1)), "wrong summon orientation");
            Require(One(tiger ? 10892 : 10165).Anchor == caster && One(tiger ? 10893 : 10170).Anchor == caster, "summon not anchored at caster");
            Require(birds[0].Start < epsilon && birds[^1].Start >= 2.67 && Math.Abs(birds[0].End - birds[1].Start) < epsilon,
                "missing reveal or hold");
            Require(birds[^1].Mode == (tiger ? 4 : 3) && impact > birds[^1].Start &&
                (birds[^1].To.X - birds[^1].From.X) * (team == 0 ? -1 : 1) > 0, "wrong flight or early damage");
            var trails = events.Where(e => e.Sprite == (tiger ? 10896 : 10171)).ToArray();
            Require(trails.Length == (id is 12016 or 22011 ? 2 : 8), "incomplete rush tracks");
            Each(tiger ? 10899 : 10133, trails.Select(e => e.Start).Distinct().Order().ElementAt(^2));
        }
        if (id == 12014)
        {
            var drop = One(10056);
            var burst = One(10140);
            Require(One(10078).Anchor == caster && Math.Abs(drop.Start - 0.8) < epsilon, "wrong charge");
            Require(Math.Abs(drop.End - burst.Start) < epsilon && Math.Abs(impact - 0.95) < epsilon &&
                Math.Abs(burst.Start - impact) < epsilon, "burst out of sync");
            var expected = team == 0 ? new Vector2(236, 260) : new Vector2(570, 440);
            Require((burst.Anchor * scale + BattleLayout.Origin).IsEqualApprox(expected) && drop.Anchor == burst.Anchor &&
                ((drop.To - drop.From) * scale).IsEqualApprox(Vector2.Down * 150), "incorrect field coordinates");
        }
        if (id == 14060)
            foreach (var sprite in new[] { 10069, 10454, 10455 }) Each(sprite, impact);
        if (id == 10010) Require(One(10007).Anchor == targets[0], "duplicate or misplaced dome");
        if (id is 11014 or 20026)
        {
            Each(10012, impact - 0.45);
            Each(10019, impact);
        }
        if (id == 12003)
        {
            var projectiles = events.Where(e => e.Mode == 4).ToArray();
            Require(projectiles.Length == targets.Length && projectiles.All(e => Math.Abs(e.End - impact) < epsilon), "arrows desynchronized");
            foreach (var arrow in projectiles)
            {
                var delta = (arrow.To - arrow.From).Abs() * scale;
                var distance = Math.Max(delta.X, delta.Y);
                if (distance > 18) Require(Math.Abs(distance / (arrow.End - arrow.Start) - 360) < 0.1, "arrow speed changed with formation");
            }
            Each(10101, impact);
        }
    }

    private static void CheckHorses(BattleFxPlayer fx, int team)
    {
        var horses = Enumerable.Range(0, 5).Select(i => fx.GetNode<Sprite2D>($"ArmyHorse{i}")).ToArray();
        fx._Process(0.79);
        if (horses.Any(h => h.Visible)) throw new InvalidOperationException("early horses");
        fx._Process(0.05);
        var start = horses[2].Position;
        var frame = horses[2].Texture;
        fx._Process(0.12);
        var travel = (horses[2].Position - start) * (team == 0 ? -1 : 1);
        if (horses.Any(h => !h.Visible || h.Texture == null) || horses.Select(h => h.Position).Distinct().Count() != 5 ||
            travel.X <= 0 || travel.Y <= 0 || frame == horses[2].Texture) throw new InvalidOperationException("missing moving horse formation");
    }

    private static void CheckCart(BattleFxPlayer fx, Vector2 caster, int team, PlaybackEvent[] events)
    {
        var cart = fx.GetNode<Sprite2D>("ThrowStoneCart");
        var stone = events.First(e => e.Sprite == 10011);
        var scale = fx.ActorScale;
        var rear = team == 0 ? 1 : -1;
        if (cart.Visible || cart.Texture != null) throw new InvalidOperationException("Cart visible before entry");
        fx._Process(0.82);
        var entry = (cart.Position - caster) * scale * rear;
        if (!cart.Visible || cart.Texture == null || entry.X <= 67 || entry.Y <= 35 ||
            !cart.Scale.IsEqualApprox(Vector2.One / scale) || cart.ZIndex + fx.ZIndex > 0)
            throw new InvalidOperationException($"Cart did not enter behind caster: {entry}");
        fx._Process(stone.Start - 0.82 - 0.005);
        var dock = cart.Position;
        var ready = cart.Texture;
        if (!((dock - caster) * scale * rear).IsEqualApprox(new Vector2(67, 35)) || ready == null)
            throw new InvalidOperationException("Missing stationary pose");
        fx._Process(0.01);
        var launch = stone.From - (stone.To - stone.Anchor);
        if (!cart.Visible || cart.Texture == null || cart.Texture == ready || cart.Position != dock ||
            !((dock - launch) * scale).IsEqualApprox(Vector2.Down * 70) ||
            cart.Texture.GetHeight() != (team == 0 ? 118 : 122))
            throw new InvalidOperationException("Wrong arm frame or stone origin at release");
        var poses = new HashSet<Texture2D> { ready, cart.Texture };
        for (var i = 0; i < 3; i++)
        {
            fx._Process(0.23);
            if (!cart.Visible || cart.Texture == null || !poses.Add(cart.Texture))
                throw new InvalidOperationException("Missing cart follow-through");
        }
        var last = cart.Texture;
        fx._Process(0.23);
        if (cart.Texture != last) throw new InvalidOperationException("Cart did not hold last pose");
    }

    /// <summary>按原始指令启动四系各档召唤，验证实际分派、音效队列和单次结算。</summary>
    private static void CheckSummonLevels(BattleFxPlayer fx, Battle battle, BattleProfiles profiles)
    {
        foreach (var id in new[] { 10016, 11016, 12016, 13015 })
        {
            for (var stage = 0; stage < 4; stage++)
            {
                var actor = BattleUnit.Create(1, "caster", skillRanks: new Dictionary<int, int> { [id] = 1 + 3 * stage });
                var skill = battle.Skills[id].For(actor);
                var positions = Enumerable.Range(0, skill.TargetCount)
                    .Select(i => new Vector2(-150 + 50 * (i / 5), -100 + 40 * (i % 5))).ToArray();
                var hits = 0;
                fx.Play(skill, new Vector2(145, 61), positions, 0, false, profiles.StrikeSeconds, () => hits++);
                if (fx.ActivePlayback != $"Skill{id}" || fx.ResolvedPlayback != $"Skill{id + stage}" ||
                    fx.LastVisualId != id + stage || fx.Audio.Scheduled.Count == 0)
                    throw new InvalidOperationException($"召唤形态或音效错误 {id}:{stage}");
                for (var frame = 0; fx.IsPlaying() && frame < 400; frame++) fx._Process(1.0 / 30);
                if (fx.IsPlaying() || hits != 1 || fx.Audio.Played != fx.Audio.Scheduled.Count)
                    throw new InvalidOperationException($"召唤结算错误 {id}:{stage}");
            }
        }
        GD.Print("summon levels: 16 PASS");
    }

    private static void CheckRandomSelection(BattleFxPlayer fx, Battle battle, BattleProfiles profiles)
    {
        var row = battle.Skills[12035].Row;
        foreach (var id in new[] { 12022, 12009 })
        {
            var chosen = battle.Skills[id];
            var skill = new BattleSkill(row, chosen.Effects, chosen.TargetCount, id);
            var hits = 0;
            var hit = fx.Play(skill, new Vector2(145, 61), [new Vector2(-145, -61)], 0, false,
                profiles.StrikeSeconds, () => hits++);
            var audio = fx.Audio.Scheduled;
            if (fx.ActivePlayback != "Skill12035" || fx.ResolvedPlayback != $"Skill{id}" ||
                (id == 12022 ? audio.Count != 1 || audio[0].At >= hit : audio.Count != 2 || audio[0].At != hit))
                throw new InvalidOperationException($"Random skill failed to switch to {id}");
            for (var frame = 0; fx.IsPlaying() && frame < 300; frame++) fx._Process(1.0 / 30);
            if (fx.IsPlaying() || hits != 1 || fx.Audio.Played != audio.Count)
                throw new InvalidOperationException($"Random skill did not finish {id}");
        }
    }

    /// <summary>在己方分层与敌方整图上检查旋风转身、受击不中断、解除与倒地复位。</summary>
    private void CheckWhirlwindStatus(string root, BattleFxPlayer fx)
    {
        foreach (var team in new[] { 0, 1 })
        {
            var unit = BattleUnit.Create(1, "target", team);
            var actor = new BattleActorView(root, new(2000, 0, new Dictionary<int, int>(), team == 0 ? 0 : 1156), unit, fx);
            AddChild(actor);
            var status = actor.GetNode<BattleStatusView>("Statuses");
            var wind = status.GetNode<Sprite2D>("Whirlwind");
            var body = actor.SkillMotion.GetChild<Sprite2D>(0);
            void Tick(double time)
            {
                actor.Tick(time, 0.05);
                status._Process(0.05);
            }

            Tick(0);
            var idle = body.Texture;
            unit.Statuses[BattleStatus.Whirlwind] = 2;
            actor.PlayAction(BattlePose.Hurt, 0.26);
            var facings = new HashSet<Texture2D>();
            for (var i = 0; i < 16; i++)
            {
                Tick(i * 0.05);
                if (!wind.Visible || wind.Texture == null || body.Offset.Y >= 0 || fx.IsPlaying())
                    throw new InvalidOperationException("Whirlwind stopped during a hit or held the action queue");
                facings.Add(body.Texture);
            }
            if (facings.Count != 8) throw new InvalidOperationException($"Whirlwind team {team}: {facings.Count} facings");
            unit.Statuses.Remove(BattleStatus.Whirlwind);
            Tick(0.8);
            if (wind.Visible || body.Offset != Vector2.Zero || body.Texture != idle)
                throw new InvalidOperationException("Whirlwind did not release the actor");
            unit.Statuses[BattleStatus.Whirlwind] = 1;
            Tick(0.85);
            if (!wind.Visible || wind.Frame != 0) throw new InvalidOperationException("Whirlwind did not restart");
            unit.Hp = 0;
            Tick(0.9);
            if (wind.Visible || body.Offset != Vector2.Zero) throw new InvalidOperationException("Whirlwind survived defeat");
            actor.Free();
        }
        GD.Print("Whirlwind status: PASS");
    }

    /// <summary>用真实人物帧检查湧泉的顶升、四段横摆、双向倒地和退水回落。</summary>
    private void CheckFountain(string root, BattleFxPlayer fx, BattleSkill skill)
    {
        foreach (var team in new[] { 0, 1 })
        {
            var unit = BattleUnit.Create(1, "target", team);
            var target = new BattleActorView(root, new(2000, 0, new Dictionary<int, int>(), team == 0 ? 0 : 1156), unit, fx);
            AddChild(target);
            var slot = new Vector2(150, 70) * (team == 0 ? 1 : -1);
            target.SetHome(slot);
            target.Tick(0, 0);
            var body = target.SkillMotion.GetChild<Sprite2D>(0);
            var idle = body.Texture;
            var hits = 0;
            var impact = fx.Play(skill, -slot, [slot], 1 - team, false, 0.3, () => hits++, views: [target]);
            var clock = 0.0;
            void Sample(double time, float x, float y)
            {
                var delta = impact + time - clock;
                clock += delta;
                fx._Process(delta);
                target.Tick(clock, delta);
                if (target.Position != slot || target.SkillMotion.Position.DistanceTo(new(x, y)) > 0.01 || hits != 1)
                    throw new InvalidOperationException($"Fountain team={team} t={time}: {target.SkillMotion.Position}, hits={hits}");
            }

            Sample(0.15, 0, -54);
            const double top = 118 / 360.0;
            Sample(top + 1.0 / 6, 20, -118);
            Sample(top + 2.0 / 6, 0, -118);
            var left = body.Texture;
            Sample(top + 3.0 / 6, -20, -118);
            Sample(top + 3.5 / 6, -10, -118);
            var right = body.Texture;
            if (left == right || left == idle || right == idle)
                throw new InvalidOperationException("Fountain must show both knockdown directions");
            Sample(1.04, 0, -118);
            Sample(1.14, 0, -46);
            Sample(1.24, 0, 0);
            if (body.Texture != (team == 0 ? left : right))
                throw new InvalidOperationException("Fountain landed facing the wrong side");
            Sample(2, 0, 0);
            target.Tick(0, 0);
            if (fx.IsPlaying() || target.Knockdown != null || body.Texture != idle)
                throw new InvalidOperationException("Fountain did not release the target");
            target.Free();
        }
        GD.Print("Fountain motion: PASS");
    }

    public override void _Ready()
    {
        try
        {
            var root = NtsPaths.ResolveAssetsRoot();
            var rows = SkillTable.Load(root);
            var battle = new Battle([BattleUnit.Create(1, "a")], [BattleUnit.Create(2, "b", team: 1)], rows, selection: new Random(1));
            battle.BeginInteractiveRound();
            var profiles = BattleProfiles.Load();
            var fx = new BattleFxPlayer(root);
            AddChild(fx);
            CheckWhirlwindStatus(root, fx);
            CheckFountain(root, fx, battle.Skills[11005]);
            EarthReactionChecks.Run(this, root, fx, battle);
            CheckRandomSelection(fx, battle, profiles);
            CheckSummonLevels(fx, battle, profiles);
            using var levels = Godot.FileAccess.Open("res://.godot/skill-levels.csv", Godot.FileAccess.ModeFlags.Write);
            levels.StoreCsvLine(["id", "name", "level", "maxLevel", "visualId", "targets", "sp", "turns", "charges", "chanceOverride", "localPower", "levelSource"]);
            using var strips = Godot.FileAccess.Open("res://.godot/skill-strips.csv", Godot.FileAccess.ModeFlags.Write);
            strips.StoreCsvLine(["id", "name", "visualId", "sprite", "frames", "frameSource", "intervalMs", "pixelsPerMs", "call"]);
            using var report = Godot.FileAccess.Open("res://.godot/skill-coverage.csv", Godot.FileAccess.ModeFlags.Write);
            using var trace = Godot.FileAccess.Open("res://.godot/skill-timelines.csv", Godot.FileAccess.ModeFlags.Write);
            using var details = Godot.FileAccess.Open("res://.godot/skill-events.csv", Godot.FileAccess.ModeFlags.Write);
            using var routes = Godot.FileAccess.Open("res://.godot/skill-routes.csv", Godot.FileAccess.ModeFlags.Write);
            routes.StoreCsvLine(["id", "visual", "team", "targets", "formationSize", "source", "impactMs", "playback", "style", "pose", "skillClass"]);
            details.StoreCsvLine(["id", "visual", "team", "targets", "formationSize", "source", "impactMs", "kind", "atMs", "asset", "mode", "first", "last", "frames", "intervalMs", "endMs", "anchor"]);
            trace.StoreCsvLine(["id", "visual", "team", "targets", "formationSize", "source", "impactMs", "startMs", "endMs", "sprite", "mode", "first", "last", "x", "y"]);
            var failures = new List<string>();
            var runs = 0;
            report.StoreCsvLine(["id", "name", "use", "effects", "targets", "motion", "source", "visualId", "impact"]);
            var counts = new Dictionary<string, int>();
            foreach (var row in rows.OrderBy(row => row.Id))
            {
                var usage = SkillCatalog.Default.Usage(row).ToString();
                if (!battle.Skills.TryGetValue(row.Id, out var skill))
                {
                    report.StoreCsvLine([row.Id.ToString(), row.Name, usage, "", "", "", "not-cast", "", ""]);
                    continue;
                }
                for (var level = 1; level <= Math.Max(1, row.MaxLevel); level++)
                {
                    var actor = BattleUnit.Create(1, "caster", skillRanks: new Dictionary<int, int> { [row.Id] = level });
                    var resolved = skill.For(actor);
                    levels.StoreCsvLine([row.Id.ToString(), row.Name, resolved.Level.ToString(), row.MaxLevel.ToString(),
                        resolved.PresentationId.ToString(), resolved.TargetCount.ToString(), actor.SpCost(resolved).ToString(),
                        resolved.StatusTurns?.ToString() ?? "", resolved.StatusCharges?.ToString() ?? "",
                        resolved.StatusProbability?.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) ?? "",
                        resolved.PowerMultiplier?.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) ?? "",
                        resolved.LevelSource]);
                }
                var motion = profiles.Motion(skill.PresentationId);
                foreach (var stage in fx.StagesFor(skill.PresentationId))
                {
                    var source = stage.Frames == 0 ? "detected" : stage.SharedFrames ? "same-bitmap" : stage.Call != null ? "indexed" : "program";
                    strips.StoreCsvLine([row.Id.ToString(), row.Name, skill.PresentationId.ToString(), stage.Sprite.ToString(),
                        stage.Frames == 0 ? "" : stage.Frames.ToString(), source,
                        stage.Frames == 0 || stage.SharedFrames ? "" : stage.Interval.ToString(),
                        stage.PixelsPerMs?.ToString(CultureInfo.InvariantCulture) ?? "", stage.Call ?? ""]);
                }
                foreach (var team in new[] { 0, 1 })
                    foreach (var count in new[] { skill.TargetCount, 1 }.Distinct())
                        foreach (var formation in new[] { count, BattleFormation.Capacity }.Distinct())
                        {
                            runs++;
                            var friendly = skill.Effect is SkillEffect.Buff or SkillEffect.Cleanse or SkillEffect.Heal or SkillEffect.RestoreSp or SkillEffect.Revive;
                            var crowded = BattleLayout.Crowded(formation, formation);
                            var positions = Enumerable.Range(0, count).Select(i => BattleLayout.Home(
                                BattleUnit.Create(i + 1, "target", team: friendly ? team : 1 - team, slot: formation - count + i), formation, crowded)).ToArray();
                            if (skill.PresentationId == 10007 && positions.Length == 2)
                            {
                                var column = formation == 2 ? 0 : BattleFormation.Columns - 1;
                                for (var i = 0; i < 2; i++)
                                {
                                    var rowIndex = formation == 2 ? i : 1 - i;
                                    var slot = rowIndex * BattleFormation.Columns + column;
                                    positions[i] = BattleLayout.Home(BattleUnit.Create(10 + i, "target", team: 1 - team, slot: slot), BattleFormation.Capacity, true);
                                }
                            }
                            if (skill.PresentationId == 10005 && positions.Length == 3)
                                (positions[0], positions[1]) = (positions[1], positions[0]);
                            var notifications = 0;
                            var home = BattleLayout.Home(BattleUnit.Create(1, "caster", team: team), formation, crowded);
                            var caster = motion.Destination(new Vector2(1, 0.32f).Normalized() * (team == 0 ? 1 : -1), positions[0]) ?? home;
                            var impact = fx.Play(skill, caster, positions, team, motion.Pose == BattlePose.Strike, profiles.StrikeSeconds,
                                () => notifications++, home, BattleFormation.Cell(formation - count).Row);
                            var events = fx.Snapshot();
                            string[] key = [row.Id.ToString(), skill.PresentationId.ToString(), team.ToString(), count.ToString(), formation.ToString(), fx.LastSource, Ms(impact)];
                            if (fx.ActivePlayback != $"Skill{row.Id}" || fx.ResolvedPlayback != $"Skill{skill.PresentationId}")
                                throw new InvalidOperationException($"{row.Id}: dispatched {fx.ActivePlayback} for visual {skill.PresentationId}");
                            routes.StoreCsvLine([.. key, fx.ActiveBehavior, fx.ActiveStyle, motion.Pose.ToString(), fx.ActivePlayback]);
                            details.StoreCsvLine([.. key, "cast", "0", "", "", "", "", "", "", "", ""]);
                            foreach (var e in events)
                            {
                                var targetIndex = Array.IndexOf(positions, e.Anchor);
                                var anchor = e.Anchor == caster ? (targetIndex < 0 ? "caster" : $"caster+target{targetIndex}")
                                    : targetIndex >= 0 ? $"target{targetIndex}" : "field";
                                details.StoreCsvLine([..key, "strip", Ms(e.Start), e.Sprite.ToString(), e.Mode.ToString(),
                            e.First.ToString(), e.Last.ToString(), e.Frames.ToString(), e.IntervalMs.ToString(), Ms(e.End), anchor]);
                            }
                            foreach (var cue in fx.Audio.Scheduled)
                                details.StoreCsvLine([.. key, "audio", Ms(cue.At), cue.File, "", "", "", "", "", "", ""]);
                            if (events.Length == 0) trace.StoreCsvLine([.. key, "", "", "", "", "", "", "", ""]);
                            foreach (var e in events.OrderBy(e => e.Start))
                                trace.StoreCsvLine([.. key, Ms(e.Start), Ms(e.End), e.Sprite.ToString(), e.Mode.ToString(), e.First.ToString(), e.Last.ToString(),
                            e.Anchor.X.ToString("F2", CultureInfo.InvariantCulture), e.Anchor.Y.ToString("F2", CultureInfo.InvariantCulture)]);
                            try
                            {
                                if (fx.LastSource == "unresolved" && skill.PresentationId is not (20006 or 20007 or 20008 or 20020 or 20030 or 20031 or 20032 or 20046 or 23023))
                                    throw new InvalidOperationException($"{row.Id}: missing client effect");
                                if (!fx.IsPlaying() || notifications != 0 || !double.IsFinite(impact) || impact <= 0 || impact > 15)
                                    throw new InvalidOperationException($"{row.Id}: invalid impact {impact}");
                                Validate(skill.PresentationId, team, caster, positions, fx.ActorScale, impact, events);
                                if (skill.PresentationId is >= 10000 and <= 10034)
                                    EarthPlaybackChecks.Validate(skill.PresentationId, team, positions, impact, events, fx);
                                if (skill.PresentationId >= 11000)
                                    ElementPlaybackChecks.Validate(skill.PresentationId, team, positions.Length, impact, events, fx);
                                var audio = fx.Audio.Scheduled;
                                if (skill.PresentationId is 12002 or 12004 or 12005 or 12006 or 12007)
                                {
                                    var burst = skill.PresentationId switch { 12002 => 10055, 12004 => 10096, 12006 => 10000, 12007 => 10104, _ => 10098 };
                                    var soundFile = skill.PresentationId == 12006 ? "WB0010.wav" : "WB0011.wav";
                                    if (audio.Any(c => !c.File.Equals(soundFile, StringComparison.OrdinalIgnoreCase)) ||
                                        !audio.Select(c => Ms(c.At)).SequenceEqual(events.Where(e => e.Sprite == burst).Select(e => Ms(e.Start))))
                                        throw new InvalidOperationException($"{row.Id}: fire impact sounds out of sync");
                                    if (skill.PresentationId is not (12004 or 12007) && caster != home)
                                        throw new InvalidOperationException($"{row.Id}: skill must approach from home");
                                }
                                if (skill.PresentationId == 12022)
                                {
                                    var opening = events.Single(e => e.Sprite == 10291 && e.Mode == 2);
                                    var flight = events.Single(e => e.Sprite == 10291 && e.Mode == 4);
                                    var bite = events.Single(e => e.Sprite == 10292);
                                    if (events.Length != 3 || opening.Anchor != home || Math.Abs(opening.Start) > 0.0001 ||
                                        Math.Abs(opening.End - 0.1) > 0.0001 || Math.Abs(flight.Start - opening.End) > 0.0001 ||
                                        Math.Abs(flight.End - impact) > 0.0001 || Math.Abs(bite.Start - impact) > 0.0001 ||
                                        bite.Anchor != positions[0] || flight.Anchor != positions[0] ||
                                        ((flight.From - opening.To) * fx.ActorScale - new Vector2(30, -30)).Length() > 0.01 ||
                                        audio.Count != 1 || Math.Abs(audio[0].At - 0.1) > 0.0001 ||
                                        !audio[0].File.Equals("WA0065.wav", StringComparison.OrdinalIgnoreCase))
                                        throw new InvalidOperationException("Fire dragon lost its launch, trajectory, bite or sound");
                                }
                                if (skill.PresentationId is 10006 or 10021 or 11005 or 12015)
                                {
                                    var sword = skill.PresentationId == 10021;
                                    var through = skill.PresentationId == 12015;
                                    var file = sword ? "WB0003.WAV" : "WB0011.wav";
                                    if (audio.Count != (sword || through ? 2 : 1) || audio.Any(c => !c.File.Equals(file, StringComparison.OrdinalIgnoreCase)) ||
                                        Math.Abs(audio[0].At - impact) > 0.0001 || (audio.Count == 2 &&
                                        Math.Abs(audio[1].At - impact - (sword ? 0.16 : 300 / 360.0)) > 0.0001))
                                        throw new InvalidOperationException("Incorrect leap or landing sound");
                                }
                                if (skill.PresentationId == 13024 && (audio.Count != 4 || audio[0].At != 0 ||
                                    !audio[0].File.Equals("WB0015.wav", StringComparison.OrdinalIgnoreCase) ||
                                    audio.Skip(1).Where((cue, i) => Math.Abs(cue.At - impact - 0.5 * i) > 0.0001 ||
                                        !cue.File.Equals("WB0002.wav", StringComparison.OrdinalIgnoreCase)).Any()))
                                    throw new InvalidOperationException("Shadow combo: wrong release or repeated sound");
                                if (skill.PresentationId == 12012 && events.Where(e => e.Sprite == 10133).Any(e =>
                                    !audio.Any(cue => Math.Abs(cue.At - e.Start) < 0.001)))
                                    throw new InvalidOperationException("Rabid: burst missing impact audio");
                                if (skill.PresentationId is 13027 or 20011 or 20012)
                                {
                                    var (release, sound, hitSound) = skill.PresentationId switch
                                    {
                                        13027 => (0.6, "WA0059.wav", "WB0012.wav"),
                                        20011 => (0.0, "WB0008.wav", "WB0006.wav"),
                                        _ => (0.0, "WB0018.wav", "WB0011.wav")
                                    };
                                    var arrivals = events.Where(e => e.Mode is 3 or 4).Select(e => e.End).ToArray();
                                    if (audio.Count < 2 || Math.Abs(audio[0].At - release) > 0.0001 || Math.Abs(audio[1].At - impact) > 0.001 ||
                                        !audio[0].File.Equals(sound, StringComparison.OrdinalIgnoreCase) ||
                                        arrivals.Any(t => !audio.Skip(1).Any(c => Math.Abs(c.At - t) < 0.001)) ||
                                        audio.Skip(1).Any(c => !c.File.Equals(hitSound, StringComparison.OrdinalIgnoreCase) ||
                                            !arrivals.Any(t => Math.Abs(t - c.At) < 0.0001)))
                                        throw new InvalidOperationException($"{row.Id}: launch and arrival sound mismatch");
                                }
                                if (skill.PresentationId == 13006)
                                {
                                    var gust = events.Single(e => e.Sprite == 10093);
                                    var rise = Vector2.Up * 100 / fx.ActorScale;
                                    if (!(gust.Anchor - rise).IsEqualApprox(positions[0]) || !(gust.To - gust.From).IsEqualApprox(rise) ||
                                        Math.Abs(impact - gust.Start - 0.010) > 0.00001 || Math.Abs(gust.End - gust.Start - 0.625) > 0.00001)
                                        throw new InvalidOperationException("Gale: wrong origin, vertical movement or hit timer");
                                }
                                var timer = skill.PresentationId switch
                                {
                                    12025 => (10290, 0.6),
                                    22005 => (10825, 1.0),
                                    22007 => (10821, 0.8),
                                    23007 => (10847, 0.8),
                                    _ => (0, 0.0)
                                };
                                if (timer.Item1 != 0 && (impact != timer.Item2 || positions.Any(p => !events.Any(e =>
                                        e.Sprite == timer.Item1 && e.Anchor == p && Math.Abs(e.Start - impact) < 0.00001))))
                                    throw new InvalidOperationException($"{row.Id}: incorrect target timer");
                                if (skill.PresentationId == 13002 && (audio.Count != 1 || audio[0].At >= impact ||
                                    !audio[0].File.Equals("WA0059.WAV", StringComparison.OrdinalIgnoreCase)))
                                    throw new InvalidOperationException("Whirlwind: expected launch audio only");
                                if (skill.PresentationId == 21024)
                                {
                                    var strikes = events.Where(e => e.Sprite == 10000).ToArray();
                                    if (audio.Count != 3 || strikes.Length != 3 || audio.Any(c => c.At >= impact ||
                                        !c.File.Equals("WB0005.WAV", StringComparison.OrdinalIgnoreCase)) ||
                                        strikes.Where((s, i) => Math.Abs(s.Start - audio[i].At) > 0.00001).Any() ||
                                        events.Any(e => e.Sprite == (team == 0 ? 10756 : 10754)))
                                        throw new InvalidOperationException("Cold Gorgeous: incorrect facing or strike audio");
                                }
                                if (skill.PresentationId == 12013)
                                {
                                    foreach (var target in positions)
                                    {
                                        var layers = events.Where(e => e.Sprite == 10108 && e.Anchor == target).ToArray();
                                        if (layers.Length != 3 || layers.Any(e => Math.Abs(e.Start - 1) > 0.00001) ||
                                            layers.Select(e => Math.Round(e.End - e.Start, 2)).Distinct().Count() != 3)
                                            throw new InvalidOperationException("Three Fire: lost a concurrent layer");
                                    }
                                }
                                if (skill.PresentationId is 12003 or 13001 or 13004 or 13006 or 22001 or 23001 &&
                                    (audio.Count != 2 || audio[1].At != impact || audio[0].At >= impact ||
                                    !events.Any(e => e.Mode is 3 or 4 && Math.Abs(e.Start - audio[0].At) < 0.00001)))
                                    throw new InvalidOperationException($"{row.Id}: projectile and sound out of sync");
                                if (skill.PresentationId == 10005) CheckCart(fx, caster, team, events);
                                else if (skill.PresentationId == 10013) CheckHorses(fx, team);
                                else
                                {
                                    if (skill.PresentationId is 12004 or 12007)
                                    {
                                        fx._Process(0.81);
                                        var cellSize = skill.PresentationId == 12007 ? 250 : 90;
                                        var ball = fx.GetChildren().OfType<Sprite2D>().SingleOrDefault(s =>
                                            s.Visible && !s.IsQueuedForDeletion() && s.Texture?.GetSize() == new Vector2(8, 3) * cellSize);
                                        if (ball == null || ball.GetRect().Size != Vector2.One * cellSize)
                                            throw new InvalidOperationException("Fireball must occupy one square atlas cell");
                                        for (var step = 0; step < 3; step++)
                                        {
                                            var before = ball.Position;
                                            var cell = ball.FrameCoords;
                                            fx._Process(1.0 / 30);
                                            var delta = ball.Position - before;
                                            var facing = Vector2.Up.Rotated(cell.X * Mathf.Pi / 4);
                                            if (cell.Y != step || delta != Vector2.Zero && facing.Dot(delta.Normalized()) < 0.9238f)
                                                throw new InvalidOperationException("Fireball frame does not follow its direction or phase");
                                        }
                                        fx._Process(impact - 0.91 - 0.00001);
                                    }
                                    else fx._Process(impact - 0.00001);
                                    if (notifications != 0) throw new InvalidOperationException($"{row.Id}: premature impact");
                                    fx._Process(0.00002);
                                    if (skill.PresentationId is 10023 or 10032)
                                    {
                                        var elephants = fx.GetChildren().OfType<Sprite2D>().Where(s => s.Name.ToString().StartsWith("Elephant")).ToArray();
                                        var war = skill.PresentationId == 10032;
                                        if (elephants.Length != (war ? 17 : 9) || elephants.Count(s => s.Visible && s.Texture != null) < (war ? 16 : 9))
                                            throw new InvalidOperationException($"{row.Id}: missing elephant model at crossing");
                                    }
                                    if (notifications != 1) throw new InvalidOperationException($"{row.Id}: missed impact");
                                    if (skill.PresentationId is 12015 or 12022 && fx.GetNodeOrNull<Sprite2D>("ThroughShadow") is not { Visible: true, Texture: not null })
                                        throw new InvalidOperationException("Missing Shadow2 under lifted target");
                                }
                            }
                            catch (InvalidOperationException error) { failures.Add($"formation={formation} {error.Message}"); }
                            for (int frame = 0; fx.IsPlaying() && frame < 600; frame++) fx._Process(1.0 / 30);
                            if (fx.IsPlaying()) throw new InvalidOperationException($"{row.Id}: playback timeout");
                            if (notifications != 1) throw new InvalidOperationException($"{row.Id}: impact count {notifications}");
                            var cues = fx.Audio.Scheduled;
                            if ((skill.PresentationId == 11002 ? cues.Count != 0 : cues.Count == 0) || fx.Audio.Played != cues.Count)
                                failures.Add($"{row.Id} audio: played {fx.Audio.Played}/{cues.Count}");
                            if (skill.PresentationId == 12021 && (cues.Count != 3 || cues.Any(c =>
                                !c.File.Equals("WB0002.wav", StringComparison.OrdinalIgnoreCase)) ||
                                !cues.Select(c => Ms(c.At)).SequenceEqual(events.Where(e => e.Sprite is 10113 or 10114).Select(e => Ms(e.Start)))))
                                failures.Add($"{row.Id}: expected one sword sound per slash");
                            if (skill.PresentationId == 12009 && (cues.Count != 2 || cues.Any(c =>
                                !c.File.Equals("WB0002.wav", StringComparison.OrdinalIgnoreCase)) ||
                                !cues.Select(c => Ms(c.At)).SequenceEqual(events.Where(e => e.Sprite == 10133).Select(e => Ms(e.Start)))))
                                failures.Add($"{row.Id}: expected a hit sound on each fly-fire burst");
                            if (skill.PresentationId is 10005 or 10013 && (cues.Count != 2 || cues[0].At >= impact ||
                                !cues[0].File.Equals(skill.PresentationId == 10005 ? "WB0018.wav" : "WA0061.wav", StringComparison.OrdinalIgnoreCase) ||
                                cues[1].At != impact || !cues[1].File.Equals("WB0011.wav", StringComparison.OrdinalIgnoreCase)))
                                failures.Add($"{row.Id}: wrong release or impact audio");
                            if (fx.HasNode("ArmyHorse0")) throw new InvalidOperationException("horse left after charge");
                            if (fx.HasNode("Elephant0")) throw new InvalidOperationException("elephant left after charge");
                            if (skill.PresentationId == 10005 && fx.GetNode<Sprite2D>("ThrowStoneCart") is not { Visible: false, Texture: null })
                                throw new InvalidOperationException("Cart left on field after dust");
                            if (team != 0 || count != skill.TargetCount || formation != count) continue;
                            counts[fx.LastSource] = counts.GetValueOrDefault(fx.LastSource) + 1;
                            report.StoreCsvLine([row.Id.ToString(), row.Name, usage, string.Join("+", skill.Effects.Select(e => e.Kind)),
                        skill.TargetCount.ToString(), motion.Pose.ToString(), fx.LastSource, fx.LastVisualId.ToString(), impact.ToString("F3", CultureInfo.InvariantCulture)]);
                        }
            }
            GD.Print($"Playback checks: {runs} scenarios, {failures.Count} failures");
            if (failures.Count > 0) throw new InvalidOperationException(string.Join("\n", failures));
            GD.Print("Skill playback: ", string.Join(", ", counts.Select(p => $"{p.Key}={p.Value}")));
            if (counts.ContainsKey("missing-strip") || counts.Values.Sum() != 299) throw new InvalidOperationException("Coverage mismatch");
            GetTree().Quit();
        }
        catch (Exception ex)
        {
            GD.PushError(ex.ToString());
            GetTree().Quit(1);
        }
    }
}
