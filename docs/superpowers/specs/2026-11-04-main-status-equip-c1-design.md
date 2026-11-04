# 主面板与真装备窗（C1）设计规格

| 字段 | 值 |
|------|-----|
| 状态 | 对话批准（2026-11-04） |
| 范围 | C1 only；路线图见 `2026-11-04-main-hud-roadmap-design.md` |
| 前序 | 人物 OOP（`Character`/`IEquipCatalog`）；皮肤 UI（`SkinWindow`） |
| 数据 | `assets/data/Item.Dat`（§04.1）；`assets/pic/item*.BMg`（§03.5） |
| 场景 | `scenes/ui/main_Status.tscn`；`scenes/ui/form_Equip.tscn` |

## 1. 背景与目标

### 1.1 问题

主面板与装备窗已有 SkinWindow 壳，但无属性绑定、无真物品表；装备仍靠 `StubEquipCatalog`。用户需要可查看属性、打开装备窗并用真数据换装。

### 1.2 目标

- 解析 `Item.Dat` 并实现可注入的 `ItemEquipCatalog : IEquipCatalog`。
- 从 `item*.BMg` 解析装备图标。
- `PlayerInventory` 内存背包（启动种子一批真 ItemId）。
- `main_Status`：属性只读 + 装备入口；背包/PK 按钮占位。
- `form_Equip`：槽位展示与换装主入口。
- 开关主面板：角落按钮 + 快捷键（默认 `C`；`Esc` 关顶层窗）。

### 1.3 非目标

- 正式背包 UI（C2）
- PK / 对战入口逻辑
- 商店、掉落、存档持久化背包
- 造型部位 7..11 的完整外观换装（本期不展示，见 §3.2）
- 宣称全部效果码已 100% 还原（仅最小可用映射）

### 1.4 已定决策

| 决策 | 选择 |
|------|------|
| 路线 | 总览 C1→C2；本期仅 C1 |
| 换装候选 | 内存背包（真 Id），非 Stub 固定三件、非只读展示 |
| 开面板 | 快捷键 + 角落按钮 |
| 架构 | 领域 Catalog/Inventory + UI 意图 |
| 装备部位 UI | 仅常规 `EquipSlot` 1..6（盔/甲/武器/腕/靴/饰） |

## 2. 数据层

### 2.1 `ItemTable`

- 读取无头 plain `Item.Dat`，记录长 370；跳过版本卡与空行（§04.1）。
- 至少暴露：`Id`（+22）、`Name`、`Category`（+21）、`EquipSlot`（+48）、`Effect1/2 Code/Value`、`IconGroup`（+93）。
- 文本：反序 Big5（现有 `NtsText`）。

### 2.2 `ItemEquipCatalog`

- 实现 `IEquipCatalog`。
- 将 Item 行映射为 `EquipmentItem`：
  - 槽位：Item `EquipSlot` 1..6 → 现有 `EquipmentSlot`（Weapon/Body/Head/Shoes/Accessory 等；**实现计划附映射表**，盔→Head、甲→Body、武器→Weapon、腕→Accessory 或扩展枚举——若现有五槽不够，允许在 CHG 中扩展 `EquipmentSlot`）。
  - 加成：效果码最小集（至少 210 攻击、211 防御、25/207 HP → `AtkBonus`/`DefBonus`/`HpBonus`）；其余码忽略并注释 `source: partial`。
- `WeaponBlockId`：无可靠映射时保持 0（不改 JMA 武器块）；外观仍以现有 Character 块为准。

### 2.3 `ItemIconResolver`

- 输入 `IconGroup`（及解析约定，实现时对照 `item.BMg` / `itemN.BMg` 条目名实测）。
- 输出：解码后的光栅或 Godot 纹理字节；失败返回 false。
- 复用 Core 归档/BMP 能力（`NtsArchive` / `NtsBmp`）。

### 2.4 `PlayerInventory`

- 结构：有序列表 `(ItemId, Count)`（C1 Count 恒 1 亦可）。
- API：`IReadOnlyList` 查询；`TryRemove`/`TryAdd`（换装时从背包移到身上或对调）。
- 启动：Factory/Session 注入**可配置种子 Id 列表**（真表中存在的装备）。

## 3. UI 与交互

### 3.1 `main_Status`

- SkinWindow；Content 内属性 Label（至少 MaxHp/Hp、Atk、Def，来自 `Player.EffectiveStats()`）。
- 按钮：装备 → 显示 `form_Equip`；背包 → 禁用或提示占位；PK → 占位。
- 挂在 World 的 `CanvasLayer`；默认打开时 UI 吞鼠标，不点穿地图。

### 3.2 `form_Equip`

- 槽位 1..6：图标 + 名称（空槽占位）。
- 点槽 → 列出背包中同槽候选 → 选择 → `Character.TryEquip`；同步 Inventory（卸下件回背包）。
- 关闭：SkinWindow 关闭按钮。

### 3.3 输入

| 输入 | 行为 |
|------|------|
| 角落 SkinButton | 切换 `main_Status` 可见 |
| 键 `C` | 同上 |
| 键 `Esc` | 关闭最顶层皮肤窗（装备优先，其次主面板） |

## 4. 模块边界

| 位置 | 内容 |
|------|------|
| Core | `ItemTable` 解析、图标字节解码辅助（无 Godot） |
| Inventory | `ItemEquipCatalog`、`PlayerInventory`；可依赖 Core |
| Player | 继续 `Character.TryEquip`；Session/Factory 注入 catalog + 种子背包 |
| scenes/ui | `MainStatusController`、`EquipFormController`；薄脚本 |
| WorldMap | 仅挂载/转发；不解析 Item |

治理：改 `src/` / `tests/` 须新 CHG（建议含 `core`, `inventory`, `player`, `ui`, `tests`）。

## 5. 错误处理

| 情况 | 行为 |
|------|------|
| 缺 Item.Dat | 启动或打开装备时日志 + UI 提示；不崩溃 |
| 缺图标 / 解析失败 | 槽位文字仍显示名称；图标占位 |
| TryEquip 失败 | 显示 error 字符串 |
| 种子 Id 不在表中 | 跳过并日志 |

## 6. 测试与验收

- **自动化**：Item 抽样字段；效果码映射；Inventory 换装进出；图标失败路径。
- **手测**：走图 → 开主面板 → 看属性 → 开装备 → 换一件 → 属性与图标更新 → Esc/关闭。

## 7. 成功标准

- 运行路径不再依赖 Stub 作为唯一装备源。
- 主面板可键盘与按钮开关。
- 装备窗完成至少一次真物品换装并反映到 `EffectiveStats`。
