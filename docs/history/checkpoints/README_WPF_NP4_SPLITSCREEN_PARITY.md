# NP4 — Native SDF 171 SplitScreen preview

## Scope

Based on NP3B (474 files). The retail PC GUI_SplitScreen package has two SDF 171 (AB) blocks, 33 pages, 5,620 objects and 33 textures. The old WPF workspace hid all 33 pages. This checkpoint makes them available in the existing page explorer and read-only hierarchy and routes preview preparation through a dedicated managed SDF 171 entry point. No C++ renderer change, JavaScript runtime or new general rendering reverse engineering is included.

## Implementation

- `Core/LegacySplitScreenPreview.cs`: explicit AB graph opt-in, read-only authored scenes, stored matrices, mask scheduling and layer composition, and a bounded draw-order fallback. The AB zone gate checks single-bit masks, zone modes, typed 2D matrices/scales and serialized group/list names and member order before accepting the authored schedule. It rejects foreign page references and keeps cycle/depth and vertex-budget protection. On the authenticated package 31 page schedules are usable; Master fails the AB gate and Online has 55 unmatched masks, so both fall back. These are legacy reference findings, not managed execution results.
- `Core/DirectNavigationCompiler.cs`: graph opt-in defaults off. AB opt-in does not construct incoming ownership information and cannot mark words private. All existing compiler call sites still use the AD-only default, and the original SplitScreen hash remains outside the compile allowlist.
- `Core/RenderGeometry.cs` and `Core/RenderScenes.cs`: version-specific bounded preview paths. AB uses stored matrices instead of the AD prepared-transform/relative-position path, excludes AD ordinary stock expansion and original mesh shader candidates, and limits explicit scene samples to the old common numeric channels. No AD activation is enabled. Existing AD bulk regression paths remain unchanged in scope.
- `Editor/ManagedWorkspace.cs` and `ManagedWorkspaceViewport.cs`: display AD and AB page counts; allow selection and object property inspection for AB. AB authoring inspector is explicitly read-only; existing compiler checks remain in force.
- `Editor/ManagedPreview.cs`: separate AB options dialog, with stored or explicitly selected numeric scene/frame, layer and schedule options, fixed-function draw preparation. AB native camera, host activation, dynamic browser projection and recovered shader options are intentionally unavailable. The legacy Master camera path itself produced no camera groups in the regenerated reference; this is not a full native 3D implementation.

## Reference and tests

`evidence/np4-splitscreen-reference.json` records results from the retired JS worker outside the active repository, using authenticated original GUI_SplitScreen(4).fchunk, Fonts.fchunk, loc(2).sp and global(2).fchunk. The three dependencies reproduce the historical Master reference exactly: 4,776 packets and 124,698 vertices. Online yields 9,793 packets and 257,385 vertices with layers enabled. There are 33 stored-page cases and 3 explicit numeric scene samples (SS_01_main_menu, SS_17_main_menu_cooperative and SS_15_menu_options_volume). Across stored-page cases: 17,280 packets, 534,306 vertices (includes repeated background layers across different pages), 277 authored scene identities and 3,313 schedule events. Three blank pages legitimately have no draw packets.

An independent raw-byte Python audit, outside the delivered source tree, reconstructed all 33 schedule records and 277 scene identities from the original SDF blocks, and verified the 36 fixture identity hashes and vertex totals. This is a reference-data validation, not a C# execution test. Packet geometry hashes were produced by the retired worker and are not independently validated by a managed execution here.

`Tests/LegacySplitScreenParityTests.cs` validates all schedule records, scene identities, ownership restrictions and exact packet identity / float32 XYUV / ARGB hashes, with first differing packet reported where applicable. Standard suite runs the strict acceptance gate. To get a report without failing solely on packet mismatch, run the diagnostic variant (metadata and safety checks remain strict):

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\DSFResources" "$PWD" --legacy-splitscreen-diagnostic-only
```

To require exact parity:

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\DSFResources" "$PWD" --legacy-splitscreen-only
```

Resource filenames with upload suffixes or without them are accepted, but SHA-256 must match the fixture. The original files are not redistributed. The Windows build remains `powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1`.

## Limits and next step

No .NET SDK or Windows WPF/D3D9 runtime is available in this environment, so managed compilation, all 36 managed packet comparisons, and GPU results are pending. Full AB packet parity is not certified. The managed renderer may still omit cases where legacy reference geometry and managed assumptions differ, especially text/layout edge cases, fallback zones and animations; the acceptance suite exposes these rather than silently accepting them. SDF 171 package authoring and native 3D rendering are not newly implemented (not necessary for restoring the demonstrated legacy bounded preview). The next stage is NP5: restore outstanding reference regression coverage, run managed and Windows acceptance, and close confirmed parity mismatches before general rendering consolidation. Do not treat source implementation as a passed parity gate.
