# Task 8 报告：form_Equip 换装 UI

## Status

**完成** — 装备窗六槽 + 背包候选列表；`EquipSwap.TryEquipFromBag`；换装后刷新主面板属性并触发 `OnEquipChanged`（ActorView）。

## 变更

| 文件 | 说明 |
|------|------|
| `scenes/ui/EquipFormController.cs` | 新建：槽位刷新、候选列表、图标（ItemIconResolver） |
| `scenes/ui/WorldHudController.cs` | `OpenEquip` 懒加载 `form_Equip`；移除 stub partial |
| `scenes/ui/form_Equip.tscn` | Content 下 6× `Slot_*` + `CandidateList`；脚本接 EquipFormController |
| `Qhlc.Game.csproj` | 编译 EquipFormController |

## 测试

```
dotnet test tests/Qhlc.Core.Tests --filter TraceId=TEST-0008
dotnet build Qhlc.Game.csproj
```

TEST-0008：6 passed。Game 工程编译通过。

## Concerns

- `form_Equip` / `CandidateList` 坐标为占位，需编辑器微调对齐皮肤。
- `ItemTable.Load` 在 HUD 首次开装备窗时执行；缺 AssetsRoot 或表失败时仅名称、无图标，不崩溃。
- Task 9：`check_all.ps1` + CHG `manual_review` 收尾。

## Commit

`feat(ui): form_Equip swap from memory bag`
