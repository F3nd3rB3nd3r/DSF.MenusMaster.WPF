# v0.93.2 — New localization resource authoring

Baseline: v0.93.1. Adds bounded insertion of new numeric localization IDs into existing SLRR tables of the observed retail PC loc.sp and global.fchunk profiles. No GUI journal format change, native renderer change, or ASI dependency. The previous replacement API remains compatible.

## Compiler

`CompileLocalizationEdits` accepts replacements and additions in one atomic output. Additions name an explicit original table offset, a nonzero uint32 ID, and UTF-16 text. The complementary localization package is mandatory for additions; both snapshots are bound to their SHA-256 hashes and independently checked against the supported table profiles (14 tables with SSIC versus one without SSIC). IDs must be unused in both packages and all staged additions. The two stock fixtures contain 6,565 entries with no overlap. This is a collision check against the selected pair, not a proof of a globally reserved game ID namespace. The UI suggests the first available ID from 250000 upward; the actual native lookup constraints still need testing.

The compiler updates the SLRH count, sorts the merged table by unsigned ID, regenerates SLRC offset/ID rows and SLRS UTF-16 pool, and recomputes aligned pool offsets after lookup growth. New records consume 8 bytes plus UTF-16 text with terminator and any alignment changes. The extra stock 16-byte padding block remains preserved. The enclosing NONR extent must remain identical. Root directory, spool offsets, SSIC/SSLP, metadata, and untouched tables remain unchanged; output is independently reparsed by the existing dependency decoder as part of compilation. Source and companion bytes are not mutated. A 4096 combined edit limit and the existing per-string limits remain. Existing IDs cannot be removed or moved; no new tables or unrestricted spool expansion are introduced.

## Editor workflow

1. Tools → Edit localization package…; open the intended loc.sp or global.fchunk source copy.
2. Choose complementary loc.sp / global.fchunk…; select the other active package. Its hash is recorded and the file is re-read and reauthenticated on export.
3. Select an existing row in the desired table. Click Add new ID in selected table… and enter an unused numeric ID plus the desired Unicode translation.
4. New IDs appear with a [NEW] prefix; select and stage text edits or revert to remove a staged addition. Existing translations may be edited in the same batch.
5. Compile and export new copy…; choose a fresh filename. If the combined lookup/pool growth exceeds capacity or canonical packing would change the outer allocation, export is refused without modifying either source. The pool growth shown in the UI is the initial budget, not remaining space after staged additions.
6. Clear assets / Add assets to load the intended dependency set with the exported file in place of its original. Use the existing localization picker to assign the new ID to eligible text or button objects. The source GUI package is saved independently using its existing journal workflow.

This is not yet a unified multi-file project or language manager. If editing both dependencies, export one and select the newest exported version as companion when editing the other. The actual game must receive compatible copies of all edited dependencies; the native runtime lookup, formatting and bitmap glyph coverage are unvalidated. No in-game acceptance is claimed.

## Verification

`evidence/localization-v0932-oracle.json`: independent Python CHNK repacker and decoder, executed against both original fixtures. 27 successful cases (21 loc, 6 global): beginning/middle/end insertion, combined replacements and additions, alignment growth, special extra padding and multi-table changes, including a separate insertion into every one of the 15 tables. All preserve outer directory, package length, existing entries (except intended replacements), table identities and bytes outside touched allocations. 12 negative cases (six per fixture) reject source/companion collisions, duplicate staged IDs, invalid target table, excessive growth and ID zero. The independent script is not part of the repository/runtime.

The managed regression group `Localization new ID insertion` compares exact output hashes, checks decoder/preview resolution, reopening of the edited dependency and rejection of invalid additions, missing or tampered companion hashes and malformed UTF-16. The v0.93.1 replacement regression remains intact. Managed compilation and tests were NOT run because dotnet is unavailable in this environment; Windows build and stock Driver.exe tests are outstanding.

## Recommended checkpoint

Build and run the focused managed tests on Windows:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -AdOnly -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('Localization package reconstruction','Localization new ID insertion','Stored text compiler')"
```

A useful native check is to add an unused ID in a copy of global.fchunk or loc.sp, assign it to a visible menu label, export the GUI package and test the original Driver.exe on backed-up files. Start with ASCII translation to separate native lookup from glyph availability. Then try accented text. Test the original dependency set first, and never overwrite backups. Runtime behavior could require further investigation of SSIC/SSLP or additional native indexing.

Next: integrated localization workspace, clearer table selection/capacity preview, dependency replacement and font coverage diagnostics. Broad performance optimization remains postponed.
