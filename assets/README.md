# 游戏资源存放规范

游戏正式使用的图片和数据只放在根目录 assets 下。按“资源类型 / 功能模块 / 可选主题”选择位置，先复用同类目录。每份资源只有一个源文件；场景、代码、配置生成器、调试工具读取同一份，不另存副本。

## 目录与读取方式

| 相对仓库根目录 | 内容 | 消费方 |
|---|---|---|
| `assets/images/ui/ink/` | 汉阙原画、纹章、按钮笔触、材质、边角及同名 .import | JadeUi.Art 通过 Godot 纹理加载；tools/ink/paint.py 离线制版 |
| `assets/images/<模块>/` | 新增角色、地图、物品等独立图片，应按实际用途建子目录 | Game 对应视图；不要在场景目录旁放图片 |
| `assets/data/combat/skill_rules.json` | 技能规则 | Gameplay 编译时嵌入，SkillCatalog 读取 |
| `assets/data/combat/skill_levels.json` | 技能阶数、状态参数和召唤分段 | Gameplay 编译时嵌入，SkillLevelCatalog 读取 |
| `assets/data/combat/` 其余 JSON | battle_profiles 配招与表现、client_fx 特效索引、summon_sequences 召唤序列、battle_audio 音效映射、battle_feedback_audio 反馈覆盖 | Game 通过 res://assets/data/combat/ 读取。生成表和手工覆盖分开 |
| `assets/data/progression/hero.json` | 四系初始特技、升级与加点 | Gameplay 嵌入，GrowthRules 读取 |
| `assets/data/progression/factions.json` | 四方势力、委托地点、物资、声望、酬金、军营折价 | Gameplay 嵌入，FactionRules 对照 Medicine 与 MarketCatalog 校验 |
| `assets/data/inventory/market.json` | 上架清单、交易数量上限和住宿费用；买卖基价只取原表 | Gameplay 嵌入，MarketCatalog 读取；物品走 ItemIcons，店主由区域表指定 |
| `assets/data/progression/chapter.json` | Companions 记录武将招募、小传；Medicines 记录药品 InitialCount。按原表 Id 开放，DisplayName 仅本地化，不允许覆盖模板 | Gameplay 嵌入一次，CompanionProfile 和 Medicine 分别继承 Npc.Dat 与 Item.Dat；已发行编号不可复用 |
| `assets/data/progression/skills.json` | 剧情技能编号、分支位置与配招上限 | Gameplay 嵌入，SkillTree 校验；名称、说明、属性、气力、前置、点数及上限均取 Skill.Dat |
| `assets/data/encounters/opening.json` | 初战遭遇配置 | Gameplay 嵌入，OpeningEncounter 读取 |
| `assets/data/eve.Emg` | 原始地图事件包，按目录名取图，按脚本中的换图指令关联目标键 | EveArchive 解析；CampaignRoads 筛选开放图，触发区和目标为一基格，路标为像素，见 [P06](../docs/rpg/P06.md) |
| `assets/data/quests/` | regions.json 存开放地图、人物、服务归属、条件目标键和宝箱；beacon.json 存委托分支、对话与药品奖励；nameless.json 存序章、寻人对白、地图与伙伴编号和经验奖励 | Gameplay 嵌入；CampaignRegion、QuestDefinition 和 ChapterDefinition 加载，人物编号取 Npc.Dat，X/Y 为脚底像素，不定义换图坐标 |
| `assets/pic/item*.BMg` 或 `assets/pic/item/*.BMg` | 药品、装备等物品原图，只读本地归档 | 物品编号 → Item.Dat 的 +24 IconId → 按归档目录查找 IconId.bmp；+93 是限制位。复用 ItemIcons，缺图保留名称，不单绘或导出 PNG |
| `assets/data/<模块>/` | 未来物品、任务、对话等表，例如 inventory、quests、dialogue | 纯 C# 模块优先沿用嵌入资源，不引入 Godot |

## 边界与版本管理

- **项目自有资源**：目录和标识符用英文；新文件优先小写下划线，枚举映射须与程序大小写一致。PNG 与 Godot 生成的 .import 一并纳入版本管理。JSON 用 UTF-8，编辑嵌入表后重新构建。若将来导出游戏，需同时包含以 FileAccess 读取的非场景数据，并在导出包中实测。
- **外部原始素材**：assets/data 根部的 Dat、MMG 等表，已有 images 散图、pic、jma、menu、font、sound、mp3s 和 tsdocs 等保持原层级，只读、本地同步。不要将外部资源目录整体覆盖到已维护的子目录，不要整体放开 assets 的 Git 忽略规则。
- **不属于游戏资源**：scenes 放场景树与节点属性；src 放代码和工程声明；tools 放生成程序；analysis 放不参与游戏的分析报告和核对图；tests 放测试专用样本；docs/rpg/progress.json 是开发台账。缓存留在 .godot，玩家进度写 user://。一旦报告或样本成为运行依赖，应将正式版本归入 assets，并修改读取方。

## 新增或迁移清单

1. 先核对归属与来源。新模块目录同步更新本表、根 .gitignore 中的精确白名单及 [资源检查](../scripts/check_assets.ps1) 的自有目录和类型。不能使用强制添加将整批本地素材带入仓库。
2. 图片保留 .import 的 UID，用 Godot .NET 重新导入；核对 source_file 和实际画面。不要提交 .godot/imported 缓存。数据表更新 .csproj 的 EmbeddedResource 或 Game 的 res:// 读取路径，移动时保留已有 LogicalName。
3. 同步生成工具、测试、说明和 [断点台账](../docs/rpg/progress.json)。在根目录运行 `./scripts/check_assets.ps1`，检查 `git status --short --untracked-files=all -- assets`，确认资源可见、原始素材未混入。
4. 按 [仓库约定](../AGENTS.md) 构建、运行相关场景和全量检查。目录检查只负责位置、Git 可见性、JSON 解析与图片导入路径，不能代替实际加载或人工验收。
