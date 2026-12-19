using Godot;

namespace Qhlc.Game;

// JMA pairs consecutive slots for ally and enemy facing (tsdocs 03.4).
/// <summary>角色 JMA 动作槽起始编号，两个阵营使用相邻朝向。</summary>
internal enum BattlePose { Dash = 8, Idle = 16, Down = 26, Held = 28, Hurt = 30, Airborne = 32, Strike = 34, Cast = 42, Bow = 44 }

/// <summary>施法前的移动策略。返回空目的地表示由技能自己处理位移。</summary>
internal interface IActionMotion
{
    BattlePose Pose { get; }
    Vector2? Destination(Vector2 forward, Vector2 target);
}

/// <summary>近身攻击：以目标位置为基准，留出挥击距离。</summary>
internal sealed record CloseStrike(float Distance) : IActionMotion
{
    public BattlePose Pose => BattlePose.Strike;
    public Vector2? Destination(Vector2 forward, Vector2 target) => target + forward * Distance;
}

// The skill owns the entire approach, starting at the actor's current cell.
/// <summary>从原位起跳或施法，跳跃轨迹交给具体技能。</summary>
internal sealed record JumpFromHome(BattlePose Pose) : IActionMotion
{
    public Vector2? Destination(Vector2 forward, Vector2 target) => null;
}

/// <summary>远程施法：先移到本方出列点，朝向由阵营决定。</summary>
internal sealed record RangedCast(float Distance, BattlePose Pose) : IActionMotion
{
    public Vector2? Destination(Vector2 forward, Vector2 target) => forward * Distance;
}
