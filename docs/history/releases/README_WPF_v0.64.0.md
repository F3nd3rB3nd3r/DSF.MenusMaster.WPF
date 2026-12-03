# v0.64.0 — Integrated editor usability

Baseline v0.63.0, retail PC. Final planned Section D implementation milestone. No new rendering profile authentication, game resource edits, shader changes or native runtime reproduction is claimed. Windows compilation and GPU validation remain deferred.

## Shared preview composition

The main workspace has a separate Composition selector alongside the existing shader/target Render profile. Standard (default) preserves existing scheduled settings. BoundedCamera enables the bounded camera path only. ExperimentalRecovery additionally requests partial mask schedule recovery, 2D text scale sampling, stock camera order recovery and editor depth isolation; stencil isolation is enabled only with layers. Actual recovery remains subject to existing authenticated guards. SDF 171 and unscheduled stored-pose authoring cannot gain AD-only features through these presets. The AB dialog's existing independent layer and scene choices remain available.

Composition initializes the advanced modal options (which remain individually overridable) and is applied to timeline frame rendering. The timeline still previews the selected page without background/foreground layers. Explicit dynamic browser, chapter, and mission fixture workflows retain their specialized options. Presets are session-local; they are not persisted to projects or game files.

Quick toolbar actions now open Render options and Diagnostics. Changing either profile invalidates the workspace frame. Cancelling the custom render dialog retains the previous frame and timeline identity. After an edit, only a valid stored authoring frame or a matching restored timeline scene is automatically refreshed; custom preview settings are not silently replaced or replayed using stale offsets. Reopen Render options to render the revised custom scene. Existing edit authentication, drag bounds and journal rules remain unchanged.

## Preview inspector

A fourth inspector tab (Preview) shows CPU preparation timings and cumulative graph/mesh/scene cache counters; these are not GPU timing or FPS. It reports per-object nonempty/total packet counts, vertex counts, and exact offset-associated preparation diagnostics. Selection synchronizes with the hierarchy, including selection via diagnostic rows. Name, class or hex-offset filtering and a diagnostic-only filter are provided. Page-level, unowned and ambiguous diagnostics remain separate. No prepared packet is not proof of native invisibility or unsupported rendering. Empty packets are not treated as geometry. Layer packets are excluded from selected-page object counts. Evidence is cleared on workspace invalidation and is included in diagnostic JSON alongside the selected composition preset. GPU completion remains separately reported. Modal diagnostics are collapsible to avoid crowding the preview surface.

## Timeline

First, minus one frame, plus one frame and Last controls clamp to scene bounds and stop playback before stepping. With Render on slider release selected, stepping also requests a viewport refresh. Otherwise it only moves the timeline cursor. No new key editing operation is introduced; existing scene authoring, key editing, interpolation and playback paths remain unchanged.

## Verification

New acceptance group `Integrated workspace preview policy and object evidence` checks all 24 composition scopes (3 profiles × 2 SDF versions × 2 scheduling states × 2 layer states), object packet attribution, empty vs absent geometry, duplicate diagnostic deduplication, ambiguous/page-level diagnostics and page identity rejection. It is registered but not executed here. The offline archive verifier confirms that the packet construction and shader preparation statements are unchanged, that all prior files and evidence are retained, and that the patch reconstructs the complete release. The offline verifier is not a C# compiler, a WPF interaction test, or evidence of GPU parity.

Historical managed acceptance: 117/134 (87.3%); 17 newer groups pending, plus historical regression testing. The historical 117 have not been re-run. Windows validation remains deferred as requested; this environment has no .NET SDK.

When resuming testing, start with `dotnet build .\DSF.MenusMaster.sln -c Release`, then run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('Integrated workspace preview policy and object evidence','Revision-scoped render caching and exact prepared packet parity')"
```

Manual WPF checks: switch compositions on SDF 173 and 171; inspect and filter a rendered page's objects; select a diagnostic row and verify hierarchy selection; switch page/dependencies/profile and verify evidence clears; step timeline endpoints; cancel Render options on a timeline frame; edit a custom-preview page and verify the preview invalidates; verify stored-pose manipulation still requires a complete GPU frame. No such manual test was executed here.

## Next

Section D's seven planned implementation milestones are now present, not fully validated. Prioritize a visual gap closure pass on the four model-backed camera pages (`Dummy_Vehicle` / `box_ref` / `boxmap`) and seven unresolved material passes, retaining the existing protection gates. Actual model submission, native depth and substitution semantics remain open. No new overall visual fidelity percentage is assigned.
