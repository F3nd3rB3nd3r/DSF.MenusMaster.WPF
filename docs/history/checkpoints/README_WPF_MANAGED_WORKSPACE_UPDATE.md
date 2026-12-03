# Managed workspace and JavaScript dependency reduction

## Scope

This update is based on the Managed Camera Update. It adds a separate, bounded managed WPF workspace and source-level build configuration which excludes the legacy editor and its Node.js worker. The existing full editor remains available and unchanged in its choice of production rendering/compiler backend (except dependency discovery now uses C#). No original game packages are redistributed in this archive.

**Validation boundary:** the .NET SDK, Windows WPF and Direct3D GPU execution are unavailable in the development environment. The C# sources, PowerShell build and managed parity suites have not been executed. All reported passed checks below are executed JavaScript reference, independent Python or static source checks, not managed runtime parity or native game acceptance.

## Build and launch

Normal full editor (requires the original Node.js reference backend):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

Open its separate managed workspace without starting the worker:

```powershell
.\build\app\DSF.MenusMaster.Editor.exe --managed-only
```

Standalone managed-only build (requires .NET 10 SDK, CMake, Visual Studio C++/Windows SDK; does not invoke Node.js):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build-ManagedOnly.ps1
```

Launch `build\app-managed\DSF.MenusMaster.Editor.exe`. This configuration conditionally excludes `MainWindow.xaml`, `MainWindow.xaml.cs`, `ReferenceWorker.cs` and all Reference content. A C# PE ABI checker verifies actual native exports; a separate managed metadata check rejects a published assembly containing the legacy MainWindow/ReferenceWorker types or JavaScript files. The source archive deliberately retains Reference for the full build and reproducing verification evidence. Extract to a fresh directory; the build cleans generated outputs, including `Core/obj`, `Editor/obj`, `Tests/obj` and their `bin` folders.

## Standalone workspace

- Open an AD FCHUNK/SP package and filter pages by name or offset.
- Discover or manually select localization, font and SFX dependencies. Unique required files and authenticated shader pairs are loaded; ambiguous language files and duplicate authenticated shader candidates are not auto-selected.
- Preview stored geometry, authored scenes, masks, layers, bounded camera zones and optional original shaders through the managed preparation path and existing native Direct3D renderer.
- Inspect the normalized authored Main pose, and a selected explicit button animation event (0, 1, 6, 7). The UI exposes independent Main and button phase values in [0,1]. It is not a continuous game clock or callback interpreter.
- Edit privately owned position and scale (optional compatible scene/reset propagation), direct `CbuttonPage` destinations, and create one Settings-donor registered button from the exact clean FrontEnd package. The button dialog defaults to `buttonChapterSelect`, `CHAPTER SELECT`, `ChapterSelect`, X .428 / Y .743.
- Author new bounded managed transactions; keep the original separate from the current preview package. Replay supported existing journals, append additional transactions (up to 12) and save a separate rebuilt binary plus `.project.json`. Replays authenticate the original and every intermediate output hash. Before saving, replay the journal again and compare the resulting bytes. Arbitrary modified source packages and raw binary patches are not allowed. The complete reference editor is still needed for other editing surfaces and unsupported operations.

## Source changes

- `Core/RenderTiming.cs`: independent wrapper, button list/event and authored timing parsing; normalized phase resolution; protected gates, indexed modes, duplicate scenes and data-list collisions; scalar scene activation.
- `Core/SceneActivation.cs`, `Core/RenderGeometry.cs`: optional camera numeric sampling in combined scene requests; default 2D behavior unchanged.
- `Core/DependencyDiscovery.cs`: bounded directory discovery, filename normalization, ambiguity handling and authenticated SFX pairs; replaces the ordinary editor's `discover` worker request too.
- `Core/ManagedJournalAuthoring.cs`: new transaction and journal construction from authenticated original or verified prior journal, no caller-supplied output hashes.
- `Editor/ManagedWorkspace.cs`, `Editor/ManagedAuthoringDialog.cs`, `Editor/ManagedPreview.cs`: independent WPF browser, phase selector and bounded authoring dialogs.
- `Build-ManagedOnly.ps1`, `Editor/DSF.MenusMaster.Editor.csproj`, `Tests/ManagedBuildContract.cs`: independent build and actual publish checks (authored, not executed here).

## Reference verification completed

All 297 original retail AD pages have a supported normalized Main wrapper profile. Independent binary reconstruction matched 301 Main timing nodes, 1,338 authored button records and all 634 supported explicit animation-event decisions (265 action 0, 327 action 1, 17 action 6, 25 action 7). 45 combined poses matched reference requests and activation summaries, including 3,813 2D and 492 3D numerical values. The pose samples exercise Main and action-0 selection; other actions were audited at the metadata/eligibility level. The numerical reconstruction uses previously independently verified track fixtures and a Python envelope evaluator.

Seven discovery reference scenarios passed: unique files, nonrecursive behavior, language ambiguity, same-size invalid shader, duplicate authenticated shader, missing dependency and filename normalization. Static checks passed for the new build conditions, source closure, explicit startup, absence of worker calls from managed runtime sources, separate output path and metadata audit, balanced lexical delimiters, and the two existing ChapterSelect reference output hashes. Existing source preflights still pass: 73 XAML controls, 62 event handlers and 21 required native ABI exports. No compiled ABI or managed publish verification was executed. The full historical regression suite was not rerun.

## Managed parity commands (Windows)

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-timing-only
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-discovery-only
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-authoring-only
```

Authoring tests target six transaction outputs across the Stage225 project, historical two-step registered-button proof, ChapterSelect clone and direct redirect control. Their expected binary hashes are historical/reference evidence; the managed authoring tests have not executed. `Build-ManagedOnly.ps1 -Resources ...` runs the new managed suites and existing managed render, scene, camera, journal, structure and button suites without invoking Node. It requires the complete six original menu resources, the three font/localization assets and both authenticated SFX files.

## Remaining work

The standalone managed-only configuration is a bounded working-source candidate, not a fully validated replacement for the complete WPF editor. Still dependent on JavaScript in the full editor: complete interactive object/resource/logic/animation authoring UI, worker inventory/selection information, dynamic action trace/host fixtures, production export and legacy renderer packet preparation. The standalone workspace does not yet include all of those editing surfaces. Generalized button and arbitrary hierarchy duplication, dynamic resource dispatch, native callbacks and scene transition timing remain incomplete. The optional original shader/compositor path and the disappearing button label are not validated. No changes were made to the user's existing ChapterSelect test FCHUNKs.

Next recommended work: run the managed-only build and parity suites; port the full inspector's remaining read-only catalog/interaction-bounds functions, then migrate the remaining authoring UI to the managed journal API. Implement the bounded action VM/host fixture afterward, retaining native game execution as a separate validation milestone.
