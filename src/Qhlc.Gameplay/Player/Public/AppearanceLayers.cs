namespace Qhlc.Player.Public;

/// <summary>合成人物帧时所用的身体、装备部件和武器资源。</summary>
public readonly record struct AppearanceLayers(
    int BodyBlockId,
    int WeaponBlockId,
    IReadOnlyDictionary<int, int> PartOverrides);
