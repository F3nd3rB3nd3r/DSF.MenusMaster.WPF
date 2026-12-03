> **v0.94.2 — Bounded bitmap font authoring.** Inspect stock fonts and stage Agency FB glyphs from grayscale PNG. Export and activate a separate Fonts dependency. [Release and verification](../releases/v0.94.2.md)

> **v0.94.1.1 — Visual Studio and Codex development integration.** [Setup guide](../../VISUAL_STUDIO.md) · [Codex startup task](checkpoints/CODEX_START.md) · [Release report](releases/README_WPF_v0.94.1.1.md)

> **v0.94.1 — Private mesh and material authoring:** see [release report](releases/README_WPF_v0.94.1.md). Resource browser integration, staged geometry/material editing and bounded local wireframe. Managed and native validation pending.

> **v0.94.0 — Resource manager: private sprite texture authoring:** see [release report](releases/README_WPF_v0.94.0.md). Direct resource browser texture assignment/import and material inventory.

> **v0.93.4 — Installation-aware dependency discovery and language previews:** see [release report](releases/README_WPF_v0.93.4.md). Automatic shared resource discovery, installed language profiles, raw localization ID preview and read-only language comparison.

> **v0.93.3 — Integrated localization workspace:** see [release report](releases/README_WPF_v0.93.3.md). Unified active catalogs, dependency switching, direct text assignment, capacity validation and bitmap font coverage warnings. Managed and stock-game validation pending.

> **v0.93.2 — New localization resource authoring:** see [release report](releases/README_WPF_v0.93.2.md). Insert unused numeric IDs into existing bounded tables with complementary dependency collision checking. Managed and stock-game validation pending.

> **v0.93.1 — Bounded localization package reconstruction:** see [release report](releases/README_WPF_v0.93.1.md). Existing UTF-16 translations can be replaced in a standalone dependency copy while preserving enclosing spool allocations. Managed and stock-game validation pending.

> **v0.93.0 — Existing localization resource authoring:** see [release report](releases/README_WPF_v0.93.0.md). Existing IDs can be assigned to eligible text and text-based controls. Localization package modification is not yet implemented. Windows validation pending.

> **v0.92.1 — Authored page-state previews:** see [release report](releases/README_WPF_v0.92.1.md). Normal Main start/end and all stored states are separate; explicit button-state inspection is view-only. Windows validation pending.

> **v0.92.0 — Bounded revision cache and history restoration:** see [release report](releases/README_WPF_v0.92.0.md). Exact-prefix history hits avoid replay; AD journal limit expanded to 64 transactions within the existing operation bound. Windows validation pending.

> **v0.91.0 — Trusted incremental journal compilation:** see [release report](releases/README_WPF_v0.91.0.md). One compiler-owned verified working revision eliminates previous-transaction replay on an exact-prefix append. Windows validation pending.

> **v0.90.0 — Unified editor integration:** see [release report](releases/README_WPF_v0.90.0.md). Integrates the Windows-tested UI branch from the exact v0.76.4 ancestor; Core and Native are unchanged.

> **v0.76.4 — Build stabilization:** see [release report](releases/README_WPF_v0.76.4.md). Corrects CS1061 in the transfer dependency audit; no new authoring functionality.

> **v0.76.3 — AD balanced relocation reparenting:** see [release report](releases/README_WPF_v0.76.3.md). Structural phase frozen; AB remains deferred.

> **v0.76.2 — AD fixed-footprint group reparenting:** see [release report](releases/README_WPF_v0.76.2.md). AB remains deferred.

> **v0.76.1 — AD fixed-footprint leaf reparenting:** see [release report](releases/README_WPF_v0.76.1.md). AB remains deferred.

> **v0.76.0 — AD fixed-footprint hierarchy authoring:** see [release report](releases/README_WPF_v0.76.0.md). AB remains deferred.

> **v0.74.0 — AD discrete activation and text alignment preview:** see [release report](releases/README_WPF_v0.74.0.md). AB remains deferred.

> **v0.73.0 — AD typed animation value editing and transfer dependency preflight:** see [release report](releases/README_WPF_v0.73.0.md). AB remains deferred.

> **v0.72.0 — AD typed native callback expansion:** see [release report](releases/README_WPF_v0.72.0.md). AB remains deferred.

> **v0.71.0 — AD structural authoring:** see [release report](releases/README_WPF_v0.71.0.md) for the new versioned duplication operation, ownership audit, tests and scope. AB remains deferred.

# DSF Menus Master — PC WPF editor (v0.94.2)

**Extract into a new directory. Do not overlay an older source tree.** The previous JavaScript worker, legacy WPF window and script tests have been removed from this project. The default application now starts the existing managed workspace directly. C# (.NET 10), WPF and C++ Direct3D 9Ex are the application implementation; PowerShell/CMake are build orchestration. JSON and binary evidence are data, not scripting dependencies.

Primary scope is retail PC AD/SDF 173 (297 pages). Use `Validate-Managed.ps1 -AdOnly -Resources ...` for the AD gate and `-List -AdOnly` to list groups. The default all-format gate is also available. [Current acceptance status](../releases/v0.94.2.md)


## Windows build

For a quick managed-only compilation check before building the native renderer:

```powershell
dotnet build .\DSF.MenusMaster.sln -c Release
```

Requirements: Windows x64, .NET 10 SDK and Windows Desktop Runtime, Visual Studio C++ desktop workload with Windows SDK, CMake, and PowerShell. No Node.js, npm, Python, browser or WebView is required.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

Launch `build/app/DSF.MenusMaster.Editor.exe`. `Build-ManagedOnly.ps1` is a compatibility entry point producing the same application at `build/app-managed/DSF.MenusMaster.Editor.exe`.

Run the complete C# regression suite with the original authenticated resource files (see archived fixtures for exact names and hashes):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1 -Resources 'E:\DSF Resources'
```

This runs the source contract, native PE export check, publication audit and (when resources are supplied) all existing managed suites plus historical compiler-hash regressions. v0.45.0 includes 94 independently reported acceptance groups and writes `build/np5-acceptance.json` (nonzero exit code if any group fails). Check the thirteen original input hashes first with `--resource-preflight-only`. Source-only audit:

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- --source-contract .
```

## v0.45.0 — Validation before further feature expansion

The Core and Tests projects target portable `net10.0`; they can be built and tested without the Windows Desktop Runtime, CMake or Direct3D. From a fresh extraction, run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -Resources 'E:\DSF Resources'
```

Both validation entry points accept a flat reference directory or the game installation root. The resolver selects the exact 13 manifest hashes (including localized `loc.sp` and `global.fchunk`), stages temporary copies under build, and blocks before running acceptance if any exact input is missing. It never writes to the game installation. See `resources-resolved.json` for candidate paths and hashes. For normal editor previews, choose the intended language pair manually via Project > Add assets when recursive discovery is ambiguous.

This produces a unique `build/validation/<run-id>/` folder with `run.json`, `build.log` and, if execution starts, `acceptance.log` and `acceptance.json`. Upload that directory (or zip it) if a build or test fails. The acceptance report is updated before and after each group, so completed results survive an interrupted run. `-List` lists the exact suite names; `-Group` selects one or more exact names (not a full acceptance pass). The existing `Build.ps1` remains the Windows native/WPF build entry point. The full managed aggregate still uses 13 authenticated resource inputs; their digests have been independently matched in this checkpoint.

See [v0.45.0 maturity audit](releases/README_WPF_v0.45.0.md) for the coverage metrics, explicit release gates and Windows smoke test matrix. Do not equate historical binary reference matches with managed or runtime passes.

## v0.44.0 — Visual transformation controls

Render a complete **Stored pose**, select an eligible visual, enable **Manipulate selection**, and choose **Move** or **Uniform resize**. Drag the selected bounds or the lower-right scale handle. **Arrange objects** allows a bounded independent multi-selection for alignment, equal-gap distribution or collective viewport alignment. The Properties pane can load authored rotation (radians) and anchor fields explicitly. **Preview candidate** compiles an isolated working revision before accepting; disable it for numeric editing without GPU preview. Arrangement always previews. Queued edits preserve the existing draft mode and journal guards. See [v0.44.0 notes](releases/README_WPF_v0.44.0.md); acceptance filter `--workspace-transforms-only`.

## v0.43.0 — Integrated navigation and logic

Use **Logic** in the quick toolbar or the inspector tab. Load the same-SDF direct-navigation adjacency, registered buttons, command events, expressions and observed callback descriptors. Select outgoing links to retarget or open resolved incoming/outgoing pages. Seed or append supported literal commands through the existing authenticated journal. Conditional navigation, cross-SDF links and native execution are not modeled here. See [v0.43.0 notes](releases/README_WPF_v0.43.0.md); acceptance filter `--workspace-logic-only`.

## v0.42.0 — Integrated animation timeline

Use **Timeline** in the quick toolbar or the **Animation** tab of the right-hand workspace inspector. Load decoded numeric scenes, filter channels by selected object or name, scrub a sampled curve, and render the chosen frame through the existing scheduled preview. Supported private float keys can be edited, inserted, removed or assigned TCB parameters through the normal journal. Shared/unsupported numeric tracks are read-only; unsupported channels are counted rather than invented. See [v0.42.0 notes](releases/README_WPF_v0.42.0.md); acceptance filter `--workspace-animation-only`. Windows WPF and managed execution remain pending.

## SC2 — Same-parent sprite duplication

Child-leaf sprite clones now use the verified first-child/next-sibling pair at object +0x50, with independently allocated private matrices, sizes, name and reset values. The object inspector chooses `cloneChild` for a child sprite and the existing `clone` for a root sprite. This is bounded to ordinary authenticated SDF 173 packages, channel-free scene membership, known private/reset layouts and M/D registrations. Child deletion, cross-page transfer, and generalized resource cloning are not yet supported. See below for bounded group duplication. See `README_WPF_SC2_CHILD_DUPLICATION.md`.

## v0.31.0 — Independent group animation duplication

`cloneGroup` duplicates a root `CObjectEmpty2D` with 1–32 eligible leaf sprites with supported animation profiles under a new independent root. New names, UIDs, private allocations, parent/sibling references and registrations are rebuilt in one journal step. Sprite resources remain shared. Constant float, integer and fixed-string channels and supported float-keyed tracks are duplicated independently, including shared donor holders. Nested groups are supported in the bounded v0.32.0 profile below; mixed classes are extended in v0.33.0 below; cross-page groups remain unsupported. See [v0.31.0 notes](releases/README_WPF_v0.31.0.md); acceptance filter `--structural-animation-duplication-only`. Historical static group regression: `--structural-group-duplication-only`.

## v0.32.0 — Recursive subtree duplication

The existing `cloneGroup` journal operation now traverses complete bounded Empty2D/sprite subtrees, including sprites with children and Empty2D leaves. The selected nonempty Empty2D may be a page root or child group. Child-group duplication inserts the new subtree immediately after its donor under the original parent; only that parent and donor sibling link change. Descendant references, private hierarchy pairs, matrices, reset records, scene/render registries and supported animation chains are reconstructed. In v0.32.0 no resource was copied; v0.33.0 adds explicit resource forks. Bounds: 128 objects, depth 8, 32 children per node, existing 1 MiB SDF append budget. Unsupported classes and references still reject. See [v0.32.0 notes](releases/README_WPF_v0.32.0.md); acceptance filter `--structural-subtree-duplication-only`.

## v0.41.0 — Unified visual authoring workspace

The main window now has resizable page, hierarchy, viewport and property panes; grouped commands; object search; revision-aware object selection; inline local position/scale proposals; explicit stored-pose drag/apply/cancel with snapping; direct hierarchy context actions; and a persistent atomic draft review panel. Existing authoring and diagnostic dialogs remain accessible. The binary compiler and native renderer have not been changed. See [v0.41.0 notes](releases/README_WPF_v0.41.0.md); acceptance filter `--workspace-authoring-only`. WPF, managed compilation and GPU validation remain pending.

## v0.40.0 — Hierarchy movement and recursive deletion

`moveHierarchy` supports same-page root/sibling ordering and reparenting to an eligible Empty2D or the page root, preserving local transforms, object addresses, resources and render order. `deleteHierarchy` retires supported subtrees and their verified registrations, preserving shared animation holders while still referenced. The final object, button-bound visuals and unsupported incoming references are protected. The WPF hierarchy follows serialized order where verified. Eight offline reference workflows (45 operations) cover these changes. See [v0.40.0 notes](releases/README_WPF_v0.40.0.md); acceptance filter `--structural-hierarchy-editing-only`. Managed compilation, acceptance and runtime validation remain pending.

## v0.39.0 — Independent page input and navigation

`firstNavigationButton` initializes a verified empty input zone using a same-SDF navigation donor. `seedPageSoundEvent` initializes a fresh event with a verified same-menu uncached literal sound command. Supported navigation-only single-list destinations can receive additional copied content without changing their button registrations. Six first-button and two subsequent-button references cover all four supported visual classes. Five offline workflows (19 operations) include a two-page sequence with an original Main Menu entry. See [v0.39.0 notes](releases/README_WPF_v0.39.0.md); acceptance filter `--structural-first-navigation-only`. Managed compilation, acceptance and runtime validation remain pending.

## v0.38.0 — Cross-page keyed float animation transfer

The existing `copyToPage` compiler now duplicates supported float animator, holder, envelope and key allocations into an eligible single-Main-scene destination. It appends independent animators to the destination page registry and independent holders to the shared menu manager, preserving previous registry order. Blank destinations inherit source first/last frames; populated destinations require equal bounds and compatible scalar scene metadata. Existing resource sharing is unchanged. The editable-curve authoring profile accepts registry-head and single-key float curves with full ownership proof; the legacy parameterless inventory is unchanged. Six independent sequence references (15 copies), an isolated key-edit reference and 21 v0.37.0 prefix hashes were verified offline. Keyed integer/string, non-Main memberships, buttons/input controls and cross-SDF transfer remain protected. See [v0.38.0 notes](releases/README_WPF_v0.38.0.md); acceptance filter `--structural-cross-page-animation-only`. Managed execution and game validation are pending.

## v0.37.0 — Populated-page copying and text registration

**Copy root to page** now permits repeated copying into independently verified empty or populated destinations in the same SDF 173 menu. Supported text objects receive private state and a rebuilt destination text registry, while registered text/font resources remain shared. Destination root, name/UID, render, Main scene and saved-state registrations are preserved and extended. A bounded repair also permits earlier generated empty shells to remain usable after the page array is retired. At v0.37.0 keyed animation, buttons/input containers, moves and cross-SDF transfer remained unsupported. See [v0.37.0 notes](releases/README_WPF_v0.37.0.md); acceptance filter `--structural-populated-page-copy-only`. Six independent reference sequences passed; managed and runtime execution remain pending.

## v0.36.0 — Blank page creation and cross-page copying

Select a verified empty SDF 173 donor and use **Create blank page**. Use **Copy root to empty page** on a different page in the same SDF to populate the new shell with one supported root hierarchy. Existing objects are preserved; registered resources remain shared. This is not a general page clone, move, populated-target merge, or input-container authoring implementation. Use the existing navigation editor after copying content to route a supported button to the new page. Named steps `blankPage` and `copyToPage` can be included in an atomic draft or sequence. See [v0.36.0 notes](releases/README_WPF_v0.36.0.md); acceptance filter `--structural-page-creation-only`. Independent binary reconstruction succeeded; C# and runtime execution remain pending.

## v0.35.0 — Atomic structural transactions

New queue-mode drafts compile up to 16 ordered operations into one authenticated journal transaction. The core also accepts `sequence` with raw current-revision steps or explicit `named` steps scoped by SDF block ordinal and unique exact page/object/button name. Every intermediate is reconstructed and reparsed privately; a failure leaves the prior draft and committed history unchanged. The direct navigation compiler now writes the destination pointer and packed string length. Historical `navigation` rows retain pointer-only behavior for hash-compatible replay; new direct retargeting uses `retargetNavigation`. See [v0.35.0 notes](releases/README_WPF_v0.35.0.md); acceptance filter `--structural-atomic-transaction-only`. Managed execution is pending.

## v0.34.0 — Registered navigation buttons and events

The inspector can bind an existing unbound visual to a new same-SDF `CbuttonPage` using a supported same-page donor profile. `navigationButton` registers a fresh button, 14 empty command events and (where required) a verified auxiliary record. `seedButtonEvent` independently initializes an empty event using a bounded same-page literal donor callback; existing `actionInsert` supports subsequent appends. Neither operation guarantees input hit-testing or in-game activation. The Settings proof remains separate. See [v0.34.0 notes](releases/README_WPF_v0.34.0.md); acceptance filter `--structural-registered-navigation-only`. Managed execution is pending.

## v0.33.0 — Resource ownership and mixed subtrees

`cloneGroup` now also supports eligible `CObjectMesh2D` and `CObjectText` descendants. The text registry is reconstructed and private text state copied; mesh, text and font resources remain shared by default. `forkResource` is a separate authenticated journal operation available in the inspector for eligible 2D text/sprite objects. It adds a registered resource node and private editable metadata (and a text buffer for text), and redirects only the chosen object. The underlying image and font remain shared. Subsequent text and UV edits can target the new resource. Runtime logic that changes bindings is not rewritten. See [v0.33.0 notes](releases/README_WPF_v0.33.0.md); acceptance filter `--structural-resource-ownership-only`. Independent binary verification has been executed; C# acceptance and in-game validation are pending.

## Scope and limitations

This checkpoint removes the retired editor branch; it does not claim feature parity with that branch, complete renderer correctness or in-game validation. The managed workspace retains bounded authoring and existing rendering diagnostics. The former live JS inventory comparison is replaced by frozen detailed inventory fixtures and managed fixture suites; the original JS generators and optional Python research scripts remain in the previous checkpoint, outside this repository. Historical JSON/MD/log evidence is preserved, including data-only catalogs. Historical documentation may describe obsolete scripts or builds; use this README for current instructions.

Current version: v0.48.1 independent non-Main scenes, same-SDF cross-object float channel templates, 2–128 authored linear keys and private constant-to-keyed conversion, building on the v0.47.6 native control factory. v0.46.x runtime validation remains outstanding. See [SC1 development and verification notes](checkpoints/README_WPF_SC1_STRUCTURAL_OWNERSHIP.md). The managed suites and Windows editor/GPU checks must still run before native functional parity can be accepted. Rendering consolidation has begun with opt-in ordinary 2D blend and A8 target integration.

## NP5B — legacy workflow acceptance
See [README_WPF_NP5B_LEGACY_WORKFLOWS.md](checkpoints/README_WPF_NP5B_LEGACY_WORKFLOWS.md). Six new acceptance groups are included; use `--legacy-sequences-only` for the targeted suite. The native runtime is still dependency-free with respect to the retired worker. Managed execution and Windows validation are pending.

## NP5C — final offline parity consolidation
See [README_WPF_NP5C_OFFLINE_PARITY.md](checkpoints/README_WPF_NP5C_OFFLINE_PARITY.md). Four new acceptance groups are included; use `--legacy-final-parity-only` for the targeted suite. The remaining five partial mappings and unexecuted native tests are not certified complete.

## NP5D — integration parity
See [README_WPF_NP5D_INTEGRATION_PARITY.md](checkpoints/README_WPF_NP5D_INTEGRATION_PARITY.md). Five new acceptance groups; use `--legacy-integration-parity-only`. Host pose isolation, standalone proof export and optional interaction geometry diagnostics are implemented in source. Native execution remains pending.

## RC1 — viewport material integration
See [README_WPF_RC1_VIEWPORT_MATERIAL.md](checkpoints/README_WPF_RC1_VIEWPORT_MATERIAL.md). Rebuild both C++ and C# (ABI `0x00020009`). New targeted acceptance option `--managed-gui-viewport-only`.

## RC2 — capture-backed ordinary mesh material profile
See [README_WPF_RC2_VIEWPORT_MESH.md](checkpoints/README_WPF_RC2_VIEWPORT_MESH.md). Rebuild both C++ and C# (ABI `0x0002000A`). New targeted acceptance option `--managed-gui-mesh-viewport-only`.

## RC3 — masked sprite blends and layer isolation
See [README_WPF_RC3_VIEWPORT_STENCIL.md](checkpoints/README_WPF_RC3_VIEWPORT_STENCIL.md). Rebuild both C++ and C# (ABI `0x0002000B`). New targeted acceptance option `--managed-gui-stencil-viewport-only`. Both new preview settings are opt-in.

## RC5 rendering profiles

See [RC5 viewport profiles and validation workflow](checkpoints/README_WPF_RC5_VIEWPORT_PROFILES.md). Default `OriginalShaders` preserves the previous candidate path; `RecoveredMaterials` and `RecoveredA8` are optional. The native ABI remains `0x0002000C`.

## SC1 — structural ownership
See [README_WPF_SC1_STRUCTURAL_OWNERSHIP.md](checkpoints/README_WPF_SC1_STRUCTURAL_OWNERSHIP.md). Use `--structural-ownership-only` for the targeted acceptance group. Read-only ownership and subtree diagnostics, no generalized mutation yet.

## v0.47.0 — typed native callback authoring
See [release notes](releases/README_WPF_v0.47.0.md). Use `--typed-event-only` for focused managed acceptance. Native execution is not yet validated. The previous managed validation script remains applicable.

## v0.47.1 — Independent local action creation
See [release notes](releases/README_WPF_v0.47.1.md). Create literal-true Manual actions, append typed callbacks and invoke them from button events using DoAction. Use `--local-action-only` for focused managed acceptance (96 registered groups overall). Managed and runtime execution remain outstanding.

## v0.47.2 — Local action condition authoring
See [release notes](releases/README_WPF_v0.47.2.md). Stage `setLocalCondition` on a supported literal-true Manual action after appending its commands. A same-page observed type-2 variable reference and a signed integer operand form a three-atom expression (comparison opcode 13 or 14). Terminal if/else branch reconstruction is supported for a private linear command list and observed same-page branch and condition templates. Nested branches, arbitrary expressions, and cross-page variable binding remain outstanding. Focused acceptance: `--conditional-action-only` (98 registered groups; not executed here).

## v0.47.3 — Named menu integers and stateful actions
See [release notes](releases/README_WPF_v0.47.3.md). Register named integers, append assignments, bind whole-action conditions, and create terminal if/else branches directly by variable name. Ten original SDF 173 blocks match the bounded table/repack profiles; the main FrontEnd SDF and streamed menusmaster wrapper remain protected. The focused acceptance group is `--named-variable-only` (99 total registered; not executed here).

## v0.47.4 — Main FrontEnd logic coverage
See [release notes](releases/README_WPF_v0.47.4.md). Main FrontEnd table relocation, bounded compound integer conditions and terminal branches, and literal action-cycle protection. Focused acceptance: `--logic-coverage-only` (101 groups registered; unexecuted here).

## v0.47.5 — Ordinary and back-page control authoring
See [release notes](releases/README_WPF_v0.47.5.md). Logic workspace creation of ordinary and back controls, private command events, first control on empty pages, corrected stored button index for the new operations. Focused acceptance: `--general-control-only` (103 groups registered; unexecuted here). Historical navigation journals preserve their existing index behavior.

## v0.47.6 — Automatic native control configuration
See [release notes](releases/README_WPF_v0.47.6.md). Logic workspace **Place native control…** resolves ordinary, navigation and Back classes automatically for compatible visuals and lists. New versioned operation `nativeControlV476` uses corrected indices; historical journals retain byte-exact behavior. Optional observed native sound feedback, mixed compatible lists, and first navigation controls have independent reference outputs. Focused acceptance: `--native-control-only` (105 groups registered; unexecuted here). No runtime hit-test/back-stack or WPF validation claimed.

## v0.48.0 — Independent scenes and initial float channels
See [release notes](releases/README_WPF_v0.48.0.md). New scene + native wrapper registration and private two-key linear float channels in verified profiles, with automatic donor resolution and timeline authoring controls. Focused acceptance `--scene-creation-only` (two new groups, unexecuted here). ADD01–86 handover retained as research evidence only. No native runtime validation claimed.

## v0.48.1 — Generalized float channel authoring
See [release notes](releases/README_WPF_v0.48.1.md). New journal operation `authorFloatChannelV481` automatically resolves same-class, same-channel templates across pages in the same SDF, creates private 2–128-key linear curves, and optionally replaces private constant float tracks. Historical `createFloatChannelV480` remains unchanged. Focused acceptance `--general-float-channel-only` (109 groups registered; unexecuted here). Native button animation bindings remain outstanding.
