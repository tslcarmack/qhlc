namespace Qhlc.Game;

// WaterGod and Basaltic use the same slot gates, with different bitmap families.
/// <summary>水神与玄武共用的潮汐时间轴，图条来自各自的播放方案。</summary>
internal class TidePlayback(SkillContext cast) : SummonPlayback(cast)
{
    protected override double Schedule()
    {
        var strips = Cast.Program.Spawns;
        Charge([strips[0].Sprite, strips[1].Sprite]);
        var anchor = Large ? Cast.Field(400, 327) : Small ? Cast.Primary : Cast.Field(390, 407);
        var body = Small ? strips[2] with { X = -6, Y = -134 } : strips[2];
        var offset = Large ? (15, 0) : Small ? (-1, -134) : (11, -92);
        FxCatalog.Spawn Layer(int i) => strips[i] with { X = offset.Item1, Y = offset.Item2 };
        var idle = 0.9 + Emit(body, anchor, 0.9);
        var buildup = idle + Emit(Layer(3), anchor, idle);
        var hit = buildup + Emit(Layer(5), anchor, buildup);
        ReleaseSound = idle;
        FollowSound = hit;
        var fadeStart = hit + Emit(Layer(6), anchor, hit);
        const double fade = 24 * 0.06;
        Cast.Player.AddParticle(strips[4] with { X = body.X, Y = body.Y }, anchor, idle,
            hold: fadeStart - idle + fade, scale: Cast.Scale, fadeOut: fade);
        // 0x63ec95: the two extra overlays are only used for friendly targets.
        foreach (var target in Cast.Targets) Emit(strips[7], target, hit);
        React(hit, 0.8, Cast.Forward * (Large ? 52 : Small ? 24 : 38), Large ? 42 : 26, !Small);
        return hit;
    }
}
