# v0.92.1 — Authored page-state previews

## Scope

Based on the exact v0.92.0 repository. This is a focused viewport correction, before the v0.93.0 localization authoring milestone. No localization authoring, package bytes, journal compiler/history, animation compiler, or native renderer changed.

## Root cause and evidence

The former normal Preview and automatic page preview call `PrepareScheduledDrawAudit` with neither an explicit scene nor active scene set. Authored draw order is not runtime scene membership; the `eligible` filter is null. Stored-pose and timeline sampling intentionally remain different diagnostics. `ReadAuthoredTiming` already authenticates the bounded wrapper and selection relationships; `SampleSceneSet` models the scalar membership flags without executing native callbacks. The new normal preview calls these through `WorkspacePageStatePlan`.

A fresh independent binary check against the authenticated GUI_FrontEnd(10).fchunk reconstructed object ownership, class/relocation tables, serialized flags and scene member lists. Its output is `evidence/v0.92.1-page-state-independent.json`. Main Menu: 65 objects, 39 Main members, 24 eligible; seven supported action-0 selection events each add exactly one named CObjectMesh2D (six `button*_select` and one `selected`). PC_Settings_Audio: 86 objects, 76 Main members, 61 eligible; `select1`–`select4`, `deselect1`–`deselect4`, `back_select` and `back_deselect` are excluded from the Main-only state. These counts describe the scalar eligibility model, not visible draw packet counts or a comparison against native pixels.

## Changes

- Normal and automatic preview have a persistent Page state selector: Main — end (new default), Main — start, All stored states (old scheduled composition).
- Main start/end uses the actual authored range per wrapper rather than assuming a global duration or selecting a scene by name. No native input/clock/callback execution is claimed.
- Unsupported Main timing and AB use clearly labeled stored-composition fallback. Unexpected failures are reported, not silently hidden.
- View > Preview button state… displays the Main end pose plus one supported local button event at a normalized phase; each event is labeled with actual identity, no guessed input names or selection mapping. PC_Settings_Audio has no supported simple button event in the existing catalog; complex slider/focus behavior remains unresolved. The advanced rendering and timeline interfaces remain accessible.
- Page mode participates in asynchronous preview identity; change requests invalidate stale workers. Automatic refresh of an ordinary page state after edits is supported when Refresh preview after edit is enabled. Explicit button/advanced diagnostics invalidate after a revision change rather than carrying stale offsets.
- Main/button views enable a conservative prepared-producer guard for stencil consumers, with page-local stencil isolation for layered composition. It can omit a consumer when its producer is filtered or unavailable. This is an offline policy, not native stencil parity.
- Existing Stored pose remains the direct-manipulation view; hierarchy and binary flags are never modified by switching views. Timeline sampling behavior is unchanged.
- Background/foreground composition is still stored-state scheduling for other layers: only the selected page receives the Main/explicit event state. Page layers can be disabled for inspection. Discrete channel 62/119 and native callbacks remain separate experimental/diagnostic paths. No automatic first-button focus or guessed values.

## Windows test

`powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1`

Open the same package and dependencies, select Main Menu, compare Main — end / All stored states / Main — start. Repeat for PC_Settings_Audio. Try View > Preview button state… for Main Menu, event 0 for button1 and button2 separately (phase 1). Confirm only the intended state is shown in this offline model. Verify Stored pose, Edit selection, timeline, undo/redo and normal auto-refresh. Export workspace diagnostics for any unexpected differences. If localization labels are missing, check the selected loc/global and Fonts dependencies separately; this patch does not change font/text resolution.

Managed validation groups: `Integrated workspace preview policy and object evidence` and `ManagedTimingTests.Run` (existing gates, expanded tests for state resolution, selected-page eligibility, and prepared mask producers). No .NET SDK was available in the execution environment, so managed execution and Windows testing are pending. Independent binary evidence and static ZIP/patch integrity checks are distinct from managed passes.

Next: v0.93.0 localization authoring, including assigning existing IDs, Unicode/encoding checks, and localization package writing with validation. Further render-state work can follow demonstrated native differences rather than replacing hidden objects with guessed names.
