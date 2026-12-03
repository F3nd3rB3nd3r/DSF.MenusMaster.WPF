# DSF MenusMaster WPF v0.32.0 — Recursive same-page subtree duplication

**Status: source implementation complete for the bounded profile; independent original-binary reference reconstruction passed; managed compilation/execution and retail game validation pending.**

Baseline: `DSF_MenusMaster_WPF_v0.31.0.zip`. This release retains its journal format (`cloneGroup`), C# WPF/.NET 10 architecture and native D3D9Ex ABI `0x0002000C`. No ASI or script runtime is introduced.

## Implementation

- Replace the flat root-group planner with bounded preorder DFS over authenticated hierarchy pairs. Preserve exact sibling order, validate all internal parent links and reject cycles, external hierarchy links and unsupported classes.
- The selected object must be a nonempty `CObjectEmpty2D`; descendants may be `CObjectEmpty2D` (including empty leaves) or `CObjectSprite` (including sprites that themselves own children). Bounds: 128 objects, 32 children per cloned node, maximum relative depth 8 (root depth zero), 1 MiB append budget. Depth three is the deepest independently rebuilt original fixture; the larger limits are defensive implementation bounds, not tested capacities.
- A page-root clone is inserted into the page root list. A child group is inserted immediately after the source group, retaining its original parent and former next sibling. The source group receives a new next-sibling pointer; its parent's ordered child chain gains exactly one root. Descendant parent, child and sibling references are remapped to the new allocations. The original source subtree and unrelated hierarchy chains remain intact.
- All known private object, name, matrix, size, saved-state and reset allocations are rebuilt. Scene, render, saved-state, name and UID indexes are maintained with the existing ownership safeguards. Sprite resources remain shared. Descendant local transforms and authored animation values are preserved. Root position edits are still base/reset changes that may be overridden by animation.
- Permit the observed `CObjectEmpty2D` flag profile `0x24005` in addition to `0x4005`, without altering the flag or inferring its runtime meaning. Permit absence of authored scene membership only for the observed `0x20005`/`0x24005` object profiles after checking all incoming references and the remaining registration profiles. Do not generate any new scene memberships for these members.
- Extend the float envelope clone profile from 2–128 to 1–128 keys. For a singleton, both envelope head and tail point to the sole key; its previous and next links are zero. Existing ownership checks verify both incoming links and independent allocation. This is duplication support, not a new general single-key animation authoring feature.
- The WPF inspector exposes `Duplicate subtree` for both page-root and child Empty2D groups and shows the planned object count, maximum depth, insertion context and animation counts. No new journal opcode is needed.

## Independent verification

The existing Python research environment was used only externally to the active repository. Original authenticated retail PC SDF 173 packages were inspected. The independent reference implementation rebuilds the same serialized allocation shapes using a separate binary writer, reparses the result and compares identities, local hierarchy edges, original and cloned sibling order, scene membership (including absence), original words outside explicit writes, relocation/class sets, registration chains, copied animation scalars, key ownership and clone-only mutation proofs. Second-generation references rebuild from the first output. These are expected results for the C# acceptance suite, not evidence that the C# implementation ran.

| Package / group | Insertion | Depth | Objects | Constant tracks | Float tracks | Keys |
|---|---|---:|---:|---:|---:|---:|
| Online / null_multi_glowblast | Page root | 2 | 16 | 6 | 64 | 266 |
| FilmDirector / null_ability_tutorial_flare | Same parent, terminal sibling | 2 | 24 | 0 | 145 | 635 |
| Online / null_leaderboard_glowblast_05 (2) | Same parent, existing successor | 2 | 11 | 4 | 108 | 452 |
| FrontEnd / King_Null | Same parent, existing successor | 1 | 3 | 0 | 0 | 0 |
| FilmDirector / prompt_primary_multi_Blue | Same parent, existing successor | 1 | 12 | 0 | 132 | 600 |
| Online / null_ability_tutorial_flare | Same parent, terminal sibling | 2 | 24 | 0 | 145 | 635 |
| FilmDirector / null_ability_tutorial_shake | Page root | 3 | 25 | 0 | 151 | 663 |
| SinglePlayer / null_ability_tutorial_shake | Page root | 3 | 25 | 0 | 151 | 663 |
| **Total** | | | **140** | **10** | **896** | **3,914** |

Five cloned members across the fixtures have no scene membership; four cloned float tracks use singleton envelopes. First-generation outputs account for 3,676 private object/reset allocations, 170 scene memberships and 280 render memberships (animation allocations are counted separately). The two depth-three fixtures add 115,100 bytes to their selected SDF payloads. Four second-generation outputs were independently reconstructed. Seven non-static first-generation fixtures have clone-only word-mutation checks. All six historical v0.31.0 reference output SHA-256 hashes were reproduced exactly by the extended traversal before the singleton profile was enabled; the final change only expands the acceptance bound for key counts and does not change copying of previously accepted profiles.

The independent eligibility scan specifically examined the **new** scope (nested page-root groups plus eligible-class child groups, excluding already supported flat page-root groups). 66 candidates matched the bounded class/tree filter; 62 passed the independent geometry and animation planner, including 4 page-root and 58 child groups. Of these, 36 have depth one, 23 depth two and 3 depth three. Before enabling singleton envelopes, 46 passed. The other four still reject: two unsupported reset-channel profiles and two unsupported render-membership profiles. This is an independent preliminary scan, not 62 fully rebuilt FCHUNKs or a managed/runtime acceptance rate.

Evidence files:

- `evidence/v0.32.0-subtree-reference.json` — eight full output hashes, per-member hierarchy mappings, animation allocation maps, mutation hashes, and four second-generation hashes.
- `evidence/v0.32.0-subtree-eligibility.json` — scan results and rejection examples.
- `evidence/v0.32.0-regression-hashes.json` — six old reference hashes reproduced by the expanded traversal.
- `evidence/v0.32.0-verification.json` — implementation/verification boundary, repository audit and summary.

## Build and acceptance

Extract to a clean directory. Build from Windows with .NET 10 SDK, Windows Desktop Runtime, Visual Studio desktop C++ workload, Windows SDK, CMake and PowerShell:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

Focused C# acceptance suite (one new group, eight first-generation and four second-generation reference outputs, hierarchy assertions, journal replay, name/position/authentication rejections and three unsupported original donor cases):

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --structural-subtree-duplication-only
```

Run the complete acceptance suite (81 test groups):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1 -Resources 'E:\DSF Resources'
```

.NET SDK, Windows WPF and Direct3D runtime were unavailable in this Linux environment. No managed build, acceptance execution, Windows/GPU rendering or in-game behavior is claimed. The previously unexecuted v0.30.0 and v0.31.0 managed cases also remain pending. The archive is a source checkpoint, not a validated retail release.

## Limitations and next work

Mixed-class trees containing text, mesh, button or Zone3D objects; unrecognized private allocations, arbitrary logic references, missing required M/D render memberships, unsupported reset channels, keyed integer/string animations and cross-page insertion still reject. Resource references remain shared. Selection is restricted to nonempty Empty2D groups; a sprite can participate in a subtree but cannot yet be selected as its root via `cloneGroup`. General subtree deletion/reparenting is not implemented. SDF 171 remains read-only. Next: v0.33.0 resource ownership and reference remapping, including controlled expansion into commonly encountered mixed-class subtrees where their serialized layouts and resource ownership are verified. No dedicated renderer work is needed absent a demonstrated discrepancy.
