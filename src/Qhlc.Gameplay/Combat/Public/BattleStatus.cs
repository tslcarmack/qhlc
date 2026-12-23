namespace Qhlc.Combat.Public;

/// <summary>状态编号及其规则。状态编号与造成状态的技能编号属于不同的数据。</summary>
public static class BattleStatus
{
    public const int Frozen = 0;
    public const int Whirlwind = 1;
    public const int Roots = 2;
    public const int Stun = 3;
    public const int Sleep = 4;
    public const int Poison = 5;
    public const int Confusion = 6;
    public const int Guard = 7;
    public const int Weaken = 8;
    public const int Mirror = 9, ReflectStatus = 10, Dodge = 11, Hidden = 12, Clone = 13;
    public const int Slow = 14, Haste = 15, Empower = 16, Focus = 17, Protect = 18, Bind = 19;
    public const int BoundarySkill = 10010, GoldShieldSkill = 10031, IceWallSkill = 11002;

    public static bool BlocksAction(int id) => id is Frozen or Roots or Stun or Sleep or Whirlwind or Bind or Confusion;
    public static bool Beneficial(int id) => id is Guard or Mirror or ReflectStatus or Dodge or Hidden or Clone or Haste or Empower or Focus or Protect;
    public static int Duration(int id) => id == Frozen ? 2 : 3;
    public static double DamageRate(int id) => id switch
    {
        Roots => 0.05,
        Sleep => 0.08,
        Poison => 0.10,
        _ => 0,
    };

    public static string Name(int id) => id switch
    {
        Frozen => "冰封",
        1 => "旋風",
        Roots => "樹精",
        Stun => "暈擊",
        Sleep => "昏睡",
        Poison => "中毒",
        Confusion => "混亂",
        Guard => "護盾",
        Weaken => "弱化",
        Mirror => "鏡",
        ReflectStatus => "靈鏡",
        Dodge => "閃躲",
        Hidden => "隱身",
        Clone => "分身",
        Slow => "遲緩",
        Haste => "加速",
        Empower => "強化",
        Focus => "會心",
        Protect => "護主",
        Bind => "束縛",
        _ => "狀態",
    };
}
