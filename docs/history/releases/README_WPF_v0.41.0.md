# v0.41.0 — Unified visual authoring workspace

## Scope

This version consolidates previously implemented, bounded SDF 173 authoring operations into the existing native WPF workspace. No serialized class layout, binary compiler profile, shader pipeline or native ABI has been expanded in this milestone. OriginalShaders remains the default render profile. The native renderer is unchanged (ABI 0x0002000C). SDF 171 remains read-only.

## Workspace

- Four resizable panes: page browser, serialized object hierarchy, viewport and persistent selected-object properties.
- Six grouped command tabs: Project, View, Authoring, Transactions, Logic / fixtures and Diagnostics. The prior commands remain available. Common actions have a separate quick command row.
- Search the hierarchy by object name, class, hexadecimal offset or UID; Find next selects matches, expands ancestors and updates the viewport outline.
- Preserve object selection across authenticated rebuilds, draft edits and history changes when the page revision mapping succeeds and the object has the same unique offset, UID, name and class. Do not select by name alone. Deletion or ambiguous identity clears selection. Changing the page filter without changing the selected page no longer destroys the frame.
- Inline position and scale fields use invariant finite Float32 values and omit unchanged property pairs; protected fields are read-only. Apply compiles through the existing authenticated journal, not through direct binary writes. Unapplied field proposals are discarded when changing selection or revision.
- Right-click an object to access object authoring, group duplication, movement/reparenting, deletion, visual layout, rotation/anchor, copy to page, animation/resource inspection and ownership reporting. Supported group duplication selects the new root after successful compilation. The direct reparent dialog excludes descendants, presents eligible Empty2D candidates and shows the insertion-index range; the compiler still enforces the full profile. Deletion presents the audited subtree count and requires confirmation.
- Existing numeric/visual dialogs now preselect the workspace object when eligible rather than silently selecting the first unrelated candidate. Animation and resource inspector shortcuts open their corresponding tabs and prefer the selected object's records. If no corresponding record exists, the user must select one explicitly.

## Direct visual movement

1. Open an authenticated retail PC GUI package and select a page.
2. Select **Stored pose** in the quick command row. The same renderer and profile system is used; this command prepares the stored pose without scheduled scenes or camera/layer composition.
3. Select a privately editable drawn 2D object in the tree or viewport.
4. Enable **Drag selected object**. Drag inside the selected gold outline; the blue dashed outline is only a screen-space proposal. Snap is 0, 1, 4, 8 or 16 authored pixels. Choose whether to propagate compatible scene values.
5. Apply move to resolve the requested translation with the existing stored-transform inverse/Jacobian and submit a normal layout journal operation. Cancel move, changing selection or invalidating the frame clears the proposal. No package is written during mouse movement.
6. If Queue edits is enabled, Apply stages the change and keeps committed history unchanged. Otherwise Apply commits it. With Refresh stored pose after edit enabled and a previously rendered frame, the exact new working revision is rendered after compilation. The old Visual layout modal remains available for uniform resize, alignment and pre-commit candidate rendering.

Direct dragging is deliberately restricted to a completed stored-pose frame, authenticated source, SDF 173, visible bounds and a private position on a sprite, text or mesh object. Compiler constraints and animated/shared tracks can still reject the proposal. Draw bounds are diagnostic rectangles, not native input hit regions. The optional automatic refresh intentionally renders a stored pose, not the previous scheduled scene. A GPU refresh failure does not invalidate an already compiled transaction. Reparenting retains local, not world-space, position.

## Transactions

The new collapsible Transaction review panel lists current staged operations and the committed transaction count. It provides selected-row removal, last-step undo, commit and discard using the existing ManagedPendingEdits rules. Removing an earlier relocating operation may be rejected. Review and auto-refresh use the current working package, and export remains journal/replay checked. Undoing to the original after saving a different journal is now recognized as a changed save state.

## Verification

An external independent Python reconstruction read all six original SDF 173 packages using their relocation and class tables. For one original Empty2D object per package, it checked that the matrix and scale allocations were privately owned, the scalar/flag profile matched the existing compiler and only the permitted position, matrix flag or scale fields were changed. It independently reconstructed position-only, scale-only and combined edits (18 outputs total), reparsed the results and verified unchanged page inventories, relocation/class tables, identity and all bytes outside the permitted write slots. Reference SHA-256 values are in `evidence/v0.41.0-workspace-layout-reference.json`. The cases use base-only layout edits (`scene185=false`), not new claims about scene propagation.

The new `WorkspaceAuthoringTests` managed acceptance group checks those exact hashes through the workspace proposal builder, atomic journal, reparse and replay. It also checks read-only gating, stale/ambiguous/deleted identity, search, numeric input validation, omission of unchanged pairs, no-op rejection before compilation, draft removal and a historical cross-SDF relocation fixture. These managed tests have **not** been executed in this environment. Total acceptance groups: 90.

Executed: independent binary reconstruction (18/18); static delimiter check of nine changed/new C# files; mirror of source dependency contract; baseline inventory and native source comparison; ZIP integrity and file digest comparison. The delimiter check is not a syntax compiler. No .NET SDK, Windows WPF or Direct3D environment is available here; C# compilation, the managed acceptance suite, WPF event wiring, GPU visual correctness and in-game validation are pending.

## Windows acceptance

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1

dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --workspace-authoring-only
```

Manual WPF checks: select a page and object, filter the page list, find an object by name/offset, edit one then both property pairs, queue two edits, inspect and remove the last staged row, commit, undo and redo. Render stored pose, drag and cancel, then drag and apply. Check that the selected object remains selected across rebuilds and deleted objects are deselected. Right-click a supported group, duplicate it and verify new selection; move it and undo; delete it and verify reference rejection on button-bound objects. Verify unauthenticated and SDF 171 pages cannot write. Use an existing supported fixture for each structural operation rather than assuming all original pages qualify. Verify shader and diagnostic tools remain reachable in the command tabs.

## Remaining work

Persistent scene/timeline and logic editing are still separate advanced dialogs; no live game runtime or pixel-accurate hit testing is introduced. Inline rotation/anchor, richer on-canvas handles, render-order editing, page-navigation graph, and context-aware button/resource authoring are follow-on workspace tasks. The broader compiler restrictions (multiple scenes, unsupported animation types, general hit-area authoring, button-containing subtree transfer, cross-SDF copy and last-object deletion) remain unchanged.

Next suggested target: v0.42.0 — integrated scene/timeline workspace and richer viewport manipulation, followed by integrated navigation/logic authoring and Windows acceptance. Prioritize a real Windows build and smoke test before treating the editor UI as validated.
