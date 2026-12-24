# 战斗技能扩展

## 入口和数据流

`SkillTable` 从 `Skill.Dat` 读取 ID、名称、消耗和说明。`SkillCatalog` 将记录和嵌入 `Qhlc.Gameplay` 的 `assets/data/combat/skill_rules.json` 合并。改动这个 JSON 后需要重新编译。普通战斗的配招、近身和弓类列表、动作时间在 `assets/data/combat/battle_profiles.json`。

1. `Battle.BeginInteractiveRound` 固定本回合随机技能，`Row.Id` 和消耗保留原值，`PresentationId` 指向抽取结果。离线池按家族选取攻击技能，不是原服概率表。
2. `BattleSkill` 持有按序执行的 `ISkillEffect` 列表。目标只要满足其中一个效果的条件即可入选。`PreviewSkillTargets` 不扣 SP、不改变状态、不投骰。选人和实际结算共用同一个筛选器。
3. `BattleController` 控制出列、命中、收招和归位。`IActionMotion` 给出目的地与 JMA 动作，`BattleFxPlayer.Play` 返回命中延迟（秒）。特效尾帧结束后才归位，常驻状态不占用播放队列。
4. `Battle.ExecuteAction` 在命中时扣一次 SP，按目标建立 `EffectContext`，每个效果重新检查目标。反弹、闪避和护主拦截会终止该目标的后续效果。直接受击触发 `BattlePassive`；反弹和持续伤害只执行死亡钩子，避免反弹递归。
5. `BattleStep.Hits` 和 `RoundEndHits` 记录实际变化。`BattleHit.Amount` 正数为扣血，负数为回血；`SpDelta` 使用资源实际增减的符号。`HitPresenter` 按目标分组，让 `IHitFeedback` 组件处理身体反馈和飘字。敌我复用，不依赖玩家 UI。多段目前在一个命中点结算，飘字依次显示。

规则从 [SkillCatalog](../../src/Qhlc.Gameplay/Combat/Public/SkillCatalog.cs) 进入，共用的数值效果放在 [Effects](../../src/Qhlc.Gameplay/Combat/Effects)。播放从 [SkillRegistry](../../src/Qhlc.Game/Combat/Playback/SkillRegistry.cs) 进入。例如 [火球 12004](../../src/Qhlc.Game/Combat/Skills/Fire/Skill12004.cs) 只提供图集和爆炎编号，共用的飞行时间轴在 [FireballVolleyPlayback](../../src/Qhlc.Game/Combat/Playback/Elements/FireballVolleyPlayback.cs)。

## 新增技能

需要分段受击时在技能的时间轴中调用 `React`，单位为秒、战场像素。由 `BattleFxPlayer.PresentResults` 将真实命中列表交给播放对象，避免闪避、反弹时让原目标受伤。镜反弹用 `BattleHit.MirrorOwnerId` 定位防守者，扣血仍记在攻击者身上；其他反伤不填写此字段。

岩怪（10016 至 10019）三次砸地只在首击结算一次伤害，并对每个命中后存活的目标独立判定眩晕。`skill_rules.json` 的 `statusChance` 只影响状态，省略时必定生效。岩怪暂用本地概率 30%，沿用眩晕的 3 回合（含施法回合），不是已确认的原服数值。头顶星环 L10249 只读取实际眩晕状态，随禁动一起结束。

金钟罩（10031）沿用护盾的回合与驱散规则。按实测反馈，直接伤害在护主转移后由实际受击者的金钟罩格挡，打断该目标的后续效果，不免疫独立控制或回合末伤害。此为本地玩法规则，不是从客户端推导的服务端公式。施法结束后，人物状态层接续显示落地帧，不占用施法队列。

音效选择器导出的表只包含按技能号查找的默认项。`assets/data/combat/battle_feedback_audio.json` 按编号替换完整条目，单列滚动、护盾施放、镜反弹等声音。镜反弹对应状态 103 的 WB0014；护盾和解除使用灵镜音，滚石增加 WB0020 的低频声。后两项、陷阱跳高和落脚范围、受击弧线及冲散幅度是按实测反馈调校的参数，不是已确认的客户端常量。

已有效果可直接组合。例如给技能表中新增的 `90001` 设置三目标伤害及耗魔，在 `Active` 数组中加入：

```json
{"ids":[90001],"effects":["damage","burnSp"],"targets":3}
```

同一 ID 只能注册一次，目标数为 1 至 10。省略 `targets` 则优先解析说明中的人数，再使用范围码。未显式登记的地、水、火、风、武将、光、暗系记录按普通伤害处理；其他未知家族不自动开放。仅把 ID 放进配招不会创建新的 `SkillRecord`。

- 新机制：实现 `ISkillEffect`。`CanTarget` 必须无副作用；`Apply` 通过 `EffectContext` 写入资源和命中事件。实例由多名角色共享，不可保存某次施法的可变状态。可以向 `SkillCatalog(Stream, extensions)` 注入效果表，再把目录传给 `Battle`。见 `SkillCatalogTests.External_effect_can_be_composed_without_changing_battle_or_catalog`。
- 新被动：继承 `BattlePassive`，按需覆盖拦截、减伤、受击后、死亡钩子并登记 ID。将被动 ID 加进角色配招才会启用；全技能菜单只提供可主动施放的条目。
- 新动作：实现 `IActionMotion` 并由 `BattleProfiles.Motion` 选择。`BattlePose` 使用一对朝向槽位中的第一个，角色视图再按阵营偏移。
- 新视觉：`FxCatalog` 读取附录里的相位脚本和 `assets/data/combat/client_fx.json`。在安装了 Capstone 和 Pillow 的环境运行 `python tools/extract_battle_fx.py D:/App/NTSOnline/aLogin.exe` 重建索引。索引按类保留每张图首次识别到的调用，`Call` 为对应版本的调用地址。分支、重复次数和实际落点需在 `ClientSequences.cs` 单独核实。常驻状态由 `BattleStatusView` 读取，不能挂在一次性特效队列上。
- 新反馈：实现 `IHitFeedback` 并传给 `HitPresenter`，不要从显示层再次修改 HP 或 SP。

## 技能等级与核对范围

- [等级表](../../assets/data/combat/skill_levels.json) 只补战斗参数。原表 +42 约束上限，+24 固定耗气；零上限与没有阶数的角色取一级。战斗共享定义不代表具体施法者。新增曲线的每一列从一级开始，长度须等于原表上限；概率、复活比例、减伤用 0..1，Tick 为回合末固定扣血。变化来源写入 Source，不能从 +35/+36 猜出命中或回合。
- 项目采用玩家指定的镜每级一次反弹，另有回合上限。格挡与闪避先判，镜触发一次中断该目标的后续连击；灵镜只消耗成功反射的异常。重施覆盖；解除、耗尽、死亡与到期同步清理参数和次数。
- 依据前次讨论中的历史资料摘要（Nakuz 帖 2450557，未确认与当前版本相同）采用召唤 1/4/7/10 级分段和部分状态满级参数。主格同排左右、加对排同列、两排左右、全体，空位与边线不跨区补人。各段使用原表独立形态编号，指令不替换。岩怪和青龙附加状态时长为 3/4/4/5 回合。青龙附加旋风和 30% 概率是本地规则。
- 本地平衡：攻击、恢复、耗气攻击每级增加基础强度的 5%；冰封成功率 50% 至 95%，持续 2 至 6 回合，降防 2% 至 20%；全治疗和全回魔每级增加一个名额，仅选择实际缺血或缺气的人，回魔排除本人。各档数值不是已验证的原服公式。无明确进阶效果的净化类 11024、20015、20019、20050 保留基础行为。
- 全技能演练可附加 `--all-skills --skill-level=10`，只对演练己方生效；剧情仍用个人研习等级，不额外解锁技能。技能菜单悬停看阶数和上限，目标提示列出实际波及对象。
- 下方回放另输出 `.godot/skill-levels.csv`，逐级列出上限、表现编号、目标上限、气力、回合、次数、成功率覆盖值、本地强度和分级依据。空值表示没有对应等级覆盖，随机技能为固定种子下的一次抽选。299 招共 2040 组合，56 招分段或专项曲线、169 招通用强度、70 招无进阶、4 招未确认。逐级预览与执行检查在 SkillCatalogTests；专项断言见 SkillLevelTests。通过只说明项目规则按配置运行。

## 验证与边界

湧泉（11005）与地牙、地裂無雙劍共用 LeapStrikePlayback 处理出击和回跳。Skill11005 把 L10046 固定在目标脚下，命中时同步 WB0011.wav，只有人物随 SkillMotion 顶升 118 像素并横摆，水柱播完后落下。上升速度按项目默认 360 像素/秒，倒地槽 26、27 按横摆方向切换，这两项尚未逐帧核实。用 `battle_smoke.gd -- --all-skills --fountain` 验证出击、顶升、单次扣血及归位；回放测试另检验双向倒地与音效时点。

旋風、三人旋風和超級旋風共用目标的 Whirlwind 状态。飞行结束后，BattleStatusView 用 L10017 的六帧图条循环显示风圈，BattleActorView 轮换八个站立朝向。转速与抬升量属于表现参数，不影响状态回合数。用 `battle_smoke.gd -- --all-skills --whirlwind` 验证施法结束后仍持续旋转；回放测试另检验解除、重施和倒地。

逐技能复查使用无窗口回放。先运行下方 `skill_playback_smoke.tscn`，再将 `.godot` 下的 `skill-coverage.csv`、`skill-strips.csv`、`skill-timelines.csv` 一起更新到 `analysis`，运行 `python tools/extract_battle_fx.py D:/App/NTSOnline/aLogin.exe --audit` 生成 `analysis/skill-review.csv`。复查模式只写报告，不修改播放索引。

`entries` 为检查过的入口，`sites` 记录可识别的生成点、图号、帧范围、间隔和模式。`notInProgram` 表示扫描到而配置未声明的图号；`notObserved` 还包括本轮没有选中的方向、外观或随机变体。`check-branches` 表示同图在多个调用点出现，不能据此推断实际播放次数。`sprites-matched` 只表示图号匹配，不证明时序、坐标和画面一致。随机技能按本轮 `visualId` 复查，非主动记录标记为 `not-cast`。

Godot .NET 运行参数 `-- --all-skills --battle-field=105`，进入战斗后从特技菜单按系别翻页。可另加 `--full-battle`。普通游戏不带这些参数。缺少受伤、倒地或待解除状态的目标时，相应技能不可选。

```text
dotnet build qhlc.sln
dotnet test qhlc.sln --no-build
godot --headless --fixed-fps 30 res://tests/godot/skill_playback_smoke.tscn
godot --headless --fixed-fps 30 --resolution 800x600 --script res://tests/godot/battle_smoke.gd -- --all-skills --trap
godot --headless --fixed-fps 30 --script res://tests/godot/battle_smoke.gd -- --all-skills --voodoo
```

在项目根目录用 Debug 构建和 Godot .NET。第一条 Godot 检查输出 `.godot/skill-coverage.csv`，固定随机种子 1。`scripted` 表示有可解析相位或专用播放程序，`client-strips` 表示从调用点读取帧图参数（阶段时序和坐标仍可能是估算），`estimated` 表示只找到类引用的图片、需推断分帧或时序，`unresolved` 表示未确认独立图、仅保留角色动作与结算，`not-cast` 表示不作为主动技能测试。`visualId` 记录本次实际选取的视觉来源。自动检查验证能否开始、命中时间是否有效、队列能否结束，不证明每个像素或伤害值与其他版本一致。

地系回归见 `EarthPlaybackChecks.cs`，按实际表现编号检查图层和音效队列。陷阱的竹刺在 1.05 秒出现，第 1、4、10 帧切换位移目标，最后一次触发结算。战斗场景测试可将 `--trap` 换为 `--horizontal`、`--rocky`、`--elephants`、`--war`、`--quake`、`--meteor`、`--wolf`、`--snake`。陷阱免位移条件、部分跑速和缺少独立声音调用的技能仍待确认；后者沿用项目音效表。回放验证事件和资源加载，不等于实机逐帧或听感比对。

本地使用参考公式。控制持续时间、几率、伤害倍率、混乱禁动、退敌束缚、随机池及部分目标范围为离线近似。被动、触发、指令和生活记录已分组，但未全部实现；物品、捕捉、生活生产等需要对应系统，不能当作普通攻击测试。

## 从地系修复中提炼的检查顺序

1. 先查表现编号和原类的阶段跳转，再查辅助方法。资源表只列图号，不能决定播放顺序。投石车和殒星落的飞行物、落点层要连同主方法一起检查；辅助图必须在加载前登记到 FxCatalog。
2. 分开记录施法位、原站位、队列中心与单体落点。朝向分支互斥，不能把左右两套图顺序播完。重复图号也可能有不同帧段，如炎刃斩依次使用 1 至 2、3 至 4、5 至 7 帧。
3. 区分固定等待、帧号、抵达事件和并发图层。多目标共用命中时点时按最远飞行时间同步。多段伤害表现只回调一次；受击位移经实际伤害结果筛选，未命中、护主、镜反弹不能把原目标击飞。
4. 陷阱的跳动是短时反应，岩怪的眩晕星圈、旋风和分身则由角色持有的状态决定。清理施法对象不能清除回合状态，状态消耗或到期后不能残留图层。
5. 分开核对起手、命中、追加、状态反应的声音槽。相同声音在不同阶段可以重复；同一时点同一文件只入队一次。补充音效写入行为时间轴，不改生成表。没有独立声音调用的部分恢复、解除、增益在 battle_feedback_audio.json 中采用本地反馈声，并非原客户端确认值。

非地系回归见 [ElementPlaybackChecks.cs](../../tests/godot/ElementPlaybackChecks.cs)。以实际表现编号检查多段音效顺序、冰锥倒放、双向护盾定帧、风痕方向、双轮落石和飞轮分裂。回放明细在 .godot/skill-events.csv，按技能、阵营、阵型、目标数分组，不能用一个阵营的资源并集代替另一阵营的检查。

本轮对照依据是现有类调用记录和项目素材。粒子散布、位移距离、分身偏移、部分飞行速度与未确认的阶段衔接是本地适配。无独立图层的编号包括 20006 护主、20007 解护主、20008 符咒、20020 三龟必杀、20030 至 20032 白虎头及双爪、20046 退敌、23023 飘飖流风。其中 20020 和 20046 仅按已知计时安排动作，仍计入未解析。
