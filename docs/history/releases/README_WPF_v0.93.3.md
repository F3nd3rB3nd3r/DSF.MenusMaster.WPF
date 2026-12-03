# v0.93.3 — Integrated localization workspace

Baseline: exact v0.93.2 complete repository. Primary scope: retail PC AD, SDF 173. No changes to native rendering, localization binary reconstruction, GUI journal compiler or journal formats.

## Workflow

1. Open a stock authenticated menu package in the WPF editor. Use **Tools → Localization workspace…**. The ordinary dependency list supplies active `loc.sp` and `global.fchunk`. If one is absent, use Choose active copy. Supported filenames retain the canonical role (`loc.sp`, `loc (1).sp`, `global.fchunk`, `global (1).fchunk`, etc.). The selected package must match its observed binary profile.
2. Search across both catalogs by numeric ID, text, or package role. Inspect stored object references, the table allocation, source file, and the selected 2D text object's font. Missing/conflicting rows cannot be assigned. Reference counts exclude runtime callbacks and other menu packages.
3. Choose Edit source / add ID. The standalone compiler opens with the selected entry and preselected active companion. Stage replacements or create a new ID in the selected table. Validate staged edits runs the real compiler without writing and shows remaining capacity. The initial growth estimate excludes alignment; only compilation is authoritative.
4. Export to a new filename (never overwrite). Keep the canonical dependency role name, using a separate output directory or numbered filename. Close the editing window and confirm activation. The workspace verifies the output identity, profile and collision rules and replaces the previous role rather than loading two versions. The catalog reopens on the exported selected ID. Canceling activation leaves the previous dependency active.
5. With an eligible selected AD text object, choose Assign ID to selected text. This invokes the existing shared CResText structural journal operation, with a shared-consumer warning. Newly authored IDs also appear in the existing object creation and button label pickers. Normal GUI journal history is unchanged; with advanced queue enabled the normal staging rules still apply.
6. Close the manager to refresh the selected page if auto preview is enabled. Localization editing and language file selection are outside the GUI undo/redo history. Existing GUI journal exports do not include localization dependency files or persist their paths. Keep the exported dependencies with the GUI project and reselect them on reopening. Do not deploy both original and modified variants simultaneously.

## Font coverage

The new diagnostic reads the selected AD 2D object's font hash via the same pointer chain used by the existing renderer. It checks the resolved single-atlas font using the existing bounded bitmap layout rules. It reports missing characters separately from unsupported control characters and supplementary Unicode scalars. No automatic glyph substitution, atlas editing, or native rich text validation is introduced. If the font cannot be resolved, coverage is explicitly unknown. The creation dialog's picker uses the chosen style's font. The inspector picker uses the selected object's font. The manager and standalone editor show warnings when a resolved selected-object font is available; this is advisory, not a storage restriction.

Independent FNTD decoding of Fonts.fchunk identified 819, 10 and 186 glyphs in the three fonts. The 819- and 186-glyph fonts lack Ő, Ű, ő and ű, while the other is a 10-glyph font. Hungarian labels such as KILÉPÉS and Küldetésválasztó are covered by the two larger fonts. The exact font still depends on the object and loaded atlas.

## Verification

- Independently decoded original Fonts.fchunk, SHA-256 23b1724a878cb9937a764b55f7adcf0e2d7403c0c63e8504a78566d8ee4602f2. 24 sample coverage cases across three actual FNTD tables. These are independent model results, not managed execution.
- Independently reconstructed loc(2).sp with ID:250000 / Küldetésválasztó, yielding 6,566 IDs across the pair instead of 6,565. Independently reconstructed replacement of ID:236686 and demonstrated conflicting values if old and edited variants coexist, correct resolution after replacement. Evidence files: localization-v0933-font-oracle.json and localization-v0933-workspace-oracle.json.
- Managed tests added under `Localization workspace and font coverage` (font oracle parity, new ID reconstruction hash, resolution after switch, conflict prevention, source immutability, Main Menu font resolution). Existing groups `Localization package reconstruction`, `Localization new ID insertion` and `Stored text compiler` remain available.
- No .NET SDK available here. Managed tests, Windows compilation, WPF interaction and stock-game lookup still require validation. These are not claimed as passed.

## Windows acceptance

```
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -AdOnly -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('Localization package reconstruction','Localization new ID insertion','Localization workspace and font coverage','Stored text compiler')"
```

Select a Main Menu text object (not its area sprite), open the manager, search ID:236686, stage a replacement, validate, and export a copy. Then create ID:250000 if free, validate and export another copy. Activate it, select the new ID, assign it to the selected text object or create a text object through the existing picker. Verify preview, history and independent export. For in-game tests, back up original files; use the proper original filenames in an isolated test installation and test existing and new IDs separately. The GUI journal and localization exports are separate artifacts.

## Remaining limitations

Fixed outer spool allocation, one active file variant per role, no automatic language identification or multi-language translation projects, no cross-file atomic GUI+localization history, no persistent dependency manifest, no direct Unicode literal CResText authoring, no general font atlas creation. Native lookup and formatting validation remain outstanding. This is a focused localization checkpoint, not a claim of comprehensive localization completion.
