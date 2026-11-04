# 主面板与真装备窗（C1）Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 走图上可开 `main_Status` 看属性，经 `form_Equip` 用真 `Item.Dat` + `item*.BMg` 与内存背包完成至少一次换装并反映到 `EffectiveStats`。

**Architecture:** Core 解析 `Item.Dat` / 图标字节；Inventory 提供 `ItemEquipCatalog` + `PlayerInventory`；Player 的 `Character.TryEquip` 不变、UI 负责背包进出同步；Game 侧 `HudHost` 挂 CanvasLayer，WorldMap 只转发引用。

**Tech Stack:** Godot 4.7 .NET、C# / .NET 8、xUnit、`Qhlc.Governance` 门禁。

**Spec:** `docs/superpowers/specs/2026-11-04-main-status-equip-c1-design.md`  
**Roadmap:** `docs/superpowers/specs/2026-11-04-main-hud-roadmap-design.md`

## Global Constraints

- 无用户已确认 scope 的 `CHG-*.yaml` 不得改 `src/` / `tests/`。
- 规范性文档简体中文；代码标识符与契约字段英文。
- 术语以 `governance/registry/terms.zh-CN.yaml` 为准。
- `Character` 不是 `Node`；WorldMap 不解析 Item。
- SkinWindow / 槽位控件布局由人在编辑器摆好；AI 接线与数据，不凭自然语言猜像素作主路径。
- C1 仅装备部位 1..6；造型 7..11 不展示。
- `StubEquipCatalog` 可留作单测旁路；运行时主路径用 `ItemEquipCatalog`。
- 完成前跑 `scripts/check_all.ps1`（设置 `QHLC_ACTIVE_CHG=CHG-0008`）。

## File Structure（实现后）

| 路径 | 职责 |
|------|------|
| `governance/trace/requirements/REQ-0006.yaml` | C1 需求 |
| `governance/trace/changes/CHG-0008.yaml` | 变更单 |
| `governance/registry/terms.zh-CN.yaml` | 增补 item_table / player_inventory 等 |
| `src/Qhlc.Core/Nts/NtsRecordFields.cs` | Item 解扰 KEY/BIAS |
| `src/Qhlc.Core/Nts/NtsText.cs` | `DecodeItemName` |
| `src/Qhlc.Core/Public/SliceModels.cs` | `ItemRecord` |
| `src/Qhlc.Core/Nts/Tables/ItemTable.cs` | 加载 Item.Dat |
| `src/Qhlc.Core/Nts/ItemIconResolver.cs` | IconGroup + IconId → BMP 光栅 |
| `src/Qhlc.Inventory/Public/EquipmentSlot.cs` | 增补 `Wrist` |
| `src/Qhlc.Inventory/Public/ItemEquipCatalog.cs` | `IEquipCatalog` 真表实现 |
| `src/Qhlc.Inventory/Public/PlayerInventory.cs` | 内存背包 |
| `src/Qhlc.Inventory/Public/EquipSwap.cs` | 换装时 catalog+loadout+inventory 同步 |
| `src/Qhlc.World/Public/WorldSession.cs` | 可选挂 `PlayerInventory`（或由 Hud 持有） |
| `GameMain.cs` | 启动加载 Item 表 / catalog / 种子背包 |
| `scenes/ui/MainStatusController.cs` | 主面板属性与入口 |
| `scenes/ui/EquipFormController.cs` | 装备窗 |
| `scenes/ui/WorldHudController.cs` | CanvasLayer：角落钮、快捷键、窗叠放 |
| `scenes/ui/main_Status.tscn` / `form_Equip.tscn` | 人手补 Content 控件 |
| `Qhlc.Game.csproj` | Compile 新脚本 |
| `tests/Qhlc.Core.Tests/ItemTableTests.cs` | TEST-0008 |
| `tests/Qhlc.Core.Tests/ItemEquipCatalogTests.cs` | TEST-0008 |
| `tests/Qhlc.Core.Tests/ItemIconResolverTests.cs` | TEST-0008 |
| `tests/Qhlc.Core.Tests/PlayerInventoryTests.cs` | TEST-0008 |

## Slot / Effect 映射表（全任务共用）

| Item `EquipSlot` | 含义 | `EquipmentSlot` |
|-----------------:|------|-----------------|
| 1 | 頭盔 | `Head` |
| 2 | 身甲 | `Body` |
| 3 | 武器 | `Weapon` |
| 4 | 護腕 | `Wrist`（新增） |
| 5 | 靴 | `Shoes` |
| 6 | 飾品 | `Accessory` |
| 0, 7..11 | 非 C1 | 不进入 `ItemEquipCatalog.All` |

| EffectCode | → EquipmentItem |
|-----------:|-----------------|
| 210 | `AtkBonus += EffectValue` |
| 211 | `DefBonus += EffectValue` |
| 25 或 207 | `HpBonus += EffectValue` |
| 其他 | 忽略（注释 `source: partial`） |

数值按表内绝对值使用（例：短刀 Effect1Code=210、Value=102 → Atk+102）。`WeaponBlockId` 恒 0。

## Item 解扰常量（全任务共用）

来源：`assets/tsdocs/99_附录_源码/tools_py/item_fields.py` 与 §04.1。

```csharp
// NtsRecordFields
public const uint ItemU8Key = 0x9A;
public const uint ItemU16Key = 0xEFC3;
public const uint ItemU32Key = 0x0B80F4B4;
public const int ItemBias = 9;
```

名称：记录 `[1,21)` 整段反序 Big5（与 `item_fields.name` 一致）。跳过 Id=0 空行。

图标约定（实测）：

- 归档：`IconGroup==0` → `assets/pic/item.BMg`；否则优先 `item{IconGroup}.BMg`。
- 条目名：`{IconId}.bmp`，其中 `IconId` = 解扰后的 `+24`。
- 优先归档未命中时，扫描其余 `item*.BMg`（几乎全部装备的 +24 可在某一归档中找到）。

种子背包建议 Id（实现可改，须在真表且槽位 1..6）：`10002`（短刀）、`10003`（黃短刀）、再挑各一盔/甲/腕/靴/饰（打开装备窗前用 `ItemTable` 按槽抽样确认存在）。

---

### Task 1: 登记 REQ-0006 / CHG-0008 / 术语

**Files:**
- Create: `governance/trace/requirements/REQ-0006.yaml`
- Create: `governance/trace/changes/CHG-0008.yaml`
- Modify: `governance/registry/terms.zh-CN.yaml`

**Interfaces:**
- Produces: 用户确认的 CHG scope：`core`, `inventory`, `player`, `world`, `ui`, `tests`, `governance`
- Produces: TraceId `TEST-0008`

- [ ] **Step 1: 写 REQ-0006**

```yaml
id: REQ-0006
title: 主面板与真装备窗（C1）
module: MOD-UI
status: active
priority: high
description_zh: >
  走图提供 main_Status 属性与入口；Item.Dat / item*.BMg 驱动 ItemEquipCatalog；
  内存背包 + form_Equip 换装；快捷键与角落钮开关。
acceptance:
  - ItemTable 抽样字段与 §04.1 一致
  - 运行时不再仅依赖 StubEquipCatalog
  - 主面板可 C / 角落钮开关；Esc 关顶层窗
  - 至少一次真物品换装反映到 EffectiveStats
  - TEST-0008 覆盖表/目录/背包/图标失败路径
tests:
  - TEST-0008
```

- [ ] **Step 2: 写 CHG-0008**

```yaml
id: CHG-0008
title: 实现主面板与真装备窗 C1
requirements:
  - REQ-0006
scope:
  - core
  - inventory
  - player
  - world
  - ui
  - tests
  - governance
impact:
  modules:
    - MOD-CORE
    - MOD-INVENTORY
    - MOD-PLAYER
    - MOD-WORLD
    - MOD-UI
  apis: []
  data_migration: false
  manual_review:
    - description: 走图开主面板、开装备、换装、属性与图标、Esc/关闭
      confirmed: false
acceptance:
  - 符合 REQ-0006
verification:
  tests:
    - TEST-0008
  checks:
    - architecture
    - contracts
    - doc-language
documentation:
  - docs/superpowers/specs/2026-11-04-main-status-equip-c1-design.md
  - docs/superpowers/plans/2026-11-04-main-status-equip-c1.md
recovery:
  rollback: code_only
  notes: ""
approvals:
  implementer: self
  reviewer: optional
  merged_by: self
```

- [ ] **Step 3: 增补术语**

在 `terms.zh-CN.yaml` 追加：

```yaml
  - concept: item_table
    name_zh: 物品表
    identifier_en: ItemTable
    forbidden_aliases: []

  - concept: item_equip_catalog
    name_zh: 物品装备目录
    identifier_en: ItemEquipCatalog
    forbidden_aliases: []

  - concept: player_inventory
    name_zh: 玩家背包
    identifier_en: PlayerInventory
    forbidden_aliases:
      - 仓库

  - concept: main_status
    name_zh: 主面板
    identifier_en: MainStatus
    forbidden_aliases: []
```

- [ ] **Step 4: 请用户确认 CHG-0008 scope**

向用户展示 scope 列表，获得明确确认后再改 `src/` / `tests/`。

- [ ] **Step 5: 跑 impact**

Run: `dotnet run --project tools/Qhlc.Governance -- impact CHG-0008`  
Expected: 退出码 0 或仅提示待确认 manual_review。

- [ ] **Step 6: Commit**

```bash
git add governance/trace/requirements/REQ-0006.yaml governance/trace/changes/CHG-0008.yaml governance/registry/terms.zh-CN.yaml
git commit -m "chore(gov): CHG-0008 main status equip C1 scope"
```

---

### Task 2: ItemTable + 解扰字段

**Files:**
- Modify: `src/Qhlc.Core/Nts/NtsRecordFields.cs`
- Modify: `src/Qhlc.Core/Nts/NtsText.cs`
- Modify: `src/Qhlc.Core/Public/SliceModels.cs`
- Create: `src/Qhlc.Core/Nts/Tables/ItemTable.cs`
- Create: `tests/Qhlc.Core.Tests/ItemTableTests.cs`

**Interfaces:**
- Consumes: `NtsTableFile`, `NtsPaths`, `NtsScramble`
- Produces:
  - `ItemRecord(int Id, string Name, int Category, int EquipSlot, int Effect1Code, int Effect1Value, int Effect2Code, int Effect2Value, int IconGroup, int IconId)`
  - `ItemTable.Load(string assetsRoot) -> IReadOnlyList<ItemRecord>`
  - `ItemTable.TryGet(IReadOnlyList<ItemRecord> rows, int id, out ItemRecord row)`

- [ ] **Step 1: 写失败测试**

```csharp
using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;
using Qhlc.Core.Public;

namespace Qhlc.Core.Tests;

public class ItemTableTests
{
    [Fact]
    [Trait("TraceId", "TEST-0008")]
    public void Load_ShortKnife_MatchesKnownFields()
    {
        var root = NtsPaths.ResolveAssetsRoot();
        var rows = ItemTable.Load(root);
        Assert.True(ItemTable.TryGet(rows, 10002, out var knife));
        Assert.Equal("短刀", knife.Name);
        Assert.Equal(3, knife.EquipSlot);
        Assert.Equal(210, knife.Effect1Code);
        Assert.Equal(102, knife.Effect1Value);
        Assert.Equal(0, knife.IconGroup);
        Assert.Equal(1013, knife.IconId);
    }
}
```

- [ ] **Step 2: Run 确认失败**

Run: `dotnet test tests/Qhlc.Core.Tests --filter FullyQualifiedName~ItemTableTests`  
Expected: FAIL（类型不存在）

- [ ] **Step 3: 实现常量、DecodeItemName、ItemRecord、ItemTable**

```csharp
// NtsRecordFields — append
public const uint ItemU8Key = 0x9A;
public const uint ItemU16Key = 0xEFC3;
public const uint ItemU32Key = 0x0B80F4B4;
public const int ItemBias = 9;

// NtsText
/// <summary>Item.Dat name: bytes [1,21) reversed Big5.</summary>
public static string DecodeItemName(ReadOnlySpan<byte> rec370)
{
    if (rec370.Length < 21) return string.Empty;
    return DecodeReversedBig5(rec370.Slice(1, 20));
}

// SliceModels
public readonly record struct ItemRecord(
    int Id,
    string Name,
    int Category,
    int EquipSlot,
    int Effect1Code,
    int Effect1Value,
    int Effect2Code,
    int Effect2Value,
    int IconGroup,
    int IconId);

// ItemTable.cs
public static class ItemTable
{
    public const int RecordSize = 370;

    public static IReadOnlyList<ItemRecord> Load(string assetsRoot)
    {
        var path = Path.Combine(NtsPaths.DataDirectory(assetsRoot), "Item.Dat");
        var file = NtsTableFile.Open(path, RecordSize);
        var list = new List<ItemRecord>();
        foreach (var rec in file.EnumerateDataRows())
        {
            if (rec.Length < RecordSize) continue;
            var id = (int)NtsRecordFields.ReadScrambled(
                rec, 22, 2, NtsRecordFields.ItemU16Key, NtsRecordFields.ItemBias);
            if (id == 0) continue;
            var name = NtsText.DecodeItemName(rec);
            var category = (int)NtsRecordFields.ReadScrambled(
                rec, 21, 1, NtsRecordFields.ItemU8Key, NtsRecordFields.ItemBias);
            var equipSlot = (int)NtsRecordFields.ReadScrambled(
                rec, 48, 1, NtsRecordFields.ItemU8Key, NtsRecordFields.ItemBias);
            var e1c = (int)NtsRecordFields.ReadScrambled(
                rec, 32, 2, NtsRecordFields.ItemU16Key, NtsRecordFields.ItemBias);
            var e2c = (int)NtsRecordFields.ReadScrambled(
                rec, 34, 2, NtsRecordFields.ItemU16Key, NtsRecordFields.ItemBias);
            var e1v = (int)NtsRecordFields.ReadScrambled(
                rec, 38, 4, NtsRecordFields.ItemU32Key, NtsRecordFields.ItemBias);
            var e2v = (int)NtsRecordFields.ReadScrambled(
                rec, 42, 4, NtsRecordFields.ItemU32Key, NtsRecordFields.ItemBias);
            var iconGroup = (int)NtsRecordFields.ReadScrambled(
                rec, 93, 1, NtsRecordFields.ItemU8Key, NtsRecordFields.ItemBias);
            var iconId = (int)NtsRecordFields.ReadScrambled(
                rec, 24, 2, NtsRecordFields.ItemU16Key, NtsRecordFields.ItemBias);
            list.Add(new ItemRecord(
                id, name, category, equipSlot, e1c, e1v, e2c, e2v, iconGroup, iconId));
        }
        return list;
    }

    public static bool TryGet(IReadOnlyList<ItemRecord> rows, int id, out ItemRecord row)
    {
        foreach (var r in rows)
        {
            if (r.Id == id) { row = r; return true; }
        }
        row = default;
        return false;
    }
}
```

- [ ] **Step 4: Run 确认通过**

Run: `dotnet test tests/Qhlc.Core.Tests --filter FullyQualifiedName~ItemTableTests`  
Expected: PASS

- [ ] **Step 5: Commit**

```bash
git add src/Qhlc.Core tests/Qhlc.Core.Tests/ItemTableTests.cs
git commit -m "feat(core): load Item.Dat via ItemTable"
```

---

### Task 3: Wrist 槽 + ItemEquipCatalog

**Files:**
- Modify: `src/Qhlc.Inventory/Public/EquipmentSlot.cs`
- Create: `src/Qhlc.Inventory/Public/ItemEquipCatalog.cs`
- Create: `tests/Qhlc.Core.Tests/ItemEquipCatalogTests.cs`

**Interfaces:**
- Consumes: `ItemRecord` / `ItemTable`, `IEquipCatalog`
- Produces: `ItemEquipCatalog : IEquipCatalog`；`TryMapSlot(int itemEquipSlot, out EquipmentSlot slot)`

- [ ] **Step 1: 写失败测试**

```csharp
using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;
using Qhlc.Inventory.Public;

namespace Qhlc.Core.Tests;

public class ItemEquipCatalogTests
{
    [Fact]
    [Trait("TraceId", "TEST-0008")]
    public void ShortKnife_MapsToWeaponAtk102()
    {
        var rows = ItemTable.Load(NtsPaths.ResolveAssetsRoot());
        var cat = new ItemEquipCatalog(rows);
        Assert.True(cat.TryGet(10002, out var item));
        Assert.Equal(EquipmentSlot.Weapon, item.Slot);
        Assert.Equal(102, item.AtkBonus);
        Assert.Equal(0, item.WeaponBlockId);
        Assert.Equal("短刀", item.Name);
    }

    [Fact]
    [Trait("TraceId", "TEST-0008")]
    public void NonEquipOrFashion_NotInAll()
    {
        var rows = ItemTable.Load(NtsPaths.ResolveAssetsRoot());
        var cat = new ItemEquipCatalog(rows);
        Assert.DoesNotContain(cat.All, i => i.Id == 0);
        Assert.All(cat.All, i => Assert.True(
            i.Slot is EquipmentSlot.Head or EquipmentSlot.Body or EquipmentSlot.Weapon
                or EquipmentSlot.Wrist or EquipmentSlot.Shoes or EquipmentSlot.Accessory));
    }
}
```

- [ ] **Step 2: Run 确认失败**

Run: `dotnet test tests/Qhlc.Core.Tests --filter FullyQualifiedName~ItemEquipCatalogTests`  
Expected: FAIL

- [ ] **Step 3: 扩展枚举并实现目录**

```csharp
public enum EquipmentSlot
{
    Weapon = 0,
    Body = 1,
    Head = 2,
    Shoes = 3,
    Accessory = 4,
    Wrist = 5,
}

public sealed class ItemEquipCatalog : IEquipCatalog
{
    private readonly Dictionary<int, EquipmentItem> _byId;

    public ItemEquipCatalog(IReadOnlyList<ItemRecord> rows)
    {
        var list = new List<EquipmentItem>();
        foreach (var r in rows)
        {
            if (!TryMapSlot(r.EquipSlot, out var slot))
                continue;
            var (atk, def, hp) = MapEffects(r);
            list.Add(new EquipmentItem(r.Id, r.Name, slot, WeaponBlockId: 0, atk, def, hp));
        }
        _byId = list.ToDictionary(i => i.Id);
        All = list;
    }

    public IReadOnlyList<EquipmentItem> All { get; }

    public bool TryGet(int itemId, out EquipmentItem item) =>
        _byId.TryGetValue(itemId, out item!);

    public EquipmentItem? DefaultWeaponForNpc(int npcId) =>
        All.FirstOrDefault(i => i.Slot == EquipmentSlot.Weapon);

    public static bool TryMapSlot(int itemEquipSlot, out EquipmentSlot slot)
    {
        slot = itemEquipSlot switch
        {
            1 => EquipmentSlot.Head,
            2 => EquipmentSlot.Body,
            3 => EquipmentSlot.Weapon,
            4 => EquipmentSlot.Wrist,
            5 => EquipmentSlot.Shoes,
            6 => EquipmentSlot.Accessory,
            _ => (EquipmentSlot)(-1),
        };
        return itemEquipSlot is >= 1 and <= 6;
    }

    // source: partial — only 210/211/25/207
    private static (int Atk, int Def, int Hp) MapEffects(ItemRecord r)
    {
        int atk = 0, def = 0, hp = 0;
        Apply(r.Effect1Code, r.Effect1Value, ref atk, ref def, ref hp);
        Apply(r.Effect2Code, r.Effect2Value, ref atk, ref def, ref hp);
        return (atk, def, hp);
    }

    private static void Apply(int code, int value, ref int atk, ref int def, ref int hp)
    {
        switch (code)
        {
            case 210: atk += value; break;
            case 211: def += value; break;
            case 25:
            case 207: hp += value; break;
        }
    }
}
```

注意：`ItemEquipCatalog` 在 Inventory 程序集，需 `using Qhlc.Core.Public;`（Inventory 已依赖 Core）。

- [ ] **Step 4: Run 确认通过**

Run: `dotnet test tests/Qhlc.Core.Tests --filter FullyQualifiedName~ItemEquipCatalogTests`  
Expected: PASS

- [ ] **Step 5: Commit**

```bash
git add src/Qhlc.Inventory tests/Qhlc.Core.Tests/ItemEquipCatalogTests.cs
git commit -m "feat(inventory): ItemEquipCatalog from Item.Dat slots 1-6"
```

---

### Task 4: ItemIconResolver

**Files:**
- Create: `src/Qhlc.Core/Nts/ItemIconResolver.cs`
- Create: `tests/Qhlc.Core.Tests/ItemIconResolverTests.cs`

**Interfaces:**
- Consumes: `NtsArchive`, `NtsBmp`, `NtsPaths`
- Produces: `ItemIconResolver.TryDecode(string assetsRoot, int iconGroup, int iconId, out NtsRaster raster) -> bool`

- [ ] **Step 1: 写失败测试**

```csharp
[Fact]
[Trait("TraceId", "TEST-0008")]
public void ShortKnife_IconDecodesNonEmpty()
{
    var root = NtsPaths.ResolveAssetsRoot();
    Assert.True(ItemIconResolver.TryDecode(root, iconGroup: 0, iconId: 1013, out var raster));
    Assert.True(raster.Width > 0 && raster.Height > 0);
}

[Fact]
[Trait("TraceId", "TEST-0008")]
public void MissingIcon_ReturnsFalse()
{
    var root = NtsPaths.ResolveAssetsRoot();
    Assert.False(ItemIconResolver.TryDecode(root, 0, iconId: 999999, out _));
}
```

- [ ] **Step 2: Run 确认失败**

- [ ] **Step 3: 实现**

```csharp
public static class ItemIconResolver
{
    public static bool TryDecode(string assetsRoot, int iconGroup, int iconId, out NtsRaster raster)
    {
        raster = null!;
        var pic = Path.Combine(assetsRoot, "pic");
        if (!Directory.Exists(pic)) return false;
        var entry = $"{iconId}.bmp";
        foreach (var path in CandidateArchives(pic, iconGroup))
        {
            if (!File.Exists(path)) continue;
            try
            {
                var arch = NtsArchive.Open(path);
                if (!arch.TryReadEntry(entry, out var bmp) || bmp.Length == 0)
                    continue;
                raster = NtsBmp.Decode(bmp, NtsBmpKey.PureGreen);
                return raster.Width > 0 && raster.Height > 0;
            }
            catch
            {
                // try next archive
            }
        }
        return false;
    }

    private static IEnumerable<string> CandidateArchives(string picDir, int iconGroup)
    {
        var primary = iconGroup <= 0
            ? Path.Combine(picDir, "item.BMg")
            : Path.Combine(picDir, $"item{iconGroup}.BMg");
        yield return primary;
        foreach (var path in Directory.EnumerateFiles(picDir, "item*.BMg"))
        {
            if (!string.Equals(path, primary, StringComparison.OrdinalIgnoreCase))
                yield return path;
        }
    }
}
```

- [ ] **Step 4: Run 确认通过**

- [ ] **Step 5: Commit**

```bash
git add src/Qhlc.Core/Nts/ItemIconResolver.cs tests/Qhlc.Core.Tests/ItemIconResolverTests.cs
git commit -m "feat(core): resolve item icons from item*.BMg"
```

---

### Task 5: PlayerInventory + EquipSwap

**Files:**
- Create: `src/Qhlc.Inventory/Public/PlayerInventory.cs`
- Create: `src/Qhlc.Inventory/Public/EquipSwap.cs`
- Create: `tests/Qhlc.Core.Tests/PlayerInventoryTests.cs`

**Interfaces:**
- Produces:
  - `PlayerInventory`：`IReadOnlyList<(int ItemId, int Count)> Entries`；`TryAdd` / `TryRemove` / `ItemsForSlot(IEquipCatalog, EquipmentSlot)`
  - `EquipSwap.TryEquipFromBag(Character, PlayerInventory, IEquipCatalog, int itemId, out string error)`

- [ ] **Step 1: 写失败测试**

```csharp
[Fact]
[Trait("TraceId", "TEST-0008")]
public void Swap_MovesPreviousBackToBag()
{
    var rows = ItemTable.Load(NtsPaths.ResolveAssetsRoot());
    var cat = new ItemEquipCatalog(rows);
    var inv = new PlayerInventory(new[] { 10002, 10003 });
    var hero = new PlayerCharacter(
        1, "t", 2000, new CharacterStats(100, 100, 50, 50, 10, 10, 10, 10, 0), cat);
    Assert.True(EquipSwap.TryEquipFromBag(hero, inv, cat, 10002, out _));
    Assert.True(EquipSwap.TryEquipFromBag(hero, inv, cat, 10003, out _));
    Assert.Contains(inv.Entries, e => e.ItemId == 10002);
    Assert.DoesNotContain(inv.Entries, e => e.ItemId == 10003);
    Assert.True(hero.Loadout.TryGet(EquipmentSlot.Weapon, out var wid) && wid == 10003);
    Assert.Equal(113, hero.EffectiveStats().Atk); // Base 10 + 黄短刀 103
}
```

- [ ] **Step 2: Run 确认失败**

- [ ] **Step 3: 实现**

```csharp
public sealed class PlayerInventory
{
    private readonly List<(int ItemId, int Count)> _entries = new();

    public PlayerInventory(IEnumerable<int>? seedItemIds = null)
    {
        if (seedItemIds is null) return;
        foreach (var id in seedItemIds)
            TryAdd(id, 1);
    }

    public IReadOnlyList<(int ItemId, int Count)> Entries => _entries;

    public bool TryAdd(int itemId, int count = 1)
    {
        if (itemId <= 0 || count <= 0) return false;
        for (var i = 0; i < _entries.Count; i++)
        {
            if (_entries[i].ItemId == itemId)
            {
                _entries[i] = (itemId, _entries[i].Count + count);
                return true;
            }
        }
        _entries.Add((itemId, count));
        return true;
    }

    public bool TryRemove(int itemId, int count = 1)
    {
        for (var i = 0; i < _entries.Count; i++)
        {
            if (_entries[i].ItemId != itemId) continue;
            if (_entries[i].Count < count) return false;
            var left = _entries[i].Count - count;
            if (left == 0) _entries.RemoveAt(i);
            else _entries[i] = (itemId, left);
            return true;
        }
        return false;
    }

    public IEnumerable<int> ItemIdsForSlot(IEquipCatalog catalog, EquipmentSlot slot)
    {
        foreach (var (id, _) in _entries)
        {
            if (catalog.TryGet(id, out var it) && it.Slot == slot)
                yield return id;
        }
    }
}

public static class EquipSwap
{
    public static bool TryEquipFromBag(
        Character character,
        PlayerInventory inventory,
        IEquipCatalog catalog,
        int itemId,
        out string error)
    {
        error = "";
        if (!catalog.TryGet(itemId, out var item))
        {
            error = $"unknown item {itemId}";
            return false;
        }
        if (!inventory.TryRemove(itemId))
        {
            error = "not in bag";
            return false;
        }
        if (character.Loadout.TryGet(item.Slot, out var prev) && prev > 0)
            inventory.TryAdd(prev);
        if (!character.TryEquip(itemId, out error))
        {
            inventory.TryAdd(itemId);
            if (prev > 0) inventory.TryRemove(prev);
            return false;
        }
        return true;
    }
}
```

修复测试中的 Atk 断言为 `Assert.Equal(113, hero.EffectiveStats().Atk);`（Base 10 + 103）。

- [ ] **Step 4: Run 确认通过**

- [ ] **Step 5: Commit**

```bash
git add src/Qhlc.Inventory tests/Qhlc.Core.Tests/PlayerInventoryTests.cs
git commit -m "feat(inventory): memory bag and equip swap"
```

---

### Task 6: GameMain / World 注入真 Catalog 与背包

**Files:**
- Modify: `GameMain.cs`
- Modify: `scenes/world/WorldMapController.cs`
- Modify: `src/Qhlc.World/Public/WorldSession.cs`（若选择 Session 持有 Inventory；否则 Hud 持有亦可，二选一写进实现并保持单一持有者）

**Interfaces:**
- Consumes: `ItemTable`, `ItemEquipCatalog`, `PlayerInventory`
- Produces: `GameMain.EquipCatalog` 为 `ItemEquipCatalog`（缺表时回退 Stub + 日志）；`PlayerInventory` 可注入 World/Hud

- [ ] **Step 1: 在 `RunResolving` 成功后构建 catalog**

```csharp
// fields
public IEquipCatalog EquipCatalog { get; private set; } = new StubEquipCatalog();
public PlayerInventory PlayerInventory { get; private set; } = new();

// after ContentResolver.Resolve:
try
{
    var items = ItemTable.Load(AssetsRoot);
    EquipCatalog = new ItemEquipCatalog(items);
    var seeds = new[] { 10002, 10003 /* + 各槽各一件经 TryGet 过滤 */ };
    PlayerInventory = new PlayerInventory(
        seeds.Where(id => ItemTable.TryGet(items, id, out _)));
}
catch (Exception ex)
{
    GD.PrintErr($"Item.Dat load failed, using StubEquipCatalog: {ex.Message}");
    EquipCatalog = new StubEquipCatalog();
    PlayerInventory = new PlayerInventory();
}
```

- [ ] **Step 2: WorldMap 去掉试穿 Stub 钮（改由 Task 7 Hud 接管）；注入 Inventory**

```csharp
public PlayerInventory? PlayerInventory { get; set; }

// MountWorld:
world.PlayerInventory = PlayerInventory;

// 删除 SetupTryOnHud / OnTryOnPressed 及 TrialSword 硬编码路径
```

- [ ] **Step 3: 编译确认**

Run: `dotnet build Qhlc.Game.csproj`  
Expected: 0 Error

- [ ] **Step 4: Commit**

```bash
git add GameMain.cs scenes/world/WorldMapController.cs src/Qhlc.World/Public/WorldSession.cs
git commit -m "feat(game): inject ItemEquipCatalog and seed inventory"
```

---

### Task 7: WorldHud + main_Status 接线

**Files:**
- Create: `scenes/ui/WorldHudController.cs`
- Create: `scenes/ui/MainStatusController.cs`
- Modify: `scenes/ui/main_Status.tscn`（人手：Content 内加 `StatsLabel`、`BtnEquip`、`BtnBag`、`BtnPk`；可选关闭钮已有）
- Modify: `Qhlc.Game.csproj`
- Modify: `scenes/world/WorldMapController.cs`（`_Ready` 末尾 `AddChild` Hud）

**Interfaces:**
- Consumes: `PlayerCharacter.EffectiveStats()`, `PlayerInventory`, signals `OpenEquipRequested`
- Produces: 可见切换；属性文本刷新

- [ ] **Step 1: 人手在编辑器摆 main_Status Content 控件**（AI 不猜坐标；可用占位节点名约定）

节点名约定（必须）：

- `Content/StatsLabel` : `Label`
- `Content/BtnEquip` : `Button`（或 SkinButton）
- `Content/BtnBag` : `Button`（Disabled=true）
- `Content/BtnPk` : `Button`（Disabled=true）

- [ ] **Step 2: 实现 MainStatusController**

```csharp
public partial class MainStatusController : SkinWindow
{
    public PlayerCharacter? Player { get; set; }

    [Signal] public delegate void OpenEquipRequestedEventHandler();

    private Label? _stats;

    public override void _Ready()
    {
        base._Ready();
        _stats = GetNode<Label>("Content/StatsLabel");
        GetNode<Button>("Content/BtnEquip").Pressed += () =>
            EmitSignal(SignalName.OpenEquipRequested);
        GetNode<Button>("Content/BtnBag").Disabled = true;
        GetNode<Button>("Content/BtnPk").Disabled = true;
        Refresh();
    }

    public void Refresh()
    {
        if (Player is null || _stats is null) return;
        var s = Player.EffectiveStats();
        _stats.Text = $"HP {s.Hp}/{s.MaxHp}  ATK {s.Atk}  DEF {s.Def}";
    }
}
```

- [ ] **Step 3: 实现 WorldHudController**

```csharp
public partial class WorldHudController : CanvasLayer
{
    public PlayerCharacter? Player { get; set; }
    public PlayerInventory? Inventory { get; set; }
    public IEquipCatalog? Catalog { get; set; }
    public string AssetsRoot { get; set; } = "";
    public Action? OnEquipChanged { get; set; }

    private MainStatusController? _status;
    private EquipFormController? _equip; // Task 8
    private Button? _corner;

    public override void _Ready()
    {
        _corner = new Button { Text = "状态", Position = new Vector2(16, 16) };
        _corner.Pressed += ToggleStatus;
        AddChild(_corner);

        var packed = GD.Load<PackedScene>("res://scenes/ui/main_Status.tscn");
        _status = packed.Instantiate<MainStatusController>();
        _status.Player = Player;
        _status.Visible = false;
        _status.OpenEquipRequested += OpenEquip;
        AddChild(_status);
        // Equip form instantiated in Task 8
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false } key)
        {
            if (key.Keycode == Key.C) { ToggleStatus(); GetViewport().SetInputAsHandled(); }
            if (key.Keycode == Key.Escape) { CloseTop(); GetViewport().SetInputAsHandled(); }
        }
    }

    private void ToggleStatus()
    {
        if (_status is null) return;
        _status.Visible = !_status.Visible;
        if (_status.Visible) { _status.MoveToFront(); _status.Refresh(); }
    }

    private void CloseTop()
    {
        if (_equip is { Visible: true }) { _equip.Hide(); return; }
        if (_status is { Visible: true }) _status.Hide();
    }

    private void OpenEquip() { /* Task 8 */ }
}
```

- [ ] **Step 4: WorldMap `_Ready` 挂载 Hud**

```csharp
private void SetupWorldHud()
{
    var hud = new WorldHudController
    {
        Player = _session?.Player,
        Inventory = PlayerInventory,
        Catalog = EquipCatalog ?? new StubEquipCatalog(),
        AssetsRoot = AssetsRoot,
        OnEquipChanged = () => _playerView?.RefreshAfterEquip(_session!.Player),
    };
    AddChild(hud);
}
```

- [ ] **Step 5: Commit**

```bash
git add scenes/ui Qhlc.Game.csproj scenes/world/WorldMapController.cs
git commit -m "feat(ui): main_Status HUD with C toggle"
```

---

### Task 8: form_Equip 换装 UI

**Files:**
- Create: `scenes/ui/EquipFormController.cs`
- Modify: `scenes/ui/form_Equip.tscn`（人手：6 槽按钮/图标 + 候选列表容器）
- Modify: `scenes/ui/WorldHudController.cs`
- Modify: `Qhlc.Game.csproj`

**Interfaces:**
- Consumes: `EquipSwap`, `ItemIconResolver`, `ItemTable`（取 IconGroup/IconId；或 catalog+表旁路字典）
- Produces: 换装成功后 `Refresh` + `OnEquipChanged`

- [ ] **Step 1: 人手布局节点名约定**

- `Content/SlotHead` … 或统一 `Content/Slots` 下 6 个 `Button`：`Slot_Head`/`Slot_Body`/`Slot_Weapon`/`Slot_Wrist`/`Slot_Shoes`/`Slot_Accessory`
- `Content/CandidateList` : `ItemList` 或 `VBoxContainer`

- [ ] **Step 2: 实现 EquipFormController（核心逻辑）**

```csharp
public partial class EquipFormController : SkinWindow
{
    public PlayerCharacter? Player { get; set; }
    public PlayerInventory? Inventory { get; set; }
    public IEquipCatalog? Catalog { get; set; }
    public IReadOnlyList<ItemRecord>? ItemRows { get; set; }
    public string AssetsRoot { get; set; } = "";
    public Action? Equipped { get; set; }

    private EquipmentSlot? _picking;
    // cache slot buttons + candidate list in _Ready

    public void RefreshSlots()
    {
        foreach (EquipmentSlot slot in Enum.GetValues<EquipmentSlot>())
        {
            var btn = GetNode<Button>($"Content/Slot_{slot}");
            if (Player is not null && Player.Loadout.TryGet(slot, out var id)
                && Catalog!.TryGet(id, out var it))
            {
                btn.Text = it.Name;
                TrySetIcon(btn, id);
            }
            else btn.Text = $"({slot})";
        }
    }

    private void OnSlotPressed(EquipmentSlot slot)
    {
        _picking = slot;
        var list = GetNode<ItemList>("Content/CandidateList");
        list.Clear();
        foreach (var id in Inventory!.ItemIdsForSlot(Catalog!, slot))
        {
            Catalog!.TryGet(id, out var it);
            list.AddItem(it.Name);
            list.SetItemMetadata(list.ItemCount - 1, id);
        }
    }

    private void OnCandidateSelected(long index)
    {
        if (_picking is null || Player is null || Inventory is null || Catalog is null) return;
        var id = (int)GetNode<ItemList>("Content/CandidateList").GetItemMetadata((int)index);
        if (!EquipSwap.TryEquipFromBag(Player, Inventory, Catalog, id, out var err))
        {
            GD.PrintErr(err);
            return;
        }
        RefreshSlots();
        Equipped?.Invoke();
    }

    private void TrySetIcon(Button btn, int itemId)
    {
        if (ItemRows is null || !ItemTable.TryGet(ItemRows, itemId, out var row)) return;
        if (!ItemIconResolver.TryDecode(AssetsRoot, row.IconGroup, row.IconId, out var raster))
            return;
        // convert NtsRaster → ImageTexture（与 ActorView 相同路径）；失败则仅文字
    }
}
```

`WorldHudController.OpenEquip`：实例化或 `Show` `form_Equip`，赋值引用，`MoveToFront`，`RefreshSlots`。

缺 Item.Dat / 图标：槽位仍显示名称；`GD.Print` 警告，不崩溃。

- [ ] **Step 3: 编译 + 相关单测仍绿**

Run: `dotnet test tests/Qhlc.Core.Tests --filter TraceId=TEST-0008`  
Expected: PASS

- [ ] **Step 4: Commit**

```bash
git add scenes/ui Qhlc.Game.csproj
git commit -m "feat(ui): form_Equip swap from memory bag"
```

---

### Task 9: 门禁、手测、收尾

**Files:**
- Modify: `governance/trace/changes/CHG-0008.yaml`（`manual_review.confirmed`、verification 路径）
- 按需：`docs/ui/` 短 howto（仅当现有 howto 不足）

- [ ] **Step 1: check_all**

```powershell
$env:QHLC_ACTIVE_CHG = "CHG-0008"
./scripts/check_all.ps1
```

Expected: 全部通过。失败则修代码，不改门禁配置。

- [ ] **Step 2: 手测清单**

1. 进走图 → 角落「状态」或 `C` 开主面板 → 见 HP/ATK/DEF  
2. 点装备 → `form_Equip` → 点武器槽 → 选背包候选 → 属性变化、图标或名称更新  
3. `Esc` 先关装备再关主面板；关闭钮可用  

- [ ] **Step 3: 更新 CHG manual_review confirmed=true（手测通过后）并 commit**

```bash
git add governance/trace/changes/CHG-0008.yaml
git commit -m "chore(gov): confirm CHG-0008 manual review"
```

---

## Plan Self-Review

| Spec 项 | Task |
|---------|------|
| ItemTable 字段 | T2 |
| ItemEquipCatalog + 槽/效果映射 | T3（含 Wrist） |
| ItemIconResolver | T4 |
| PlayerInventory 种子 | T5 + T6 |
| main_Status 属性 + 入口 | T7 |
| form_Equip 换装 | T8 |
| C / 角落 / Esc | T7 |
| 缺表/缺图标容错 | T6 / T8 |
| TEST-0008 | T2–T5、T8 |
| CHG 治理 | T1、T9 |
| 非目标 C2/PK/造型7..11 | 未排期 |

无 TBD 占位；类型名跨任务一致（`ItemRecord.IconId`、`EquipSwap.TryEquipFromBag`、`EquipmentSlot.Wrist`）。
