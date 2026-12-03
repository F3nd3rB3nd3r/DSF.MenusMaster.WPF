# v0.89.0-ui.1 — cumulative UI branch integration

Common ancestor: exact v0.76.4 archive (`d5e50f9bb236586e5a8fc139446be1feeba81ccd0101beadb5e8a8d9fbe71ccb`). Last tested checkpoint: v0.88.2-ui.1, main menu labels visible; oversized top-level headers remain.

## Merge scope
- 11 existing Editor files changed, 10 added, none removed. All 904 original non-Editor files hash-identical, including Core, Native, Tests, evidence, tools and build scripts.
- The cumulative Editor patch contains only those 21 files. It was applied and hash-checked against the exact ancestor. No newer main-branch snapshot was supplied; conflict-free integration into a diverged main branch is NOT established.
- Prefer a three-way merge from v0.76.4. Do not copy the full UI repository on top of a newer main branch: that would overwrite upstream changes. Use `git apply --check` first, or `git apply --3way` in a clean integration branch with ancestor blobs available. If conflicting, merge manually. Do not take the UI project version over a newer main version by default.

## Modified ancestor files / likely conflict areas
- `Editor/App.xaml`
- `Editor/App.xaml.cs`
- `Editor/D3DViewport.cs`
- `Editor/DSF.MenusMaster.Editor.csproj`
- `Editor/ManagedVisualMove.cs`
- `Editor/ManagedWorkspace.cs`
- `Editor/ManagedWorkspaceViewport.cs`
- `Editor/WorkspaceAnimationPane.cs`
- `Editor/WorkspaceLogicPane.cs`
- `Editor/WorkspacePropertyPane.cs`
- `Editor/WorkspaceVisualToolboxDialog.cs`

High-risk reconciliation: ManagedWorkspace.cs (journal append, Run, revision refresh, async scheduler); ManagedWorkspaceViewport.cs (frame identity, eligibility, D3D lifecycle); D3DViewport.cs (ABI and shader/texture ownership); WorkspaceAnimationPane.cs (timebase, scene/channel identity, scheduler); WorkspaceLogicPane.cs and WorkspacePropertyPane.cs (compiler eligibility); ManagedVisualMove.cs (record shape). Keep both the newer main-branch authoring paths and UI safety checks. App.xaml/App.xaml.cs/theme/project metadata need ordinary integration.

## Added Editor files
- `Editor/WorkspaceBottomDock.cs`
- `Editor/WorkspaceDdsThumbnail.cs`
- `Editor/WorkspaceDopeSheet.cs`
- `Editor/WorkspaceEditProfile.cs`
- `Editor/WorkspacePreferences.cs`
- `Editor/WorkspaceResourceBrowser.cs`
- `Editor/WorkspaceSingleLine.cs`
- `Editor/WorkspaceTheme.cs`
- `Editor/WorkspaceTransformGizmo.cs`
- `Editor/WorkspaceViewportCamera.cs`

## Main-branch research and performance handoff
1. Journal replay: `Core/ManagedJournalAuthoring.cs` calls `ReplayProjectJournal(priorJournal)` and parses the result before appending. `Core/ProjectJournalCompiler.cs` enforces 1–12 steps; append enforces <12 prior transactions. Do not simply raise the cap or skip verification. Use compiler-owned immutable/trusted revision state, bound to original SHA, dependency identities and exact prior journal; validate each new transaction, compare against independent full replay on export/import and test byte/metadata equivalence, rejection, undo/redo, and history branching. Profile separate replay and new-compile times. Preserve existing journal schemas where possible.
2. Windows edit samples: v0.87.2 fourth edit 4,787 ms total / 4,207 ms append; v0.87.3 fourth edit 5,000 ms total / 4,271 ms append; latter also 248 ms parse, 193 ms hierarchy, 225 ms timeline reload, 58 ms timeline preview refresh (nested stages may overlap). Journal share 85–88%; actual incremental speedup unknown.
3. Native animation timebase is not authenticated. Current 30 authored frame units/s is a configurable assumption; playback speed and presentation cap are separate. Recover runtime time conversion before claiming original-speed parity.
4. Protected scale/animation tracks, constrained objects, full conditional graph authoring, arbitrary resource binding and original rendering parity remain limited. Do not bypass the compiler. Stored-only scale fallback can be overwritten by authored animation. AD/SDF 173 primary; AB/SDF 171 and SplitScreen remain deferred. Exported menus should run with stock Driver.exe and no ASI; this branch does not validate game runtime compatibility.
5. UI benchmarks: 23.9 FPS at v0.87.3 and 23.6 FPS at v0.88.1, 1,793 rendered frames with one device creation, zero releases/clears. These are user observations, not guaranteed rates. Check cold/warm framebuffer equivalence and device loss; no hardware GPU timestamps.

## Final release gate
Windows build and focused acceptance remain mandatory. No source audit constitutes Windows execution. Do not declare the entire editor v1.0 or fully runtime-compatible on this evidence.
