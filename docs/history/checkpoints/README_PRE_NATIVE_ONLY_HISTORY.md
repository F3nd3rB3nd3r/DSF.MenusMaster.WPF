> Latest checkpoint: [Deferred GUI state packing](README_WPF_MANAGED_GUI_DEFERRED_PACKING_UPDATE.md). Group-1 slot aliasing, descriptor comparison and batch invalidation diagnostics; 3,888 candidate selections. Native ABI 0x00020008; GPU validation pending.

> Previous checkpoint: [Compiled GUI effect base](README_WPF_MANAGED_GUI_COMPILED_BASE_UPDATE.md).

> Latest checkpoint: [Native GUI parameter overlay and sprite bindings](README_WPF_MANAGED_GUI_MERGE_UPDATE.md). Explicit-base hash overlay, technique cache/fallback, four authenticated sprite effects, 3,888 disjoint state-union comparisons. Runtime base membership and GPU validation pending; ABI 0x00020008.

> Latest checkpoint: [Native GUI sprite selection and extended state replay](README_WPF_MANAGED_GUI_NATIVE_DRAW_UPDATE.md). Authenticated 2D/3D Normal/Mask dispatch, 25 parameter templates, bounded 30 named state slots. Actual merge precedence and GPU validation pending; ABI 0x00020008.

> Latest checkpoint: [Managed GUI material state reconstruction](README_WPF_MANAGED_GUI_MATERIAL_UPDATE.md). Authenticated native state translation, explicit material candidates, observed GUI state profiles, isolated mesh depth comparison. Windows/C# GPU validation pending; ABI 0x00020008.

> Latest checkpoint: [Managed HDR resolve and editor-frame diagnostic](README_WPF_MANAGED_HDR_RESOLVE_UPDATE.md). 32-node candidate graph, authenticated serialized lookup binding, documented GUI-after-resolve order, isolated page-readback diagnostic; Windows GPU and C# execution pending. Native ABI 0x00020007.

> Latest checkpoint: [Managed HDR graph — luminance, bloom, tone mapping and edge processing](README_WPF_MANAGED_HDR_FULL_UPDATE.md). Experimental 31-node HDG3 graph, vertex-stage texture dependencies, conditioned CPU/GPU sample diagnostic; portable parser and independent oracle executed, Windows managed/native and GPU validation pending. Native ABI 0x00020007.

> Latest checkpoint: [Managed HDR native reduction chain](README_WPF_MANAGED_HDR_CHAIN_UPDATE.md). Eight R32F passes with same-device GPU target dependencies and per-pixel readback comparison; portable graph parser executed, Windows GPU and C# execution pending. Native ABI 0x00020005.

> Latest checkpoint: [Managed HDR native pass executor](README_WPF_MANAGED_HDR_NATIVE_UPDATE.md). Isolated D3D9Ex pass fixtures for all 31 steps; portable native request parser tested, managed and Windows GPU execution pending. Native ABI 0x00020004.

> Latest checkpoint: [Managed stencil shaders and captured HDR composition](README_WPF_MANAGED_STENCIL_COMPOSITION_UPDATE.md). Authenticated masked mesh/sprite candidate paths, capture dependency inventory and new native ABI 0x00020003. Native dispatch and managed/GPU execution pending.

> Latest checkpoint: [Managed shader pass and constant reconstruction](README_WPF_MANAGED_SHADER_PASS_UPDATE.md). Independent shader metadata and resource authentication, FilmDirector original mesh candidates, decoded PRES thresholds. Native pass dispatch and managed/GPU execution pending.

> Latest checkpoint: [Managed material and composition](README_WPF_MANAGED_MATERIAL_COMPOSITION_UPDATE.md). Authenticated original mesh shader candidates, material inspection, A8 GUI target and alpha readback. Managed and native execution pending.

> Latest checkpoint: [Managed visual layout and framebuffer comparison](README_WPF_MANAGED_VISUAL_LAYOUT_UPDATE.md). Adds bounded visual resize/alignment, preview-before-commit and GPU path comparison. Managed execution pending.

> Latest checkpoint: [Managed lifecycle integration and MissionBrowser pose](README_WPF_MANAGED_LIFECYCLE_INTEGRATION_UPDATE.md). Retains Chapter labels, adds bounded selection/carousel/navigation request summaries and a serialized Mission pose. Managed and Windows execution pending.

> Latest checkpoint: [Managed dynamic browser and artwork](README_WPF_MANAGED_BROWSER_UPDATE.md). Node-free explicit ChallengeBrowser and ItemBrowser fixtures; C# and Windows parity pending.

> Latest checkpoint: [Managed action interpreter and retail host fixture](README_WPF_MANAGED_ACTION_UPDATE.md). Node-free diagnostic tracing and partial visibility/text projection; managed parity pending.

> Latest checkpoint: [Managed workspace and JavaScript dependency reduction](README_WPF_MANAGED_WORKSPACE_UPDATE.md). Includes the independent `Build-ManagedOnly.ps1` configuration.

> Latest checkpoint: [Managed camera preparation](README_WPF_MANAGED_CAMERA_UPDATE.md). Previous checkpoint: [Managed scenes](README_WPF_MANAGED_SCENE_UPDATE.md).

> Latest update: [Managed rendering preparation](README_WPF_MANAGED_RENDER_PREPARATION_UPDATE.md).

> Latest update: [Managed registered-button proof](README_WPF_MANAGED_BUTTON_UPDATE.md).

# Latest checkpoint: managed sprite structure and scene propagation

Read [README_WPF_MANAGED_STRUCTURE_UPDATE.md](README_WPF_MANAGED_STRUCTURE_UPDATE.md) first. Previous journal checkpoint: [README_WPF_MANAGED_JOURNAL_UPDATE.md](README_WPF_MANAGED_JOURNAL_UPDATE.md). Older checkpoint notes follow.

# Latest checkpoint: managed logic and resource bindings

Read [README_WPF_MANAGED_LOGIC_UPDATE.md](README_WPF_MANAGED_LOGIC_UPDATE.md) first. Older checkpoint notes follow.

# Latest checkpoint: resource authoring and managed compiler

Read [README_WPF_RESOURCE_COMPILER_UPDATE.md](README_WPF_RESOURCE_COMPILER_UPDATE.md) first. Older notes follow.

# Latest checkpoint: animation and action authoring

Read [README_WPF_ANIMATION_AUTHORING_UPDATE.md](README_WPF_ANIMATION_AUTHORING_UPDATE.md) first. Older checkpoint notes follow.

# Latest checkpoint: native renderer ABI and editable offline button

Read [README_WPF_ABI_EDITABLE_BUTTON_UPDATE.md](README_WPF_ABI_EDITABLE_BUTTON_UPDATE.md) first. Use a fresh directory; the renderer DLL has a new versioned name. Older checkpoint notes follow.

# Latest checkpoint: bounded button registration proof

See [README_WPF_BUTTON_REGISTRATION_UPDATE.md](README_WPF_BUTTON_REGISTRATION_UPDATE.md) for the new offline-only ninth Main Menu button diagnostic and verification. The ordinary compiler remains unchanged.

# Latest checkpoint: animation, action trace and managed compiler

Read [README_WPF_ANIMATION_LOGIC_UPDATE.md](README_WPF_ANIMATION_LOGIC_UPDATE.md) first. It supersedes the older checkpoint instructions.

# Latest checkpoint: original SFX shaders and bounded compositor

Read [README_WPF_SFX_COMPOSITOR_UPDATE.md](README_WPF_SFX_COMPOSITOR_UPDATE.md) first. It supersedes the older checkpoint instructions.

# Latest checkpoint: captured 3D shaders and detached hierarchy

Read [README_WPF_COMPLETION_RENDERER_UPDATE.md](README_WPF_COMPLETION_RENDERER_UPDATE.md) first. It supersedes the historical instructions below.

# Latest checkpoint: build fix and stage update

Read [README_WPF_BUILD_STAGE_UPDATE.md](README_WPF_BUILD_STAGE_UPDATE.md) first. Extract the complete archive to a new directory. Older instructions below are retained for history.

# Latest checkpoint: material / host initialization update

Read [README_WPF_MATERIAL_UPDATE.md](README_WPF_MATERIAL_UPDATE.md) first for current Windows build instructions, shader testing, GPU PNG export and limitations. The original migration documentation follows.

> **Updated WPF checkpoint:** start with [README_WPF_UPDATE.md](README_WPF_UPDATE.md). The first WPF build was demonstrated on Windows by the user; this update addresses its visible defects. The original migration report below is retained as historical evidence.

# DSF Menus Master — WPF / Direct3D 9 migration preview

Development checkpoint for the proposed stages 226–271, based on the verified Stage 225 HTML/JavaScript project. This is a **source preview**, not a compiled or runtime-tested Windows application. The original Stage 225 editor remains the reference and is not modified by this package.

## What is included

- `DSF.MenusMaster.sln`: C# core, native WPF editor and console parity test projects.
- `Core/`: independent C# CHNK v3 and AD/AB SDF4 inventory reader, class/relocation tables, page indices, object trees, private 2D transform ownership, text resource and DDS reading. Independent base-position exporter derived from Stage 81, **not enabled in the production editor yet**.
- `Editor/`: XAML desktop editor shell, hierarchy and page explorer, inspector, native viewport integration, selected-object overlay, queued layout/scale edits, authored scene sampling, logic and navigation panels, custom stored text, eligible sprite clone/removal, transaction history, project journal replay, and export of compiled copies. This is a compile-and-refresh editing workflow, not continuous live render during every property change. Dragging previews an outline until committed as a transaction.
- `Native/`: C++ Direct3D 9Ex fixed-function rendering DLL; GPU triangle lists, original DDS mip chains (DXT1/3/5 and matching 32-bit BGRA), recovered six blend modes, candidate depth/alpha and bounded stencil handling. WPF `D3DImage` presents the native surface. No game shader bytecode execution or complete native compositor yet.
- `Reference/`: retained Stage 225 logic, compiler, parser, and reusable rendering preparation modules adapted to Node.js; `worker.js` is the new browser-free JSON request/response adapter. It does not execute game code. No HTML, WebView2, DOM, Canvas or Chromium required. The transition still depends on Node.js. Do not remove it until C# ports pass parity tests.
- `Tests/headless.js`: runnable regression test for the headless compatibility backend using actual game assets. `Tests/Program.cs`: independent C# inventory and base-position export parity test against the reference backend and stored test oracle.
- `evidence/`: actual headless results, exit status and log from this development run. No Windows UI screenshots or GPU captures were produced.

## Build and run on Windows

Prerequisites:

- Windows x64, Visual Studio with .NET desktop development and Desktop development with C++ workloads (MSVC x64 and a Windows SDK).
- .NET 10 SDK and Windows Desktop Runtime (or change all three project targets and the build output path together to a supported compatible target).
- CMake 3.20+ with an available Visual Studio generator for the installed MSVC version.
- Node.js 22+ on PATH (or set `DSF_NODE` to an absolute path for application execution). No npm install is required.

From the extracted folder, open PowerShell:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

If CMake selects the wrong generator, select the installed Visual Studio generator with `-Generator`. For an alternative configuration use `-Configuration Debug`. The script builds the native DLL, managed solution, publishes the desktop app to `build/app`, and copies the native DLL beside the managed binaries. The Visual Studio solution can also be opened directly; the native DLL must be built and placed next to the executable for rendering. The C++ backend is built via CMake rather than a separate `.vcxproj` in the solution.

Start `build/app/DSF.MenusMaster.Editor.exe`. If the native DLL cannot load or render, the editor reports that problem and shows diagnostic 2D geometry outlines rather than silently presenting a claimed native result. GPU support, device recovery, window resizing/DPI, actual rendering accuracy and build success require Windows validation.

## First acceptance test

1. Open a copy of the exact retail PC `GUI_FrontEnd.fchunk` (29,372,416 bytes, SHA-256 `f122dea701d468424bdb07a44262aed5c2da11f34ed1688b97418853be279d28`). Original file names may differ; authentication is based on bytes, not name.
2. Add the available original `Fonts.fchunk`, `loc.sp` and `global.fchunk` through the dependency picker. Select `Main Menu`. Inspect the status: it reports omitted drawing paths and texture upload failures. Select authored pose or a scene and frame.
3. Locate `Text.MainMenu_StoryMode` in the hierarchy. Change its local coordinates or drag a supported visible 2D object in the stored pose. Queue the layout edit; propagation of verified static scene positions is on by default.
4. Open Navigation, choose `button5`, select `PC_Settings_Audio`, queue the destination edit. These are existing same-segment targets. In Logic, select a supported expression and atom or donor call. Do not invent native signatures or force disabled edits.
5. In Compile, review pending operations and compile/reopen. The transaction applies existing authenticated Stage 225 guards. The WPF code independently opens the generated file with the new C# parser and compares its hash to the compiler result.
6. Save a journal and export the edited file to a separate location. To resume, open the exact original and load the journal. Undo/redo operates on compiled revisions. One structural operation per transaction and page-scoped pending edits are current UI limits.
7. Check the preview and test in-game only using a backed-up installation or separate mod folder. No generated game package is bundled, and no files in the installation are replaced by the application.

## Run verification

A resource directory containing the seven exact audited packages plus the three dependencies is required. File names accepted by test helpers are the original upload names or their unnumbered equivalents. The full expected SHA-256 list and counts are in `evidence/headless-results.json`; tests authenticate those hashes. Keep `menusmaster.sp` in the directory alongside the FCHUNK files.

```powershell
node .\Tests\headless.js 'D:\DSF_Resources' .\build-headless-results.json
dotnet run --project .\Tests\DSF.MenusMaster.Parity.csproj -- 'D:\DSF_Resources' "$PWD"
```

Or provide `-Resources 'D:\DSF_Resources'` to `Build.ps1` to execute both after compilation.

The console C# parity test compares package SHA-256, page and object counts, block and texture counts, page/object identities, parent links, private position/scale flags, private matrices, texture offsets/dimensions, and the original fixed-size position exporter output hash. This test has **not** been run in the current environment. If it fails, do not relax structural guards to make it pass: use the JavaScript inventory and exact original bytes to resolve the mismatch.

## Actual completed headless verification

The test ran on Node v22.16.0 under Linux with original retail PC assets. Exit code 0.

- Seven packages, 330 menu pages indexed; 15 geometry-packet checks; six camera-bearing packet cases; validated finite vertex values, primitive counts, texture links and extracted DDS byte hashes.
- Main Menu packet: 1,842 vertices, 163 draw packets, five textures; unsupported content is explicitly reported.
- Original Story object drag: 64 x 32 preview pixels converted into the expected parent-relative normalized coordinates.
- Combined layout, sound-event logic and navigation edit passed, re-parsed Settings destination `PC_Settings_Audio`.
- Clone of an eligible BonusContent sprite on a verified output passed; new journal replay produced the identical output bytes.
- An existing Stage 225 two-step journal replayed to the same recorded SHA-256 (`34ec84009bc20d8e5a4c82dc9b3d9fac2026513c1b91dfece880c150189f381a`).
- Three negative cases rejected: untrusted source, invalid destination, tampered journal hash.
- Stage 81 reference export generated the expected binary hash for the separate C# position compiler parity test.
- 215 callback registration records loaded from the previous verified catalog (including aliases and host registrations).

These are **headless preparation / reference compiler tests**, not proof of the C# parser, Windows UI, Direct3D GPU output or native game behavior. The full historical regression suite was not rerun. The environment had no .NET SDK, Windows runtime, or MSVC, and SDK download was unavailable. The managed and native code are supplied for compilation and testing, not as verified Windows binaries.

## Stage coverage and remaining work

| Stages | State in this preview | Outstanding |
|---|---|---|
| 226–230 | Solution, WPF shell, independent C# core source | First Windows build |
| 231–235 | C# inventory port and parity harness; headless seven-package inventory verified | Run C# parity; expand scene/action/resource types in C# |
| 236–240 | D3D9Ex native DLL source, D3DImage interop, DDS upload | Build, GPU output and device/driver validation |
| 241–245 | Browser-free packet generation, 2D/3D geometry, bounded blend/depth/stencil | Original shader bytecode, constants, render passes, state-matched comparisons |
| 246–250 | Native layout inspector and queued drag/edit, authored scene frame sampling | Test WPF UI; live preview, snapping, resize handles, dynamic content and full animation arbitration |
| 251–255 | Logic and navigation panels using existing Stage 225 safe editor | Windows UI testing, typed signatures, broader action authoring |
| 256–260 | Headless compiler/journal bridge and reference parity; independent C# base position source | Full native C# compiler, safe structural serialization port and parity |
| 261–270 | Existing bounded sprite/text operations preserved | Full button and hierarchy duplication; not implemented in this batch |
| 271 | Test plan | Game validation, Windows GPU captures and production release |

Prioritize the Windows build and C# parity before expanding features. Then migrate resource/geometry preparation and compiler piecewise, retaining Stage 225 as a binary oracle. A GPU viewport without correct native draw lists, shader constants, dynamic resources and scene state cannot guarantee pixel-equivalence. Full button cloning remains the outstanding structural feature; this checkpoint intentionally does not claim it is solved.

The initial renderer omits unsupported masks, cameras, objects, fonts and texture formats; source status and evidence report these omissions. Native page activation, original game shaders, Garage background rendering, Stage 165 coordinated dynamic browser preview, generalized 3D selection/manipulation and complete shader/material composition have not been ported. Performance is not measured; a new Node process per request and re-uploading textures on render are transitional design choices.


## Managed journal checkpoint
See `README_WPF_MANAGED_JOURNAL_UPDATE.md` for bounded managed journal replay and the focused Windows parity command. Production exports still use Node.

## Managed authored scenes and scheduling

See [README_WPF_MANAGED_SCENE_UPDATE.md](README_WPF_MANAGED_SCENE_UPDATE.md) for the experimental authored scene/frame preview, mask/zone scheduling, page layer traversal, scalar activation diagnostic, evidence, and dedicated parity commands. The production viewport and export backend remain on the JavaScript reference path pending managed parity. No native GPU validation is implied.

## Managed inspector checkpoint

See `README_WPF_MANAGED_INSPECTOR_UPDATE.md` for the latest managed-only inspector, visual move, journal history and test commands. The Windows build and managed runtime parity are still outstanding.

## Managed lifecycle and chapter population checkpoint

See [README_WPF_MANAGED_LIFECYCLE_UPDATE.md](README_WPF_MANAGED_LIFECYCLE_UPDATE.md) for ordered read-only action sequences, opt-in text-resource resolution, bounded channel projection and the exact primary ChapterSelect five-label fixture. The managed-only build remains the preferred experimental Node-free path. C# and GPU execution remain unverified.

### Managed transform authoring update

The managed workspace now includes **Rotation / anchor**, a bounded numeric 2D authored transform editor with compiled candidate preview. See [README_WPF_MANAGED_TRANSFORM_UPDATE.md](README_WPF_MANAGED_TRANSFORM_UPDATE.md) for the original matrix convention, ownership restrictions, journal compatibility, verification evidence and the `--managed-transform-only` test. This update does not require JavaScript at runtime. Windows compilation and C# parity are still outstanding.

### Managed HDR pass laboratory update
See [README_WPF_MANAGED_HDR_PASS_LAB_UPDATE.md](README_WPF_MANAGED_HDR_PASS_LAB_UPDATE.md) for the bounded CPU original HDR shader evaluator, explicit synthetic reduction chain, and focused parity suite. Native ABI unchanged; not a native HDR compositor.

### Managed HDR extended update

The CPU HDR pass lab now supports all 31 captured processing steps within an explicit bounded single-level fixture profile, including vertex texture reads and the final pass's structured edge-search control flow. Optional software target-format round trips cover all four captured target formats, with an R32F reduction-chain experiment. See [the HDR extended development report](README_WPF_MANAGED_HDR_EXTENDED_UPDATE.md). Managed/native execution and native surface ownership remain unverified.

### Managed GUI state replay update

The original 30-name/34-slot render-state dispatch and caller-side parameter application are now authenticated. The managed material inspector exposes ordered integer state replays and a separate forced reset sequence. See [the development report](README_WPF_MANAGED_GUI_STATE_REPLAY_UPDATE.md). Normal viewport and ABI unchanged; managed/GPU execution remains unverified.

### Managed GUI compiled effect base
See [README_WPF_MANAGED_GUI_COMPILED_BASE_UPDATE.md](README_WPF_MANAGED_GUI_COMPILED_BASE_UPDATE.md) for the latest bounded effect-base and material elision investigation, inspector and tests. The ordinary viewport is unchanged.
