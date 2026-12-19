namespace Qhlc.Game;

// Random skills retain their command identity, but the round selects the actual
// playback. Resolve before scheduling so callbacks, sounds and cleanup stay together.
/// <summary>随机技能入口。沿用本回合已抽取的表现编号，避免重新随机。</summary>
internal abstract class RandomSkillPlayback(SkillContext cast) : StripPlayback(cast)
{
    internal SkillPlayback Resolve(SkillPlaybackFactory factory) => factory.CreateSkill(Cast, Cast.Skill.PresentationId);
}
