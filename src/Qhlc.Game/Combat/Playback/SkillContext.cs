using Godot;
using Qhlc.Combat.Public;
using static Qhlc.Game.FxCatalog;

namespace Qhlc.Game;

/// <summary>单次施法的场景快照。区分施法点、原站位和按主目标优先排列的目标位置。</summary>
internal sealed record SkillContext(BattleFxPlayer Player, FxCatalog.Program Program, BattleSkill Skill,
    Vector2 Caster, Vector2 Home, IReadOnlyList<Vector2> Targets, int Team, int TargetRow,
    bool Contact, double StrikeSeconds, IReadOnlyList<BattleActorView> Views, BattleActorView? Actor)
{
    public float Scale { get; } = 1f / Player.ActorScale;
    public Vector2 Primary => Targets[0];
    public Vector2 Field(float x, float y) => (new Vector2(x, y) - BattleLayout.Origin) * Scale;
    public Vector2 RankCenter(int team, int row) => (new Vector2(136, 52) + BattleLayout.RowStep * row) * (team == 0 ? Scale : -Scale);
    public Vector2 Forward => new Vector2(1, 0.5188f).Normalized() * (Team == 0 ? -1 : 1);
    public Spawn Strip(int id) => Program.Spawns.Single(s => s.Sprite == id);
}
