# 装备换装同步玩家外观设计规格

| 字段 | 值 |
|------|-----|
| 状态 | 对话批准（2026-11-04） |
| 范围 | 槽位 1..6；务实可见（`source: partial`） |
| 前序 | C1 主面板/装备窗（`ItemEquipCatalog`、`RefreshAfterEquip`） |
| 数据 | `Item.Dat` Pack/`EquipSlot`；`WeapBody.Dat`（§04.5）；JMA 层（§03.4 / §05.5） |

## 1. 背景与目标

### 1.1 问题

换装已更新 `EffectiveStats` 与 UI，但 `ItemEquipCatalog` 将 `WeaponBlockId` 置 0，且 `ActorAnimator`/`NtsJma` 未按装备覆盖部件层，外观仍为角色本体默认合成。

### 1.2 目标

- 装备窗更换槽位 1..6 后，走图玩家精灵外观跟着变。
- 武器走 `WeapBody.Dat` 矩阵模型号叠到武器层。
- 盔/甲/腕/靴/饰：Item `Pack1..8` **partial** 层覆盖（能映射则换，不能则跳过）。
- 继续经现有 `ActorView.RefreshAfterEquip` 清缓存重绘。

### 1.3 非目标

- 造型槽 7..11
- 宣称 Pack 九位语义 100% 还原
- 改战斗公式或存档持久化外形
- 完整客户端外观装配器逆向

### 1.4 已定决策

| 决策 | 选择 |
|------|------|
| 部位范围 | 常规 EquipSlot 1..6 |
| 保真度 | 务实可见，标 `source: partial` |
| 武器 | `WeapBody` 矩阵（非 Pack） |
| 架构 | 外观解析 + 合成层覆盖（方案 1） |

## 2. 数据流与模块

```
Item.Dat Pack1..8 ──┐
                    ├──► EquipmentAppearanceResolver ──► AppearanceLayers
WeapBody.Dat + 玩家行列基线 ──┘                              │
Character.Loadout + IEquipCatalog ───────────────────────────┘
                                                              ▼
ActorAnimator / NtsJma.TrySynthesizeFrame(bodyBlock, layerOverrides)
                                                              ▼
ActorView.RefreshAfterEquip
```

| 位置 | 职责 |
|------|------|
| Core | `WeapBodyTable`（§04.5 解扰）；Pack 空槽哨兵；Item→矩阵键启发式（证据不足则 partial） |
| Inventory | `EquipmentItem` 携带外观所需字段（Pack 或预解析提示）；catalog 供 TryEquip |
| Player | `AppearanceLayers`（或扩展 `AppearanceBlocks`）：本体块 + part 覆盖 + 武器块号；从 loadout 聚合 |
| Core `NtsJma` | 默认 `body+part×100` / `w:body`；有覆盖则替换该层块号 |
| UI / World | 不改换装意图；依赖已有 `OnEquipChanged` → `RefreshAfterEquip` |

玩家武器矩阵基线：常量或 Session 配置的 `(WeaponRow, WeaponSlot)`（默认取合法常见持武值；越界或模型 0 → 不画武器）。

## 3. 层映射（§05.5，仅 1..6）

| EquipSlot | 外观来源 | 合成层 |
|-----------|----------|--------|
| 1 盔 | Pack 組0（`+50`/`+54`） | part 2 头饰（必要时兼 part 1） |
| 2 甲 | Pack 組2（`+66`/`+70`） | part 3 衣物 |
| 3 武器 | **WeapBody**（非 Pack） | `*w.jma` 武器层；块号 = 矩阵模型号（0 = 不画） |
| 4 腕 | Pack 組3 可解析部分 | part 5 等；证伪则跳过 |
| 5 靴 | Pack 組1 / 組2 | part 4 鞋 |
| 6 饰 | Pack 有值则尝试 | partial；失败跳过 |

### 3.1 Pack 规则

- 空槽哨兵：`444444444`；仅 `!=` 时参与。
- 值为九位十进制打包；位语义未定 → **禁止臆造位含义当真理**。
- 实现计划对种子装备（含 10002/10003 及各槽样本）实测「能换成哪块号」的启发式，一律标注 `source: partial`。

### 3.2 武器规则

- 读取 `WeapBody.Dat`：`model = ((u16@(82r+2c) ^ 0xECEA) - 5) & 0xFFFF`（§04.5）。
- 哨兵自检：`cell(15,1)=1026`，`cell(1,15)=0`。
- 玩家基线 `(r,c)` + Item 侧可验证差分（对种子武器探针）；无差分时至少保证「持武基线 vs 空手」可辨。
- 模型号作为 `002w`（或当前族 `*w`）内块号参与合成；缺块则跳过武器层。

## 4. 错误处理

| 情况 | 行为 |
|------|------|
| 缺 `WeapBody.Dat` | 日志；武器层回退默认/不画；不崩溃 |
| 模型 0 / 层块缺失 | 跳过该层 |
| Pack 无法映射 | 跳过该部位外观；属性换装仍成功 |
| 合成失败 | 保留上一帧缓存策略与现有 Animator 一致 |

## 5. 测试与验收

**自动化**

- WeapBody 哨兵格与解扰
- 换装前后 `AppearanceLayers`（或等价）变化
- 合成/缺文件失败路径
- 现有 `RefreshAfterEquip` 清缓存仍成立

**手测**

1. 走图 → 开装备 → 换武器 → 精灵手持/外形可见变化  
2. 若 Pack 可解析：换一件盔或甲 → 对应层变化  
3. 换回/卸下（若支持）→ 外观恢复合理  

**成功标准**

- 至少一把武器换装后外观肉眼可辨  
- 属性与换装逻辑不被外观失败拖垮  
- 规格与代码对 partial 边界诚实标注  

## 6. 治理

改 `src/` / `tests/` 须新 CHG（建议 scope：`core`, `inventory`, `player`, `tests`；若动 Game 合成接线则含 `ui`）。
