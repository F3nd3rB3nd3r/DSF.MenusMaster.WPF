# v0.49.1 — Canvas placement and dependent page authoring

Section B (integrated visual authoring). Numeric versioning; builds on v0.49.0. No new runtime dependencies or native renderer changes.

## Workspace

- Select a toolbox tool with **Click canvas to place** enabled (default), click a root pivot, choose a verified source style and confirm. The click uses the existing logical 1280×720 WPF canvas inside the uniform Viewbox, not screen coordinates. The normalized root position is X/1280, Y/720. The selected snap increment is in logical pixels; clamp after snapping to the canvas extent. The rendered bounds may be displaced by the authored anchor. No rendered GPU frame is required to place on a blank page. Esc, right-click, page changes and preview invalidation cancel placement. Disable the checkbox for the original numeric dialog workflow.
- The style picker filters names, text and texture identifiers and preserves clicked coordinates when changing style. Suggested names avoid case-insensitive collisions against existing visual names across the same SDF. Resource names still undergo the existing compiler checks. This is a style picker, not an arbitrary texture/material import or a graphical style library.
- Creating a blank page now selects it. A completed placement selects the new hierarchy item.
- Ctrl+click drawn objects or toggle the current hierarchy item to form a group of up to 16. Group members have separate outlines, remain pinned across verified same-page edits by offset/UID/name/class, and can be cleared or toggled individually. Page changes clear the group. The existing arrangement dialog starts with that group, rejecting an incomplete set of editable bounds rather than silently dropping members. It supports alignment/distribution and viewport-edge arrangements using stored-pose bounds. This is not yet a simultaneous mouse drag/rotate/resize of the entire group.

## Compiler and journal

`placeVisualV491` is a new operation with the same placement fields as `placeVisualV490`. It can also be expressed as a named atomic row targeting a page created earlier in the sequence. Name resolution is exact and same-SDF. The existing `placeVisualV490` and `copyToPage` retain their previous destination validators and serialization. Only the new operation opts into the expanded destination validator.

Previously cross-page placement into a populated destination accepted only one navigation-button list. A newly authored ordinary or Back button prevented subsequent cross-page style placement even though copying a visual does not change the input list. The expanded profile accepts CButton, CbuttonPage and CbuttonBackPage (single list, verified registration and owner profile, correct stored indices, distinct bound visuals, existing strict command/auxiliary structures). It still checks that original destination buttons and direct links survive reconstruction. The engine is not patched, and no new native offsets are inferred.

## Independent reference

Original `GUI_FrontEnd(10).fchunk`, SHA-256 `f122dea701d468424bdb07a44262aed5c2da11f34ed1688b97418853be279d28`, SDF at 20029472. Clone blank page PC_Reset into V491_CanvasPage. Source style `BonusContent / Text.BonusContent_Title`. Three dependent placements:

| Visual | Type | Logical canvas pivot | Normalized X/Y | Native index |
|---|---|---|---|---|
| V491_Return | Back | 320, 540 | .25, .75 | 0 |
| V491_Title | Text | 322, 90 snapped to 320, 88 | .25, 88/720 | — |
| V491_Confirm | Ordinary button | 320, 360 | .25, .5 | 1 |

The independent Python reconstruction successfully appended a blank page, copied three static text roots, assigned private resource buffers and labels, updated pivot and saved reset values, and registered the two controls. The input compiler checks class, index, 14 fresh command events, original list prefix and Back scalar. Each operation is reparsed and unchanged original payload words checked outside explicitly changed words. Final SHA-256 `b3bb16b838d1fe4d2389228e80b219d466fc0f393f42c339cf1cae6d790e8d56`. There are 15 new stage hashes (one blank + 14 placement stages), including three final placement hashes. The historical v0.36.0 blank-page SHA-256 `81c6e85829dfea6dfd3d661760c78b8441c4f4e0858e1c88a12e20333dc68d83` was also independently reproduced. Full data: `evidence/v0.49.1-canvas-reference.json`.

New managed acceptance group `Canvas placement and dependent page authoring` checks normalization, snap, rejection, group identities, named transaction prefixes against reference hashes, old-profile protection, native registration, private resource ownership, replay and rollback. It is registered, not executed here. The .NET SDK, Windows WPF and game runtime are unavailable in this environment. No claim is made that the C# implementation reproduces those hashes until tests actually execute.

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --canvas-placement-only
```

## Remaining limits / next focus

- The source style is still a verified static leaf root and same-SDF. Sprite, mesh and container placement are exposed but the new end-to-end references cover text only.
- Cross-page destinations still require one Main scene; creating feedback scenes before subsequent cross-page placement can block later placements. Existing animation/scene ownership checks intentionally remain protected. Place all static visuals/controls first or leave feedback off for the new-page workflow; expanding multi-scene placement is the next compiler priority, not a native runtime workaround.
- New controls have no independently proven full native mouse/controller behavior. This offline workflow does not link the newly created page from the existing menu or verify any in-game navigation.
- Arbitrary style/resource creation, custom hit areas, sliders/text input, simultaneous group dragging and rotation, WPF playback and rendering remain outstanding. Prioritize multi-scene destinations and a more complete visual style/property editing experience, then transition to broader structural/resource authoring (C) and matched rendering comparisons (D).
