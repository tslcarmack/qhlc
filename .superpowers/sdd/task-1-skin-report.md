# Task 1 Report: 登记 REQ/CHG/术语（皮肤 UI 管线）

## 状态

**完成** — scope 已由 controller 确认：`ui`, `tests`, `governance`。

## 交付物

| 文件 | 说明 |
|---|---|
| `governance/trace/requirements/REQ-0005.yaml` | Godot 皮肤 UI / SkinWindow / TEST-0007 |
| `governance/trace/changes/CHG-0007.yaml` | 本期变更单；`manual_review` 列表形态同 CHG-0005/0006 |
| `governance/registry/terms.zh-CN.yaml` | 增补 `skin_window`、`skin_button` |

## 验证

```text
scripts/check_all.ps1（默认 CHG-0001）→ 通过
scripts/check_all.ps1 + QHLC_ACTIVE_CHG=CHG-0007 → 预期失败至 Task 4 落地 TEST-0007 且手测确认 manual_review
```

## 接口产出

- TraceId: `TEST-0007`（REQ/CHG 已登记，测试待后续任务）
- CHG scope: `ui`, `tests`, `governance`

## 遗留 / 风险

- 在实现 TEST-0007 前，勿以 `QHLC_ACTIVE_CHG=CHG-0007` 跑完整门禁。
- `manual_review.confirmed` 仍为 `false`，Godot 手测留待实现阶段。
