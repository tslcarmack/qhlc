# 战斗与地图敌方 NPC 整图外观 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 己方继续玩家分层；敌方在地图和战斗中按解扰 `ModelId` 显示各自 `001` 整图。

**Architecture:** `ContentResolver` 为敌方生成 `NpcIdToNpcBlockId`；`Character.NpcBlockId` 与 `BodyBlockId` 分路；`NtsJma` 从 `001` 族（含分片）取整图；战斗缺槽回退待机，地图接站立/行走。

**Tech Stack:** Godot 4.7 .NET、C# / .NET 8、xUnit、治理门禁。

**Spec:** `docs/superpowers/specs/2026-12-19-battle-npc-appearance-design.md`

## Global Constraints

- 无用户确认的 `CHG-*.yaml` 不得改 `src/` / `tests/`。Task 1 完成后必须停下来等用户确认 scope。
- 规范性文档简体中文；代码标识符英文。
- 术语以 `governance/registry/terms.zh-CN.yaml` 为准。
- `Character` 不是 Node；World 与 Combat 不互相调用。
- `BodyBlockId` 仍只表示玩家身体；禁止把 `1156` 送进 `TrySynthesizeFrame`。
- 己方（含队友 `NpcCharacter`）`NpcBlockId` 恒为 0。是否画整图只看 `NpcBlockId`，不看类型。
- 本期不读 `001w`，不做巡逻，不改己方原貌。
- 有本地 `assets/jma/001.jma` 时测试必须真正断言；缺资源才允许与现有测试一样直接 `return`。
- 完成前：`$env:QHLC_ACTIVE_CHG="CHG-0010"; ./scripts/check_all.ps1`。不得把 `manual_review.confirmed` 设为 true。
- 本期不新增 Godot 无界面场景测试；战斗/地图画面用手测清单验收。

## File Structure

| 路径 | 职责 |
|------|------|
| `governance/trace/requirements/REQ-0008.yaml` | 敌方整图需求 |
| `governance/trace/changes/CHG-0010.yaml` | 变更单 |
| `src/Qhlc.Core/Nts/NtsJma.cs` | `001` 族查找、单帧、帧数、战斗槽探测 |
| `src/Qhlc.Core/Nts/NpcJmaPlayback.cs` | 战斗/地图缺槽回退后的序列选择 |
| `src/Qhlc.Core/Public/ResolvedContent.cs` | 新增 `NpcIdToNpcBlockId` |
| `src/Qhlc.Core/Nts/ContentResolver.cs` | 填对照表 |
| `src/Qhlc.Gameplay/Player/Public/AppearanceLayers.cs` | 增加 `NpcBlockId` |
| `src/Qhlc.Gameplay/Player/Public/Character.cs` | 持有 `NpcBlockId` 并写入外观 |
| `src/Qhlc.Gameplay/Player/Public/NpcCharacter.cs` | 构造传入 `NpcBlockId` |
| `src/Qhlc.Gameplay/Player/Public/CharacterFactory.cs` | 仅地图敌人赋值 |
| `src/Qhlc.Gameplay/Player/Public/ActorAnimator.cs` | 地图 NPC 站立/行走取帧 |
| `src/Qhlc.Game/World/ActorView.cs` | NPC 锚点不用 002 的 29px |
| `src/Qhlc.Game/World/WorldMapController.cs` | 敌人 `ActorView` 并每帧 Tick |
| `src/Qhlc.Game/Combat/BattleActorView.cs` | 战斗整图与待机回退 |
| `src/Qhlc.Game/GameMain.cs` | 日志打印敌方 NPC 块号 |
| `docs/architecture.zh-CN.md` | 外观从角色取出 |
| `tests/Qhlc.Core.Tests/NpcJmaTests.cs` | 读图与 `ModelId` |
| `tests/Qhlc.Core.Tests/ContentResolverTests.cs` | 默认遭遇对照表 |
| `tests/Qhlc.Core.Tests/CharacterFactoryTests.cs` | 工厂赋值 |
| `tests/Qhlc.Core.Tests/AppearanceLayersTests.cs` | 换装不改 `NpcBlockId` |
| `tests/Qhlc.Core.Tests/NpcJmaPlaybackTests.cs` | 缺槽回退 |
| `tests/Qhlc.Core.Tests/ActorAnimatorTests.cs` | 地图 NPC 站立帧推进 |
| `tests/Qhlc.Integration.Tests/EncounterLifecycleTests.cs` | 补 `ResolvedContent` 新参数 |

查找顺序：先 `001.jma`，再按文件名排序的 `001_*.jma`。同名块以先找到的为准。

默认遭遇验收：`10206→1156`，`10209→1066`。分片探针块：`1729`（不在 `001.jma`，槽 17 有 4 帧）。

---

### Task 1: REQ-0008 / CHG-0010

**Files:**
- Create: `governance/trace/requirements/REQ-0008.yaml`
- Create: `governance/trace/changes/CHG-0010.yaml`
- Create: `docs/superpowers/plans/2026-12-19-battle-npc-appearance.md`（本文件若尚未入库则一并提交）

**Interfaces:**
- Produces: 待用户确认的 scope：`core`, `player`, `tests`, `governance`；Game 脚本在 `src/Qhlc.Game`，清单无独立 game 模块时把 Game 改动记入 `impact.modules` 的现有模块说明，并在 CHG `documentation` 列出场景脚本路径。
- Produces: `TEST-0010`

- [ ] **Step 1: 写 REQ/CHG**

```yaml
# governance/trace/requirements/REQ-0008.yaml
id: REQ-0008
title: 敌方战斗与地图使用 NPC 整图外观
module: MOD-PLAYER
status: active
priority: high
description_zh: >
  己方保持 002:2000 分层。敌方按解扰 ModelId 读取 001 整图，
  地图播放站立并预留行走槽。缺块或缺少战斗待机/出手槽时回退 2000。
acceptance:
  - 默认遭遇敌方 10206 为 1156、10209 为 1066
  - 己方 NpcBlockId 为 0
  - 缺射箭槽时战斗回退该阵营待机
  - TEST-0010
tests:
  - TEST-0010
```

```yaml
# governance/trace/changes/CHG-0010.yaml
id: CHG-0010
title: 实现敌方 NPC 整图外观
requirements:
  - REQ-0008
scope:
  - core
  - player
  - tests
  - governance
impact:
  modules:
    - MOD-CORE
    - MOD-PLAYER
    - MOD-WORLD
    - MOD-COMBAT
  apis:
    - ResolvedContent.NpcIdToNpcBlockId
    - Character.NpcBlockId
    - AppearanceLayers.NpcBlockId
    - NtsJma.TryReadNpcSequence
    - NtsJma.TryReadNpcFrame
    - NtsJma.TryGetNpcSeqFrameCount
  data_migration: false
  manual_review:
    - description: 默认遭遇中两名敌人造型不同，己方仍为玩家分层
      confirmed: false
    - description: 地图敌人显示站立循环，进入战斗后仍为各自整图
      confirmed: false
acceptance:
  - 符合 REQ-0008
verification:
  tests:
    - TEST-0010
  checks:
    - architecture
    - contracts
    - doc-language
documentation:
  - docs/superpowers/specs/2026-12-19-battle-npc-appearance-design.md
  - docs/superpowers/plans/2026-12-19-battle-npc-appearance.md
  - docs/architecture.zh-CN.md
recovery:
  rollback: code_only
  notes: 001w and ally original looks out of scope
approvals:
  implementer: self
  reviewer: optional
  merged_by: self
```

- [ ] **Step 2: 跑影响分析**

Run: `dotnet run --project tools/Qhlc.Governance -- impact CHG-0010`  
Expected: 打印模块与 API 影响，无 CLI 崩溃。

- [ ] **Step 3: Commit**

```powershell
git add governance/trace/requirements/REQ-0008.yaml governance/trace/changes/CHG-0010.yaml docs/superpowers/plans/2026-12-19-battle-npc-appearance.md
git commit -m "chore(gov): CHG-0010 enemy NPC appearance scope"
```

- [ ] **Step 4: 停下，请用户确认 scope**

在对话中列出 scope：`core`, `player`, `tests`, `governance`。用户确认前不得改 `src/` 或 `tests/`。若用户要求任务分支，从当前 `main` 建 `chg-0010-npc-appearance` 再继续。

---

### Task 2: `001` 族读图与 ModelId

**Files:**
- Modify: `src/Qhlc.Core/Nts/NtsJma.cs`
- Create: `tests/Qhlc.Core.Tests/NpcJmaTests.cs`
- Test: `tests/Qhlc.Core.Tests/NpcTable` 可并入同一测试文件

**Interfaces:**
- Consumes: 现有 `TryReadNpcSequence`、`NpcTable.Load`、`JmaSet`
- Produces:
  - `NtsJma.TryReadNpcSequence(string assetsRoot, int modelId, int sequence, out NpcFrame[] frames)` — 改为搜索 `001` 族全部归档
  - `NtsJma.TryReadNpcFrame(string assetsRoot, int modelId, int sequence, int frameIndex, out NpcFrame frame)`
  - `NtsJma.TryGetNpcSeqFrameCount(string assetsRoot, int modelId, int sequence, out int frameCount)`
  - `NtsJma.NpcHasBattleSlots(string assetsRoot, int modelId)` — 槽 16、17、34、35 帧数均 > 0

- [ ] **Step 1: 写失败测试**

```csharp
using Qhlc.Core.Nts;
using Qhlc.Core.Nts.Tables;

namespace Qhlc.Core.Tests;

public class NpcJmaTests
{
    private static string? AssetsRoot()
    {
        var root = NtsPaths.ResolveAssetsRoot();
        return File.Exists(Path.Combine(NtsPaths.JmaDirectory(root), "001.jma")) ? root : null;
    }

    [Fact]
    [Trait("TraceId", "TEST-0010")]
    public void ZhangJiao_ModelId_Is_001_Block_1051()
    {
        var root = AssetsRoot();
        if (root is null) return;
        var zhang = NpcTable.Load(root).Single(n => n.Id == 10001);
        Assert.Equal(1051, zhang.ModelId);
    }

    [Fact]
    [Trait("TraceId", "TEST-0010")]
    public void DefaultEnemyBlocks_ReadBattleIdle()
    {
        var root = AssetsRoot();
        if (root is null) return;
        Assert.True(NtsJma.TryReadNpcSequence(root, 1156, 17, out var bandit));
        Assert.True(bandit.Length > 0);
        Assert.True(NtsJma.TryGetNpcSeqFrameCount(root, 1066, 17, out var n) && n > 0);
        Assert.True(NtsJma.NpcHasBattleSlots(root, 1156));
        Assert.True(NtsJma.NpcHasBattleSlots(root, 1066));
    }

    [Fact]
    [Trait("TraceId", "TEST-0010")]
    public void ShardOnlyBlock_1729_CanReadIdle()
    {
        var root = AssetsRoot();
        if (root is null) return;
        Assert.True(NtsJma.TryReadNpcFrame(root, 1729, 17, 0, out var frame));
        Assert.True(frame.Raster.Width > 0 && frame.Raster.Height > 0);
    }

    [Fact]
    [Trait("TraceId", "TEST-0010")]
    public void Block_1156_HasNoBowSlot()
    {
        var root = AssetsRoot();
        if (root is null) return;
        Assert.False(NtsJma.TryGetNpcSeqFrameCount(root, 1156, 45, out var count) && count > 0);
    }
}
```

- [ ] **Step 2: 跑测试，确认失败**

Run: `dotnet test tests/Qhlc.Core.Tests/Qhlc.Core.Tests.csproj --filter "FullyQualifiedName~NpcJmaTests" -v n`  
Expected: FAIL（`TryReadNpcFrame` / `NpcHasBattleSlots` 不存在，或 `1729` 读不到）。

- [ ] **Step 3: 实现读图**

在 `NtsJma` 把只打开 `001.jma` 的逻辑换成族内查找。保留 `modelId / 1000 == 1`。`ThrowStoneCart` 的 `1024` 与 `HorseFrames` 的 `1010` 仍须成功。

```csharp
public static bool TryReadNpcSequence(string assetsRoot, int modelId, int sequence, out NpcFrame[] frames)
{
    frames = [];
    if (!TryGetNpcSeqFrameCount(assetsRoot, modelId, sequence, out var count) || count < 1)
        return false;
    var result = new NpcFrame[count];
    for (var i = 0; i < count; i++)
    {
        if (!TryReadNpcFrame(assetsRoot, modelId, sequence, i, out result[i]))
            return false;
    }
    frames = result;
    return true;
}

public static bool TryReadNpcFrame(
    string assetsRoot, int modelId, int sequence, int frameIndex, out NpcFrame frame)
{
    frame = default;
    if (!TryResolveNpcSet(assetsRoot, modelId, out var set, out var index))
        return false;
    if (!set.TryGetSeqLength(index, sequence, out var count) || frameIndex < 0 || frameIndex >= count)
        return false;
    if (!set.TryGetFrame(index, sequence, frameIndex, out var image))
        return false;
    var raster = new NtsRaster(image.BitmapWidth, image.BitmapHeight, image.ToRgba());
    if (!RasterHasVisiblePixel(raster))
        return false;
    frame = new NpcFrame(raster, image.DrawOffsetX, image.DrawOffsetY);
    return true;
}

public static bool TryGetNpcSeqFrameCount(
    string assetsRoot, int modelId, int sequence, out int frameCount)
{
    frameCount = 0;
    return TryResolveNpcSet(assetsRoot, modelId, out var set, out var index)
        && set.TryGetSeqLength(index, sequence, out frameCount)
        && frameCount > 0;
}

public static bool NpcHasBattleSlots(string assetsRoot, int modelId) =>
    TryGetNpcSeqFrameCount(assetsRoot, modelId, 16, out _)
    && TryGetNpcSeqFrameCount(assetsRoot, modelId, 17, out _)
    && TryGetNpcSeqFrameCount(assetsRoot, modelId, 34, out _)
    && TryGetNpcSeqFrameCount(assetsRoot, modelId, 35, out _);

private static bool TryResolveNpcSet(
    string assetsRoot, int modelId, out JmaSet set, out int index)
{
    set = null!;
    index = -1;
    if (modelId / 1000 != 1)
        return false;
    var dir = NtsPaths.JmaDirectory(assetsRoot);
    if (!Directory.Exists(dir))
        return false;
    foreach (var path in EnumerateNpcArchives(dir))
    {
        if (!TryLoadSet(path, out set))
            continue;
        if (set.TryResolveBlockIndex($"{modelId}.jmp", out index))
            return true;
    }
    return false;
}

private static IEnumerable<string> EnumerateNpcArchives(string jmaDir)
{
    var body = Path.Combine(jmaDir, "001.jma");
    if (File.Exists(body))
        yield return body;
    foreach (var path in Directory.EnumerateFiles(jmaDir, "001_*.jma")
                 .OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
        yield return path;
}
```

现有 `JmaSet.TryGetSeqLength` 在帧数为 0 时返回 false。`TryGetNpcSeqFrameCount` 直接沿用该结果即可。

- [ ] **Step 4: 跑测试，确认通过**

Run: `dotnet test tests/Qhlc.Core.Tests/Qhlc.Core.Tests.csproj --filter "FullyQualifiedName~NpcJmaTests" -v n`  
Expected: PASS（有资源时）。另跑：`dotnet test tests/Qhlc.Core.Tests/Qhlc.Core.Tests.csproj --filter "FullyQualifiedName~NtsJma" -v n`，旧合成测试仍绿。

- [ ] **Step 5: Commit**

```powershell
git add src/Qhlc.Core/Nts/NtsJma.cs tests/Qhlc.Core.Tests/NpcJmaTests.cs
git commit -m "feat(core): read 001-family NPC frames including shards"
```

---

### Task 3: ContentResolver 对照表

**Files:**
- Modify: `src/Qhlc.Core/Public/ResolvedContent.cs`
- Modify: `src/Qhlc.Core/Nts/ContentResolver.cs`
- Modify: `tests/Qhlc.Core.Tests/ContentResolverTests.cs`
- Modify: `tests/Qhlc.Core.Tests/CharacterFactoryTests.cs`
- Modify: `tests/Qhlc.Integration.Tests/EncounterLifecycleTests.cs`
- Modify: `src/Qhlc.Game/GameMain.cs`（仅日志；若 Task 1 用户确认发生在 Game 改动前，把本步留到 Task 6 亦可，但 record 新参数必须同步所有构造点）

**Interfaces:**
- Consumes: `NpcTable`、`NtsJma.NpcHasBattleSlots`
- Produces: `ResolvedContent.NpcIdToNpcBlockId`（`IReadOnlyDictionary<int,int>`）。缺省空字典。己方 Id 不出现。

`ResolvedContent` 改为：

```csharp
public sealed record ResolvedContent(
    int AreaId,
    string SceneName,
    IReadOnlyList<int> AllyNpcIds,
    IReadOnlyList<int> EnemyNpcIds,
    IReadOnlyDictionary<int, int> NpcIdToBlockId,
    IReadOnlyDictionary<int, int> NpcIdToNpcBlockId);
```

所有现有 `new ResolvedContent(...)` 补最后一个参数。测试里无 NPC 整图时传 `new Dictionary<int, int>()`。

- [ ] **Step 1: 写失败测试**

在 `ContentResolverTests` 追加：

```csharp
[Fact]
[Trait("TraceId", "TEST-0010")]
public void Resolve_maps_default_enemies_to_npc_blocks()
{
    var root = AssetsRoot();
    if (root is null) return;
    var r = ContentResolver.Resolve(root);
    Assert.Equal(1156, r.NpcIdToNpcBlockId[10206]);
    Assert.Equal(1066, r.NpcIdToNpcBlockId[10209]);
    Assert.False(r.NpcIdToNpcBlockId.ContainsKey(10001));
    Assert.Equal(2000, r.NpcIdToBlockId[10206]);
    Assert.All(r.AllyNpcIds, id => Assert.False(r.NpcIdToNpcBlockId.ContainsKey(id)));
}
```

同步改构造点，否则后续无法编译。`CharacterFactoryTests.TestContent` 末尾先补 `new Dictionary<int, int>()`；`EncounterLifecycleTests.Area` 改为：

```csharp
private static readonly ResolvedContent Area = new(1, "Town", [1, 2], [3], new Dictionary<int, int>(), new Dictionary<int, int>());
```

工厂写入 `NpcBlockId` 放到 Task 4。

- [ ] **Step 2: 跑测试，确认失败**

Run: `dotnet test tests/Qhlc.Core.Tests/Qhlc.Core.Tests.csproj --filter "FullyQualifiedName~ContentResolverTests" -v n`  
Expected: FAIL（无 `NpcIdToNpcBlockId` 或映射仍为空）。

- [ ] **Step 3: 实现对照表**

`TryPickParty` 在填完 `blocks` 后：

```csharp
var npcBlocks = new Dictionary<int, int>();
var npcById = npcs.ToDictionary(n => n.Id);
foreach (var enemyId in enemies)
{
    if (!npcById.TryGetValue(enemyId, out var row))
        continue;
    if (NtsJma.NpcHasBattleSlots(assetsRoot, row.ModelId))
        npcBlocks[enemyId] = row.ModelId;
}
```

`Resolve` 把 `npcBlocks` 传入 `ResolvedContent`。`LogSelection` 增打 `npcBlocks`。禁止把 `ModelId` 写入 `NpcIdToBlockId`。

- [ ] **Step 4: 跑测试，确认通过**

Run: `dotnet test qhlc.sln --filter "FullyQualifiedName~ContentResolverTests|FullyQualifiedName~EncounterLifecycleTests|FullyQualifiedName~CharacterFactoryTests" -v n`  
Expected: PASS。`Resolve_returns_3_allies_and_2_enemies` 仍要求 `NpcIdToBlockId.Count == 5`。

- [ ] **Step 5: Commit**

```powershell
git add src/Qhlc.Core/Public/ResolvedContent.cs src/Qhlc.Core/Nts/ContentResolver.cs tests/Qhlc.Core.Tests/ContentResolverTests.cs tests/Qhlc.Core.Tests/CharacterFactoryTests.cs tests/Qhlc.Integration.Tests/EncounterLifecycleTests.cs
git commit -m "feat(core): map enemy ModelId to 001 NPC blocks"
```

---

### Task 4: Character / AppearanceLayers / 工厂

**Files:**
- Modify: `src/Qhlc.Gameplay/Player/Public/AppearanceLayers.cs`
- Modify: `src/Qhlc.Gameplay/Player/Public/Character.cs`
- Modify: `src/Qhlc.Gameplay/Player/Public/NpcCharacter.cs`
- Modify: `src/Qhlc.Gameplay/Player/Public/CharacterFactory.cs`
- Modify: `tests/Qhlc.Core.Tests/CharacterFactoryTests.cs`
- Modify: `tests/Qhlc.Core.Tests/AppearanceLayersTests.cs`

**Interfaces:**
- Consumes: `ResolvedContent.NpcIdToNpcBlockId`
- Produces:
  - `Character.NpcBlockId`（`int`，缺省 0）
  - `AppearanceLayers(int BodyBlockId, int WeaponBlockId, IReadOnlyDictionary<int,int> PartOverrides, int NpcBlockId)`
  - `NpcCharacter(..., int npcBlockId = 0)`
  - `CreateParty` 全员 `NpcBlockId==0`；`CreateMapNpcs` 按表赋值

`AppearanceLayers` 现有三参数构造全部改为四参数，第四个为 `NpcBlockId`。`Character.GetAppearanceLayers()`：

```csharp
return new AppearanceLayers(BodyBlockId, weaponBlockId, EmptyPartOverrides, NpcBlockId);
```

`Character` 构造增加 `int npcBlockId = 0`，赋给 `NpcBlockId`。`PlayerCharacter` 不传，保持 0。

- [ ] **Step 1: 写失败测试**

`CharacterFactoryTests.TestContent` 增加：

```csharp
new Dictionary<int, int> { [10206] = 1156, [10209] = 1066 }
```

```csharp
[Fact]
[Trait("TraceId", "TEST-0010")]
public void Factory_assigns_npc_blocks_only_to_map_enemies()
{
    var content = TestContent();
    var party = CharacterFactory.CreateParty(content, new StubEquipCatalog());
    Assert.All(party.Members, m => Assert.Equal(0, m.NpcBlockId));
    var npcs = CharacterFactory.CreateMapNpcs(
        content, new StubEquipCatalog(), [(1, 2), (3, 4)]);
    Assert.Equal(1156, npcs[0].NpcBlockId);
    Assert.Equal(1066, npcs[1].NpcBlockId);
    Assert.Equal(2000, npcs[0].BodyBlockId);
}
```

`AppearanceLayersTests.Character_EquipWeapon_UpdatesAppearanceLayers` 末尾加：

```csharp
Assert.Equal(0, hero.GetAppearanceLayers().NpcBlockId);
```

并新增：

```csharp
[Fact]
[Trait("TraceId", "TEST-0010")]
public void Enemy_equip_does_not_clear_npc_block()
{
    var cat = LoadCatalog();
    var enemy = new NpcCharacter(
        10206, "bandit", 2000,
        new CharacterStats(100, 100, 50, 50, 10, 10, 10, 10, 0),
        cat, npcBlockId: 1156);
    Assert.True(enemy.TryEquip(10002, out _));
    var layers = enemy.GetAppearanceLayers();
    Assert.Equal(1156, layers.NpcBlockId);
    Assert.Equal(2015, layers.WeaponBlockId);
}
```

- [ ] **Step 2: 跑测试，确认失败**

Run: `dotnet test tests/Qhlc.Core.Tests/Qhlc.Core.Tests.csproj --filter "FullyQualifiedName~CharacterFactoryTests|FullyQualifiedName~AppearanceLayersTests" -v n`  
Expected: FAIL。

- [ ] **Step 3: 实现赋值**

`CreateMapNpcs` 调用：

```csharp
var npcBlockId = content.NpcIdToNpcBlockId.TryGetValue(enemyId, out var npcBlock)
    ? npcBlock
    : 0;
var npc = BuildNpc(enemyId, content, catalog, resolveStats, resolveName, npcBlockId);
```

`CreateParty` 的 `BuildNpc` 不传或传 0。`ResolveBlockId` 仍只读 `NpcIdToBlockId`。

- [ ] **Step 4: 跑测试，确认通过**

Run: `dotnet test tests/Qhlc.Core.Tests/Qhlc.Core.Tests.csproj --filter "FullyQualifiedName~CharacterFactoryTests|FullyQualifiedName~AppearanceLayersTests" -v n`  
Expected: PASS。

- [ ] **Step 5: Commit**

```powershell
git add src/Qhlc.Gameplay/Player/Public/AppearanceLayers.cs src/Qhlc.Gameplay/Player/Public/Character.cs src/Qhlc.Gameplay/Player/Public/NpcCharacter.cs src/Qhlc.Gameplay/Player/Public/CharacterFactory.cs tests/Qhlc.Core.Tests/CharacterFactoryTests.cs tests/Qhlc.Core.Tests/AppearanceLayersTests.cs
git commit -m "feat(player): carry NpcBlockId on enemy appearance layers"
```

---

### Task 5: 缺槽回退与地图动画

**Files:**
- Create: `src/Qhlc.Core/Nts/NpcJmaPlayback.cs`
- Create: `tests/Qhlc.Core.Tests/NpcJmaPlaybackTests.cs`
- Modify: `src/Qhlc.Gameplay/Player/Public/ActorAnimator.cs`
- Modify: `tests/Qhlc.Core.Tests/ActorAnimatorTests.cs`

**Interfaces:**
- Consumes: `TryGetNpcSeqFrameCount`、`TryReadNpcFrame`、`JmaFacing`
- Produces:
  - `NpcJmaPlayback.ResolveBattleSequence(string root, int npcBlockId, int requestedSeq, int team, out int sequence)`
  - `NpcJmaPlayback.ResolveMapSequence(string root, int npcBlockId, int requestedSeq, out int sequence)`
  - `ActorAnimator` 在 `NpcBlockId>0` 时用上述地图序列取帧；失败再走 `BodyBlockId` 分层

回退规则（与规格第 4 节一致）：

- 战斗：`requestedSeq` 有帧则用之；否则 `16+team`；再否则返回 false。
- 地图：`requestedSeq` 有帧则用之；否则取 `8..15` 中最小且帧数 > 0 的槽；再否则返回 false。

- [ ] **Step 1: 写失败测试**

```csharp
using Qhlc.Core.Nts;

namespace Qhlc.Core.Tests;

public class NpcJmaPlaybackTests
{
    private static string? AssetsRoot()
    {
        var root = NtsPaths.ResolveAssetsRoot();
        return File.Exists(Path.Combine(NtsPaths.JmaDirectory(root), "001.jma")) ? root : null;
    }

    [Fact]
    [Trait("TraceId", "TEST-0010")]
    public void EnemyBow_FallsBackToTeamIdle()
    {
        var root = AssetsRoot();
        if (root is null) return;
        Assert.True(NpcJmaPlayback.ResolveBattleSequence(root, 1156, requestedSeq: 45, team: 1, out var seq));
        Assert.Equal(17, seq);
    }

    [Fact]
    [Trait("TraceId", "TEST-0010")]
    public void EnemyStrike_KeepsRequestedSlot()
    {
        var root = AssetsRoot();
        if (root is null) return;
        Assert.True(NpcJmaPlayback.ResolveBattleSequence(root, 1156, requestedSeq: 35, team: 1, out var seq));
        Assert.Equal(35, seq);
    }

    [Fact]
    [Trait("TraceId", "TEST-0010")]
    public void MapPresentStand_KeepsRequestedSlot()
    {
        var root = AssetsRoot();
        if (root is null) return;
        Assert.True(NpcJmaPlayback.ResolveMapSequence(root, 1156, requestedSeq: 12, out var seq));
        Assert.Equal(12, seq);
    }

    [Fact]
    [Trait("TraceId", "TEST-0010")]
    public void MapMissingMountSlot_FallsBackToLowestStand()
    {
        var root = AssetsRoot();
        if (root is null) return;
        Assert.False(NtsJma.TryGetNpcSeqFrameCount(root, 1156, 18, out _));
        Assert.True(NpcJmaPlayback.ResolveMapSequence(root, 1156, requestedSeq: 18, out var seq));
        Assert.InRange(seq, 8, 15);
        Assert.True(NtsJma.TryGetNpcSeqFrameCount(root, 1156, seq, out _));
        for (var stand = 8; stand < seq; stand++)
            Assert.False(NtsJma.TryGetNpcSeqFrameCount(root, 1156, stand, out _));
    }
}
```

`ActorAnimatorTests` 追加（有资源才跑）：

```csharp
[Fact]
[Trait("TraceId", "TEST-0010")]
public void Npc_idle_advances_stand_frames()
{
    var root = Qhlc.Core.Nts.NtsPaths.ResolveAssetsRoot();
    if (!File.Exists(Path.Combine(Qhlc.Core.Nts.NtsPaths.JmaDirectory(root), "001.jma")))
        return;
    var cat = new StubEquipCatalog();
    var enemy = new NpcCharacter(
        10206, "bandit", 2000,
        new CharacterStats(10, 10, 10, 10, 1, 1, 1, 1, 0),
        cat, npcBlockId: 1156);
    enemy.Facing = 4;
    var anim = new ActorAnimator();
    anim.Tick(0, enemy);
    Assert.True(anim.TryGetFrame(root, enemy, out var raster, out _, out _));
    Assert.True(raster.Width > 0);
    anim.Tick(0.2, enemy);
    Assert.True(anim.FrameIndex >= 0);
}
```

- [ ] **Step 2: 跑测试，确认失败**

Run: `dotnet test tests/Qhlc.Core.Tests/Qhlc.Core.Tests.csproj --filter "FullyQualifiedName~NpcJmaPlaybackTests|FullyQualifiedName~ActorAnimatorTests" -v n`  
Expected: FAIL。

- [ ] **Step 3: 实现回退与 Animator**

`NpcJmaPlayback.cs`：

```csharp
namespace Qhlc.Core.Nts;

/// <summary>为 NPC 整图选择实际播放槽位。战斗缺槽回退阵营待机，地图缺槽回退最小可用站立槽。</summary>
public static class NpcJmaPlayback
{
    public static bool ResolveBattleSequence(
        string assetsRoot, int npcBlockId, int requestedSeq, int team, out int sequence)
    {
        sequence = requestedSeq;
        if (NtsJma.TryGetNpcSeqFrameCount(assetsRoot, npcBlockId, requestedSeq, out _))
            return true;
        sequence = 16 + team;
        return NtsJma.TryGetNpcSeqFrameCount(assetsRoot, npcBlockId, sequence, out _);
    }

    public static bool ResolveMapSequence(
        string assetsRoot, int npcBlockId, int requestedSeq, out int sequence)
    {
        sequence = requestedSeq;
        if (NtsJma.TryGetNpcSeqFrameCount(assetsRoot, npcBlockId, requestedSeq, out _))
            return true;
        for (var stand = 8; stand <= 15; stand++)
        {
            if (!NtsJma.TryGetNpcSeqFrameCount(assetsRoot, npcBlockId, stand, out _))
                continue;
            sequence = stand;
            return true;
        }
        return false;
    }
}
```

`ActorAnimator.TryGetFrame`：若 `layers.NpcBlockId > 0`，先 `ResolveMapSequence`，再 `TryReadNpcFrame(..., _animFrame % count, out frame)`，成功则输出 `frame.Raster` 与 `frame.OffsetX/Y`。失败则继续现有 `BodyBlockId` 合成。`RefreshAnimFrameCount` 对 NPC 走 `TryGetNpcSeqFrameCount`。缓存键要把 `NpcBlockId` 算进去，避免和玩家帧混用。

- [ ] **Step 4: 跑测试，确认通过**

Run: `dotnet test tests/Qhlc.Core.Tests/Qhlc.Core.Tests.csproj --filter "FullyQualifiedName~NpcJmaPlaybackTests|FullyQualifiedName~ActorAnimatorTests" -v n`  
Expected: PASS。玩家 `Stick_facing_keeps_walk_frame_phase` 仍绿。

- [ ] **Step 5: Commit**

```powershell
git add src/Qhlc.Core/Nts/NpcJmaPlayback.cs src/Qhlc.Gameplay/Player/Public/ActorAnimator.cs tests/Qhlc.Core.Tests/NpcJmaPlaybackTests.cs tests/Qhlc.Core.Tests/ActorAnimatorTests.cs
git commit -m "feat(player): play NPC stand and walk frames on the map"
```

---

### Task 6: 战斗视图与地图敌人视图

**Files:**
- Modify: `src/Qhlc.Game/Combat/BattleActorView.cs`
- Modify: `src/Qhlc.Game/World/ActorView.cs`
- Modify: `src/Qhlc.Game/World/WorldMapController.cs`
- Modify: `src/Qhlc.Game/GameMain.cs`

**Interfaces:**
- Consumes: `AppearanceLayers.NpcBlockId`、`NpcJmaPlayback`、`TryReadNpcFrame`、`WorldSession.MapNpcs`
- Produces: 战斗/地图按 `NpcBlockId` 分支绘制；己方路径不变

本期无新的 Godot 单测。实现后编译 Game 工程，画面靠 Task 7 手测。

- [ ] **Step 1: 改 BattleActorView**

`SetSequence` / `PoseDuration` / `ApplyFrame`：当 `_layers.NpcBlockId > 0`：

1. `NpcJmaPlayback.ResolveBattleSequence(_root, _layers.NpcBlockId, sequence, _unit.Team, out var resolved)`
2. 成功则用 `TryGetNpcSeqFrameCount` / `TryReadNpcFrame`
3. 失败则回退现有 `_layers.BodyBlockId` + `_layers.WeaponBlockId` 分层
4. NPC 帧：`_sprite.Position = new Vector2(frame.OffsetX, frame.OffsetY)`，不要用 `FootY=29`
5. 缓存键包含 resolved 序列与帧号；`SetSequence` 在回退后把 `_sequence` 设为实际播放槽，避免每帧重复解析失败

`Tick` 里请求的 `sequence` 仍按现逻辑计算（位移用 `_walk`，否则 `pose + Team`），回退发生在取帧时。

- [ ] **Step 2: 改 ActorView 与 WorldMapController**

`ActorView.SyncTransform`：若 `character.NpcBlockId > 0`，`_sprite.Position = new Vector2(originX, originY)`（`TryReadNpcFrame` 的 DrawOffset）；否则保持 `(-originX, FootOffsetY - originY)`。

`WorldMapController`：

- 增加 `List<ActorView> _enemyViews`
- `SpawnEnemies` 改为遍历 `_session.MapNpcs`（位置用 `FootX/FootY`），为每个敌人建 `Node2D` + `Sprite2D` + `ActorView`，`BindAssetsRoot`，`Prime`
- 保留 `Area2D` 点击盒；贴图失败时仍可用现占位，但优先 `ActorView`
- `_Process` 在 `_playerView.Tick` 之后：`for (i) _enemyViews[i].Tick(delta, _session.MapNpcs[i])`
- 删除仅用于静帧的 `TryLoadEnemyStandSprite` 路径，或留作 `ActorView` 失败时的回退；回退时敌方 `NpcBlockId==0` 仍合成 `2000`

`GameMain.PrintResolvedContent` 增加：

```csharp
var npcBlocks = string.Join(
    ",",
    content.NpcIdToNpcBlockId.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key}->{kv.Value:D4}"));
```

打进现有启动日志。

- [ ] **Step 3: 编译**

Run: `dotnet build qhlc.sln -c Debug`  
Expected: 0 error。

- [ ] **Step 4: Commit**

```powershell
git add src/Qhlc.Game/Combat/BattleActorView.cs src/Qhlc.Game/World/ActorView.cs src/Qhlc.Game/World/WorldMapController.cs src/Qhlc.Game/GameMain.cs
git commit -m "feat(game): draw enemy NPC whole images in battle and on the map"
```

---

### Task 7: 架构说明、门禁与手测记录

**Files:**
- Modify: `docs/architecture.zh-CN.md`
- Modify: `governance/trace/changes/CHG-0010.yaml`（只更新 verification / recovery notes，不改 `manual_review.confirmed`）
- Create: `.superpowers/sdd/chg-0010-hand-test.md`（手测清单，可不入库）

**Interfaces:**
- Consumes: Task 2–6 全部产物
- Produces: 文档与 `check_all` 结果

- [ ] **Step 1: 更新架构文档**

在「从入口跟一次战斗」第 2、3 步各补一句：地图敌人与战斗单位从 `Character.GetAppearanceLayers()` 取外观；`NpcBlockId>0` 时 Game 读 `001` 整图，否则按 `BodyBlockId` 分层。在「按问题找文件」表增加一行：敌方外观 → `ContentResolver` / `Character.NpcBlockId` / `BattleActorView`。

- [ ] **Step 2: 跑 TEST-0010 与全量检查**

```powershell
dotnet test qhlc.sln --filter "TraceId=TEST-0010"
$env:QHLC_ACTIVE_CHG="CHG-0010"
./scripts/check_all.ps1
```

Expected: TEST-0010 全绿；`check_all` 通过。format 失败则只改本变更触及的文件。

- [ ] **Step 3: 手测清单（执行者勾选，不把 confirmed 改为 true）**

1. 普通启动进入涿郡：地图上 `竄山賊` 与 `黃巾軍師` 造型不同，且能对上双刀山贼与持杖军师。
2. 遇敌进入战斗：两名敌人仍是上述整图；己方三人仍是玩家分层。
3. 己方换武器：走图外观仍随武器变。
4. `--full-battle`：能解析到 `001` 块的敌人不再共用同一张图。
5. 将某敌人 `NpcBlockId` 临时改为 `1999` 再开战：该敌人回退 `2000` 分层，战斗不中断。测完还原。

- [ ] **Step 4: Commit**

```powershell
git add docs/architecture.zh-CN.md governance/trace/changes/CHG-0010.yaml
git commit -m "docs: record enemy NPC appearance architecture and CHG-0010 checks"
```

---

## Plan Self-Review

| Spec | Task |
|------|------|
| 解扰 ModelId 即 001 块号 | T2 |
| 分片可读 | T2（1729） |
| NpcIdToNpcBlockId / 默认 1156、1066 | T3 |
| 己方 NpcBlockId=0，仅地图敌人赋值 | T4 |
| 换装不改 NpcBlockId | T4 |
| 战斗缺槽回待机 | T5、T6 |
| 地图站立/行走与回退最小站立槽 | T5、T6 |
| NPC 锚点不用 29px | T6 |
| 失败回退 2000 | T5–T6 |
| 架构文档与 CHG | T1、T7 |
| 不叠 001w、不改己方原貌、不巡逻 | Global Constraints |
| Godot 场景测试 | 明确改为手测，见 Global Constraints |

无 TBD。`ResolvedContent` 新增参数后，Integration 构造点已列入 T3。`ThrowStone`/`HorseFrames` 继续走扩展后的 `TryReadNpcSequence`。
