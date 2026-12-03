# v0.78.0-ui.1 — B: hierarchy and page navigation

Incremental base: v0.77.0-ui.1 (user reported successful Windows build, launch and rendering with manually added dependencies). Common upstream: v0.76.4.

## Changes

- Compact name-first hierarchy rows with type glyphs; full class, offset and UID on hover; optional technical labels restore class and offset in the visible row.
- Case-insensitive filtering using existing `WorkspaceAuthoring.Matches` (name, class, hex offset, UID). Keep matching ancestors and the current selection visible; bold actual matches; count matches separately from the pinned selection. Clear restores prior expansion except that the selected path stays open. Filtering never removes a node from the hierarchy or changes its tag or parent.
- Next match follows the retained serialized/fallback order; Enter in hierarchy search advances, Escape clears. Ctrl+Shift+F focuses hierarchy search; Ctrl+F remains page search. Expand/collapse visible branches with selected ancestors retained. Selection path breadcrumb and condensed group help.
- Page filtering supports name, page and SDF hexadecimal offsets, and version labels. It preserves the current page and rendered preview while typing, even when the current page is outside results; count labels distinguish that case. Existing navigation, selection restoration and revision mapping still use the original Core methods.
- Back/forward buttons store up to 100 page visits within the exact in-memory package revision. A different package instance (including committed/draft revisions and undo/redo) resets history rather than using unverified old addresses. History navigation does not replay game logic, preview rendering or journal edits.
- Existing object creation, selection, context commands, group membership, guarded transaction handlers and native rendering remain unchanged except for selection presentation.

## Verification boundaries

Source/archive checks only for this release. No C# or WPF compilation, managed acceptance, Windows launch or interaction, performance measurement or game-runtime export test. The prior version's Windows result is user-reported, not a validation of this release. Glyph display, selection events, scrolling and resizing must be checked on Windows. The next recommended test is after C (viewport interaction); no download required now.

## Combined B+C Windows checklist

1. Build with `powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1`.
2. Load a retail AD package and dependencies, select a page, render stored pose. Type a page query excluding current page: active preview should remain; clear restores all rows. Select two other pages, then use Back and Forward. Verify filters and history reset on package revision changes.
3. Search hierarchy by name, class, hex offset and UID; verify matching ancestors, bold matches, pinned current selection, match count, Next/Enter and Esc/Clear. Toggle technical labels and inspect tooltips. Expand/collapse and verify selection breadcrumb.
4. Select an object from the viewport while hierarchy filter is active. Ensure selected row becomes visible; test group selection and existing contextual commands without changing original files. Verify a safe edit and undo preserve the expected selection and reset page history.
5. Send screenshots or build errors; do not overwrite original game packages.

## Deferred

Clickable breadcrumbs, remembered per-page expansion, virtualization, drag-and-drop hierarchy editing, persistent preview presets, toolbar icons, theme polish and viewport zoom/pan are not implemented here. No new binary editing capabilities or AB changes. See roadmap and merge notes.
