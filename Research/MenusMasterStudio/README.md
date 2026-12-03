# v0.15.0 — Retail AD channel definitions and authoring terminology

## Scope
This is a research-only continuation of v0.14.0, using the original Menus Master Studio video as authoring-workflow context and the archived WPF v0.94.1.1 source as a read-only reference. It does not duplicate the editor, change WPF source, restore cut content, or modify game assets. The previous Studio-to-AD trace and video screenshots are retained.

## Major new discovery
The full retail AD property/channel descriptor catalog is present in every inspected AD SDF. Unlike an inferred historical lookup, it is directly indexed by `CMenu +0x29C`. The pointer addresses a table with slot zero pointing at the `Channels` group and slot `N+1` pointing at the embedded descriptor node for ordinary ID N (the node is physical record +8). ID 201 is null; IDs 0–229 otherwise exist. Slot 232 points to the `(not a channel)` sentinel, which can occur before or after the numeric descriptor span. Slot 231 is not interpreted here. Do not treat the table as an array of pointers to the physical record start.

Across five stock GUI FCHUNK files, all eleven AD payload occurrences have 558 physical descriptor records: 229 ordinary channel IDs, 265 extended IDs, 63 group records (61 distinct group name strings), and one sentinel. All 494 channel IDs have the same names and compared metadata fields in the 11 payloads. Raw serialized references differ by payload and group links are not fully understood. Two AB SplitScreen payloads are explicitly excluded. The scan is bounded to this version/layout and verified input files; it is not a universal or hardened production parser.

All 216 July AB standard IDs and names match AD. AD adds IDs 217–229, all text auto-scroll/selection properties. No observed scene track uses the 13 new IDs in this corpus. Two shared historical metadata fields (+0x2C) change: ID 109 First Line of Text and ID 211 First Char of Text, both 0 to 4. Do not generalize historical metadata to retail without checking.

## Physical descriptor layout (72 bytes)
| Offset | Meaning / evidence |
|---|---|
| +0x00, +0x04 | Raw linked-node metadata; +0x04 can reference another group node but is NOT reliably a parent pointer |
| +0x08 | Name relocation / embedded node start |
| +0x0C | Name metadata `(length including terminator << 16) | 1` |
| +0x10 | Channel ID; group=FFFFFFFE; sentinel=FFFFFFFF |
| +0x14 | Type word, 5=int, 6=float, 7=string for all observed tracks |
| +0x18 | Raw flags, not yet interpreted |
| +0x1C | Raw category word |
| +0x20, +0x24 | Unknown/sentinel; extended descriptors vary |
| +0x28, +0x2C | Raw metadata, unknown meaning |
| +0x30, +0x34 | Raw metadata |
| +0x38, +0x3C | Float range-hint candidates |
| +0x40 | Raw metadata |
| +0x44 | For group records, pointer to a candidate first child |

Group relations: 49 distinct group child pointers per payload land within the descriptor span. 48/49 disagree with the target's raw +0x04 group link, consistently across payloads. Therefore `group_name` in descriptor_occurrences.csv is the raw target label, NOT a parent. `group_candidate` prioritizes group child pointers, otherwise retains the raw-link candidate; the source column makes the distinction. Do not use this as a verified complete tree. ID 139 has no candidate group; two extended shader-variable descriptors have inconsistent candidate groups across packages. Preserve unknowns. For example, Position 2D's child pointer identifies 2D Pos X, despite that channel's raw +4 field referencing Resources.

Range hints: 13,480 finite static numeric scene tracks were checked. Eleven exceed the serialized float pair, all scale channels. Example musicBarMask Scale X = 410, despite nominal -10..10. These are candidate UI hints only, never hard validity bounds or permission to write a property. No claim is made about original editor clamping or unit conversion.

## Scene usage and generated fixture
The actual page/scene/scene-member/track chains in 278 page occurrences and 3,331 scene occurrences produce 61,515 track occurrences (some content repeats across packages). 80 distinct standard IDs observed; 0 extended IDs observed. All tracks match an ID and all 15,087 static track types and 46,428 animated track classes match the catalog type word. This is serialized evidence, not proof of renderer support, writable fields, or native execution.

The original FrontEnd, older control patch, and older ChapterSelect new-button fixture preserve all 494 names and compared descriptor fields in both payloads. The generated button adds 22 tracks in its primary SDF, with all names resolved. This does not certify the fixture generally (see the stale destination metadata from v0.14.0). No current Codex source or outputs were available.

## WPF integration
Archived `Editor/WorkspaceDopeSheet.cs` defines only five explicit channel labels. `Core/AnimationChannelEvidence.cs` already has inspection-only typed evidence and the render/authoring gates in `Core/RenderScenes.cs` and compiler classes. Use this new catalog to label existing tracks and display raw provenance. Never use a descriptor's existence, range, or observed object-class use to expand supported mutation or rendering profiles. Prefer per-payload catalog parsing with validated relocation and string bounds; fall back to `Channel <id>` rather than guess. Retain independent editable/preview status indicators. See CODEX_TASK.md.

## Files
- `retail_channels/catalog.json` / `catalog.csv`: WPF-ready read-only name catalog plus raw metadata, candidate groups and observed usage.
- `descriptor_occurrences.csv`: exact per-payload descriptor, ID/name references, file and payload offsets and raw words.
- `scene_tracks.csv`: page/object/scene/track provenance; value/animator offsets.
- `class_channel_usage.csv`: observed counts by serialized object class, not class support registry.
- `payload_inventory.csv`: source and SDF SHA-256, root/table/record spans.
- `generated_fixture_comparison.csv`: direct export fixture check.
- `static_numeric_ranges.csv` / `static_range_exceptions.csv`: actual numeric evidence.
- `summary.json` / `skipped_non_ad.csv`: bounded results and exclusions.

The [Studio-to-AD mapping](README-v0.14.0.md) records the source video timestamps and describes the original material definitions behind the comparison tables. The video frames and original XML are local archive inputs. The published mapping, traces, and comparison tables summarize the observations used by the WPF project.

## Reproduction
From this directory with the actual GUI files supplied (not bundled):
```
python recover_ad_channels.py <FrontEnd.fchunk> <SinglePlayer.fchunk> <FilmDirector.fchunk> <Permanent.fchunk> <Online.fchunk> <SplitScreen.fchunk>
python audit_channel_values.py <folder containing original and older generated fixtures> <additional source folder>
python verify_v015.py
```
The audit expects the exact original filenames and hashes in the supplied datasets. The scanner records hashes; it does not pretend all inputs are identical to the WPF fixtures. Python is an offline research dependency only. New structural assertions and dataset checks passed; no Windows build, native evaluator execution, or in-game test was performed. Prior v0.14.0 verification is retained, not rerun here.
