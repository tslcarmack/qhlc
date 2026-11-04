# Task 6 Report: 换装刷新回归 + 门禁

## Status

**Complete（自动化）** — TEST-0009 共 7 项全绿；`RefreshAfterEquip` 接线未改意图；`dotnet format` 通过；`check_all` 仅因 `manual_review.confirmed: false` 退出 1（预期，待走图）。

## RefreshAfterEquip（无代码变更）

| 链路 | 位置 |
|------|------|
| 装备窗换装 | `WorldHudController` → `OnEquipChanged?.Invoke()` |
| 走图重绘 | `WorldMapController.SetupWorldHud` → `_playerView?.RefreshAfterEquip(_session!.Player)` |
| 实现 | `ActorView.RefreshAfterEquip` — `InvalidateAppearanceCache` + `Tick(0)` |

## 验证

```text
dotnet test qhlc.sln --filter TraceId=TEST-0009 -c Release → 7 passed
dotnet test qhlc.sln -c Release → 62 passed (Governance 4 + Integration 2 + Core 52 + Combat 4)
dotnet format --verify-no-changes qhlc.sln → pass（本机 `dotnet format qhlc.sln` 已归一化 EOL）
$env:QHLC_ACTIVE_CHG='CHG-0009'; ./scripts/check_all.ps1 → format OK；governance 阻塞 manual_review 未确认
```

## 手测清单（人工）

前置：Godot 打开 World 场景，`assets/` 完整；登录进走图。

- [ ] 打开主面板 → 装备窗（C1 路径）
- [ ] 记录当前手持武器外观（站立/行走任一方向即可）
- [ ] 将武器从 **短刀**（catalog `10002`）换为 **黃短刀**（`10003`），或反向
- [ ] **预期**：地图上玩家精灵手持武器块立即变化（无需切场景）；位置/寻路不受影响
- [ ] （可选）换防具槽：无 PartOverrides 时不强求可见变化
- [ ] 确认后：将 `CHG-0009` 的 `impact.manual_review[].confirmed` 设为 `true` 并重跑 `check_all`

## Commits

- 本任务无新增功能 commit；EOL 在本 worktree 与 index 一致，未产生可提交 diff
-  prior：`7db519d` feat(core): synthesize JMA with weapon block override

## CHG

`CHG-0009` — `recovery.notes` 指向本报告手测清单；**未**设置 `manual_review.confirmed: true`
