# v0.82.0-ui.1 — Horizontal animation and normal edit history

Incremental base: v0.81.2-ui.1. Common upstream: v0.76.4.

## Changes
- History panel uses existing ManagedJournalHistory; Undo/Redo restores validated journal revisions. Editor-only labels mirror successful pushes, resets and advances; new edits after Undo truncate redo labels. No changes to the journal format, underlying revision class or binary compilers. History rows are informational, not direct jump targets.
- Queue edits moved to Edit > Advanced atomic editing…; legacy draft commands remain under Edit > Advanced editing. An active queue is identified in the status bar; hide advanced editing turns queue mode off only when no pending edits remain. Normal edits are applied to the working revision and saved explicitly. Existing viewport Apply and optional candidate confirmation remain in this release; automatic mouse-release application is planned under H, not claimed here.
- Timeline toolbar opens a horizontal collapsible workspace below the viewport, while Properties remains accessible. Scene and transport controls at top, searchable channel list, scrollable multi-track keyframe sheet, existing editable curve view, and key editor plus collapsible scene/channel creation sections. Click the sheet to select a track or scrub. Time zoom 1–5x; first 200 filtered tracks shown in sheet, no track omitted from the original list. Gold indicates authenticated editable curves, slate indicates read-only; a line represents a constant track. Original curve drag/authoring callbacks retained. No new animation binary capabilities.
- All v0.81.2-ui.1 changes included, including bounded RGB DDS thumbnails and draft-state fixes. No new scripts in repository.

## Verification
Static comparisons of protected directories and build scripts against v0.76.4, frozen offline tool hashes, command registrations (59 matched source registration patterns), original animation event handlers and selected guarded authoring method lines. Independent Python models (external to repository): 10000 history state transitions and 1616 timeline coordinate checks. These are models, not execution of C# or WPF. .NET SDK/Windows runtime not available; compilation and Windows interaction unverified.

## Windows checkpoint
No download required yet. Test cumulative F/G release: create a text with default queue off, verify history, undo, redo, new edit after undo; ensure save and advanced drafts still work. Open timeline on Main Menu, choose a scene, filter by name, scroll and zoom time, select a track, scrub and render a frame, play/pause, test existing private key editing then undo. Confirm the viewport retains space and the right inspector remains usable. Also validate RGB DDS thumbnails and real staged edits via advanced mode if desired.
