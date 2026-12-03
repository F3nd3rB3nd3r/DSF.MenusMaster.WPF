# DSF Menus Master WPF — build and stage update

This complete source archive supersedes the material update. It targets the retail PC format only. Stage 225 remains the binary oracle. This is not a compiled Windows release.

## Fix for CS0103

The preceding complete material ZIP contained `x:Name="HostFixture"` and `x:Name="OriginalMeshShaders"` in MainWindow.xaml. The reported failure therefore indicates that the generated fields were not present in the user's compilation; a mixed source tree or stale generated markup is consistent with that symptom, but the exact local cause was not inspected. MainWindow now obtains both controls by name after InitializeComponent, rather than referring to those two generated fields. `Tests/source-contract.js` checks required control declarations, name uniqueness and event handler presence. It runs before MSBuild. `Build.ps1` defaults to removing project-local generated `bin` and `obj` folders; `-Incremental` opts out. No original game files are modified.

Extract the full ZIP into a **new directory**, close the previous editor, and use PowerShell in that directory:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

Expected executable: `build/app/DSF.MenusMaster.Editor.exe`. Node.js 22+, CMake and the installed .NET 10 SDK / Visual Studio C++ desktop tools are still required. Do not copy only MainWindow.xaml.cs over an older project. A source contract check is not a substitute for compilation; Linux has no Windows SDK, WPF runtime or .NET SDK, so this exact update has not been compiled here. Your log confirmed the previous native DLL, Core and Parity projects built successfully; the Editor did not.

## New editor functionality (246–250)

- Snap displacement in preview pixels: Off, 1, 4, 8, 16.
- Six viewport alignment controls (left, center X, right, top, center Y, bottom).
- Selected drawable uniform resize corner handle with a bounded ratio and a retained authored pivot. Only supported stored-state drawables with private eligible scale values may be edited. Dragging uses the existing parent-relative coordinate conversion. The tentative outline follows the pointer; actual scene preview updates when the edit is queued. This is not continuous GPU redrawing during a drag.
- Scene/frame slider synchronized to valid authored frame/phase range, with explicit Render action. Static scene propagation and original fixed-size guards remain intact.

The pure manipulation math has C# console acceptance tests; the interaction paths require Windows testing. Existing reference worker dragging and preview regressions were rerun, not the new WPF pointer controls.

## GPU acceptance diagnostics (236–245)

Open the exact retail FrontEnd and select **Run GPU self-test**. It uses a separate 64×64 offscreen D3D9Ex device/target, not the editor viewport. Save the JSON report. It checks all six known framebuffer modes, two stencil samples and depth ordering (9 cases). With exact FrontEnd it also checks four original shader creation operations, original mesh pair setup, and six candidate mesh tint branches (11 additional cases). Each successful draw case compares actual readback RGB to a numeric oracle with a documented tolerance. A failed operation is recorded as a failure, and a failure to create a diagnostic device is surfaced to the user. The shader cases test candidate shader declarations and constants, not equivalence to the entire native game renderer. No GPU tests have been run here.

Also test Main Menu with dependencies (Fonts.fchunk, loc.sp, global.fchunk, optional gui.sp and EBoard.sp), Authored Main end pose, selected button1 and Retail host values enabled. Export GPU PNG with experimental mesh shaders disabled and enabled. Sprite/text/3D original shader integration, complete multipass render-target composition and generalized native state-matched rendering are still open.

## Independent C# compiler migration (231–235, 256–260)

`Core/DirectNavigationCompiler.cs` implements an independent AD relocation reader, per-page input-zone/button-list traversal, fixed-size direct CbuttonPage destination edits, and private base-scale edits. It authenticates original source hashes, checks pointer ownership and same-SDF page identity, and re-parses modified bytes. It intentionally does not implement AB edits, conditional cached ChangePage, arbitrary action compilation, structural transactions, or native game behavior. The C# port is **not enabled in the production editor**, which still uses the verified headless Node worker. The existing base-position C# compiler remains available for parity testing.

The JS reference produced 11 binary oracle outputs (six scale and five direct-page destination cases) across six original AD PC packages. The independent Python verifier reproduced all 11 hashes and confirmed 146 direct-page records. These are JS/Python results, not executed C# parity. Run:

```powershell
dotnet run --project .\Tests\DSF.MenusMaster.Parity.csproj -c Release -- 'D:\DSF_Resources' "$PWD"
```

The resource directory must contain the seven exact audited original PC packages, including the Garage `menusmaster.sp`. Test helpers accept original names or numbered upload names. To build and then execute the parity and headless tests, use `Build.ps1 -Resources 'D:\DSF_Resources'` (full resource fixture required). Compare results to `evidence/fixed-parity-oracle.json` and `evidence/headless-results.json`. Resolve any C# mismatches before switching the editor to the C# exporter. Do not relax ownership guards.

## Button dependency cloning (261–270)

`Reference/src/menu_button_detached_wpf.js` is an authenticated Main Menu payload-specific detached serializer, deliberately not wired to the compiler or editor. It extends the existing command clone into an independent CbuttonPage header, all 16 event records (14 command event records and two animation-list event records), four populated command chains, 14 private initialized words, two private animation descriptors, one auxiliary 0x148 record and proposed replacement arrays (nine slots each). The actual original auxiliary and button array orders differ; the new proof resolves the auxiliary record by button identity and preserves each original ordering.

Actual proof: 2,580 detached bytes, 140 relocations and 24 class registration entries, all new event back-references re-parsed, original source hash unchanged. Three negative cases reject duplicate name, invalid destination and unsupported donor button. Proposed registration words are recorded, not applied. The detached visual target is intentionally null; `button225_select` and `button225_deselect` have no registered scene wrappers. No game FCHUNK containing the detached button was emitted. Remaining work includes the six-object visual hierarchy, independent text/mesh/hit-area references, five authored scenes and their animated tracks, wrapper registration, full structural insertion, editor UI and runtime validation. Do not apply the proposed registration plan manually.

## Executed verification in this checkpoint

| Evidence | Actual result |
|---|---|
| `Tests/source-contract.js` | 42 XAML names, 44 handlers checked; pass |
| Python XML parse | Both XAML files parse |
| `evidence/material-regression-latest.json` | 11/11 headless cases |
| `evidence/renderer-regression-latest.json` | 20/20 headless cases |
| `evidence/compiler-regression-latest.json` | 5/5 headless cases including exact Stage 225 journal replay |
| `evidence/fixed-oracle-independent.json` | 11/11 independent binary reference checks |
| `evidence/button-detached.json` | detached graph pass, three negative cases pass |

No new Windows compilation, C# runtime parity, GPU self-test or in-game test was performed here. The full historical regression suite has not been rerun. The earlier WPF and material reports are retained as history, not current acceptance claims.

## Completion gates

| Stage batch | Current deliverable | Still needed to close |
|---|---|---|
| 226–230 | WPF solution, explicit XAML lookup and clean-build preflight | Successful build/run of this archive |
| 231–235 | C# inventory, additional direct-link reader and parity suite | Run C# parity, migrate remaining resource/action/scene preparation |
| 236–240 | Working earlier D3D9Ex foundation, GPU self-test source | Verify latest Windows build, pixel tests and device recovery |
| 241–245 | Mesh tint correction, original mesh shader candidate, native-state fixture and diagnostics | Original sprite/text/3D shader passes, constants, compositor and state-matched native captures |
| 246–250 | Layout/scene controls, new snapping/alignment/resize/slider source | Windows interaction acceptance, continuous preview and complete animation behavior |
| 251–255 | Existing logic/navigation panels and fixed-size direct links | Windows interaction tests, typed callback semantics and broader action authoring |
| 256–260 | JS compiler retained; independent C# position/scale/direct-link source and oracle | Executed C# byte parity; C# migration of remaining compiler/structural operations |
| 261–270 | Detached Settings button/event/auxiliary proof | Full visual and scene cloning, registration, integrated compiler, tested ninth button |
| 271 | Windows acceptance tests and GPU report mechanism | Real game-load and behavior validation, final release |

This checkpoint advances several unfinished batches but does not close all 46 stages. The priority is to validate the current Windows build and GPU diagnostic first, then use the results to finish native composition and register the custom button safely.
