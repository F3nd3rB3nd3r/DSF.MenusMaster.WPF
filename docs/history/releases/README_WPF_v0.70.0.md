# v0.70.0 — AD-focused capability and acceptance audit

Base: v0.69.0. This source candidate closes the planned Section E audit milestone, not the entire project. Retail PC SDF 173 (0xAD) is the primary target. SDF 171 (0xAB), GUI_SplitScreen-specific reproduction and AB-to-AD migration are deferred; no prior compatibility implementation is removed. No native game files are distributed or changed. Core/Editor/Native production code is unchanged in this release. The user-reported executable AD version gate has not been independently reverified here.

## Independent AD-only audit

The offline verifier stages only twelve authenticated files, physically excluding GUI_SplitScreen, and executes the original resource and composition audit twice. Both outputs are byte-identical. All six primary packages, twelve SDF blocks, 297 pages and 20,372 objects are recovered. This is serialized-data evidence, not execution of the managed parser.

| Package | Blocks | Pages | Objects |
|---|---:|---:|---:|
| GUI_FrontEnd | 2 | 92 | 4,728 |
| GUI_Online | 3 | 74 | 7,514 |
| GUI_SinglePlayer | 2 | 41 | 3,631 |
| GUI_FilmDirector | 2 | 37 | 2,777 |
| GUI_Permanent | 2 | 34 | 564 |
| menusmaster.sp | 1 | 19 | 1,158 |
| Total | 12 | 297 | 20,372 |

Resource counts: all 5,571 textured sprite bindings resolve to a unique payload using the AD-only asset set; all 5,571 UVs remain within the audited range. All 166 nonempty page-layer names resolve within their own SDF. All 510 positive-size textured 2D resource identities have unanimous observed size pairs. There are 1,802 explicit textureless sprites and 15 unbound zero-native-size sprites; these are not automatically renderable or errors. Of 5,104 2D/3D text objects, one references the missing `Buttons` font: FilmDirector `No_Storage_Screen` / `Text.ButtonACross`, SDF 11935776, page 872540, object 855256. Preserve original placeholders and do not invent a font. 2,565 physical `SetObjectResource` call atoms are not a successful-action count.

## Capability maturity — evidence-based rather than a single subjective percentage

| Domain | Source implementation and evidence | Remaining gap / release gate |
|---|---|---|
| Parser, package inventory | All stock AD pages and objects independently inventoried; frozen detailed parity covers hierarchy, resource references, matrices, DDS metadata. | Re-run the managed parser on stock and edited files; malformed and generalized layouts are not certified. |
| Visual layout | Persistent WPF workspace, private position/scale, rotation/anchor, resize, group arrangement, visual placement and preview diagnostics. Four common 2D classes form a class-level ceiling of 17,541/20,372 (86.1%). | Class inclusion is not operation eligibility; unsupported 3D/cursor/zone types and guarded fields remain. Test drag/edit/export/reopen and rendering of modified scenes. |
| Structural authoring | Journaled create/duplicate/reparent/delete, bounded four-class group planner, blank and populated page copies. Historical structural ownership oracle covers 155,576 incoming edges and 137,668 exclusive spans; its complete-extent marker covers sprites (5,480), not newer independent planners. | No unrestricted object factory or universal ownership/registration planner. Broaden supported source/destination profiles based on actual user workflows, not guessed allocations. |
| Materials and composition | 122/122 pass records characterized, 115/122 strict historical classification; 7 alternatives authenticated; bounded shader/texture remap. 289/297 strict or exact-occurrence scheduling, all 297 strict or partial source profiles. | Eight partial pages, 14 unresolved consumers; actual native mask lifetime, material/depth states and GPU parity. Seven alternative dispatches remain unvalidated. |
| 3D | 9/13 bounded camera profiles; indexed model geometry/texture/shader evidence for remaining four. | Four model-backed pages have no authenticated integrated model submission; sprite-camera convention rejected the stored model projection. Need actual native matrix, substitutions, dispatch and composition evidence. |
| Resources | DDS import, sprite and mesh resource forks, private material/mesh editing, stock remap and bounded resource-switch preview. | Arbitrary resource/material/shader creation and dynamic destination sizing/scene activation not established. One missing font, intentional-placeholder candidates, and live callback effects. |
| Animation | 63,094/63,094 raw records characterized; historical numeric + text-scale profile 55,514/63,094 (88.0%); typed inspection and optional dimension sampling. Private float key/TCB/interior key edits, independent scenes/channels, endpoint timing and bounded animated transfers. | Integer/string runtime behavior and authoring, arbitrary scene/track ownership, event/gate precedence and full playback parity. Do not equate inspection with preview. |
| Controls and logic | 1,338 buttons, 18,732 command events, 9,732 items in frozen inventory; observed ordinary/page/back controls, typed callbacks, local actions, integer variables, bounded comparisons/terminal branches, recursion protection, lifecycle preview. | Native input/focus/hit areas/Back routing, arbitrary expressions/branch graphs and host callbacks such as Story mode. Independent binary proof is not native execution. |
| Cross-package operations | AD same-SDF and cross-SDF transfers; bounded native-control, logic and animated page/subtree copy in same address space; static cross-package sprite remap, missing texture import and merge. | Cross-package transfer of arbitrary animated/logic/material dependencies is not implemented. Require atomic transitive dependency mapping, collision handling, rollback and identity tests. |
| FCHUNK rebuild and export | Authenticated source/replay journals, atomic sequences, independent compiler hash oracles, preserved original data, WPF export workflow. | Managed regression, Windows WPF/native build, generated package load and actual in-game input/action verification. A valid CHNK/SDF structure is not proof of game behavior. |

These domains all have implemented paths, but none is claimed universally complete. Do not average unrelated measurements or infer 100% reproduction from 100% structural availability. The current release adds audit and acceptance infrastructure, not new runtime reproduction or general-purpose authoring algorithms.

## AD acceptance path

`Validate-Managed.ps1 -AdOnly` selects 137 of the existing 139 groups. The two dedicated AB groups (`SDF 171 strict packet parity`, `SplitScreen SDF 171 bounded authoring`) are not selected and cannot be explicitly requested in this scope. Eight shared groups retain their AD assertions and omit physical AB inputs/cases: original resource preflight, aggregate inventory, detailed frozen inventory, headless packet smoke, structural ownership, render cache parity, typed animation inventory and mask occurrence closure. Synthetic guards against accidental AB writes remain useful and are retained. The historical default all-format suite and direct legacy-only commands retain their behavior. The exact catalog is stored in the audit JSON. Scope classification is static and needs the actual managed run to confirm no transitive dependency on the AB asset remains.

The resource resolver stages 12 rather than 13 manifest files in AD scope; all-format mode still stages all 13. Reports retain the 139 total registrations and add `catalog: ad`, `scopeVersion: 173`, `scopeRegistered: 137`, and `scopePass`. An AD pass can never set `fullPass` (all-format aggregate). The synthetic acceptance-runner tests cover exclusion, rejection of explicitly requested AB groups, and reporting semantics. Build entry points accept the same opt-in flag; normal application build and rendering behavior are unchanged.

Historical evidence: 117 groups were reported passed across older all-format runs (not a current pass count). A new AD-specific denominator does not justify subtracting two from the historical passed count without the exact old results; no current managed groups were run here. On Windows, start with:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -List -AdOnly
powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -AdOnly -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('Required original resources','Source dependency contract','Acceptance runner reporting','Lossless mask occurrences and guarded legacy schedule recovery','Extended animation payload evidence and bounded sprite dimensions','Revision-scoped render caching and exact prepared packet parity','Bounded 2D action resource switch projection')"
```

Full AD managed acceptance (when testing resumes):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -AdOnly -Resources 'E:\Games\Driver San Francisco Hook Test'
```

Do not interpret the selected smoke run as a full AD pass. Windows runtime tests remain deferred as requested. `Build.ps1 -AdOnly -Resources ...` runs the full AD managed gate after building/publishing the native/WPF application; omit `-Resources` to build without acceptance.

## Build-contract correction

v0.69.0 included `tools/audit_graph.py` and `tools/audit_resource_composition.py`, but the existing source-contract unconditionally rejected `.py` files. This is a deterministic static contradiction that would block `Build.ps1` before the WPF build; it was not observed by executing the build here. The corrected source contract allows ONLY those two exact source-relative paths and exact SHA-256 contents. Modified Python scripts, other scripting files and Python bytecode remain forbidden; published output has no exemption. The original source tool bytes are unchanged. Neither tool is invoked by the application, the managed test runner or PowerShell build. The new independent audit script is shipped separately in the offline verification archive, and uses `PYTHONDONTWRITEBYTECODE` for the older tools. This is not a return to the retired JS/Python application backend.

## Section F — recommended priorities (not yet implemented)

1. v0.71.0: AD authoring eligibility and ownership closure. Independently audit four-class planner eligibility on real stock pages, distinguish external references/controls/scenes/registries, expose exact blockers to WPF, and expand common 2D editing profiles safely. Focus FrontEnd workflows rather than introducing AB conversions.
2. v0.72.0: AD logic/control and callback completion. Generalize safe authored expressions and event/command dependencies where evidence exists, expose focus and event semantics, and define an ASI-free native navigation/callback validation matrix. Avoid unsupported assumptions about ESC or Story activation.
3. v0.73.0: AD animation authoring and cross-package dependencies. Prioritize multi-scene, integer/string tracks and controlled resource/action transfers; avoid silently copying unresolved native targets.
4. v0.74.0: AD visual fidelity closure. Focus on the eight partial schedules, four model-backed cameras, seven alternate material passes and native dynamic composition. Use game capture evidence if offline data stops distinguishing hypotheses; no invented native substitutions.
5. v0.75.0: AD round-trip release hardening. Managed compilation/full AD acceptance, WPF build, export/reopen, GPU matched frames and actual in-game navigation/action/animation tests when Windows testing resumes. Version numbers are proposed, not promises of completion.

A primary release should support the intended PC AD workflow end to end; AB migration is not a release requirement. Do not weaken existing guards or exact reference hashes to make the gate pass.

## Verification limits and reproducibility

This environment has no .NET SDK, PowerShell executable, Windows/WPF, GPU or game runtime. The C# and PowerShell changes were reviewed statically, not compiled or executed. The independent AD resource audit and historical evidence consistency checks ran twice with byte-identical output. Source candidate only. Archive integrity, patch reconstruction, retention of old files/evidence, and unchanged Core/Editor/Native trees are verified separately in the release verification JSON.

To repeat the independent audit, extract the offline verification tools outside the repository and run `python -B audit_ad_v070.py --repo PATH_TO_V070_REPOSITORY --resources PATH_TO_FLAT_ORIGINAL_RESOURCES --output PATH_TO_OUTPUT_JSON`. It copies the 12 exact manifest files to a temporary directory, does not require the AB file, does not modify inputs, and does not execute C# or PowerShell. It verifies historical evidence identities/counts and static group registration, not native execution. Keep generated Python bytecode outside the editor repository.
