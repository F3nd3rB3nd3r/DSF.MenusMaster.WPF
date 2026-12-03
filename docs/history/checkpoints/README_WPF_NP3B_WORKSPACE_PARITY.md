# NP3B — Persistent workspace and diagnostic parity

Baseline: `DSF_MenusMaster_WPF_NP3_Editor_Parity_Update.zip`. This is a continuation of NP3, not a rendering-correctness milestone. The C++ renderer, core geometry/material/shader preparation algorithms, FCHUNK compilers, and existing evidence are unchanged. No JavaScript or other scripting runtime dependency is introduced.

## Workspace

- Main WPF window now displays the page list, persistent object hierarchy, diagnostic viewport and read-only object properties together. Select a page, then **Render workspace** and choose the existing preview profile. Selecting an object in the hierarchy displays properties and highlights its prepared bounds; clicking the viewport selects a matching bounding box. This is diagnostic bounding-box selection, not exact alpha/triangle picking, and overlapping objects may require the hierarchy to disambiguate. Duplicate offsets are omitted from the tree; orphan/cyclic chains are displayed at root.
- **Inspect page / selected object** opens the existing authoring inspector on the selected object. Actual edits still go through the existing authenticated journal compiler and modal editor. Other legacy preview and authoring windows remain available. No drag/resize gestures are added to the main viewport; the existing Visual layout window is unchanged.
- Page, package/revision, dependency or shader-preference changes invalidate the old preview. Object selection is cleared when the page/revision changes. Page selection is restored only if version, SDF, offset and name uniquely match. This is a conservative identity check, not a generalized relocation resolver. Re-render manually after edits. Search, shader preference and workspace controls are disabled during an operation to prevent selection races.
- **Workspace PNG** exports GPU pixels without the selection overlay. **Export workspace diagnostics** exports current source and working hashes, page identity, dependencies and discovery results, staged count, GPU status/completeness and draw profile, available shader-probe results, draw/vertex counts, non-drawn selected-page objects, detailed omissions, shader hashes and dependency conflicts. The render section is absent until the current workspace preview has been prepared; it is cleared when invalidated. It is not a byte-for-byte clone of the old JS report and does not recreate unavailable native host/pose reports. It does not export raw vertices or execute game code.
- **Probe available shaders** requires a rendered workspace frame to initialize the D3D9Ex device. It uses the authenticated original package and selected dependencies, independent of the current draw packet. Restores the full exact-original FrontEnd four-stage probe and the authenticated SfxSprite/SfxMisc inventories, with duplicate effect/stage bytecode verification. Existing GPU material self-tests share this catalog. Other packages can contribute the already-authenticated mesh pair. Creation success alone does not establish visual parity.

## Pending-edit workflow

- **Undo draft step** removes the last pending transaction without committing it.
- **Export draft journal** independently verifies replay and saves the full candidate journal, including any committed baseline, without changing history or saved state.
- **Restore draft journal** independently replays the candidate. With a committed baseline, it requires the exact committed prefix and additional steps; a different branch, tampered journal or baseline-only journal is rejected. On a clean project it restores the entire journal as pending. The restored draft is not committed until explicitly requested. Existing drafts must be committed or discarded before restoring; original authentication and the 12-transaction limit are retained.
- This is still a sequential authenticated journal, not the former arbitrary cross-object pending-edit map. Per-expression and per-curve grouped operations from NP2/NP3 remain available. General mixed transaction authoring and an integrated editable property/timeline surface are later work.

## Testing

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1

dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\DSFResources" "$PWD" --managed-workspace-parity-only

dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\DSFResources" "$PWD" --managed-pending-only
```

The first new suite tests unique page identity, orphan/cyclic/duplicate hierarchy handling, diagnostic hit testing, exact FrontEnd shader inventory and optional authenticated dependency catalog parity. The pending suite now also tests full draft restoration, exact committed-prefix restoration, rejection isolation, and discarding a restored draft. Both are part of the full suite. The optional shader dependency test only exercises packages available in the provided resource directory.

Manual Windows acceptance: open authenticated FrontEnd, choose a page and render in the main window; select objects from hierarchy and viewport; inspect the selected object; stage an edit; confirm preview invalidates; render the working revision; export diagnostics/PNG; export draft journal, discard and restore it; confirm staged and committed states remain distinct; commit and undo; probe available shaders after rendering. The old modal Visual layout and preview operations should also be checked. These checks are not claimed as executed here.

## Remaining parity

NP3B improves workspace integration and diagnostic/draft functionality, but complete editor parity is not certified. Full mixed pending-edit map semantics, full legacy report field compatibility, and exact hit testing remain bounded or absent. NP4 SDF 171 browsing/preview remains next: the 33 SplitScreen pages are still filtered by the current workspace. NP5 remains the complete regression migration and Windows validation. No further rendering consolidation or HDR research was performed.

## Verification limits

See the accompanying JSON verification report for the actual offline checks. The container lacks the .NET SDK, Windows/WPF and GPU runtime. New managed code and tests were not compiled or executed here. Reference-side binary hashes and shader spans are independently checked, not evidence that the C# test suites or GPU pass.
