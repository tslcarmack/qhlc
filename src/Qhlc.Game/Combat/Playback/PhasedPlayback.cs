using Godot;

namespace Qhlc.Game;

/// <summary>分段技能共享的朝向、并发图层和齐射操作。时点为相对施法开始的秒数。</summary>
internal abstract class PhasedPlayback(SkillContext cast) : SkillPlayback(cast)
{
    protected Vector2 Center => Cast.Targets.Aggregate(Vector2.Zero, (sum, point) => sum + point) / Cast.Targets.Count;
    protected int Face(int ally, int enemy) => Cast.Team == 0 ? ally : enemy;
    protected FxCatalog.Spawn Layer(int id) => Cast.Program.Spawns.First(s => s.Sprite == id);

    /// <summary>同一图号可以在不同阶段换帧段和模式，静止层不得继续套用飞行起点。</summary>
    protected void Show(Vector2 anchor, double at, params int[] ids)
    {
        foreach (var id in ids)
        {
            var layer = Layer(id);
            Emit(layer.Mode is 3 or 4 ? layer with { Mode = 1 } : layer, anchor, at);
        }
    }

    protected void Each(double at, params int[] ids)
    {
        foreach (var point in Cast.Targets) Show(point, at, ids);
    }

    /// <summary>同一批飞行物按最远距离同步抵达，返回统一命中时点，避免按目标重复结算。</summary>
    protected double Volley(double launch, params int[] ids)
    {
        var travel = Cast.Targets.Max(t => Cast.Player.FlightTime(Cast.Caster, t, Layer(ids[0]).PixelsPerMs));
        foreach (var id in ids)
        {
            var layer = Layer(id);
            foreach (var target in Cast.Targets)
                Cast.Player.AddParticle(layer with { Mode = layer.Mode == 4 ? 4 : 3 }, target, launch, Cast.Caster, travel, scale: Cast.Scale);
        }
        return launch + travel;
    }
}
