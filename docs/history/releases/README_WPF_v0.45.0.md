# DSF MenusMaster WPF v0.45.0 — Maturity audit and managed validation

Baseline: v0.44.0. Retail PC only. This is a validation infrastructure and audit checkpoint, not a feature-completion or runtime certification release. The editor, Core compilers, native renderer and ABI are unchanged.

## What changed

- `Validate-Managed.ps1`: builds Core and Tests independently of WPF, CMake and Direct3D. A unique run directory stores a stage manifest, build output and acceptance output. Missing SDK and failed builds are explicit, not disguised as failed binary tests. Runs on Windows PowerShell or PowerShell 7 with .NET 10 SDK. The script has not been executed in this environment.
- `Tests/NativeAcceptanceRun.cs`: registers group actions before running them, supports exact selection and discovery, and writes a schema-2 JSON checkpoint before and after each group using a same-directory temporary file and replacement. `running`, `notRun`, `notSelected`, `passed` and `failed` are distinct. A selected successful subset is not a full pass. Exceptions inside a group do not hide later groups. A process kill can leave the last snapshot incomplete; there is no automatic resume or certification across runs.
- `Tests/Program.cs`: new `--acceptance-list`, repeated `--acceptance-group <exact name>` and optional `--acceptance-report <path>` aggregate options. Existing focused filters and full-suite syntax remain accepted. The catalog contains 94 unique groups (93 baseline plus one runner test).
- `Tests/AcceptanceRunnerTests.cs`: synthetic listing, bad selections, failure continuation, in-flight checkpoint, subset reporting and full-pass tests. Implemented, not executed.
- `evidence/v0.45.0-coverage-audit.json`: audited counts and exact group names. Combines previously recorded independent evidence, freshly checks all resource SHA-256 digests, and statically checks native import/export names. It is not a fresh execution of every historical reconstruction.

## Audit: what is and is not established

The archived native-parity inventory is a frozen output of the retired reference parser, with source hashes authenticated by the current resource check. The class counts, prior eligibility datasets and native catalog are evidence of known layouts and planner scopes, not C# runtime results.

| Measure | Numerator / denominator | Meaning |
|---|---:|---|
| Authenticated original resources | 13/13 | Fresh byte-length and SHA-256 checks |
| SDF 173 original pages | 297 | 12 SDF blocks, 6 packages |
| SDF 173 objects | 20,372 | Frozen original inventory |
| Four supported structural classes | 17,541/20,372 (86.1%) | Class-level ceiling only; individual operations have additional guards |
| Other SDF 173 classes | 2,831 | Includes 1,908 Sprite3D and 328 Text3D instances |
| SDF 171 SplitScreen | 33 pages, 5,620 objects | Read-only preview; no structural editing |
| v0.33 mixed subtree planner | 1,065/1,433 (74.3%) | Historical scoped candidates, not current exhaustive eligibility |
| v0.38 cross-page destinations | 40/297 (13.5%) | Historical eligible original destination profiles |
| v0.39 first-input targets | 74/297 (24.9%) | Empty compatible input zones, not all initialized-page support |
| Both destination profiles | 39/297 (13.1%) | Exact file/SDF/page join of the above datasets; not a combined authoring pass |
| Navigation donors | 47/146 (32.2%) | Historical navigation-only donor planner |
| Direct links resolved | 88/146 (60.3%) | Unique exact name in the same SDF, unresolved not necessarily invalid |
| Legacy relevant JS workflows mapped | 51/53 | Source-level mapping only; 2 partial; 2 build and 2 superseded outside denominator |
| Managed acceptance groups | 94 | Registered; zero executed in this environment |
| Native P/Invoke names | 31 | All declared in native source; no built PE or ABI execution verified |

SDF 173 class distribution: Empty2D 1,758; Sprite 5,480; Mesh2D 5,527; Text 4,776; Sprite3D 1,908; Text3D 328; Empty3D 242; Zone3D 173; Cursor 163; Camera 13; Object3D 4. Private position and scale flags in the frozen inventory cover 17,541 objects; these flags do not prove a specific operation is safe.

Animation inventory: 63,094 tracks (46,575 float animators; 481 integer animators; 178 string animators; 13,270 constant floats; 883 constant integers; 1,707 constant strings). Float animator and supported constant duplication profiles exist; this is not a measure of editable curves. Timeline authoring is limited to verified private float curves and bounded interior insertion/removal. Scene creation and channel creation are still missing. Cross-page copies are single-Main-scene and timing-compatible. Integer/string editing and multiple-scene transfers are open.

Logic inventory: 1,338 buttons, 1,017 bound visuals, 18,732 command events, 3,409 initialized event headers and 9,732 command items. The persistent Logic pane supports existing literal donors, direct navigation and observed callbacks; it does not author arbitrary expression trees, local variable declarations, conditionals, input hit areas or native behavior. Non-navigation button classes, bound-subtree transfer and safe removal remain significant gaps.

## Goal-by-goal maturity (source implementation, not pass rate)

| Original objective | Implementation assessment | Remaining release-critical work |
|---|---|---|
| Open/parse existing retail PC packages | Broad inventory and resource parser; SDF 171 restricted | Run complete managed inventory/packet acceptance; reject malformed inputs reliably |
| Accurate visual reproduction | Four consolidated profiles; original shader/material and camera/stencil evidence | Real matched game frame comparisons, missing texture/shader diagnosis and GPU checks |
| Explore pages/objects/hierarchies/resources | Persistent browser and inspectors | Coverage for unsupported types, ambiguity and nondrawn taxonomy |
| Visual position, dimensions, rotation, colors | Position/scale/rotation/anchor, resize, batch arrangement; other fields bounded | Persistent size/color/visibility tools, stable world-space transforms and verified previews |
| Create/duplicate/delete/reparent objects | Four-class donor-based operations, recursive hierarchy edits | Independent object creation, broader registries, last-object removal and bound-visual handling |
| Independent registered buttons | Navigation-only same-SDF donor-based creation | Hit areas, selection/focus, callbacks, ordinary controls and in-game activation |
| Edit/create logic and native callbacks | Observed catalog, fixed expression edits and literal event commands | Typed general expression/action authoring and reference resolution, branch/state semantics |
| Connect navigation or game functionality | Same-SDF direct links and bounded commands | Cross-SDF resolution, genuine Story/other native function validation |
| Edit/create animations, scenes, channels | Persistent timeline and private float edits, copies | Scene/channel creation, non-float channels, multi-scene transfers, playback |
| Create pages and transfer objects | Blank shells, repeated same-SDF bounded root copies | Multiple scene profiles, populated page clone, destructive transfer, cross-SDF remapping |
| Rebuild original game-compatible FCHUNKs | Authenticated journal and independent binary references | Actual C# execution, WPF author/export/reopen and game load/navigation tests |

The previous 76% project implementation and approximately 80% visual estimates were subjective. Do not replace them with a higher percentage merely because more code exists. The measurable percentages above have different denominators and must not be averaged into a completion number.

## Validation gates and development order

1. **Managed compilation and full acceptance** — run Core/Tests first; resolve compile errors, then classify failed suites by compiler/parser vs reference drift. Do not weaken exact hashes to make tests pass. A complete schema-2 aggregate report with 94 passes is the managed exit gate for this version; a selected run or listing does not satisfy it.
2. **Windows native and WPF build** — `Build.ps1` without resources is sufficient after the managed run to build the native DLL, publish the editor and check PE exports/published types. Collect build logs, OS/SDK/runtime and GPU details. Launch editor; validate open, select, transform preview, queue/undo/redo, export/reopen.
3. **Game-compatible authoring** — independently test small modifications using backups of original retail packages, no ASI required by the exported assets. Use minimal navigation retarget, isolated layout, registered navigation button, then generated page workflow. Test keyboard/mouse/controller hit area, focus and activation. Record build, resource/output hashes and actual menu routes; no automatic game file replacement by this repository.
4. **Visual correctness** — run GPU material tests and matched original-game comparisons. Existing profile-vs-profile comparisons measure editor differences, not game fidelity. Follow RC5 notes for candidate page/pose cases. Fix demonstrated discrepancies instead of restarting speculative shader research.
5. **Remaining editor implementation** — prioritize real button functionality and logic/animation creation, then expand cross-page/cross-SDF coverage and additional object types as required by practical workflows. Keep unsupported layouts explicitly rejected.

Suggested future milestones (adjust after real results): v0.45.x compile/acceptance fixes; v0.46.x Windows and minimal game round trip; v0.47.x typed callback/action and hit-area authoring; v0.48.x scene/channel creation; subsequent versions cross-page/SDF ownership expansion, visual defect fixes and release hardening. Do not advance version numbers solely for tests that cannot run. A complete validated v1.0.0 still needs explicit feature scope and successful runtime gates.

## Run commands

Full portable managed validation, from a clean extracted directory:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -Resources 'E:\DSF Resources'
```

List groups (SDK required, resources not required):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -List
```

Run a specific group, after the initial full compile attempt:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -Resources 'E:\DSF Resources' -Group 'Acceptance runner reporting'
```

Direct CLI (repeat `--acceptance-group` for multiple exact names):

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- 'E:\DSF Resources' . --acceptance-group 'Required original resources' --acceptance-group 'Aggregate package inventory' --acceptance-report 'build/selected.json'
```

Report status: `complete` means the selected run reached its end; `fullPass` means all registered aggregate groups passed in that run. Existing `--acceptance-report` syntax still runs the entire catalog when no filters are given. `Validate-Managed.ps1` records build failure even when no acceptance report is possible. The regular full Windows build command is unchanged:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

## Windows smoke evidence checklist

| Test | Expected evidence |
|---|---|
| Open six AD packages and AB SplitScreen | Selected pages, accurate inventory, SDF 171 read-only warning |
| Stored pose and animated scene | PNG, workspace diagnostics JSON, exact page/scene/frame and dependency list |
| Transform preview and apply, undo/redo | Before/after PNG, journal, reloaded exported hash |
| Timeline and logic pane | Selected object/track or button retained, actual preview and export results |
| Register navigation button and generated page | Output hash, exact source and destination; in-game navigation and input evidence |
| GPU material self-test | Export `managed-gpu-material-tests.json` using the existing GPU material tests command |
| Matched game comparisons | Equivalent resolution, page/scene/frame/host state, game PNG and editor PNG; record actual shader coverage |

If a step fails, retain the first error, full build/test log, stage manifest and acceptance snapshot. Never infer that a later test was run when an earlier build prevented execution.

## Verification in this environment

The working environment has CMake but no .NET SDK, PowerShell, Windows desktop or Direct3D runtime. All 13 original resources were newly hashed against the existing manifest. Source/ZIP and catalog checks are static; the new C# acceptance runner and PowerShell wrapper have not been executed. No editor binary compiler, WPF editor source or native renderer modification was made. No original game packages are redistributed. See `evidence/v0.45.0-verification.json` for the precise checks.
