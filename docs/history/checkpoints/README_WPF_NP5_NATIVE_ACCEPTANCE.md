# NP5 — Native regression restoration and acceptance harness

## Scope and implementation

This update continues from NP4 (478 files). No editor or C++ renderer files were changed; the only Core change is a read-only full AD sprite-resource catalog API. JavaScript and Python remain absent from the active repository. The retired worker was executed **outside** this tree to regenerate frozen reference fixtures; neither the application nor the native acceptance suite invokes it.

1. `LegacyInventoryParityTests.cs` now checks all fields recorded by the old worker inventory: 14 SDF blocks, 330 page identities/version/layer names, 25,992 object identities/hierarchy/flags/UIDs/masks/stored transforms/native sizes/text/resource identities and 365 DDS headers (including FourCC). The previous private-position and scale ownership assertions remain.
2. `ReadAllSpriteResources` in `Core/SpriteResourceCompiler.cs` returns the complete AD block catalog without changing the existing page-scoped UI or the write eligibility checks. `LegacyResourceParityTests.cs` checks all 622 resources, 7,373 consumer relationships, aliases, texture IDs, UV coordinates, write eligibility and representative page-scoped filtering across the six original AD packages.
3. `LegacyEditedPreviewTests.cs` compares the actual compiled bytes and common draw fields before and after the two original resource UV edits and three sprite-rebinding edits. It checks ordered packet identities, float32 XY/Z/RHW, UV and ARGB hashes, unchanged geometry, and the precise set of changed common-field packets. Shader descriptor and bounds metadata are not fully included, and these are prepared-packet tests, not GPU framebuffer tests.
4. `NativeAcceptanceRun.cs` and `Tests/Program.cs` expose 54 independently reported groups. The default complete suite now continues after an individual test group throws and exits nonzero if any group fails. Optional `--acceptance-report <json-path>` saves structured failures with exception details and durations; `Build.ps1 -Resources ...` writes `build/np5-acceptance.json` automatically. The source contract and exact resource preflight are included in the full run. All previous targeted suite switches remain available. No diagnostic-only run is counted as a strict acceptance pass.
5. `evidence/np5-required-resources.json` records thirteen authenticated retail inputs (seven menu packages and six dependencies). The SfxSprite filename is consistently `(5)` or the canonical game filename; the previous optional `(3)` probe could silently skip a supplied `(5)` file. The complete suite requires the exact source hashes. The game files are **not** bundled.
6. `evidence/np5-test-crosswalk.json` maps all 57 retired JS test scripts, with the old file hash, current native test counterpart and remaining scope. It is a source crosswalk, not executed coverage certification.

## Reference results

| Package | Resources | Texture-backed | Writable | Shared | Consumers |
|---|---:|---:|---:|---:|---:|
| FrontEnd | 114 | 89 | 86 | 78 | 1905 |
| Online | 225 | 220 | 214 | 123 | 2561 |
| SinglePlayer | 94 | 91 | 89 | 63 | 1215 |
| FilmDirector | 134 | 131 | 128 | 85 | 1100 |
| Permanent | 14 | 9 | 9 | 5 | 94 |
| MenusMaster | 41 | 30 | 30 | 38 | 498 |
| Total | 622 | 570 | 556 | 392 | 7373 |

All six totals match the historical `resource-inventory.json`. The raw binary verification reconstructed resource aliases, UVs, ownership/writability, texture references and consumer relationships directly from the 12 SDF blocks. 1,908 consumers are 3D sprite objects.

| Edit | Page | Draws / vertices (both before and after) | Changed common-field packets | Changed legacy full packets |
|---|---|---|---:|---:|
| UV | Main Menu | 163 / 1842 | 1 | 18 |
| UV | ChallengeBrowser | 891 / 6789 | 20 | 31 |
| Rebind | AchievementsTrophies | 216 / 1737 | 1 | 11 |
| Rebind | leaderboards_selected | 538 / 6063 | 1 | 1 |
| Rebind | PauseMenu | 125 / 1833 | 1 | 1 |

The full legacy packet counts also include shader-descriptor differences, so the common-field counts are intentionally not substituted for the full counts. All five compiled output hashes were independently reconstructed by applying the raw UV or resource-pointer edits to the exact original bytes. Geometry hashes are reference-worker outputs; no managed execution has yet compared them.

The recovered SfxSprite(5).fchunk has the expected SHA-256 `1688e2c7865f7f5a399970b12340723413eea8fa51ea1f4a0249bb414265c651`. The recovered retail gui(4).sp hash is `aadb62925387307af7e2bc5091d5e583823e553c23d4e71c5dd6bb71936da11f`. All 42 original shader spans (38 unique effect-stage identities) in FrontEnd, SfxSprite and SfxMisc have verified bytecode hashes and token boundaries.

## Retired-test crosswalk status

- 39 scripts have directly mapped fixture or assertion checks. This includes the new resource and edited-preview tests; not every descriptor or assertion in the retired scripts is reproduced.
- 14 scripts have partially mapped coverage. The detailed crosswalk identifies the remaining old smoke sequences, negative matrices, button preview/hit-area checks, SFX unchanged-packet checks, trace/report formats and shader-descriptor coverage. Some are redundant with stricter newer tests but are not claimed equivalent here.
- 2 are build-time source/PE checks, and 2 were superseded intermediate detached-graph/trace instrumentation helpers rather than application runtime features.

This is not 57 passing tests. The classifications only describe source-level mapping.

## Windows acceptance — recommended next step

Extract into a new directory; use the exact original files in a separate resource directory. Either the upload-style filenames from `evidence/np5-required-resources.json` or their unsuffixed canonical names are accepted. Requires .NET 10 SDK, Visual Studio desktop C++ workload, Windows SDK and CMake. No Node.js, npm or Python needed.

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- 'E:\DSFResources' "$PWD" --resource-preflight-only

powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1 -Resources 'E:\DSFResources'
```

The build checks source, C++ PE ABI exports, application publishing, then runs the full managed suite. Upload `build/np5-acceptance.json` and the PowerShell console output. If compilation fails before tests begin, the report will not be generated; the console errors are then the useful evidence. You may instead run the managed suite directly without building the C++ DLL or WPF application:

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- 'E:\DSFResources' "$PWD" --acceptance-report "$PWD\np5-acceptance.json"
```

Targeted commands: replace `--acceptance-report ...` with `--legacy-inventory-only`, `--legacy-resource-only`, `--legacy-edited-preview-only`, `--legacy-batch-only`, `--managed-pending-only`, `--managed-workspace-parity-only`, or `--legacy-splitscreen-only`.

After compilation and strict offline tests, smoke-test in the editor without launching the game:

- Open original FrontEnd; confirm page hierarchy, viewport and property selection. Change a position in draft mode and confirm the preview changes without modifying the original. Commit, undo/redo, export journal, reload and replay it; export rebuilt package separately.
- Open a logic expression with compatible reference options; stage multiple atoms and multiple animation keys, inspect pending edits and export/restore a draft. Verify invalid combinations are rejected.
- Test navigation following, native callback catalog, DDS export, GPU PNG export, shader creation probe and reset.
- Open SplitScreen; confirm all 33 pages appear, preview at least Master and Online (fallback) plus SS_01_main_menu (authored schedule), select numeric scene/frame, inspect objects and verify authoring remains protected.
- Capture console/errors, any unexpected preview output, and exact file names/hashes. Do not equate application launch or the ability to render a page with full functional parity.

## Verification limits and next development

Actual executed work: legacy reference generation, historical count comparisons, raw SDF and output SHA checks, shader bytecode checks, static source/ABI declaration and archive checks. No managed C# tests, WPF build, GPU validation, or in-game tests were executed in this Linux environment because the required SDK/runtime are unavailable. The test corpus has grown; genuine C# mismatches may still exist. Continue NP5 by resolving observed managed failures and remaining partial coverage before returning to rendering consolidation. Do not inflate the overall project progress estimate solely because more test code exists.
