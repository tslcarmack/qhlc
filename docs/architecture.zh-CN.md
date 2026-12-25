# C# 工程结构与功能归属

产品代码按依赖方向分成三个工程。日常开发使用同一个解决方案 `qhlc.sln`。测试和命令行工具独立构建，不进入游戏运行时。

| 工程 | 职责 | 直接引用 |
| --- | --- | --- |
| Qhlc.Game | GameMain、Godot 场景、输入、绘制和音频 | Gameplay、Core |
| Qhlc.Gameplay | 角色、装备、地图会话、战斗等可独立测试的 C# 逻辑 | Core |
| Qhlc.Core | 资源格式、表记录、归档访问和寻路等基础算法 | 无其他项目 |

## 从入口跟一次战斗

Godot 4.7 编辑器按 project.godot 所在目录查找同名程序集的工程文件，因此 [Qhlc.Game.csproj](../Qhlc.Game.csproj) 留在根目录。它编译 [src/Qhlc.Game](../src/Qhlc.Game) 中的脚本。场景树在 scenes 下，播放配置在 assets/data/combat 下，脚本路径以 res://src/Qhlc.Game/ 开头。

1. [GameMain](../src/Qhlc.Game/GameMain.cs) 在启动时校验资源，选择区域与角色，创建装备目录和演练背包。[标题界面](../src/Qhlc.Game/Ui/LoginController.cs) 分流：战斗演练直接进入地图；新旅程或继续旅程通过 [GameSession](../src/Qhlc.Game/World/GameSession.cs) 创建剧情专属地图、主角和背包，校验成功后才进入地图。
2. [WorldMapController](../src/Qhlc.Game/World/WorldMapController.cs) 调用 [WorldSessionFactory.Open](../src/Qhlc.Gameplay/World/Public/WorldSessionFactory.cs) 创建或恢复地图。PlayerPathDriver 推进移动，WorldSession 检查遇敌。进入战斗前，GameMain 保留会话，释放地图场景。地图敌人与战斗单位从 `Character.GetAppearanceLayers()` 取外观；`NpcBlockId>0` 时 Game 读 `001` 整图，否则按 `BodyBlockId` 分层。整图 `DrawOffset` 相对 JMA 实体原点，视图再下移 29 像素落到脚底。
3. [BattleController](../src/Qhlc.Game/Combat/BattleController.cs) 用 [BattleEncounter](../src/Qhlc.Gameplay/Combat/Public/BattleEncounter.cs) 建立单位与原角色的对应关系。选招菜单和自动决策都向 Submit 提交 BattleAction。剧情主角从成长数据取个人配招与阶数，不使用演练全技能开关。
4. [Battle](../src/Qhlc.Gameplay/Combat/Public/Battle.cs) 先预览目标。BattleFxPlayer 启动 [SkillPlayback](../src/Qhlc.Game/Combat/Playback/SkillPlayback.cs)，到达命中点时回调 OnSkillImpact，控制器才调用 ExecuteAction 结算。多张图、多次音效可以共用一次命中。
5. [HitPresenter](../src/Qhlc.Game/Combat/Feedback/HitPresenter.cs) 把 BattleStep 中的变化显示为血条、动作和数字。动作归位后继续下一指令。结束时 Complete 回写己方数值，MarkEncounterConsumed 防止回图后原地重复遇敌。

## 剧情与存续

- 规则：[成长表](../assets/data/progression/hero.json) 和 [初战表](../assets/data/encounters/opening.json) 随 Gameplay 嵌入，修改后重构建。[HeroGrowth](../src/Qhlc.Gameplay/Player/Public/HeroGrowth.cs) 推导等级、点数、初始技能。BattleEncounter.Complete 首次胜利结算时发奖；重复调用返回已有战果。
- 操作：[CampaignHud](../src/Qhlc.Game/Ui/CampaignHud.cs) 显示地图状态，[GrowthPanel](../src/Qhlc.Game/Ui/GrowthPanel.cs) 只持有草稿。预览、确认分别经 PlayerCharacter.Preview 和 TryAllocate，UI 不直接改属性。
- 持久化：GameMain 在建角、战后、确认加点、换装及手动存档时写入 [CampaignSave](../src/Qhlc.Gameplay/Save/Public/CampaignSave.cs)。[CampaignStore](../src/Qhlc.Gameplay/Save/Public/CampaignStore.cs) 负责文件替换与恢复；读入后按装备目录重建属性，再由 GameSession 校验地图和脚底坐标。战斗过程和草稿不存盘。
- 制作交接见 [阶段计划](rpg/README.md) 和 [P01 验收](rpg/P01.md)。开发断点是仓库里的任务证据，与玩家存档分开管理。

## 原表与章节差异

- [NtsTemplates](../src/Qhlc.Core/Nts/Tables/NtsTemplates.cs) 按启动时选定的资源根延迟读取 Item.Dat、Npc.Dat、Skill.Dat、Scene.Dat、WeapBody.Dat，默认目录供章节与界面共享。替换 DAT 后重启，修改嵌入的 JSON 后重新构建。原表解析只保留记录字段，不推导剧情身份、价格或掉率。
- [Medicine](../src/Qhlc.Gameplay/Inventory/Public/Medicine.cs) 和 [CompanionProfile](../src/Qhlc.Gameplay/Player/Public/CompanionProfile.cs) 以章节声明的编号筛选模板，保留 Template 供原值查询。缺失或重复编号、额外数值字段会阻止目录加载。只有加入清单的条目才对存档有效；不得复用已发行的编号。
- DisplayName 只用于本地化。不支持 Overrides。按原生系别和等级选取角色，不改能力或技能。章节内容、玩家背包和名册分开，存档不保存模板副本。

## 行囊与战斗物资

- [P02](rpg/P02.md) 使用 [章节配置的 Medicines](../assets/data/progression/chapter.json) 控制开放范围和初始数量。原表类别 18、行为 0 的普通药按两组效果码分别读取 HP 和 SP，属性原值减 100。物品 Id 对应 Item.Dat，不是图标号。[ItemIcons](../src/Qhlc.Game/Ui/ItemIcons.cs) 按 +24 图号从 BMg 目录索引加载，+93 是限制位，地图行囊与武备共享缓存。新物品不单绘图标。
- [BagPanel](../src/Qhlc.Game/Ui/BagPanel.cs) 预览由 Medicine 和 EquipSwap 提供。GameSession 只在新建时发放初始药品；CampaignSave 读取一版旧档时补给，二版只还原现存数量。
- 战斗模块通过 Inventory.Public 读取和扣减同一背包。Battle.Medicines 只预览；确认后在 ExecuteAction 结算，BattleHit 回传实际增量。战斗中不落盘，Complete 后和角色一起保存。演练不挂剧情库存。

## 特技成长

- [P03](rpg/P03.md) 的 [图谱](../assets/data/progression/skills.json) 只声明编号、位置与槽数。SkillTree 取 Skill.Dat 的 +26 属性、+40..42 点数和上限、+43/+48 前置；元气为二选一。跨系只加倍初学点数。在加载时验证入口、位置与逐层依赖，SkillBook 检查全套前置、点数和出战上限。HeroGrowth 只接受本人的合法配置；跨系资格来自已结识武将，与出战状态无关。
- [特技谱](../src/Qhlc.Game/Ui/SkillPanel.cs) 为每次打开创建独立草稿。[SkillBranch](../src/Qhlc.Game/Ui/SkillBranch.cs) 只绘制路线和节点。确认后写剧情档，取消不落盘。一至二版旧档回读默认只有本命一阶，不追扣技能点。
- BattleEncounter 读取个人出战顺序，手选、自动、预览和结算均由 BattleUnit.SpCost 读取 +24，阶数不减气力。
- [等级目录](../src/Qhlc.Gameplay/Combat/Skills/SkillLevelCatalog.cs) 读取[等级表](../assets/data/combat/skill_levels.json)。BattleUnit 入战复制阶数，BattleSkill.For(actor) 派生只读指令。菜单、自动决策、预览、结算和表现均走此入口。基础编号用于消耗与研习；召唤形态或本轮随机结果只用于表现。回合结束减时长，拦截成功才消耗次数，两者任一耗尽即解除。等级规则不新增存档字段。

## 武将与布阵

- [章节配置的 Companions](../assets/data/progression/chapter.json) 的键为 NPC 编号，不是整图模型号或战斗 UID。Npc.Dat 提供整图模型、基础能力、+61 系别和三格基础技能。章节指定招募路线、小传，主角达到原等级后才可招募。禁止捕捉的模板不可用于单挑招降；配招必须在当前系技能树内。CompanionProfile.Create 生成独立角色。剧情武将走 001 整图，按 +35/+36 查 WeapBody.Dat，用同槽同帧武器在归档原点合成，缺帧保留身体。主角分层按 Item.Dat +28/+30 选武器，不按配色推算。
- [CompanionRoster](../src/Qhlc.Gameplay/Player/Public/CompanionRoster.cs) 归 HeroGrowth 持有，先恢复已结识与出战阵序，再执行 SkillBook 的资格检查。名册是永久记录；地图窗口里只有阵序是可撤销的草稿。
- [武将录](../src/Qhlc.Game/Ui/CompanionPanel.cs) 通过 WorldHudController 发起单挑，GameMain 只挂载目标。BattleEncounter 核实一对一和准入，Battle.DuelChoice 为当前主角提供留手或招降，Complete 用 NPC 编号一次性入册。普通讨伐时 GameSession.Assemble 按出战顺序构造队伍，战斗副本才计同系羁绊，伙伴每场以初始血气参战。
- [P04](rpg/P04.md) 用四版存档。前三版旧档恢复空名册，未知版本不读备份降级。演练队伍不接入邀约、单挑或羁绊。

## 地图与任务

- [P05](rpg/P05.md) 将剧情区域和演练分开。[区域表](../assets/data/quests/regions.json) 记录开放地图、人物、服务归属与条件选路。[EveArchive](../src/Qhlc.Core/Nts/EveArchive.cs) 按目录解析地图事件；[CampaignRoads](../src/Qhlc.Gameplay/World/Public/CampaignRoads.cs) 将事件绑定到可走格，保留单向关系。路标按本图和事件目的键取 Scene.Dat 名称，缺名才用目的地区域名。WorldMapController 在移入新路口时请求换场，GameSession 用出发快照的脚底复核唯一出口，校验对图落点可走且不与出口重叠。GameMain.Travel 使用原存档快照建立独立 GameSession，核实地图和写盘后换场；原队伍不会被目标地图出生点覆盖。
- [QuestJournal](../src/Qhlc.Gameplay/Quest/Public/QuestJournal.cs) 按[委托表](../assets/data/quests/beacon.json)推导目标与奖励。Quest 依赖 World 与 Inventory；Dialogue 依赖 Quest，不引用存档或战斗。[QuestDialogue](../src/Qhlc.Gameplay/Dialogue/Public/QuestDialogue.cs) 只生成选项；实际操作再次校验。战果经 GameMain 返回，保留单挑标记直到判定结束。
- [QuestMarkers](../src/Qhlc.Game/World/QuestMarkers.cs) 挂载人物、路标与宝箱，点击经 PlayerPathDriver 寻路，抵达后复查距离；[QuestPanel](../src/Qhlc.Game/Ui/QuestPanel.cs) 共享行记、对话和确认遮罩。QuestInteraction 将请求交给 GameSession，不直接改库存。Save 依赖 Quest 的公开记录；五版 Beacon 包含阶段、稳定路线编号和开箱事实，持久化失败撤销本次奖励。

## 势力与经济

- [P06](rpg/P06.md) 的势力归属和本命独立。HeroGrowth 持有 [FactionOffice](../src/Qhlc.Gameplay/Player/Public/FactionOffice.cs)，按[四方表](../assets/data/progression/factions.json)推导声望、归属和通行印。GameSession.RecordBattle 并行通知烽火与势力履历，不让单挑推进任何讨伐。API-0002 六版保留履历事实，一至五版中立进入。
- [P07](rpg/P07.md) 从烽火复命衔接[首章剧情表](../assets/data/quests/nameless.json)。[ChapterJournal](../src/Qhlc.Gameplay/Quest/Public/ChapterJournal.cs) 按物理地图和人物校验任务转换；[ChapterDialogue](../src/Qhlc.Gameplay/Dialogue/Public/ChapterDialogue.cs) 只生成页和选项。QuestInteraction 负责近身提交，GameMain 仅为井边开战保留单次标记，回图先判定剧情战果，再保存。守灯不兼算普通讨伐。
- [ChapterSettlement](../src/Qhlc.Gameplay/Save/Public/ChapterSettlement.cs) 经任务接口复核位置，独立角色预演复命或入册，写盘成功才更新实时角色。七版存档的 Chapter 区分救人方式和领奖状态；名册仍是武将归属的唯一依据。
- [TownPanel](../src/Qhlc.Game/Ui/TownPanel.cs) 只接续对应使者或店主的近身对话，不跨服务切换。FactionBoard 与 MarketStall 分别呈现军令与市场。GameSession.CreateAccount 将当前区域、角色、库存和写盘回调绑定给 TownAccount，换图重新装配。
- [市价表](../assets/data/inventory/market.json) 由 Inventory 的 MarketCatalog 加载，只开放清单中的药品。买卖基价只取 Item.Dat 的 +84、+88，校验禁售位和价格后才应用势力规则。Player 的 [TownMarket](../src/Qhlc.Gameplay/Player/Public/TownMarket.cs) 在预览和成交两次核对条件。[TownAccount](../src/Qhlc.Gameplay/Player/Public/TownAccount.cs) 先校验余额，再按订单增减物资或补满血气；写盘失败撤销本次改动。军令与市井共用该入口，未增工程或模块依赖。

## 按问题找文件

游戏界面先看[汉阙·丹青规范](rpg/ui.zh-CN.md)。视觉与交互由 [JadeUi](../src/Qhlc.Game/Ui/JadeUi.cs) 统一，立像与血气条分别在 [HeroFigure](../src/Qhlc.Game/Ui/HeroFigure.cs) 和 [VitalRibbon](../src/Qhlc.Game/Ui/VitalRibbon.cs)。原创图面在 assets/images/ui/ink；[离线制版工具](../tools/ink/paint.py) 不参与运行时或产品工程构建。

| 想改什么 | 从哪里看 |
| --- | --- |
| 范围、伤害、状态 | [目标规则](../src/Qhlc.Gameplay/Combat/Rules/BattleTargeting.cs)、[效果实现](../src/Qhlc.Gameplay/Combat/Effects)、[回合末结算](../src/Qhlc.Gameplay/Combat/Rules/RoundStatusResolver.cs) |
| 某个技能如何播放 | 在 [SkillRegistry](../src/Qhlc.Game/Combat/Playback/SkillRegistry.cs) 搜编号，打开 [Skills](../src/Qhlc.Game/Combat/Skills) 下对应入口，再跟到 Playback 中的基类 |
| 动作、音效和常驻图层 | [移动策略](../src/Qhlc.Game/Combat/Motion/IActionMotion.cs)、[战斗音效](../src/Qhlc.Game/Combat/BattleAudio.cs)、[角色状态](../src/Qhlc.Game/Combat/BattleStatusView.cs) |
| 换装备及属性更新 | [装备窗口](../src/Qhlc.Game/Ui/EquipFormController.cs) → [EquipSwap](../src/Qhlc.Gameplay/Player/Public/EquipSwap.cs) → [Character](../src/Qhlc.Gameplay/Player/Public/Character.cs) |
| 敌方外观 | [ContentResolver](../src/Qhlc.Core/Nts/ContentResolver.cs) / [Character.NpcBlockId](../src/Qhlc.Gameplay/Player/Public/Character.cs) / [BattleActorView](../src/Qhlc.Game/Combat/BattleActorView.cs) |

## 代码放在哪里

游戏图片、规则表和独立表现配置按[资源存放规范](../assets/README.md)归入 assets。场景仅负责节点和布局；构建嵌入表和运行时读取表共用 assets/data 下的模块目录。生成工具代码留在 tools，正式产物输出至 assets，分析用报告不进入游戏资源导入流程。

`src/Qhlc.Gameplay/` 下按功能分目录。沿用 `Qhlc.<模块>.Public` 命名空间，跨模块调用从 Public 进入。实现细节优先使用 internal。

- Inventory：装备目录、背包、初始物品。Player：角色、队伍、穿戴和属性。换装由 Player 的 EquipSwap 协调，Inventory 不需要知道角色类型。
- World：WorldSessionFactory 创建或恢复地图会话，WorldSession 管理地图上的队伍和遇敌状态。贴图归档读取在 Core/Nts，贴图显示在 src/Qhlc.Game/World。
- Combat：BattleEncounter 把队伍映射到战斗单位，战斗结束后回写一次。Battle 负责回合，Rules 负责决策、选取目标和状态结算。World 和 Combat 通过 Game 层切换，不直接互相调用。
- Ui：与引擎无关的皮肤切片和窗口位置计算。实际控件在 src/Qhlc.Game/Ui。
- Quest：委托路线、状态迁移与奖励。Dialogue：给定区域与日志的只读对白及选择。
- Save：保留既有快照，剧情槽使用独立 [API-0002](../governance/registry/contracts/API-0002.yaml)，仅经 Player 和 Inventory 的 Public 契约还原角色与背包，不持有地图或节点。

例如，修改技能命中范围先看 Combat/Rules/BattleTargeting.cs；改选人菜单看 src/Qhlc.Game/Combat/BattleCommandMenu.cs；改播放表现看 [技能扩展说明](combat/skill-effects.zh-CN.md)。

独立流程和可复用行为各自成文件，例如各个技能效果与召唤播放类。仅配套使用的短枚举、参数记录和小型策略保留在同一文件，例如 BattleAction 和指令类别、SummonProfiles 和召唤参数。注释优先说明调用时机、数据归属、单位和状态变化。

## 边界与验证

新增玩法优先加目录和类。需要独立运行、复用或隔离第三方依赖时，再考虑新工程。新增模块要登记 [modules.yaml](../governance/registry/modules.yaml) 中的模块名、公开命名空间和依赖。工程引用按程序集合并检查；同一工程内另外检查源代码中显式的 Qhlc 命名空间引用和模块依赖环。

```powershell
dotnet build qhlc.sln
dotnet test qhlc.sln --no-build
dotnet run --project tools/Qhlc.Governance --no-build -- check all
```
