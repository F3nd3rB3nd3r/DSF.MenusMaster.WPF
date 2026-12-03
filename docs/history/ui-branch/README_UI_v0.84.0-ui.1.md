# v0.84.0-ui.1 — H1: workspace sizing and panel organization

## Changes
- One bottom workspace dock: Animation, Logic, History and Output / details; Advanced atomic editing remains hidden until explicitly opened. Click a selected tab again or Hide panel to reclaim the viewport.
- Drag the horizontal grip above the active dock to resize; double-click the grip to restore the preferred 310 WPF-unit height. The dock preserves the preferred size during window resizing, reserving upper-workspace space (320 units plus a 60-unit strip allowance whenever the available space permits).
- Larger dock height increases the visible timeline, track/key lists and logic columns. Small heights remain scrollable.
- Separate Hierarchy and Create object navigation tabs, a compact scrollable hierarchy header, and folded group/technical-label options. Page/hierarchy splitter retained; Ctrl+Shift+F reveals hierarchy search. Selecting an object externally reveals its hierarchy.
- Existing history, draft, placement, logic and animation editing handlers retained. Leaving Animation pauses playback. No journal/renderer changes.

## Verification
- 904 protected upstream files match byte-for-byte; 59 original command registrations retained. Static dependency audit model and source checks passed.
- 1206 independent sizing cases; 16384 independent panel-state transitions. These model the sizing/state rules rather than executing WPF.
- No .NET SDK or Windows runtime available in this environment; build and Windows interaction not verified.

## Windows checkpoint
Skip this download if proceeding to H2. When testing, build with `powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1`. Open Main Menu; switch between Animation, Logic, History and Output; drag/double-click the grip; resize the window; check that hierarchy stays accessible and timeline playback stops when switching away. Open Edit > Advanced atomic editing and verify the existing draft controls. Check that creation tools still permit click-to-place.

## Deferred
Direct movement gizmos, auto-apply on release and independent visual scaling are H2. Actual rendering performance and theme changes are later H releases. Layout size is session-only. No new binary capabilities or AB work.
