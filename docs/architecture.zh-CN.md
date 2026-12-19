# C# 工程结构与功能归属

产品代码按依赖方向分成三个工程。日常开发使用同一个解决方案 `qhlc.sln`。测试和命令行工具独立构建，不进入游戏运行时。

| 工程 | 职责 | 直接引用 |
| --- | --- | --- |
| Qhlc.Game | GameMain、Godot 场景、输入、绘制和音频 | Gameplay、Core |
| Qhlc.Gameplay | 角色、装备、地图会话、战斗等可独立测试的 C# 逻辑 | Core |
| Qhlc.Core | 资源格式、表记录、归档访问和寻路等基础算法 | 无其他项目 |

## 从入口跟一次战斗

Godot 4.7 编辑器按 project.godot 所在目录查找同名程序集的工程文件，因此 [Qhlc.Game.csproj](../Qhlc.Game.csproj) 留在根目录。它编译 [src/Qhlc.Game](../src/Qhlc.Game) 中的脚本。场景树和播放配置仍在 scenes 下，脚本路径以 res://src/Qhlc.Game/ 开头。

1. [GameMain](../src/Qhlc.Game/GameMain.cs) 在启动时校验资源，选择区域和角色，创建装备目录和背包。登录按钮触发 MountWorld。
2. [WorldMapController](../src/Qhlc.Game/World/WorldMapController.cs) 调用 [WorldSessionFactory.Open](../src/Qhlc.Gameplay/World/Public/WorldSessionFactory.cs) 创建或恢复地图。PlayerPathDriver 推进移动，WorldSession 检查遇敌。进入战斗前，GameMain 保留会话，释放地图场景。地图敌人与战斗单位从 `Character.GetAppearanceLayers()` 取外观；`NpcBlockId>0` 时 Game 读 `001` 整图，否则按 `BodyBlockId` 分层。整图 `DrawOffset` 相对 JMA 实体原点，视图再下移 29 像素落到脚底。
3. [BattleController](../src/Qhlc.Game/Combat/BattleController.cs) 用 [BattleEncounter](../src/Qhlc.Gameplay/Combat/Public/BattleEncounter.cs) 建立单位与原角色的对应关系。选招菜单和自动决策都向 Submit 提交 BattleAction。地图敌人与战斗单位从 `Character.GetAppearanceLayers()` 取外观；`NpcBlockId>0` 时 Game 读 `001` 整图，否则按 `BodyBlockId` 分层。整图 `DrawOffset` 相对 JMA 实体原点，视图再下移 29 像素落到脚底。
4. [Battle](../src/Qhlc.Gameplay/Combat/Public/Battle.cs) 先预览目标。BattleFxPlayer 启动 [SkillPlayback](../src/Qhlc.Game/Combat/Playback/SkillPlayback.cs)，到达命中点时回调 OnSkillImpact，控制器才调用 ExecuteAction 结算。多张图、多次音效可以共用一次命中。
5. [HitPresenter](../src/Qhlc.Game/Combat/Feedback/HitPresenter.cs) 把 BattleStep 中的变化显示为血条、动作和数字。动作归位后继续下一指令。结束时 Complete 回写己方数值，MarkEncounterConsumed 防止回图后原地重复遇敌。

## 按问题找文件

| 想改什么 | 从哪里看 |
| --- | --- |
| 范围、伤害、状态 | [目标规则](../src/Qhlc.Gameplay/Combat/Rules/BattleTargeting.cs)、[效果实现](../src/Qhlc.Gameplay/Combat/Effects)、[回合末结算](../src/Qhlc.Gameplay/Combat/Rules/RoundStatusResolver.cs) |
| 某个技能如何播放 | 在 [SkillRegistry](../src/Qhlc.Game/Combat/Playback/SkillRegistry.cs) 搜编号，打开 [Skills](../src/Qhlc.Game/Combat/Skills) 下对应入口，再跟到 Playback 中的基类 |
| 动作、音效和常驻图层 | [移动策略](../src/Qhlc.Game/Combat/Motion/IActionMotion.cs)、[战斗音效](../src/Qhlc.Game/Combat/BattleAudio.cs)、[角色状态](../src/Qhlc.Game/Combat/BattleStatusView.cs) |
| 换装备及属性更新 | [装备窗口](../src/Qhlc.Game/Ui/EquipFormController.cs) → [EquipSwap](../src/Qhlc.Gameplay/Player/Public/EquipSwap.cs) → [Character](../src/Qhlc.Gameplay/Player/Public/Character.cs) |
| 敌方外观 | [ContentResolver](../src/Qhlc.Core/Nts/ContentResolver.cs) / [Character.NpcBlockId](../src/Qhlc.Gameplay/Player/Public/Character.cs) / [BattleActorView](../src/Qhlc.Game/Combat/BattleActorView.cs) |

## 代码放在哪里

`src/Qhlc.Gameplay/` 下按功能分目录。沿用 `Qhlc.<模块>.Public` 命名空间，跨模块调用从 Public 进入。实现细节优先使用 internal。

- Inventory：装备目录、背包、初始物品。Player：角色、队伍、穿戴和属性。换装由 Player 的 EquipSwap 协调，Inventory 不需要知道角色类型。
- World：WorldSessionFactory 创建或恢复地图会话，WorldSession 管理地图上的队伍和遇敌状态。贴图归档读取在 Core/Nts，贴图显示在 src/Qhlc.Game/World。
- Combat：BattleEncounter 把队伍映射到战斗单位，战斗结束后回写一次。Battle 负责回合，Rules 负责决策、选取目标和状态结算。World 和 Combat 通过 Game 层切换，不直接互相调用。
- Ui：与引擎无关的皮肤切片和窗口位置计算。实际控件在 src/Qhlc.Game/Ui。Save 目前仅提供快照；Quest 和 Dialogue 是预留目录。

例如，修改技能命中范围先看 Combat/Rules/BattleTargeting.cs；改选人菜单看 src/Qhlc.Game/Combat/BattleCommandMenu.cs；改播放表现看 [技能扩展说明](combat/skill-effects.zh-CN.md)。

独立流程和可复用行为各自成文件，例如各个技能效果与召唤播放类。仅配套使用的短枚举、参数记录和小型策略保留在同一文件，例如 BattleAction 和指令类别、SummonProfiles 和召唤参数。注释优先说明调用时机、数据归属、单位和状态变化。

## 边界与验证

新增玩法优先加目录和类。需要独立运行、复用或隔离第三方依赖时，再考虑新工程。新增模块要登记 [modules.yaml](../governance/registry/modules.yaml) 中的模块名、公开命名空间和依赖。工程引用按程序集合并检查；同一工程内另外检查源代码中显式的 Qhlc 命名空间引用和模块依赖环。

```powershell
dotnet build qhlc.sln
dotnet test qhlc.sln --no-build
dotnet run --project tools/Qhlc.Governance --no-build -- check all
```
