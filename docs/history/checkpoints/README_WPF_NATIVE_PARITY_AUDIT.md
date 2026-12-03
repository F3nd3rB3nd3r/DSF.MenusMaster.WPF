# Native functional parity audit — before rendering consolidation

Compared `DSF_MenusMaster_WPF_Managed_GUI_Deferred_Packing_Update.zip` (623 files) against `DSF_MenusMaster_WPF_Native_Only_Update.zip` (456 files). This is a source comparison and reference-side execution, not a successful Windows/.NET build. No rendering, native C++, core compiler, or WPF UI changes are included in this verification update.

## Findings

- The original 55 reference JavaScript modules and 57 JavaScript tests were removed. All 60 Core files, four Native files and 278 pre-existing evidence files are byte-identical across the two baselines. There is no JavaScript execution requirement in the current WPF build.
- Imported all 55 retired reference modules in a separate audit directory; export inventory is in `evidence/native-parity-module-inventory.json`. Function names are an inventory, not proof of semantic parity. The legacy module files are not included in this update.
- The 215-row callback catalog contains two duplicated names (GetDisplayWidth and GetDisplayHeight, GUI and host registrations). `menu_logic195.js` uses a last-row-wins name map. The C# `NativeLogicCatalog.Entries` reproduces all 213 unique name/address/min/max entries of that map. The standalone full catalog viewer, including both registrations and additional metadata, is absent from the current workspace. Full source catalog preserved as `evidence/retired-reference-data/native195-catalog.json`.
- The native journal compiler rejects two or more atoms in the same expression (`ProjectJournalCompiler.cs`, `values.EnumerateObject().Count()==1`) and two edits to one curve (`curves.Add((sdf,page,id))`). Both cases were successfully compiled by the old JavaScript compiler in this audit, using the authenticated retail FrontEnd. See `evidence/native-parity-batch-gaps.json` for exact steps, writes and output SHA-256. These are concrete feature gaps, not just missing UI controls.
- The old page explorer listed SDF 171 and 173. `ManagedWorkspace.Refresh` filters `p.Version==173` and `ManagedPreview.Prepare/Choose` reject non-173. The old archived headless report records the SplitScreen Master preview with 4,776 draws and 124,698 vertices (bounded, not perfect). The 33 SplitScreen pages are parsed by the core but invisible in the current explorer; restoring SDF 171 browsing and its previously supported preview is a parity requirement for a retail PC editor.
- Existing C# core readers and compilers are extensive. Source counterparts alone do not prove numerical, binary, or UI parity.

## Worker operation crosswalk (10 operations)

| Retired operation | Active native counterpart | Assessment |
|---|---|---|
| `discover` | `DependencyDiscovery.Scan`, `ManagedWorkspace.Discover` | implemented, exact behavior needs execution |
| `inventory` | `Package.Open`, `Package.Pages`, `Package.Textures`, `Package.Blocks` | implemented; detailed regression restored in this update |
| `catalog` | `NativeLogicCatalog.Entries`, frozen complete catalog | lookup map verified; full viewer missing |
| `inspect` | `ManagedInspectorWindow`, `ManagedInspector`, logic/navigation/resource readers | partial UI parity, AD only |
| `scene` | `ManagedPreview`, `RenderGeometry`, `RenderScenes`, `RenderTiming`, `RenderCamera`, `RenderDependencies`, `RenderMaterials`, `D3DViewport` | partial: SDF 171 unsupported, numerical parity not executed |
| `actionTrace` | `ManagedActionCatalog`, `ManagedActionInterpreter`, `ManagedActionWindow` | current committed-state tracing exists; queued logic edit projection workflow missing |
| `compile` | `ProjectJournalCompiler`, specialized compilers, `AppendManagedJournal` | partial: demonstrated batch gaps |
| `replay` | `ReplayProjectJournal`, `ManagedWorkspace.Replay` | present; legacy journal compatibility incomplete for multi-atom/same-curve steps |
| `buttonRegistrationProof` | `CompileRegisteredButtonProof` | present; archived byte-hash test, not executed here |
| `buttonProofProject` | `AppendManagedJournal` with first `buttonProof` step | present; journal proof tests, not executed here |

## Detailed inventory regression restored (test-only change)

All seven original files were recovered and checked against the exact SHA-256 in `headless-results.json`. The retired worker's `inventory` operation was executed afresh, outside the active source tree. Frozen JSON includes every page, object, block and texture record, not just totals.

| Package | SDF version | Pages | Objects | Textures |
|---|---:|---:|---:|---:|
| GUI_FilmDirector(2).fchunk | 173 | 37 | 2,777 | 77 |
| GUI_FrontEnd(10).fchunk | 173 | 92 | 4,728 | 81 |
| GUI_Online(3).fchunk | 173 | 74 | 7,514 | 96 |
| GUI_Permanent(3).fchunk | 173 | 34 | 564 | 17 |
| GUI_SinglePlayer(3).fchunk | 173 | 41 | 3,631 | 51 |
| menusmaster(6).sp | 173 | 19 | 1,158 | 10 |
| GUI_SplitScreen(4).fchunk | 171 | 33 | 5,620 | 33 |
| **Total** | | **330** | **25,992** | **365** |

`Tests/LegacyInventoryParityTests.cs` restores every detailed assertion removed from the previous live comparison: page names/identities, object names/classes/identities, parent, private position/scale flags, private matrices and scales, and texture UID/offset/length/width/height. Also checks cardinality per page and package. It runs in the default suite and can be invoked separately. 17,541 private position matrices and 17,541 private scales are represented. Additional fixture fields are preserved but not yet asserted (e.g. flags, UID, mask, non-private transforms, stored text, resource class, native size and FourCC). This deliberately restores the previous test scope rather than claiming new untested assertions.

`Tests/LegacyBatchParityTests.cs` is an opt-in acceptance gate for the two reproduced batch gaps, expected to fail on the current C# implementation. It verifies exact expected compiled output and journal replay. It is not counted as a passing default regression; once both gaps are fixed, include it in the default suite.

Run on Windows from extracted project root, replacing the resource directory with your original PC resources:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1

dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\DSFResources" "$PWD" --legacy-inventory-only

dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\DSFResources" "$PWD" --legacy-batch-gap-only
```

Full C# suite: `dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\DSFResources" "$PWD"` (requires other exact original dependencies used by existing tests). No Node.js required for any of the above. The original source packages themselves are not bundled.

## Legacy UI and workflow gaps

| Capability | Status / exact source |
|---|---|
| Export current rendered GPU PNG | `D3DViewport.SavePng` remains; old `GpuPng_Click` removed, no equivalent in ordinary `ManagedPreview.Show` |
| Export exact referenced DDS | `Package.ReadTexture` remains; `ResourceDds_Click` previously resolved duplicate UID conflicts and exported raw bytes; managed resource inspector has UV/rebind only |
| Follow chosen destination directly | `Follow_Click` existed; no follow/open destination button in managed navigation dialog |
| View full native callback catalog | `Catalog_Click` removed; catalog data preserved, no standalone viewer |
| Select logic string, variable, function reference | `CompileLogicReference` exists and journal dispatches single reference edits; old `Atom_Changed` populated allowed options, new inspector only numeric/comparison and whole-call UI |
| Queue multiple edits, remove/clear individual pending edits, preview before compilation | old `Queue`, `RemovePending_Click`, `Clear_Click`, `Compile_Click`; new inspector commits one transaction and closes; core supports some mixed transactions but not the two demonstrated batch cases |
| Full frame/value/TCB in one transaction | old TCB handler queued them together; new UI has separate Compile keyframe and Compile TCB controls; core supports same-key combined fields |
| Trace queued changes without committing | old `TraceAction_Click` projected pending edits; managed trace is against selected current package |
| Persistent hierarchy tree and embedded viewport | old `MainWindow.xaml` provided tree, canvas and property tabs; new workspace uses separate modal windows and flat object inspector. Restore during parity/workspace integration, not by bringing back JS |
| GPU reset and original shader probe | old `ResetGpu_Click` and `ShaderProbe_Click`; retained GPU primitives and material tests but ordinary preview lacks explicit reset/probe controls |
| Save journal independently / export package separately | old separate actions, new `Save` writes rebuilt package plus sidecar together |
| Dependency/render diagnostics | new preview summaries and omissions plus material diagnostics present; old combined diagnostic export not clearly equivalent |
| Authored Main phase, selection poses, action trace JSON, browser fixtures, undo/redo, layout/align/snap/resize, sprite UV/rebind/clone/delete, stored text, action append, direct/conditional navigation, button proof, individual animation key edits | corresponding managed features exist, scope and exact behavior still need runtime/fixture parity checks |

The legacy renderer was incomplete. Parity means retaining its implemented behavior, not reproducing features it never supported. The SDF 171 preview regression is a specific retained-scope issue; broader shader/HDR rendering work stays frozen until this parity milestone is accepted.

## Removed test coverage

The 57 JS tests and their historical evidence are inventoried in `evidence/native-parity-module-inventory.json`. Many have C# fixture-driven counterparts; some were reference generators or static source contracts, not production features. The detailed inventory comparison has been reinstated, but complete test-for-test equivalence has not been established. The two batch cases are newly reproduced, not the only possible gaps.

## Next parity stages (in order)

1. Fix compiler batch invariants and run both byte-exact acceptance cases. Preserve ownership/conflict checks; do not simply remove safeguards. Test old multi-edit journal replay.
2. Restore the missing non-rendering UI controls (DDS/PNG export, callback viewer, reference choices, navigation follow, journal controls, pending edit queue) and validate the AD workflow.
3. Restore read-only SDF 171 exploration and the bounded old preview profile. Keep this limited to previously working capabilities rather than broad rendering improvements.
4. Review the remaining removed test scripts against managed assertions; freeze missing reference fixtures and implement native tests, then run all suites on Windows.
5. Close the parity milestone only after Windows compilation, test execution and editor-only smoke tests. In-game correctness is still deferred. Then resume rendering consolidation and the remaining roadmap.

## Verification limits

Actual execution: original archive loading, exact original resource SHA-256 checks, legacy module import, complete reference inventories, both legacy compiler batch cases, catalog map comparison, archive and source checks. The C# test code and WPF application were not compiled or executed here: the container has no .NET SDK, Windows SDK or WPF runtime. The batch gate's failure is predicted from explicit C# guards, not observed from an executed C# binary. No core, renderer or editor behavior was changed in this audit update. No numerical project-completion percentage is assigned to functional parity without the corresponding managed test results.
