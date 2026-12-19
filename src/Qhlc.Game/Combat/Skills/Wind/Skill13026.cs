namespace Qhlc.Game;

/// <summary>崩雷（13026）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，L10355沿直线飞向落点，在目标处播放L10010、L10283图层。
/// 原表现类：TLightningDestroy。音效：WB0015.WAV。
/// </remarks>
internal sealed class Skill13026(SkillContext cast) : StripPlayback(cast);
