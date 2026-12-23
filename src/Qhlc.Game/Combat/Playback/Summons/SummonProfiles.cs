using Godot;
using System.Text.Json;

namespace Qhlc.Game;

internal sealed record PositionedStrip(int Sprite, int X, int Y);

internal sealed record RushProfile(int[] Charge, int[] Trail, int Hit, PositionedStrip[] Facing,
    int InitialLight, int Range, int Mode, int First, int Last, double Speed);

internal sealed record DragonPath(int BurstX, int BurstY, PositionedStrip[] Segments);

internal sealed record DragonProfile(int[] Charge, int Opening, int Portal, int Burst, DragonPath[] Facing);

/// <summary>召唤配置入口，从 summon_sequences.json 读取方向、轨迹与图层参数。</summary>
internal sealed record SummonProfiles(RushProfile TPhoenix1, RushProfile TPhoenix2, RushProfile TPhoenix3,
    RushProfile TWTiger1, RushProfile TWTiger2, RushProfile TWTiger3,
    DragonProfile TDragon1, DragonProfile TDragon2, DragonProfile TDragon3)
{
    public static readonly SummonProfiles Data = JsonSerializer.Deserialize<SummonProfiles>(
        Godot.FileAccess.GetFileAsString("res://assets/data/combat/summon_sequences.json"))
        ?? throw new InvalidDataException("Missing summon sequences");
}
