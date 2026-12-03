# v0.42.0 — Integrated animation timeline

## Scope

This version adds a persistent Animation tab to the resizable right-hand workspace inspector and a quick Timeline command. It reuses the established SDF 173 scene reader, managed envelope evaluator, private animation compiler and authenticated journal. There are no changes to serialized allocation layouts, existing compiler implementations, native renderer or ABI (0x0002000C).

## Workflow

1. Open a package, choose a page and select **Timeline** (or open the Animation tab and choose **Load page timeline**). Loading occurs off the UI thread through the existing guarded workspace action runner. The pane is revision-scoped; switching pages clears it until loaded again.
2. Select an authored scene by name and offset. The scene range, flags, decoded-track count and omitted-track count are shown. Nonfinite or reversed ranges are omitted. Only the existing decoded numeric track profile is exposed; strings and other unsupported channels remain omitted.
3. Filter by object name, channel or track offset, or enable **Selected object only**. Selecting a channel selects its object in the hierarchy. Selecting an object selects a matching visible channel where available. The scene selection is explicit; it is not native input activation.
4. Scrub the authored frame range with the slider, enter a frame, click the curve graph or select a key. The graph shows 129 uniformly sampled points, authored key markers, a frame cursor and the current sampled value. Values follow the existing diagnostic envelope evaluator. Render explicitly with **Render frame** / Enter, or use the optional render-on-slider-release checkbox (enabled initially). Graph clicking and key selection change the scrub position but do not automatically render. The viewport uses the existing scheduled preview with explicit scene and frame, without page layers, activation or 3D camera composition. This is a sampled preview, not continuous playback or native scene arbitration.
5. For an authenticated SDF 173 private curve, edit a key's frame/value or TCB tension, continuity and bias, and apply. For insertion, select the following key and enter a frame strictly between adjacent keys. Only interior keys may be removed. The proposal builder rejects nonfinite numbers, out-of-range values, unordered frames, stale key offsets, ambiguous private-curve matches and protected endpoints for structural operations. Shared and unsupported tracks remain read-only. The established binary compiler independently enforces the full profile; a displayed editable curve does not guarantee every structural container supports insertion.
6. Queue mode, undo, redo, commit and export use the existing journal workflow. On revision changes of the same authenticated project and surviving page, a previously loaded timeline is rebuilt from the new revision. Scene/track/key offsets, scene name and track object/channel identity are used to recover the bookmark where possible. If a record no longer exists, selection falls back to a visible record. Unapplied field proposals are discarded. Auto-preview refresh can rerender the selected scene/frame if the preceding viewport was a timeline frame. Otherwise it retains the existing stored-pose refresh policy.

## Source changes

- `Core/WorkspaceAnimation.cs`: portable scene/curve projection, matching guards, frame clamping, key and TCB/structure proposal builders. The projection only joins a private curve to a decoded numeric track when scene, track, object, channel and decoded key metadata agree. No binary writes.
- `Editor/WorkspaceAnimationPane.cs`: persistent scene/channel/key browser, graph and scrub controls, edit proposals.
- `Editor/ManagedWorkspaceViewport.cs`: property/animation tabs and object-selection connection.
- `Editor/ManagedWorkspace.cs`: guarded loading, explicit scheduled frame rendering and same-project revision refresh.
- `Tests/WorkspaceAnimationTests.cs`: proposal/replay/reload and expected-hash acceptance, registered in the complete suite and focused command.

## Verification

Executed independently in Python against six exact original authenticated source hashes: inspect the scene membership, animator/holder/envelope and key chain, reproduce six historical value-only key edit hashes, construct six new frame+value edits and reparse them, and confirm the class/relocation tables, page inventories, key-chain identity and bytes outside the intended fields are unchanged. Additionally reconstruct the historical Online TCB edit and match its hash with only 12 targeted bytes changed. The new reference file `evidence/v0.42.0-timeline-reference.json` records the six cases and their expected hashes. The historical TCB oracle remains unchanged. Total independently rebuilt in this turn: 13 outputs (7 historical matches, 6 new references).

The new managed acceptance group is designed to check 23 expected hashes (12 key edits, one TCB edit and ten historical insert/remove outputs from five archived cases), plus synthetic projection and validation, draft rollback, reload and journal replay. The ten structural outputs were not independently rebuilt in this turn. No managed test was executed. Total reported managed groups: 91.

No .NET SDK, Windows WPF runtime or Direct3D environment is available in this container. Compilation, managed execution, UI interactions, GPU output and game behavior are unverified. The static dependency check and archive checks are not a substitute for building the editor.

## Windows acceptance

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1

dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --workspace-animation-only
```

Manual smoke checks: load Main Menu and an animated Online page, open the timeline, select different scenes/tracks, filter selected object, click a key, scrub to first/last frames, render by button and slider release, resize the inspector, and compare the selected object with the hierarchy/viewport. Edit a known private key and TCB, insert before an interior or final key and remove the inserted key. Check undo, redo, queued edits, discard, and scene/track restoration. Verify constants and shared tracks cannot be edited; verify switching page/package invalidates old proposals and SDF 171 is excluded. Test stored-pose dragging after returning from the timeline. Check scheduled-preview omissions and GPU failures are clearly reported.

## Remaining work

No continuous playback, direct graph-key dragging, scene/channel creation, multi-curve authoring, explicit scene retiming, native activation simulation, string animation decoding or arbitrary key types is introduced. Existing advanced animation inspector and batch editing remain available. Next priority: integrated page navigation and logic authoring (v0.43.0), followed by a Windows build and smoke test before treating the editor as validated.
