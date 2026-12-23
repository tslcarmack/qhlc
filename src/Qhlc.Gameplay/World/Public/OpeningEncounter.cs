using System.Text.Json;
using Qhlc.Core.Public;

namespace Qhlc.World.Public;

/// <summary>首阶段剧情用的单人遭遇，借用地图敌人的模型，不改变演练或 NPC 原表。</summary>
public static class OpeningEncounter
{
    private sealed record Opponent(string Name, int Hp, int Attack, int Defense, int Agility);
    private static readonly Opponent Enemy = Load();

    private static Opponent Load()
    {
        using var data = typeof(OpeningEncounter).Assembly.GetManifestResourceStream("Qhlc.World.opening.json")
            ?? throw new InvalidDataException("缺少首战配置");
        return JsonSerializer.Deserialize<Opponent>(data) ?? throw new InvalidDataException("首战配置为空");
    }

    /// <summary>首战敌人只使用普通攻击，避免套用高等级武将的技能与数值。</summary>
    public static NpcRecord Prepare(NpcRecord source) => source with
    {
        Name = Enemy.Name,
        Level = 1,
        Hp = Enemy.Hp,
        Sp = 0,
        Atk = Enemy.Attack,
        Def = Enemy.Defense,
        Int = 1,
        Agi = Enemy.Agility,
        Faction = 0
    };
}
