namespace Qhlc.Game;

/// <summary>召唤时间轴基类，统一规格判断和施法者蓄力图层。</summary>
internal abstract class SummonPlayback(SkillContext cast) : SkillPlayback(cast)
{
    protected bool Large => Cast.Program.Style.EndsWith('1');
    protected bool Small => Cast.Program.Style.EndsWith('3');
    protected void Charge(int[] sprites)
    {
        foreach (var id in sprites) Emit(Cast.Strip(id) with { X = 10 }, Cast.Caster, 0);
    }
}
