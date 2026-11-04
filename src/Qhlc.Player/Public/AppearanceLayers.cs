namespace Qhlc.Player.Public;

public readonly record struct AppearanceLayers(
    int BodyBlockId,
    int WeaponBlockId,
    IReadOnlyDictionary<int, int> PartOverrides);
