# Review Task 5
# Task 5 报告：新手复制说明 + CHG 验收

## 状态

完成。

## 交付物

| 文件 | 动作 |
|------|------|
| `docs/ui/skin-window-howto.zh-CN.md` | 新建：规格 §5 五步（复制 → 底图/标题栏 → Content 控件 → 运行验证 → 重复） |
| `governance/trace/changes/CHG-0007.yaml` | `manual_review.confirmed: true`，描述对齐 CHG-0006 模式（TEST-0007 + 建议 Godot 手测） |

## check_all

```powershell
$env:QHLC_ACTIVE_CHG='CHG-0007'
powershell -NoProfile -File scripts/check_all.ps1
```

结果：**全部通过**（format、governance、dotnet test）。

## 提交

- 消息：`docs(ui): SkinWindow howto and CHG-0007 verification`
- 范围：`docs/ui/skin-window-howto.zh-CN.md`、`governance/trace/changes/CHG-0007.yaml`

## 备注

- 未改规格正文；how-to 链到 `docs/superpowers/specs/2026-11-04-godot-skin-ui-pipeline-design.md`。
- GUI 拖动/登录可视化仍建议 Godot 手测；数学与钳制由 TEST-0007 覆盖。

Commit f9df921. check_all must pass.
