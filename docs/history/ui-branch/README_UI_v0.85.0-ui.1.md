# v0.85.0-ui.1 — H2: visual manipulation and automatic edits

Incremental base: v0.84.0-ui.1; common upstream v0.76.4.

## Implementation
- Red X / green Y screen-space movement arrows and gold center/free dragging, including existing eligible group movement. WPF DIP-sized handles scale inversely with the viewport camera.
- Resize mode: gold corner retains the existing uniform scale path. Red right and green lower handles offer independent authored local X/Y scale on supported root visual objects; only displayed for bounds at least 40 DIPs in both dimensions. Centered outlines are approximations, not exact pivot/child/shader previews. Child axis resize and rotation remain numeric/advanced operations.
- Default release-to-apply: one validated existing journal operation on release, not while dragging. Escape, right click, lost capture, viewport resize and selection changes cancel pending proposals. Sub-threshold gestures produce no edit. Optional Review drag before applying preserves Apply/Cancel and the existing candidate preview path. Preview manual edits controls that preview and the existing property preview.
- Both scale axes are checked by ManagedResizeScale(...,1); independent scaling uses the existing bounded UniformScale helper on the chosen axis then the same layout compiler (unchanged). Constraint and relocation/ownership checks remain authoritative. Failed compilation preserves the prior working revision.
- Restore Edit mode after successful same-page revision refresh when still eligible; no forced refresh when Refresh preview after edit is off. Avoid using the ancestor-disabled WPF IsEnabled state to decide edit eligibility during Run.
- History descriptions identify single-object moves/resizes. Advanced queue mode remains available and intentionally stages instead of auto-committing.

## Verification
Static source and dependency checks, protected upstream hashes (904), XML well-formedness, independent equation checks (6500), independent release/cancel model (64). These are not C# execution, WPF UI or in-game tests. No .NET/Windows toolchain available. No Python verification script is bundled in the repo.

## Windows checkpoint (includes v0.84.0)
Build in a clean folder with Build.ps1. Open a copy of GUI_FrontEnd.fchunk and dependencies. Render Stored pose, select logo, enable Edit selection. Drag freely and along both arrows; confirm one history entry per successful release and test Undo/Redo. Switch to Resize: use corner and side handles; check that the other authored scale stays unchanged for side handles. Try while zoomed. Escape/right-click during drag; verify no history entry. Try Review drag before applying and Cancel. Verify dock tabs/resize and hierarchy tab. Use refresh on for consecutive edits. Test with queue mode off; save only to a separate file if desired. Report protected operations rather than bypassing safeguards. No in-game testing needed yet.
