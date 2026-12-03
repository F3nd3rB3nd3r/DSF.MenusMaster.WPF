# v0.85.1-ui.1 — H2 feedback hotfix

Base v0.85.0-ui.1; common upstream v0.76.4. User confirmed 8 of 12 H1/H2 checks: dock tab switching and sizing/hiding, editing selection, free/axis movement, zoomed manipulation, release-to-apply, undo/redo and Escape cancellation. Creation-tab switch, uniform and independent scaling, and persistent edit mode were not confirmed.

## Changes
- On authenticated AD pages, if a compatible object/group is selected and the current frame is not an editable stored pose, the Edit selection button prepares the stored pose and attempts to enter edit mode in one operation. Missing selections, protected fields, missing bounds and incomplete frames remain ineligible. Existing Stored pose command remains available.
- The compiler error `Animated/shared/unsupported scene transform track` originates in Core/LayoutPropagationCompiler.cs: scene propagation requires a private static track. A private stored scale alone is not proof of propagation eligibility. In ordinary editing only, the exact resize propagation rejection offers an explicit, default-No stored-scale-only retry via the same journal compiler; no silent downgrade, no retry for other errors or advanced draft mode. Unchecking Propagate scene/reset remains available. Existing scale animation tracks/reset values may override stored scale in-game.
- Contextual resize guidance distinguishes base-scale editing from propagation. No new binary authoring capability or animation track semantics.

## Windows validation
Build with Build.ps1. Select the logo in a custom preview and click Edit selection once. Confirm it prepares a stored pose and enables gizmos if eligible. Try a resize with propagation on: decline the retry and confirm history is unchanged; retry and accept stored-scale-only if desired. Verify scale fields, one history entry, undo/redo, and the axis that should remain unchanged. Test a compatible static object with propagation on. Check edit mode remains active after successful refresh with Refresh preview after edit enabled. Verify hierarchy/create tab.

No .NET SDK or Windows WPF runtime is available here. Static source and packaging checks only; actual resize success and in-game animated scale correctness are unverified. No Core, Native, journal format or build contract changes. H3 remains animation/logic controls.
