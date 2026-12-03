# v0.77.0-ui.1 — Workspace modernization

Extract the full repository to a new directory, or apply the incremental patch over exact v0.76.4. No game files are modified by this release. Original resources are still required for functional tests. See UI_BRANCH_CHANGELOG.md and UI_BRANCH_VERIFICATION.json.

## Windows checkpoint

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

1. Launch the editor; verify main menu, toolbar, left page/hierarchy split, wider right inspector, output and transaction review. Resize/maximize and move all splitters.
2. Open GUI_FrontEnd.fchunk with original dependencies; check page selection, double-click preview and stored-pose rendering. Confirm names, version and offsets are readable; hover for full page identity.
3. Open an existing project journal and check one safe edit, undo/redo, and queued edit preview/discard. Test Ctrl+O/S/F and undo/redo outside text boxes; check local undo inside a text box. Do not overwrite original game assets.
4. Open timeline, logic, object inspection, renderer diagnostics and the Create object expander. Check that full status text remains available in Output and Preview. Trigger a harmless missing-selection error and check output and warning dialog.
5. Send screenshots (normal/maximized) and any build errors. Note whether the three-column layout and system-light theme work for you. No in-game testing required for this UI-only checkpoint.

Source verification only: all 59 original registrations and original downstream authoring handlers retained with narrowly documented UI changes. No Windows compile or runtime test performed in this environment. No claim of actual UI appearance or measured improvement until Windows feedback.
