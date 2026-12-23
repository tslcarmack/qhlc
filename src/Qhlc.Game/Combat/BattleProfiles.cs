using System.Text.Json;
using Godot;

namespace Qhlc.Game;

/// <summary>读取战斗配招、移动距离和动作时长。由控制器在开战时加载。</summary>
internal sealed record BattleProfiles(int[][] Allies, int[][] Enemies, int[] Contact, int[] Bow,
    double AdvanceSeconds, double ReturnSeconds, double StrikeSeconds, double RecoverySeconds,
    float ContactDistance, float CastDistance)
{
    public static BattleProfiles Load()
    {
        var text = Godot.FileAccess.GetFileAsString("res://assets/data/combat/battle_profiles.json");
        var profile = JsonSerializer.Deserialize<BattleProfiles>(text);
        if (profile is not
            {
                Allies.Length: > 0, Enemies.Length: > 0, Contact: not null, Bow: not null,
                AdvanceSeconds: > 0, ReturnSeconds: > 0, StrikeSeconds: > 0, RecoverySeconds: >= 0,
                ContactDistance: > 0, CastDistance: > 0
            }) throw new InvalidDataException("Invalid battle profiles");
        return profile;
    }

    /// <summary>按表现编号选择出列方式；部分技能自行接管位移。</summary>
    public IActionMotion Motion(int id) => id is 10006 or 10021 or 10028 or 11005 or 12005 or 12006 ? new JumpFromHome(BattlePose.Airborne)
        : id == 12002 ? new JumpFromHome(BattlePose.Dash)
        : id is 10015 or 12021 ? new JumpFromHome(BattlePose.Cast)
        : id is 12015 or 12022 ? new JumpFromHome(BattlePose.Idle)
        : Contact.Contains(id) ? new CloseStrike(ContactDistance)
        : new RangedCast(CastDistance, Bow.Contains(id) ? BattlePose.Bow : BattlePose.Cast);
}
