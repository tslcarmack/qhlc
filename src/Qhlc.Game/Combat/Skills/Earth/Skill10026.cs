namespace Qhlc.Game;

/// <summary>靈鏡（10026）：友方单体，使目标能够将负面状态反射给施加者。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10080，在目标处播放L10284图层。
/// 原表现类：TSoulMirror。音效：WB0016.WAV。
/// </remarks>
internal sealed class Skill10026(SkillContext cast) : StripPlayback(cast);
