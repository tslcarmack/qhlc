# QHLC 仓库开发约定

接续单机 RPG 制作时，先运行 `./scripts/rpg_status.ps1`，读[制作计划](docs/rpg/README.md)、当前阶段记录和任务台账。每次交接写明实测、阻塞和下一步；主线任务未放行不得越过依赖。原创平衡表放 `assets/data/<模块>/`，与只读素材分开维护。

新增、重做游戏 UI 前必读[汉阙·丹青界面规范](docs/rpg/ui.zh-CN.md)。优先复用 Game/Ui 中的 JadeUi、HeroFigure、VitalRibbon 和 assets/images/ui/ink 素材。新界面不复制旧白皮肤、不用默认控件裸样式、不单开另一套主题。交接记录必须写明实机截图、输入焦点、取消路径和状态验证；自动化不替代人工审美验收。

本文件适用于整个仓库。新增或移动代码前，先读[工程结构与调用链](docs/architecture.zh-CN.md)，按下表定位职责，再找一个同类实现和对应测试。历史设计稿里的旧工程路径不能作为新代码的放置依据。

## 先决定代码放哪里

产品代码只使用三个工程。依赖方向：Qhlc.Game 可引用 Gameplay 和 Core，Qhlc.Gameplay 只引用 Core，Qhlc.Core 不引用其他产品工程。后两者保持纯 C#，不得引入 Godot 类型。

| 需要实现的职责 | 放置位置 | 边界 |
| --- | --- | --- |
| 启动、组装依赖、切换场景 | `src/Qhlc.Game/GameMain.cs` | 具体玩法交给对应模块，入口不计算数值 |
| 场景节点、输入、控件、绘制、声音 | `src/Qhlc.Game/` 下的 Combat、World、Ui | 控制器连接事件和业务对象，不直接修改战斗数值 |
| 战斗指令与结果、目标选择、状态、技能结算 | `src/Qhlc.Gameplay/Combat/` 下的 Public、Rules、Effects | Public 放对外契约，Rules 放决策与回合规则，Effects 放效果实现 |
| 角色、背包、地图、存档、任务、对话 | `src/Qhlc.Gameplay/` 下的 Player、Inventory、World、Save、Quest、Dialogue | 角色穿戴由 Player 协调 Inventory；World 与 Combat 由 Game 串联，不互相调用 |
| 地图事件与分支任务 | `src/Qhlc.Gameplay/` 的 World/Public、Quest/Public、Dialogue/Public | World 定义区域与事件点；Quest 校验路线、战果和奖励；Dialogue 只生成对白和选项。Game/World 串联换场、存档与地图热区，Game/Ui 展示行记 |
| 纯布局和皮肤计算 | `src/Qhlc.Gameplay/Ui/` | 依赖节点或纹理的代码放回 Game/Ui |
| 资源归档、表解析、基础算法、共享记录 | `src/Qhlc.Core/Nts/`、`src/Qhlc.Core/Public/` | 表解析器放 Nts/Tables；只有特定玩法使用的规则留在 Gameplay |
| 场景树和节点属性 | `scenes/` 下对应目录 | 只放场景，不放独立图片或数据表；产品 C# 脚本放 src，测试放 tests，开发工具放 tools |
| 游戏图片、数据与独立表现配置 | `assets/images/<模块>/`、`assets/data/<模块>/` | 先读[游戏资源存放规范](assets/README.md)，项目自有资源纳入 Git，外部原始归档保持只读 |

- 正式图片和数据不得散落在 src、scenes、tools 或根目录另建的内容目录。新增资源子目录同步 .gitignore 精确白名单与 scripts/check_assets.ps1；移动时更新读取代码、嵌入声明、生成工具、文档和台账。图片连同 .import 保留 UID，重新导入后运行 `./scripts/check_assets.ps1` 并实际加载场景。

- 根目录的 `Qhlc.Game.csproj` 与 `project.godot` 保持同级。移动脚本要同步已有的 .uid、场景引用和文档路径，并实际加载场景验证。
- 新功能优先在现有模块内增加类或子目录。只有需要独立运行、复用或隔离依赖时才考虑新工程，并说明理由。不要按玩法新建 .csproj。
- [模块清单](governance/registry/modules.yaml) 定义允许的依赖与公开命名空间。Gameplay 沿用 `Qhlc.<模块>.Public`，对外只用公开接口，实现细节优先 internal。每个源文件只声明一个命名空间。同程序集内也不得绕过模块边界或形成环。
- 新增模块或改变依赖时同步清单与相关 API 契约，只有跨程序集引用才改 ProjectReference。目录或职责变化时同步本文件和架构文档。

- 新增章节药品或伙伴时，按原表 ID 在 `assets/data/progression/chapter.json` 的 `Medicines` 或 `Companions` 分区开放，只允许本地化 DisplayName、招募 Route / Story 或药品 InitialCount。严禁 Overrides；等级、系别、能力、配招和可捕捉性以 Npc.Dat 为准，需要某系时选对应原武将。药效、买卖基价从 Item.Dat 读取，库存和入队事实只进存档。
- skills.json 只维护开放编号、图谱坐标和配招槽数。初学、进阶、上限、前置与气力取 Skill.Dat；跨系只加倍初学费用。出口名按 Scene.Dat 的当前地图号与事件目的键匹配，不以触发区号代替。NPC 武器按 +35/+36 查 WeapBody.Dat；玩家武器读取 Item.Dat +28/+30，不从配色推断或取模换号。
- 药品、装备等物品图统一通过 `ItemIcons` 按 Item.Dat 编号读取 `assets/pic/item*.BMg` 或 `assets/pic/item/*.BMg`。不重绘物品，不另存散图，不把物品编号直接当图标号。

## 势力与交易

- 主角履历和投效资格由 `Player/Public/FactionOffice` 管理；委托与待遇在 `assets/data/progression/factions.json`，不改变本命。地图事件经 GameSession 转交，通用剧情任务仍归 Quest。
- `assets/data/eve.Emg` 是跨图关系来源。Core 的 EveArchive 按触发区、事件号、换图指令、目标键解析；World 的 CampaignRoads 只开放 `assets/data/quests/regions.json` 中的地图，条件分支显式指定目标键。不要在剧情表手写出口、落点或补反向边。新增区域须验证各入口能走到对应出口、人物和宝箱，检查取消、重启与单向路的复命地点。走入路口切图，靠近对应人物对话办事，行记只读；不新增常驻传送、接令或商店按钮。
- 市价在 `assets/data/inventory/market.json`，Inventory 的 MarketCatalog 读取；Player 的 TownMarket 重新核算价格，TownAccount 负责同步保存与失败回滚。界面只传操作、物品编号与数量，不传价格、不直接改余额。校验折后购入价高于卖价，遵守六版存档兼容与阶段测试要求。

## 类、文件和注释

- 一个有独立职责的行为类一个同名文件。多个类能独立变更、测试或复用时，按职责拆到同一功能目录。只随主类型使用的短枚举、参数记录和小策略可同文件，例如 BattleAction 与 BattleActionKind。
- 先复用现有对象和组件。行为差异用策略或组合表达，纯参数差异优先使用已有配置。不要把新业务堆进控制器、通用工具类或某个具体技能文件。
- 标识符、节点名和契约字段用英文，说明用简体中文。新增或修改类、接口、对外方法时，用 XML 文档注释说明职责、主要调用方或调用时机；关键内部方法注明前置条件、返回语义和副作用。修改行为时同步修正注释。
- 给重要字段、非直观局部变量和常量说明来源、单位、取值或生命周期。尤其区分表 ID 与战斗 UID、像素与格子、秒与毫秒、伤害与治疗的符号。简单变量靠清晰命名，不逐行翻译代码。

## 新增战斗技能时

先读[技能扩展说明](docs/combat/skill-effects.zh-CN.md)，按技能编号从已有入口追到规则和表现。

1. 玩法：优先在 `assets/data/combat/skill_rules.json` 组合效果。新机制实现 ISkillEffect，在 SkillCatalog 装配；目标规则归 BattleTargeting。等级曲线与召唤分段在 `assets/data/combat/skill_levels.json` 标注依据，用 `BattleSkill.For(actor)` 解析，不得写入共享技能。预览不耗 SP、不改状态、不重复抽取随机结果。
2. 表现：每个可施放技能在 `src/Qhlc.Game/Combat/Skills/<分类>/Skill<编号>.cs` 有独立入口，登记到 `Playback/SkillRegistry.cs`。注释写明技能名、编号、目标和效果，注明已核实的表现与音效依据，未核实部分明确标记。
3. 共享时间轴放 Playback，出列和归位策略放 Motion，受击、血条、飘字放 Feedback，持续状态由 BattleStatusView 显示。音效由 BattleAudio 调度，表现配置放 `assets/data/combat/`。命中回调交由 Battle 执行一次指令，表现层只消费结算结果。

## 修改与验证

- 遵守[AI 权限与执行约束](governance/policies/ai-permissions.zh-CN.md)。改 src 或 tests 前核对关联 CHG、影响范围、用户已确认的 scope 和任务分支。不得为了通过检查放宽规则。
- 为行为变更补对应测试：战斗规则放 Qhlc.Combat.Tests；资源、角色和背包等沿用 Qhlc.Core.Tests；跨模块流程放 Qhlc.Integration.Tests；场景行为放 tests/godot。
- 代码变更后，在仓库根目录将 `QHLC_ACTIVE_CHG` 设为本次变更编号，再运行 `.\scripts\check_all.ps1`。涉及战斗场景或回放时先构建 Debug，再按技能扩展说明用 Godot .NET 跑相关无界面测试，核对 PASS 或失败计数。回放通过不能证明画面或音效完全一致。
- 交付时说明改动落点、实际运行的检查和未验证项。纯说明文档变更核对引用路径与适用规则即可。
