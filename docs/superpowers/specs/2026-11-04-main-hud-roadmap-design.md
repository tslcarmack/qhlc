# 主面板 / 装备 / 背包路线图

| 字段 | 值 |
|------|-----|
| 状态 | 对话批准（2026-11-04） |
| 范围 | 总目标拆分；不替代各期详细规格 |
| 前序 | 皮肤 UI 管线、人物 OOP、NTS 垂直切片 |
| 协作 | 人摆 SkinWindow 布局；AI 接线与数据层 |

## 1. 总目标

走图上提供游戏主面板（`main_Status`）：查看人物属性，并作为**装备、背包、PK**等入口。装备定义来自真 `Item.Dat`，图标来自 `assets/pic/item*.BMg`。装备窗 `form_Equip` 为替换装备主入口。

## 2. 分期

| 期 | 详细规格 | 交付 | 明确不做 |
|----|----------|------|----------|
| **C1** | `2026-11-04-main-status-equip-c1-design.md` | 主面板 + 真 Item 表/图标 + 内存背包 + `form_Equip` 换装；快捷键+角落钮 | 正式背包 UI、PK 逻辑、商店/掉落 |
| **C2** | （后续另开） | 背包窗 UI；主面板「背包」接通；穿脱与堆叠 | 拍卖、交易、完整经济 |

## 3. 共享原则

- **行为归领域对象**：`Character` / `PlayerInventory` / `IEquipCatalog`；UI 只展示与发意图。
- **SkinWindow 模板**：人在编辑器摆布局并验收。
- **真表优先**：运行时装备以 `Item.Dat` 为准；`StubEquipCatalog` 可留作单测/调试旁路。
- **UI 挂在 CanvasLayer**，不把 Item 解析塞进 `WorldMapController`。

## 4. 依赖关系

```text
C1: ItemTable + Icon + Inventory(memory) + main_Status + form_Equip
        ↓
C2: Bag window UI consuming same Inventory
```

## 5. 成功标准（路线级）

- C1 可玩：看属性、开装备、真图标换装、属性变化。
- C2 可玩：从背包窗管理物品并穿脱。
- 不把 C1+C2 绑成单次不可验收的大爆炸实现。
