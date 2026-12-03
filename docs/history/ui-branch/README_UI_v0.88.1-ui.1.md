# v0.88.1-ui.1 — Theme consistency and automatic page preview

Base: v0.88.0-ui.1; common upstream v0.76.4.

## User feedback
- Dark mode was partial: white dropdown popup with unreadable text; classic toolbar and menu, dark text on hierarchy. Toolbar and animation selectors were inconsistently sized. Automatic timeline loading confirmed on Windows. Keyframe edits still take about five seconds.

## Changes
- Remove seven application-level implicit standard-control styles that shadow the framework Fluent theme. Keep Window/workspace band and splitter styles. Use framework styles for buttons, menus, text boxes, combo boxes, hierarchy/list items and expanders. Compact top menu, toolbar, rendering selectors and animation transport via local size/padding/spacing properties rather than replacing control templates. Classic remains available. Actual contrast, popup rendering, sizes and runtime theme switching need Windows testing.
- Add persistent Auto preview checkbox (default enabled). Selecting a page requests the existing composed preview, respecting profile/composition/page layers. Changing these options requests a new composed preview. Manual Preview and advanced diagnostics remain. Double-click requests preview unless automatic work is already in flight; when Auto preview is disabled double-click works as before. No automatic page selection on package open.
- Share the existing background timeline read slot with composed preview preparation. Prioritize a pending composed preview, then load the timeline; latest selection wins. Guard presentation on generation, revision, page, settings, dependencies, and workspace state. Commands/close drain the shared read slot. Playback supersedes pending composed preview; final playback requests wait for read completion with the original playback identity checks. UI stays enabled while preparing the automatic preview; GPU presentation remains UI-thread-owned. No render retry loop on failure.
- Retain previous Core/Native binary and rendering policies; no journal latency optimization. Measured v0.87.3 journal append/replay was 4271 ms of 5000 ms, so incremental journal compilation remains main-branch work.

## Windows checkpoint
Build; check Dark/Light/Classic, menu and dropdown contrast, hierarchy and text inputs, toolbar/transport sizing. Select several different pages quickly and confirm the last selected page's preview and timeline; switch profile/layers; turn Auto preview off and test manual Preview/double-click; close/reopen to verify setting persistence. Verify playback and Stop while a page preview is being prepared; verify edit mode and undo.

## Limits
No .NET SDK or Windows WPF runtime here. No compiled tests, runtime theme claims, measured speedup or framebuffer parity claims. Automatic preview requires real resource preparation and may add time before the automatic timeline becomes available. Package changes remain guarded and may wait for a read. No Core or Native modifications.
