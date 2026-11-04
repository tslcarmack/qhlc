# Task 5 Review: 新手复制说明 + CHG 验收

**Verdict:** `APPROVED`  
**Commit:** `f9df921` (`docs(ui): SkinWindow howto and CHG-0007 verification`)  
**Reviewer scope:** 对照 task-5-skin-review-request；核对 howto zh-CN、规格 §5、CHG-0007、check_all。

## 对照 task-5-skin-review-request.md

| 项 | 结果 |
|---|---|
| `docs/ui/skin-window-howto.zh-CN.md` 新建，五步与规格 §5 一致 | 通过 |
| 链到 `2026-11-04-godot-skin-ui-pipeline-design.md` §5 | 通过 |
| `CHG-0007.yaml`：`manual_review.confirmed: true`，描述对齐 CHG-0006（TEST-0007 + 建议 Godot 手测） | 通过 |
| 提交范围仅 howto + CHG（2 文件，59 行增） | 通过 |
| `check_all`（`QHLC_ACTIVE_CHG=CHG-0007`） | 通过（复核 2026-11-04） |

## howto 内容核对

- **五步映射：** 复制模板 → 底图/标题栏/Close → Content 控件（含 SkinButton）→ 运行验证（拖/关/按钮）→ 重复；与规格 §5 条目一一对应，并补充 `Title Bar Height`、`EnableDrag`/`EnableClose`、Login 示范说明。
- **语言：** 全文简体中文；路径与标识符为英文，符合仓库 doc-language 惯例。
- **FAQ：** 与规格 §7 错误处理表一致（缺纹理、帧回退、钳制）。

## Notes（非阻塞）

1. **CHG `documentation` 列表**未登记 `docs/ui/skin-window-howto.zh-CN.md`；若治理要求 trace 与交付 doc 完全一致，可在后续 CHG 或 doc 索引中补链。
2. **`confirmed: true`** 表示自动化（TEST-0007）已覆盖数学/钳制；Godot 可视化手测仍为建议项，与 CHG-0006 语义一致，非「手测已完成」声明。

## 结论

Task 5 交付与 request 一致；f9df921 可视为 CHG-0007 文档/治理收尾。批准。
