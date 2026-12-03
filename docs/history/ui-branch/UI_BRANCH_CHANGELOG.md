# UI branch changelog

## v0.77.0-ui.1 — A: workspace shell

- Replaced action tabs with File, Edit, View, Object, Animation, Logic and Tools menus; all 59 original command registrations retained exactly.
- Reordered the existing quick toolbar and added Ctrl+O, Ctrl+S, Ctrl+Z, Ctrl+Y, Ctrl+F. Text-edit undo/redo remains local.
- Combined page browser and hierarchy into a resizable left column; widened the inspector; collapsed creation tools into an expander.
- Added shared OS-color-aware WPF style resources and a page row template with names, version, offset and count. Full identifiers remain in tooltips.
- Replaced full-height source and operation diagnostics with compact status plus expandable output. Full viewport diagnostics remain in Preview. Draft review opens on staging/restoring, and the two bottom expanders are mutually exclusive.
- Preserved transaction compiler, journal formats, renderer, tests and original resource evidence. No new binary capability is claimed.
- Windows build and usability test are required before proceeding to B. Dark theme, further hierarchy improvements, viewport zoom/pan, timeline/logic restructuring and performance measurements are deferred.

## v0.78.0-ui.1 — B: hierarchy and page navigation

- User reported v0.77.0-ui.1 builds, launches and renders the menu with dependencies. A initial Windows checkpoint passed; further theme and diagnostic presentation refinements remain.
- Added name-first hierarchy, type glyphs, technical labels, ancestor-aware filtering, pinned selection, match counts, expansion controls, breadcrumb and object-search shortcut.
- Added page count, clear filter and revision-scoped back/forward history; filtering keeps the current page and preview intact.
- Source/archive verification only. Next recommended Windows test after C. No Core, Native, Tests, evidence or tools changes.

## v0.79.0-ui.1 — C: viewport interaction

- B Windows screenshot: build/launch, page filtering, glyphs, selection properties, rendering confirmed by user; hierarchy search and navigation history still need interaction checks.
- Added display-only viewport camera with cursor-centered zoom, fit/100%, focus bounds, middle/Space-drag pan, capture guards, resize behavior and scale-compensated overlays. Preserved game-space selection, placement and guarded edit proposals.
- Shortened preview headline/status while keeping full renderer diagnostics in Preview, tooltip, Output and diagnostic export. No changes to native rendering or shared compilers.
- Windows checkpoint C required; no compiled or runtime validation of C performed here.

## v0.80.0-ui.1 — D: property inspector and contextual editing

- C user Windows checkpoint: build, launch, render, zoom, both pan gestures, object selection, focus and fit confirmed. Dragging/resizing not tested.
- Structured inspector with explicit writable/protected field status, axis labels, lazy rotation/anchor inspection, read-only resource details and collapsed technical identifiers.
- Explicit edit-mode toggle, reason for disabled manipulation, shortcut to the existing stored-pose renderer, contextual proposal controls with stable viewport extent.
- Existing move, resize, group and journal handlers retained. No shared binary or renderer changes. Windows compilation and editing tests pending; recommend checkpoint E.

## v0.81.0-ui.1 — E: object creation and resource browsing

- Added a searchable style library and two-pane creation dialog with source details, optional bounded DDS thumbnail, explicit style-position reset and page-link destination filtering. Preserved placement identity, compiler inspection and journal calls.
- Added resource browser (textures, resolved fonts, localization, mesh-object references) with search, provenance/conflicts, raw DDS thumbnails, current-page consumer selection and guarded original DDS export. No new resource mutation.
- Added direct creation menu commands, resource entry points, authoring eligibility feedback and corrected workspace version title (the previous D source still displayed C's title).
- No Core, Native, Tests, evidence, tools or shared version changes. Windows checkpoint E includes D and C manipulation testing; compiled verification pending.

## v0.81.1-ui.1 — E packaging hotfix

- User reported managed-only source audit rejected the accidentally included offline DDS Python model. Remove it from repository; preserve it in a separate external archive only. Keep the original contract and allowlist unchanged.
- Update editor version/title; no feature changes. E Windows checkpoint still pending.

## v0.81.2-ui.1 — D/E Windows feedback hotfix

- User confirmed inspector, editable pose, move proposal, texture/font and mesh browsing, and text creation. No staged edits existed in the reported draft-control failure; genuine no-op status bug corrected. Pending-draft execution not yet tested.
- Contextual draft button states, queue guidance and explicit no-op status; bounded legacy packed RGB thumbnail support with mask diagnostics. No shared binary changes. Proceed to F after focused checks (or combine with G checkpoint).

## v0.82.0-ui.1 — F: animation workspace and ordinary history

- Horizontal timeline, filtered keyframe sheet, time zoom and existing curve/key controls.
- Normal undo/redo panel; atomic drafts moved behind advanced editing.
- Existing validated journal history and compiler retained; Windows testing pending.

## v0.83.0-ui.1 — G: logic and callbacks

- Horizontal logic workspace, direct-link diagram/filter, event and expression search, observed callback catalog and template search.
- Existing guarded logic edits and journal preserved; normal history labels improved.
- Windows checkpoint G includes F and D/E hotfixes.

## v0.84.0-ui.1 — H1: workspace sizing

- v0.83.0-ui.1 Windows checkpoint: user confirmed history, resources, timeline, logic and navigation. Animation/logic authoring not exhaustively tested.
- Single bounded resizable bottom dock; separate creation tab; compact hierarchy tools; viewport space reserved. Source checks passed; Windows checkpoint deferred to H2.

## v0.85.0-ui.1 — H2: direct manipulation

- Axis gizmos, bounded root local-axis resize, release-to-apply and optional manual review.
- Preserve guarded compiler/history; restore editing on eligible refreshed revision. Windows checkpoint H1/H2 pending.

## v0.85.1-ui.1 — H2 feedback hotfix

- Windows H1/H2 checkpoint: 8/12 confirmed; resize propagation rejected by existing compiler. One-click stored-pose editing; explicit stored-scale-only retry on the exact refusal. Core unchanged.

## v0.86.0-ui.1 — H3 animation and logic controls

- Named animation channels, compact transport, previous/next key, marker selection and guarded horizontal retiming.
- Logic category filters, readable static summaries, contextual navigation and technical detail folding. Windows verification pending; no Core/Native changes.

## v0.87.0-ui.1 — H4 rendering performance

- Main workspace retains compatible GPU devices/textures; clears stale frame/recovery identities; resets on incompatible profiles, front-buffer loss or failure. Cold comparison switch and measured GPU-path counters. Static curve geometry retained during scrubbing. Windows parity/performance pending.

## v0.87.1-ui.1
Playback defaults to live preview; preserve previous frame during compatible refresh with invalid eligibility; report edit/rebuild and refresh timing; preflight visual resize constraints. Windows retest pending.

## v0.87.2-ui.1
Editor-side edit profiling and defer inactive pane reloads; Windows tests pending. Full Core journal replay retained.

## v0.87.3-ui.1
Windows v0.87.2 measurement: 4,787 ms edit; 4,207 ms journal append. Dedicated live playback scheduler, responsive transport, adaptive bounded requests and dope-sheet static drawing cache implemented. Windows playback verification pending.

## v0.88.0-ui.1
Windows v0.87.3-ui.1 playback checkpoint 10/10; 23.9 FPS and 1,793 frames with one device. Fluent themes, icon toolbar, one-click composed preview, local preferences, automatic timeline loading and playback speed settings implemented. Windows verification pending.

## v0.88.1-ui.1 — Theme and automatic page preview feedback

- Windows feedback: partial dark mode, automatic timeline load works, keyframe edit latency unchanged. Remove conflicting implicit styles, compact transport, persist Auto preview, serialize automatic composed preview with timeline reads. Windows retest pending.

## v0.88.2-ui.1 — Top-level menu contrast hotfix
User confirmed automatic page preview, its opt-out, animation playback and editing on v0.88.1. Top-level menu labels invisible in Dark despite functional submenus. Explicit dynamic foreground on top-level header TextBlocks and MenuItems; remove fixed height, preserve framework template and commands. Windows retest pending.

## v0.89.0-ui.1 — Final refinement and integration candidate
Windows v0.88.2-ui.1: menu labels visible, oversized headers remain. Add compact opt-in top-level header template; native MenuItem control and framework submenu styles preserved. Audit exact v0.76.4 ancestor and package Editor-only cumulative patch; Windows final acceptance pending.
