# DSF MenusMaster WPF v0.37.0 — Populated-page copying and text registration

## Scope
This update extends `copyToPage` from one root in an empty page to repeated root-hierarchy copies into independently verified populated destinations within the same SDF 173 block/menu. It supports CObjectSprite, CObjectMesh2D, CObjectEmpty2D and CObjectText. Private object, hierarchy, reset, text-state and supported constant animation allocations are copied; registered resources (including text and fonts) remain shared unless separately forked. It is not a general page merge, page move or cross-SDF transfer.

## Implementation
- `Core/CrossPageDestination.cs`: destination inventory and strict registration planner, including root, sorted name/UID indexes, M/D render groups and indexes, one Main scene, saved-state records, text registration and ownership checks. Existing destination objects plus the new hierarchy are capped at 4,096 (defensive compiler bound, not an engine limit).
- `Core/CrossPageCopyCompiler.cs`: append to verified existing root/render/scene/saved-state chains instead of replacing their contents; rebuild name/UID/render indexes and the text registry; preserve existing order, resource identities and original object inventory. Reject collisions and unsupported profiles. Verify rebuilt destination and copied hierarchy.
- `Core/GroupDuplicationCompiler.cs`, `Core/SpriteStructureCompiler.cs`: cross-page-only terminal-chain and singleton index handling enables generated hierarchies to be subsequent copy sources. Existing same-page behavior remains guarded.
- `Core/PageStructureCompiler.cs`: recover the exact final 32-byte index allocation of an earlier generated shell when the subsequent retired menu page array creates an apparent oversized allocation. Accept only the known final role, correct old array size, exact current page-array prefix through the shell, and absence of relocations in the gap. Observed example: 348 bytes (87 old page entries). This is not a general tolerance for unknown allocation gaps.
- `Editor/ManagedAuthoringDialog.cs`, `Editor/ManagedWorkspace.cs`: **Copy root to page** now offers eligible destinations, shows existing object and text counts, and checks source-specific compatibility before submission.
- `Tests/PopulatedPageCopyTests.cs`: new managed acceptance group checks destination inventory, sequential and atomic reference hashes, source preservation, replay and duplicate-name rollback. The suite now contains 86 groups. These tests are written but not executed here.

## Independent verification
Original resource audit: 297 pages in 12 SDF blocks, 33 eligible original destinations (11 empty, 22 populated). A separate completed source audit identified 760 text-bearing roots under the bounded source profile with a matching destination. This is eligibility/planner evidence, not 760 fully rebuilt examples. An attempted wider all-root scan exceeded the available execution limit and is not included in the counts.

Six independent binary reference workflows, 21 operations: 3 blank pages, 18 copies (14 into populated destinations), 92 copied objects (60 text, 16 sprite, 10 mesh, 6 Empty2D), 174 constant tracks, 87 new scene registrations, 184 new render registrations and 2,299 private object/reset allocations. Three copies use previously generated hierarchies as sources. The largest destination reached 58 objects. Independent verification checks original payload writes against the intended mutation set, unaffected CHNK bodies, reference/class tables, destination registrations and constant-value independence. All 17 prior v0.36.0 standalone page/copy reference hashes reproduced exactly (11 blank, 6 copy); prior combined sequence hashes were not rerun.

| Workflow | Operations | Result |
|---|---:|---|
| Three generated shells and repeated copies | 9 | Passed independent reconstruction |
| Online original populated overlay | 3 | Passed independent reconstruction |
| FrontEnd second SDF, text hierarchy | 2 | Passed independent reconstruction |
| Permanent empty then mixed/text copies | 3 | Passed independent reconstruction |
| SinglePlayer populated legend | 2 | Passed independent reconstruction |
| FilmDirector populated viewer | 2 | Passed independent reconstruction |

Evidence: `evidence/v0.37.0-destination-eligibility.json`, `evidence/v0.37.0-populated-page-sequence-reference.json`, `evidence/v0.37.0-verification.json`. The atomic three-page example is [v0.37.0-three-pages-copy.json](../examples/v0.37.0-three-pages-copy.json).

## Usage
Extract into a new directory. Build with Windows x64, .NET 10 SDK/Desktop Runtime, Visual Studio C++ desktop workload and CMake:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

Focused acceptance with authenticated original resources:

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --structural-populated-page-copy-only
```

Create a blank page (optional), choose an eligible root on another page within the same SDF, select **Copy root to page**, give the root a unique name, and repeat or queue operations atomically. Use explicit `forkResource` if a copied text resource must be independently edited. Existing supported navigation buttons can be retargeted to generated pages.

## Limitations and next work
The populated destination profile is restricted to a supported Main scene, no keyed animator registry or buttons, known object classes and registration layouts. Cross-page copying of keyed tracks, button/input logic, arbitrary scenes, unknown object classes and cross-SDF resources is rejected. No source deletion/move is implemented. Newly created blank pages do not yet have a same-page button donor for button creation. .NET SDK, Windows, D3D9Ex and game execution are unavailable in this environment; C# compilation, managed test execution and runtime behavior are not certified. Native ABI remains 0x0002000C. The next priority is keyed cross-page animation transfer with independent scene/animator registration, followed by input and button authoring for newly generated pages.
