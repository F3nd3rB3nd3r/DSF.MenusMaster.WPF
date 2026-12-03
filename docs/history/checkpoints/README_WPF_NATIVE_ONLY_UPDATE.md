# Native-only source consolidation

Baseline: DSF_MenusMaster_WPF_Managed_GUI_Deferred_Packing_Update.zip (623 files).

## Completed source migration

- Retired the JS/Node reference worker, the legacy MainWindow XAML/code-behind, and script-based regression generators. No JavaScript, TypeScript, HTML, Node package manifests or Python research scripts remain in the active source tree.
- Direct WPF startup into ManagedWorkspace. No conditional reference-mode project and no copied Reference directory.
- Build.ps1 uses only dotnet, CMake and PowerShell. Build-ManagedOnly.ps1 is now a compatibility wrapper around the same build, with its previous output path. Source and published-file checks reject scripting files and legacy worker types. The existing managed PE export validator remains in use.
- The default C# console suite no longer runs an external process. It consumes previously saved reference results for inventory totals and compilers, uses the managed registered-button compiler and compares its result with the historical output hash, and runs all managed test groups. Individual suite switches remain available. Full live per-object/texture JS inventory comparison was retired; existing independent managed render/scene/dependency fixtures provide substantial but not identical coverage. The historical generators can be recovered from the original checkpoint, not from this source tree.
- All previous Core and Native implementation files are unchanged. Existing JSON, text, logs and binary fixtures in evidence/ are preserved. Three reference data catalogs and the extracted callback catalog are retained as data. The old optional Python research scripts remain available in the previous checkpoint and are not required here.

## First rendering-consolidation increment

The workspace has a shared recovered-shader preference, enabled initially, wired into ordinary page preview, dynamic browser, ChapterSelect, MissionBrowser, visual move/candidate, and rotation/anchor preview. The regular preview dialog inherits the preference and allows explicit sprite and mesh overrides. The existing authenticated shader readers and D3D9Ex candidate dispatch/fixed-function fallback remain unchanged. The missing-sprite diagnostic now checks for sprite effects specifically rather than counting loaded mesh shaders. The preference can be unchecked if a GPU or a menu profile produces a regression. This is a viewport wiring increment, not a reconstruction of the deferred GUI state table in the renderer; HDR, deferred packing, stencil and material-specific parity are still pending.

## Verification scope

See evidence/native-only-source-verification.json. Static checks and compilation of the five portable C++ test harnesses were performed. The Linux environment does not provide the .NET 10 SDK, PowerShell, Windows SDK or WPF/D3D9Ex runtime; full C# compilation, native Windows DLL linking, running regression suites with the authenticated game resources, and Windows GPU/in-game validation remain unperformed. The former legacy window is not guaranteed to have complete feature parity with the managed workspace. Extract to a clean directory and run Build.ps1 before treating this source migration as a runtime-tested release.

## Remaining milestone order

1. Rendering consolidation: integrate recovered material/state profiles only when supported by draw evidence; compare actual viewport output and fallback paths. Avoid additional unrelated HDR/cache investigations.
2. Generalized structural compiler: object/hierarchy duplication, relocation/reference ownership, independent buttons and page authoring.
3. Unified WPF workspace: persistent viewport, hierarchy, properties, resource browser, logic editor and timeline.
4. Generalized logic authoring: events, expressions, native callbacks and navigation.
5. Animation workspace: continuous playback, selection and multi-key editing.
6. Editor completion and validation: load/edit/preview/export workflows, regression suite and later in-game acceptance.
