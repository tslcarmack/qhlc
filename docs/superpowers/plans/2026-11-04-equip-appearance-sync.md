# 装备换装同步玩家外观 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 换装（槽 1..6）后走图玩家精灵外观跟着变；武器经 `WeapBody`，防具 Pack partial。

**Architecture:** Core 读 `WeapBody` + Pack 启发式；Player 聚合 `AppearanceLayers`；`NtsJma`/`ActorAnimator` 按覆盖合成；UI 仍只调 `RefreshAfterEquip`。

**Tech Stack:** Godot 4.7 .NET、C# / .NET 8、xUnit、治理门禁。

**Spec:** `docs/superpowers/specs/2026-11-04-equip-appearance-sync-design.md`

## Global Constraints

- 无用户确认的 `CHG-*.yaml` 不得改 `src/` / `tests/`。
- 规范性文档简体中文；代码标识符英文。
- 术语以 `governance/registry/terms.zh-CN.yaml` 为准。
- Pack 九位语义未完全还原 → 启发式必须标 `source: partial`；禁止假装已 100% 还原。
- 造型槽 7..11 不实现。
- `Character` 不是 Node；WorldMap 不解析 Item/WeapBody。
- 完成前：`$env:QHLC_ACTIVE_CHG="CHG-0009"; ./scripts/check_all.ps1`

## 已探针的武器启发式（实现时采用并写注释）

对种子武器 `Pack7` 九位字符串，取前两位十进制为 `(r,c)`（均 ∈ 0..40 且非「整段空」），查 `WeapBody`：

| ItemId | Pack7 | (r,c) | model | 在 `001w` |
|-------:|------:|------:|------:|:---------|
| 10002 | 533444444 | (5,3) | 1039 | 是 |
| 10003 | 551444444 | (5,5) | 1009 | 是 |

`WeapBody` 解扰：`model = ((u16@(82*r+2*c) ^ 0xECEA) - 5) & 0xFFFF`；哨兵 `cell(15,1)=1026`，`cell(1,15)=0`。

玩家合成：身体仍用 `BodyBlockId`（如 2000/`002`）；**武器层**用矩阵 `model` 作为块号，从含该块的 `*w.jma` 读取（常见 `001w`；若落在 `002w` 2000..2063 则用同族）。`source: partial`。

防具 Pack→块号：本期若无稳定映射则**跳过该层**（仍换属性）；计划 Task 中保留扩展点，不阻塞武器可见验收。

## File Structure

| 路径 | 职责 |
|------|------|
| `governance/trace/requirements/REQ-0007.yaml` | 外观同步需求 |
| `governance/trace/changes/CHG-0009.yaml` | 变更单 |
| `src/Qhlc.Core/Nts/Tables/WeapBodyTable.cs` | 矩阵加载与取值 |
| `src/Qhlc.Core/Nts/ItemPackUtil.cs` | Pack 哨兵、九位拆位、武器 (r,c) 启发式 |
| `src/Qhlc.Core/Public/SliceModels.cs` | `ItemRecord` 增 Pack 字段（或并行 `ItemAppearance`） |
| `src/Qhlc.Core/Nts/Tables/ItemTable.cs` | 读取 Pack1..8 |
| `src/Qhlc.Inventory/Public/EquipmentItem.cs` | 外观相关字段 |
| `src/Qhlc.Inventory/Public/ItemEquipCatalog.cs` | 填入 Pack / 解析提示 |
| `src/Qhlc.Player/Public/AppearanceLayers.cs` | 本体 + part 覆盖 + WeaponBlockId |
| `src/Qhlc.Player/Public/Character.cs` | `GetAppearanceLayers()` |
| `src/Qhlc.Core/Nts/NtsJma.cs` | 合成接受层覆盖 / 跨族武器块 |
| `src/Qhlc.Player/Public/ActorAnimator.cs` | 使用新外观 API |
| `tests/Qhlc.Core.Tests/*` | TEST-0009 |

---

### Task 1: REQ-0007 / CHG-0009

**Files:**
- Create: `governance/trace/requirements/REQ-0007.yaml`
- Create: `governance/trace/changes/CHG-0009.yaml`
- Modify: `governance/registry/terms.zh-CN.yaml`（可选：`weap_body` / `appearance_layers`）

**Interfaces:**
- Produces: 用户确认 scope：`core`, `inventory`, `player`, `tests`, `governance`（若改 Game 接线再加 `ui`）
- Produces: `TEST-0009`

- [ ] **Step 1: 写 REQ/CHG**

```yaml
# REQ-0007
id: REQ-0007
title: 装备换装同步玩家外观
module: MOD-PLAYER
status: active
priority: high
description_zh: >
  槽位 1..6 换装后走图外观更新；武器经 WeapBody；防具 Pack partial。
acceptance:
  - WeapBody 哨兵格正确
  - 至少 10002↔10003 换装后武器层块号变化并可合成
  - RefreshAfterEquip 仍清缓存
  - TEST-0009
tests:
  - TEST-0009
```

```yaml
# CHG-0009
id: CHG-0009
title: 实现装备外观同步
requirements: [REQ-0007]
scope: [core, inventory, player, tests, governance]
impact:
  modules: [MOD-CORE, MOD-INVENTORY, MOD-PLAYER]
  apis: []
  data_migration: false
  manual_review:
    - description: 走图换武器（及可选防具）外观可见变化
      confirmed: false
acceptance: [符合 REQ-0007]
verification:
  tests: [TEST-0009]
  checks: [architecture, contracts, doc-language]
documentation:
  - docs/superpowers/specs/2026-11-04-equip-appearance-sync-design.md
  - docs/superpowers/plans/2026-11-04-equip-appearance-sync.md
recovery: { rollback: code_only, notes: "" }
approvals: { implementer: self, reviewer: optional, merged_by: self }
```

- [ ] **Step 2: 请用户确认 CHG-0009 scope** 后再改 `src/`/`tests/`。

- [ ] **Step 3: `dotnet run --project tools/Qhlc.Governance -- impact CHG-0009`**

- [ ] **Step 4: Commit** `chore(gov): CHG-0009 equip appearance sync scope`

---

### Task 2: WeapBodyTable

**Files:**
- Create: `src/Qhlc.Core/Nts/Tables/WeapBodyTable.cs`
- Create: `tests/Qhlc.Core.Tests/WeapBodyTableTests.cs`

**Interfaces:**
- Produces: `WeapBodyTable.Load(assetsRoot)`；`int GetModel(int row, int col)`（越界→0）

- [ ] **Step 1: 失败测试**

```csharp
[Fact, Trait("TraceId", "TEST-0009")]
public void Sentinel_Cells()
{
    var t = WeapBodyTable.Load(NtsPaths.ResolveAssetsRoot());
    Assert.Equal(1026, t.GetModel(15, 1));
    Assert.Equal(0, t.GetModel(1, 15));
    Assert.Equal(0, t.GetModel(41, 0));
}
```

- [ ] **Step 2: Run → FAIL**

- [ ] **Step 3: 实现**

```csharp
public sealed class WeapBodyTable
{
    public const int Dim = 41;
    public const uint Key = 0xECEA;
    public const int Bias = 5;
    private readonly ushort[] _cells; // Dim*Dim

    public static WeapBodyTable Load(string assetsRoot)
    {
        var path = Path.Combine(NtsPaths.DataDirectory(assetsRoot), "WeapBody.Dat");
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length != 2 * Dim * Dim)
            throw new InvalidDataException($"WeapBody.Dat size {bytes.Length}");
        var cells = new ushort[Dim * Dim];
        for (var i = 0; i < cells.Length; i++)
        {
            var raw = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(i * 2, 2));
            cells[i] = (ushort)(((raw ^ Key) - Bias) & 0xFFFF);
        }
        return new WeapBodyTable(cells);
    }

    private WeapBodyTable(ushort[] cells) => _cells = cells;

    public int GetModel(int row, int col)
    {
        if ((uint)row >= Dim || (uint)col >= Dim) return 0;
        return _cells[row * Dim + col];
    }
}
```

- [ ] **Step 4: Run → PASS → Commit** `feat(core): load WeapBody.Dat matrix`

---

### Task 3: Item Pack 字段 + 武器启发式

**Files:**
- Modify: `SliceModels.cs` (`ItemRecord` 增加 `Pack1..Pack8` 或 `ImmutableArray<int> Packs`)
- Modify: `ItemTable.cs` 读 `+50..+78`
- Create: `src/Qhlc.Core/Nts/ItemPackUtil.cs`
- Create: `tests/Qhlc.Core.Tests/ItemPackUtilTests.cs`
- Modify: `ItemTableTests` 如需断言 Pack

**Interfaces:**
- Produces: `ItemPackUtil.IsEmpty(int pack) => pack == 444444444`
- Produces: `ItemPackUtil.TryWeaponMatrixCoords(int pack7, out int row, out int col)` — 九位前两数字

- [ ] **Step 1: 测试**

```csharp
[Fact, Trait("TraceId", "TEST-0009")]
public void ShortKnives_Pack7_MapsDistinctModels()
{
    Assert.True(ItemPackUtil.TryWeaponMatrixCoords(533444444, out var r1, out var c1));
    Assert.True(ItemPackUtil.TryWeaponMatrixCoords(551444444, out var r2, out var c2));
    Assert.Equal((5, 3), (r1, c1));
    Assert.Equal((5, 5), (r2, c2));
    var wb = WeapBodyTable.Load(NtsPaths.ResolveAssetsRoot());
    Assert.Equal(1039, wb.GetModel(r1, c1));
    Assert.Equal(1009, wb.GetModel(r2, c2));
    Assert.NotEqual(1039, 1009);
}
```

- [ ] **Step 2–4: 实现 Pack 读取与 util（注释 source: partial）→ PASS → Commit**  
  `feat(core): item pack fields and weapon matrix heuristic`

---

### Task 4: EquipmentItem + Catalog 带外观；AppearanceLayers

**Files:**
- Modify: `EquipmentItem.cs` — 增加 `int Pack7`, `int Pack8`（或 `int[] Packs`）；可废弃仅依赖 `WeaponBlockId` 或改为「预解析武器块」
- Modify: `ItemEquipCatalog.cs` — 从 `ItemRecord` 填 Pack；计算 `WeaponBlockId = WeapBody.GetModel(r,c)` 若启发式成功，否则 0
- Create: `AppearanceLayers.cs`
- Modify: `Character.cs` — `GetAppearanceLayers()`；保留旧 `GetAppearanceBlocks` 转调以免破坏测试
- Create: `tests/.../AppearanceLayersTests.cs`

**Interfaces:**

```csharp
public readonly record struct AppearanceLayers(
    int BodyBlockId,
    int WeaponBlockId, // 0 = 默认/不覆盖武器层
    IReadOnlyDictionary<int, int> PartOverrides); // partIndex -> blockId；本期可空字典
```

- [ ] **Step 1: 测试** — 用 `ItemEquipCatalog` + 真表，`TryGet(10002)` 与 `10003` 的 `WeaponBlockId` 分别为 1039 / 1009；`Character` 装备后 `GetAppearanceLayers().WeaponBlockId` 跟上。

- [ ] **Step 2–4: 实现 → PASS → Commit**  
  `feat(player): appearance layers from equip weapon model`

**注意：** `ItemEquipCatalog` 构造需 `WeapBodyTable` 或 `assetsRoot`；避免 Inventory↔循环——可在 catalog 构造时注入已加载的 `WeapBodyTable`，或在 Core 侧静态解析函数 `ItemAppearance.ResolveWeaponBlock(pack7, WeapBodyTable)` 供 Inventory 调用。

---

### Task 5: NtsJma / ActorAnimator 使用武器块覆盖

**Files:**
- Modify: `NtsJma.cs` — 增加重载，接受 `weaponBlockId`（>0 时武器层用该块；族目录按 `weaponBlockId/1000` 选 `NNNw.jma`，与身体族可不同）
- Modify: `ActorAnimator.TryGetFrame` — 读 `GetAppearanceLayers()`，传入覆盖
- Modify/补测试：`ActorAnimatorTests` 或新建合成测试（有 assets 时）

**Interfaces:**
- `TrySynthesizeFrame(..., int weaponBlockId, ...)`  
  当 `weaponBlockId <= 0`：保持现行为（`w` + bodyBlockId）  
  当 `>0`：`TryAddLayer` 使用 `familyPrefix = (weaponBlockId/1000).ToString("D3")` 与块号 `weaponBlockId`

- [ ] **Step 1: 测试** — 对 whitelist 身体块 + weaponBlockId 1039，合成成功且与 weapon 0/默认帧有差异（比较 raster 哈希或非空）；缺块返回 false/回退策略与现逻辑一致。

- [ ] **Step 2–4: 实现 → PASS → Commit**  
  `feat(core): synthesize JMA with weapon block override`

---

### Task 6: 换装刷新回归 + 门禁

**Files:**
- 确认 `WorldHud`/`OnEquipChanged` → `RefreshAfterEquip` 无需改意图
- 更新 CHG-0009 verification；手测清单
- 按需修 format

- [ ] **Step 1:** `dotnet test --filter TraceId=TEST-0009` 全绿；相关旧测试不红。

- [ ] **Step 2:** `$env:QHLC_ACTIVE_CHG="CHG-0009"; ./scripts/check_all.ps1` — 修 EOL/format；**勿**在无手测时把 `manual_review.confirmed` 设 true。

- [ ] **Step 3: Commit** 门禁/格式如有改动。

**手测：** 走图装备窗 短刀↔黃短刀 → 手持外观变化。

---

## Plan Self-Review

| Spec | Task |
|------|------|
| WeapBody | T2 |
| Pack / 武器启发式 | T3–T4 |
| AppearanceLayers + Character | T4 |
| NtsJma / Animator | T5 |
| RefreshAfterEquip | T5–T6（已有接线） |
| 防具 partial 可跳过 | T4 空 PartOverrides OK |
| CHG | T1、T6 |

无 TBD；武器块号跨族（001w on 002 body）在 T5 写明。
