# Current development candidate: v0.94.2

The bitmap font workspace is available under **Tools → Bitmap font workspace**. It inspects all three authenticated stock fonts and authors bounded replacements and insertions for Agency FB 30pt. Grayscale PNG import uses a selected stock glyph as the metric template. Export independently replays the staged edit set against authenticated stock bytes and publishes a new Fonts dependency outside the game installation. Existing language coverage is the priority. Font edit history is local to the dialog. The GUI journal retains its existing schema and trust model.

See [v0.94.2 release and verification](../releases/v0.94.2.md), [binary findings](../../evidence/v0.94.2-bitmap-fonts.json) and [ROADMAP.md](../../ROADMAP.md). Native in-game lookup for inserted glyphs and WPF/GPU smoke testing are separate acceptance tasks. Generalized object creation remains the next feature milestone.

## v0.94.1.1 handover

The original v0.94.1 handover follows verbatim. v0.94.1.1 changes development setup and assembly version only; functionality and historical acceptance status are unchanged. Use this repository directly, not the older ZIP. Read `VISUAL_STUDIO.md` and `ROADMAP.md` first. The next feature milestone remains v0.94.2. Run the existing Windows build and AD regression gate before feature work.

---

# Driver: San Francisco — MenusMaster WPF editor — continuation from v0.94.1

I am moving development from a long ChatGPT conversation to a fresh context. Use the attached `DSF_MenusMaster_WPF_v0.94.1.zip` as the exact current source baseline. Do not restart completed research. Inspect the actual source, README files, tests and evidence before implementing changes. The next development milestone is **v0.94.2 — Bitmap font resource investigation and bounded glyph/atlas authoring**.

## 1. Objective and non-negotiable scope

Build a comprehensive standalone visual MenusMaster FCHUNK editor for Driver: San Francisco retail PC. The editor should reproduce the original menus accurately, edit properties/appearance/hierarchy, create and delete objects and pages, create functional navigation/buttons, edit animation/scenes and conditions/native callbacks, manage resources, transfer objects/subtrees/animations/pages between packages, and rebuild valid game-compatible packages.

- Primary target: retail PC AD, SDF 173 / 0xAD. AB (SDF 171 / 0xAB) and GUI_SplitScreen are secondary and must not block AD completion. Preserve existing AB work. Xbox compatibility is not required.
- Final authored assets must work with stock Driver.exe, without any ASI. Do not confuse this project with my other SplitScreen restoration, 150-car spool or multiplayer backend projects.
- Architecture: C#/.NET 10/WPF, native C++ Direct3D 9 renderer, managed parsing, compilation and verification, atomic journal reconstruction, managed undo/redo. JavaScript has been removed. Do not add JS or Python runtime/build dependencies. Independent external verification scripts are fine; preserve the repository's existing dependency contract.
- Preserve source authentication, exact identity/hash chains, relocation, ownership, bounds and compiler verification. Do not bypass limitations merely to make an editor control appear functional. Preserve existing journals and authored projects.
- Use numeric semantic-style versions and descriptive milestone titles, no ambiguous SC/RC labels. Continue v0.94.2, v0.94.3, etc.; v1.0.0 only after comprehensive validation.

## 2. Baseline and acceptance status

Current source: v0.94.1, 1,003 files in the release ZIP. It is an implementation candidate, not a fully validated release. v0.93.4 is the latest Windows-tested milestone: user said it looks alright when opening GUI_FrontEnd directly from the game installation. v0.94.0 and v0.94.1 have not been tested on Windows. Do not infer comprehensive localization, language switching or all dependency role checks from this brief smoke test. v0.93.3 was reported to load; detailed localization authoring testing was deferred. v0.92.1 page-state separation and button-state preview were confirmed in screenshots.

The prior assistant environment lacked the .NET SDK and Windows runtime. Source changes, independent binary investigation, ZIP integrity and exact patch equivalence were checked; new managed tests were written but not executed there. Do not report those as passing managed builds/tests. Re-check environment in the new chat; run actual tests if possible. Stock-game acceptance of new localization IDs, imported textures, private meshes/materials and all new authoring outputs remains pending.

## 3. Earlier architecture and UI work (through v0.90.0)

The original main development branch reached v0.76.4. The v0.77.0-ui.1 to v0.89.0-ui.1 UI branch completed its scoped A–H UI roadmap (shell, navigation, viewport, inspector, creation/resources, animation, logic, performance). It was integrated as v0.90.0 using the exact v0.76.4 ancestor; original Core, Native and Tests files were preserved at that integration. No newer independent main snapshot was located then. The UI branch is no longer separate. Do not restart the A–H roadmap.

Existing functionality includes:
- Fluent Light/Dark themes and classic compatibility theme, compact menu bar, persistent preferences, resizable Animation/Logic/History/Output workspace, searchable hierarchy, contextual/collapsible technical controls.
- Wheel zoom, MMB or Space+drag pan, Fit/Focus selection, viewport and hierarchy selection, explicit edit selection mode, XY movement and bounded scaling gizmos, auto-apply on release, Escape cancel, ordinary undo/redo, separate editable stored pose. Some animated/shared transforms and scale cases are intentionally protected.
- Timeline/dope sheet, scene/channel selection, authenticated names (unknown numeric channels retained), curve editor, eligible private keyframe time dragging, numeric key/interpolation editing, Play/Pause/Stop, speed multipliers, previous/next frame/key, automatic page/timeline preview, async frame scheduler and configurable FPS cap. Assumed 30 FPS timebase is NOT authenticated native timing.
- Logic workspace: direct navigation, incoming/outgoing links, button/event IDs, searchable native callbacks, expression filters, separate conditions/commands, bounded authoring. Navigation graph is not a full native execution simulation.
- Original resource thumbnails, DDS export, font atlas and mesh inspection. Earlier compilers cover more bounded operations than the ordinary UI exposes; inspect them rather than rebuilding from scratch.
- Normal completed edits auto-commit to undo/redo; underlying atomic verified journal remains. User prefers this over prominent draft/commit/discard UI. Advanced drafts may remain available.
- Rendering: automatic composed page preview, opt-out, stored pose for editing, advanced diagnostics, native D3D9 device/texture retention. Stored pose, composed and timeline paths intentionally differ. Earlier Windows playback ~23.6–23.9 FPS, 1,793 frames, one D3D device creation, zero releases/cache clears, 5/5 textures reused, no upload failures. CPU frame preparation ~15–24 ms, GPU submit/WPF lock ~1.4–3.5 ms. Cold/warm framebuffer equivalence remains outstanding. DSF_MM_DISABLE_GPU_REUSE is available for comparison.

## 4. Performance development (v0.91.0–v0.92.0)

v0.91.0: compiler-owned trusted incremental append replaces replay of all prior transactions on ordinary commits. Preserve authenticated predecessor identity, exact journal prefix, private immutable/defensive working bytes, independent replay for import/save/export, atomic success/failure, branching and proof checks. Relevant files: Core/ManagedJournalAuthoring.cs, Core/ProjectJournalCompiler.cs, Editor/ManagedWorkspace.cs, Editor/ManagedWorkspaceViewport.cs. Do not introduce caller-controlled trust flags.

User observed keyframe edit 1,803 ms total (append 1,193 ms; preparation 199 ms, compile 753 ms, finalization 241 ms; zero prior replay), previously ~5,000 ms total. Undo 5,991 ms, independent replay 5,201 ms.

v0.92.0: compiler-owned verified LRU cache up to 8 snapshots, 192 MiB accounted binary + journal text budget (not total process RAM). AD ceiling increased 12→64 transactions, existing aggregate cap 64 operations, atomic sequence cap 16, journal cap 4 Mi characters, append 1 Mi characters, package 128 MiB. AB remains 12. Cache hits reauthenticate external donor dependencies; misses independently replay; import/save/export still full replay; exact journal identity prevents branch aliasing. No disk cache.

User measured warm undo 772 ms, redo 789 ms, restoration ~27–28 ms, six cached snapshots ~168.1 MiB, more than 12 transactions worked. Text creation still 6,838 ms total (journal compile 3,830 ms, prep 262 ms, finalize 229 ms, zero replay). Earlier v0.89 text creation total 47,982 ms included dialog time; not computation. Nested timing stages may overlap. Do not optimize GPU or tiny timing differences ahead of missing features. User explicitly prefers feature development now; revisit creation compiler latency in v0.94.4. Repeated parsing, preparation/finalization and rebind costs remain candidates; measure them separately.

## 5. Page-state preview (v0.92.1)

Root cause of simultaneous highlights: composed preview used null Timing/Scene so all stored scheduled states drew together. Existing authored timing and eligibility were exposed via WorkspacePreviewPolicy, ManagedWorkspace, ManagedPreview and RenderGeometry. Page state dropdown: Main — end (default), Main — start, All stored states. Explicit View > Preview button state… uses main end plus bounded event/phase; opt-in scene mask guard suppresses masked consumers without prepared producer. User confirmed the distinction and button-state preview works on Main Menu; wants refinements later, not now.

Independent original FrontEnd check: Main Menu 65 objects/39 main members/24 eligible; seven simple action-0 events each add a single highlight. PC_Settings_Audio 86 objects/76 main/61 eligible, excludes simultaneous select/deselect/back highlights. Complex slider/focus events, native initial focus, runtime callbacks, layer scheduling, timeline visibility and discrete activation remain incomplete. This is eligibility evidence, not framebuffer proof. Stored-pose edit rendering deliberately unchanged.

## 6. Localization (v0.93.0–v0.93.4)

v0.93.0: searchable existing localization ID assignment for eligible text objects and text-based buttons (generic/navigation/back), reference tracking, validation of canonical numeric ID: values. Existing literal ASCII path preserved; direct Unicode literal CResText authoring remains unsupported. Stored IDs resolve via separate localization resources. Original English loc(2).sp has 2,028 IDs in 14 tables; global(2).fchunk has 4,537 in 1 table. No overlapping IDs in the original pair. ID:236686 resolves to EXIT.

v0.93.1: Tools > Edit localization package… supports staging translation replacements, independent export without modifying original. Rebuilds UTF-16LE pool and lookup offsets within fixed enclosing allocation. CHNK > SPOO > NONR > SLRR (SLRH header/count, SLRC numeric ID+offset records, SLRS string pool); preserve outer allocation, SSIC/SSLP, BINF and special 16-byte padding in one table. Independent model byte-exact no-op/inverse round trips; long/short Unicode edits, capacity rejection. Available growth varies by table (loc ~138–3,894 B, global 1,236 B in original fixtures). No unrestricted spool growth. Native format/control token handling not fully validated.

v0.93.2: create numeric IDs, sorted insertion, count and lookup/pool alignment reconstruction, collision checks against both active packages, reject duplicates or excess growth. Suggested ID start 250000 (not a proven reserved namespace). Highest original IDs: loc 248949, global 249144. Each new lookup record 8 bytes plus UTF-16LE string and alignment. Independent model 27 positive / 12 rejection cases. Stock native lookup of new IDs not yet proven.

v0.93.3: Tools > Localization workspace… combines active pair, searches ID/text/source, stored references, table capacity, selected-object font coverage, edit/export/activate separate localization copies, direct assign to selected text. GUI assignment uses journal undo/redo; localization package transactions are separate. Validate staged edits before export. Dependency paths not saved in GUI journal. User reported it loads; detailed testing deferred.

v0.93.4: install-aware auto-discovery from opened GUI path (up to 5 ancestors), optional remembered root via File > Choose game installation… for copied packages; bounded scans, ambiguous files not guessed, manual shared overrides take precedence. Auto roles: Fonts.fchunk, authenticated SfxSprite.fchunk/SfxMisc.fchunk/gui.sp, complete loc.sp+global.fchunk pair from same Locale language folder. Other GUI packages, menusmaster.sp, EBoard.sp and modded variants remain manual. Not a complete resource identity dependency graph.

Language dropdown selects complete installed Locale/<language>/ pair, validated together before activation, same ID in different languages is normal. Raw IDs checkbox in composed and explicit button-state preview only. No journal mutation on switching. Read-only Compare languages… window lists missing or unreadable profiles. Prefer saved language then English then single available profile. Genuine non-English resources not independently analyzed; synthetic second language fixture used. Batch multilingual authoring, language fallback, project dependency manifest, unrestricted spool growth, full localization native acceptance remain outstanding; defer unless necessary.

User's current paths: editor `E:\_DSF Mods\ai repos\DSF.MenusMaster.WPF\build\app`; game `E:\Games\Driver San Francisco Hook Test`; GUI `E:\Games\Driver San Francisco Hook Test\media\GUI_FrontEnd.fchunk`. This is in-installation package discovery even though editor exe is elsewhere. Standalone copied GUI with remembered root remains untested and not a blocker.

## 7. Resource management (v0.94.0–v0.94.1)

v0.94.0: direct private DDS import and registered sprite texture-region assignment in Resources browser; reuses existing compiler/journal paths, no new binary-writing implementation. Private resource fork for selected sprite, not global replacement of shared texture. Inventory shows owners and references. DDS import DXT1/3/5, 4–2048 pixels, <=512 KiB, one mip; no DX10 or PNG/JPG import yet. Materials inventory exposes name, UID, owner/offset, passes, shader technique/effect and parameter counts. Independent scan of four GUI packages and Fonts: 248 texture occurrences (Online 96, FrontEnd 81, SinglePlayer 51, Permanent 17, Fonts 3), 25 materials and 90 passes. Occurrences not globally unique identities. Existing core compiler and native renderer unchanged.

v0.94.1: select eligible CObjectMesh2D, Resources or Appearance/resource > Browse/edit resources > Edit target mesh/material. New local-space wireframe up to 2,048 triangles, numeric referenced vertex XY/RGBA staging, inspect all passes, edit existing decoded integer states in eligible ordinary/stencil-test passes. Supported states: rs_cullmode 0–2, rs_alphafunc 0–7, rs_alpharef 0–65535 (engine domain, D3D ref shifts >>8), rs_alphablendenable 0–1. Stencil-writing/unknown states protected. One atomic meshForkEditV541 step, fork-only meshResourceForkV540, normal commit and undo/redo. Existing compiler enforces authenticated donor, resource ownership, bounds, winding and reconstruction. Already forked mesh cannot be repeatedly edited with this path. No topology/3D/shared material editing; new materials outside original GPU authentication. Independent source checks for 3 historical cases: Msh.yellowBarUnderline (16 vertices/20 tris; combined and material only), selected (8 vertices/10 tris; geometry only). Independent model applied edits in memory; did NOT regenerate new output packages. Managed regression group uses historical independently established output hashes, not executed here. Reference evidence/v0.54.1-mesh-edit-reference.json. See README_WPF_v0.94.1.md.

User asked what mesh editing contributes. Agreed direction: retain current bounded mesh editor as an advanced feature, do not spend more milestones on dragging vertices, topology, full 3D modeling or advanced materials. Primary goal is a menu editor, not Blender. Understanding geometry is essential for rendering, but unrestricted editing is lower priority than functional pages/buttons, animations, transfers, fonts and textures. Potential external mesh import/export later.

## 8. Immediate next milestone: v0.94.2 — bitmap font investigation and bounded authoring

Original Fonts.fchunk was decoded independently during v0.93.3: three FNTD fonts, IDs 671481DF (819 glyphs), 6FFB8415 (186), 0A406ED7 (10). The two large fonts contain the usual Hungarian accented characters but lack Ő, Ű, ő, ű. The third is a small ten-glyph font. Localization UTF-16 storage is already implemented, but correct text rendering requires font atlas/metadata coverage. Example phrase Árvíztűrő tükörfúrógép reveals missing characters. Selected-object diagnostics already use existing renderer glyph/spacing rules. See evidence and README_WPF_v0.93.3.md. Verify these findings directly rather than assuming arbitrary codepoint/texture layouts.

Investigate existing font parsers and atlas texture representation, FNTD fields, codepoint lookup ordering, glyph metrics/advance/UV/spacing/kerning if present, atlas pixel format/compression and allocator/CHNK ownership. Determine safe bounded authoring (replacement or new glyph insertion) with no unintended modification to other glyphs or references. Preserve existing font resource identity and compiler/runtime safeguards, do not assume there is free atlas space without proving it. The four missing Hungarian glyphs are a concrete target, not a requirement to invent a font from scratch. If new glyph insertion is not yet provably safe, implement a useful bounded compiler/inspector and explain the actual blocker. Prefer independently validated reconstruction against original Fonts.fchunk and add managed regression tests. Avoid claiming stock-game compatibility until tested. No extra ASI or runtime dependencies. Proceed directly, do not stop at a generic plan.

## 9. Updated roadmap (supersedes earlier v0.90 handover roadmap)

- v0.94.2: font investigation and practical bounded glyph/atlas authoring.
- v0.94.3: generalized object creation (more supported types, resource selection, structural operations; inspect existing compilers first).
- v0.94.4: measured single-transaction/object creation performance optimization. Preserve journal safety.
- v0.94.5: resource integration, ownership/dependency diagnostics and combined Windows acceptance checkpoint. Arbitrary native dependency resolution may require later research; do not make all packages auto-load.
- v0.95.0: animation and scene authoring, native timebase, channels, transforms, activation/reset/scene propagation.
- v0.96.0: native logic and functional menus, conditions, callback/event authoring, real navigation/new functional pages. Stock-game tests for native behavior.
- v0.97.0: cross-package object/subtree/page/animation/resource transfer, reference remapping and dependency closure.
- v0.98.0: remaining visual and structural fidelity, shaders/materials, masks, cameras, 3D composition, page-state refinements. Reassess known research/evidence; no arbitrary completion percentages.
- v0.99.0: integration, regression coverage, project persistence/export, release hardening.
- v1.0.0: comprehensively validated retail PC AD editor, stock-game-compatible outputs. AB/SplitScreen revisited separately.

This roadmap is adjustable with evidence; do not let advanced resource editing or performance tuning displace higher-value functionality. Previously deferred issues include full journal replay acceptance, exhaustive regressions, framebuffer equivalence, stock-game validation, native timing and focus, unrestricted fonts/localization storage, and project-level dependency persistence.

## 10. Release and validation workflow

Deliver actual updated repository and patch ZIP for meaningful milestones, development README, changed-file manifest, verification report and evidence where relevant. Authenticate exact baseline, verify ZIP integrity and exact patch overlay byte equivalence. Name releases with numeric versions. Explicitly state which tests were actually run, which were independently modeled, which are static, and which remain pending. Do not treat archive checks as C# build verification. No fake percentage estimates. Prefer substantive progress per response; don't request manual testing every intermediate release. Say whether to continue without downloading, download for focused test, or download for major acceptance checkpoint.

Windows build (repo root):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

AD acceptance:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -AdOnly -Resources 'E:\Games\Driver San Francisco Hook Test'
```

Optional targeted current resource tests (unexecuted in prior environment):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -AdOnly -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('Resource browser private mesh and material authoring','Private mesh geometry and material state editing','Resource browser private sprite authoring')"
```

Localization tests: `Localization package reconstruction`, `Localization new ID insertion`, `Localization workspace and font coverage`, `Stored text compiler`, `Installed dependency and language profiles`, `ManagedDiscoveryTests.Run`. History: `ManagedJournalAuthoringTests.Run`. Existing reports have exact commands and limitations. Windows 10 19045, Visual Studio 18/2026, MSVC 19.51, .NET 10.

## 11. Files to bring into new chat

Essential now: `DSF_MenusMaster_WPF_v0.94.1.zip` and original `Fonts.fchunk`. This handover file. Original English `loc(2).sp`, `global(2).fchunk` and `GUI_FrontEnd(10).fchunk` are high priority for end-to-end testing and font binding investigation. Use these exact known original variants rather than arbitrary modified versions. Optional later: `GUI_Online(3).fchunk`, `GUI_SinglePlayer(3).fchunk`, `GUI_Permanent(3).fchunk`, `GUI_FilmDirector(2).fchunk`, `menusmaster(6).sp`, `gui(4).sp`, `SfxMisc(5).fchunk`, `SfxSprite(5).fchunk`. Genuine matched German or French loc.sp/global.fchunk pair helpful for future multilingual tests, not essential to font milestone. Distinguish languages when uploading. GUI_SplitScreen(4).fchunk secondary. Existing README/evidence/tests are inside repository; separate previous patch archives are unnecessary when using latest full ZIP. Do not require redundant uploads if exact accessible files can be recovered from library.

Start by inspecting the attached v0.94.1 archive, confirm version and existing font implementation, authenticate Fonts.fchunk and proceed with v0.94.2. If a necessary input is missing, identify exactly what is missing and why; do not restart already completed research.
