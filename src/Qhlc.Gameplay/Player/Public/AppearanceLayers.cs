namespace Qhlc.Player.Public;

/// <summary>合成人物帧时所用的身体、装备部件、武器资源和敌方整图块。</summary>
/// <param name="BodyBlockId">玩家身体块；敌方分层回退仍为 2000。</param>
/// <param name="WeaponBlockId">当前武器块；未装备时为 0。</param>
/// <param name="PartOverrides">部件覆盖；当前为空字典。</param>
/// <param name="NpcBlockId">敌方 001 整图块；己方与缺表时为 0。</param>
public readonly record struct AppearanceLayers(
    int BodyBlockId,
    int WeaponBlockId,
    IReadOnlyDictionary<int, int> PartOverrides,
    int NpcBlockId);
