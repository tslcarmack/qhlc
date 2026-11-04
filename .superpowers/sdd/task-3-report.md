# Task 3 Report: Item Pack + weapon heuristic

## Status

**Complete** — TDD: `ItemPackUtilTests` → implement → PASS.

## Artifacts

| File | Action |
|------|--------|
| `SliceModels.cs` | `ItemRecord` + `Pack1..Pack8` |
| `ItemTable.cs` | scrambled u32 at +50..+78 |
| `ItemPackUtil.cs` | `IsEmpty`, `TryWeaponMatrixCoords` (source: partial) |
| `ItemPackUtilTests.cs` | seed knives → WeapBody 1039/1009 |
| `ItemTableTests.cs` | assert Pack7 for 10002/10003 |

## Heuristic (partial)

| ItemId | Pack7 | (r,c) | model |
|-------:|------:|------:|------:|
| 10002 | 533444444 | (5,3) | 1039 |
| 10003 | 551444444 | (5,5) | 1009 |

Nine-digit Pack7: digits 1–2 = row/col (0..40); sentinel `444444444` ignored.

## Tests

- `TraceId=TEST-0009` — 2 passed (`WeapBodyTableTests`, `ItemPackUtilTests`)

## Commit

`feat(core): item pack fields and weapon matrix heuristic`

## Next

Task 4: catalog / `EquipmentItem` weapon block from heuristic.
