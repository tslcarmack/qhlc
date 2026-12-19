# 战斗与地图敌方 NPC 整图外观设计规格

| 字段 | 值 |
|------|-----|
| 状态 | 对话批准（2026-12-19） |
| 范围 | 己方仍用玩家分层；敌方战斗与地图改用 `001` 整图 |
| 前序 | 装备外观同步（CHG-0009）；角色 OOP；`002:2000` 白名单合成 |
| 数据 | `Npc.Dat +14 ModelId`（解扰后为 `001` 块号）；`001*.jma` / `.Jxa`（§03.4 / §05.1） |

## 1. 背景与目标

### 1.1 问题

当前战斗与地图上的单位都绑定 `JmaWhitelist` 的 `2000`，再用玩家分层合成，所以一场里所有人看起来一样。`BattleEncounter.AppearanceFor` 已按单位取外观，缺的是敌方没有接到各自的 NPC 整图。

`Npc.Dat +14` 与其它战斗字段一样是混排存储。`NpcTable` 解扰后的 `ModelId` 是 `001` 族 4 位块号。先前文档把 `+14` 当明文，读成 `22037` 这类 5 位数，才判定“对照表不在 `data/`”。实测：5999 条 NPC 中 5981 条的解扰 `ModelId` 能在 `001*.jma` 找到同号块；默认遭遇 `竄山賊 10206→1156`、`黃巾軍師 10209→1066` 的战斗待机帧与身份相符。

### 1.2 目标

- 己方（含队长与队友）继续 `002:2000` 分层，换装外观保持现状。
- 敌方在地图和战斗中显示各自 `001` 整图。
- 对照表由解扰 `ModelId` 生成；缺块或缺少战斗待机/出手槽时回退 `2000`。
- 地图敌人播放站立循环，并接上行走槽，供以后巡逻使用；本期敌人仍不主动移动。

### 1.3 非目标

- 己方改成各 NPC 原貌
- 叠加 `001w` 武器层（待机帧里兵器已在 `001` 本体上）
- 还原完整客户端外观装配器
- 地图敌人巡逻或其它新行为
- 修正文档库里把 `ModelId` 当明文的旧表述（实现以本规格与实测为准）

### 1.4 已定决策

| 决策 | 选择 |
|------|------|
| 己方 / 敌方 | 己方玩家分层；敌方 `001` 整图 |
| 块号来源 | 解扰 `ModelId` 写入对照表；缺块或缺战斗槽回退 `2000` |
| 地图 | 敌方也改 `001` 整图 |
| 地图动作 | 站立与行走都接上 |
| 缺战斗动作槽 | 回退该阵营战斗待机 |
| 架构 | `NpcBlockId` 与 `BodyBlockId` 分路（方案 1） |

## 2. 架构与数据流

外观仍从角色对象取出。战斗控制器和地图控制器不另查 `Npc.Dat`。

```
Npc.Dat +14 解扰 ModelId
        │
        ▼
ContentResolver：己方 NpcIdToBlockId=2000
                 敌方 NpcIdToNpcBlockId=可用 001 块号
        │
        ▼
CharacterFactory：己方 NpcBlockId=0
                  地图敌人写入 NpcBlockId
        │
        ▼
Character.GetAppearanceLayers() ──► AppearanceLayers
        │                              │
        ├─ 地图 ActorView / ActorAnimator
        └─ BattleEncounter.AppearanceFor → BattleActorView
                    │
                    ├─ NpcBlockId>0 → NtsJma 读 001 整图
                    └─ 否则 → TrySynthesizeFrame(BodyBlockId=2000)
```

| 位置 | 职责 |
|------|------|
| Core `NpcTable` | 继续解扰 `ModelId`；该值即 `001` 块号 |
| Core `ContentResolver` | 生成两张表：`NpcIdToBlockId` 全员 `2000`；`NpcIdToNpcBlockId` 仅含可用敌方块号 |
| Core `NtsJma` | `001` 族（含分片）按块号、槽位取整图帧；分层合成接口保持只服务白名单 |
| Player `Character` | 新增 `NpcBlockId`；`BodyBlockId` 仍只表示玩家身体 |
| Player `CharacterFactory` | 仅 `CreateMapNpcs` 给敌人写 `NpcBlockId`；`CreateParty` 全员为 0 |
| Player `ActorAnimator` | `NpcBlockId>0` 时走 NPC 站立/行走帧 |
| Game 地图 | 敌人改为 `ActorView`，每帧 Tick |
| Game 战斗 | `BattleActorView` 按 `NpcBlockId` 分支取帧 |

`NpcCharacter` 既用于己方队友，也用于地图敌人。是否画整图只看 `NpcBlockId`，不看类型。

## 3. 组件约定

### 3.1 对照表

`ResolvedContent` 新增 `NpcIdToNpcBlockId`。

敌方写入条件（同时满足）：

1. `NpcTable` 给出的 `ModelId` 能在 `001*.jma` 中解析到同名块。
2. 该块具备战斗待机槽 `16` 与 `17`，以及出手槽 `34` 与 `35`，且对应槽帧数大于 0。

不满足则该敌方 Id 不出现在 `NpcIdToNpcBlockId` 中。己方 Id 永不写入此表。

`NpcIdToBlockId` 保持现语义：本场每个 Id 映射到可合成的玩家身体块，当前仍为 `2000`。

默认遭遇验收值：

| NpcId | 名称 | NpcBlockId |
|------:|------|----------:|
| 10001 / 10002 / 10003 | 張角 / 張寶 / 張梁 | 0（不在敌方表） |
| 10206 | 竄山賊 | 1156 |
| 10209 | 黃巾軍師 | 1066 |

`--full-battle` 仍按 `BattleFormation.Capacity` 选取更多敌人；每个敌人独立套用同一写入条件。

### 3.2 角色外观

- `Character` 增加只读 `NpcBlockId`，缺省 0。
- `AppearanceLayers` 增加 `NpcBlockId`。
- `GetAppearanceLayers()` 返回身体块、武器块、部件覆盖和 `NpcBlockId`。
- 换装只更新武器层，不改 `NpcBlockId`。
- `BodyBlockId` 对敌方仍为 `2000`，专供整图失败时的分层回退。

### 3.3 读图

- 扩展现有 `TryReadNpcSequence`：在 `jma/001*.jma` 中按 `{块号}.jmp` 查找，覆盖 `001.jma` 与分片。块号仍须落在 `001` 族（千位为 1）。
- 新增按单帧读取，供播放使用；返回光栅与 `DrawOffsetX/Y`。
- `TrySynthesizeFrame` / 现有分层 `TryGetSeqFrameCount` 继续要求 `JmaWhitelist`，不得把 `1156` 这类 NPC 块号送进分层合成。
- NPC 帧数走新的按块号+槽位查询。

本期不读 `001w`。

### 3.4 地图显示

- 每个地图敌人使用与玩家同类的 `ActorView` + `ActorAnimator`。
- `NpcBlockId>0`：站立用槽 `8–15`，行走用槽 `0–7`，朝向规则与现有 `JmaFacing` 一致。
- NPC 锚点使用帧内 `DrawOffset`（相对 JMA 实体原点）。地图与战斗节点原点是脚底，因此与分层角色一样再下移视图的 `FootOffsetY`/`FootY`（29 像素）。直接把 `DrawOffset` 当脚底会使敌人浮空。
- `WorldMapController._Process` 每帧 Tick 敌人视图。
- 本期敌人 `Behavior` 保持待机，因此看到的是站立循环；行走槽必须能在 `Behavior` 变为行走时切过去。

### 3.5 战斗显示

- `NpcBlockId>0` 时，`BattleActorView` 用 NPC 整图替换 `TrySynthesizeFrame`。整图贴图位置为 `(DrawOffsetX, FootY + DrawOffsetY)`，与己方分层角色同一脚底原点。
- 战斗序列仍为 `pose + Team`（己方偶槽、敌方奇槽）。位移仍用行走槽。
- 目标槽无帧：改播该阵营战斗待机（`16 + Team`）。
- 待机也失败：回退 `BodyBlockId=2000` 分层合成。
- 己方路径不读 `NpcBlockId`（其值为 0）。

动作槽沿用现有 `BattlePose`：Idle 16、Down 26、Held 28、Hurt 30、Airborne 32、Strike 34、Cast 42、Bow 44。`001` 人形块通常没有射箭槽 `44/45`，因此敌方射箭动作走待机回退。

## 4. 失败回退

| 情况 | 行为 |
|------|------|
| 敌方 `ModelId` 不在 `001` 族，或缺少 `16/17/34/35` | 不写 `NpcBlockId`，地图和战斗回退 `2000` 分层 |
| 已启用整图，战斗目标槽无帧 | 改播该阵营待机 `16/17` |
| 待机整图也失败 | 回退 `2000` 分层 |
| 地图目标站立/行走槽无帧 | 改用该块 `8–15` 中编号最小且帧数大于 0 的站立槽 |
| 任意站立槽都无帧 | 回退 `2000` 分层 |
| 单帧解码失败 | 保留上一帧，不隐藏角色 |
| 己方换装或合成失败 | 保持现有逻辑 |

`TryReadNpcSequence` 对空帧或不可见图返回失败，由上层按上表回退。

## 5. 验证

自动化：

- Core：`張角` 解扰后 `ModelId=1051`；`1156`、`1066` 能读出槽 `17` 的帧；分片中的 `001` 块可按块号读取。
- Resolver：默认敌方表为 `10206→1156`、`10209→1066`；己方 `NpcBlockId` 为 0；`NpcIdToBlockId` 仍全员 `2000`。
- Player：`CreateMapNpcs` 写入对应 `NpcBlockId`；`CreateParty` 全员为 0；换装只改 `WeaponBlockId`。
- 战斗/地图：缺射箭槽时使用待机序列；敌人地图站立循环可推进帧号。

手测：

- 默认遭遇：地图和战斗里两名敌人造型不同，且能对上山贼与军师；己方三人仍是玩家分层。
- `--full-battle`：能解析到 `001` 块的敌人不再共用同一张图。
- 回退：人为用不存在的块号时，该敌人回到 `2000` 分层，战斗不中断。

治理：实现前新增 CHG，改 `src/` 与 `tests/` 前确认 scope。同步 `docs/architecture.zh-CN.md`：外观从角色取出，Game 只负责按 `NpcBlockId` 或分层结果绘制。

测试落点：资源与对照表放 `Qhlc.Core.Tests`；角色赋值放现有 Core/Integration 中覆盖 Player 的测试；场景播放放 `tests/godot`（若本期只加无界面断言，须在计划里写明手测项）。

## 6. 实现顺序（供后续计划拆分）

1. `001` 族读图与 `ModelId` 对照表
2. `Character` / `AppearanceLayers` / 工厂赋值
3. 战斗视图分支与缺槽回退
4. 地图敌人 `ActorView` 与站立/行走
5. 测试、架构说明、CHG 验证
