using Qhlc.Core.Nts.Tables;
using Qhlc.Core.Public;

namespace Qhlc.Core.Nts;

/// <summary>玩家用物品外观字段，NPC 按自身的武器行列查矩阵；两者都不从配色推导模型。</summary>
public static class ItemAppearance
{
    /// <summary>Item +28/+30 分属两套角色外观，1000 表示不绘制。</summary>
    public static int PlayerWeapon(ItemRecord item, bool alternate)
    {
        var model = alternate ? item.AppearanceB : item.AppearanceA;
        return item.EquipSlot == 3 && model > 1000 ? model : 0;
    }

    /// <summary>Npc +35 为行，+36 为列；包括空槽在内直接返回原始武器块号。</summary>
    public static int NpcWeapon(NpcRecord npc, WeapBodyTable weapons) =>
        weapons.GetModel(npc.WeaponRow, npc.WeaponColumn);
}
