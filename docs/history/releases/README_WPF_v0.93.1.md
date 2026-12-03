# v0.93.1 — Bounded localization package reconstruction

Baseline: exact v0.93.0 repository. This milestone adds standalone replacement of existing localization strings, not new localization identifiers, native format-string analysis, or complete language management. No GUI journal changes and no changes to native rendering or existing GUI authoring compilers.

## Evidence and supported profile

The original PC `loc(2).sp` and `global(2).fchunk` were recovered from prior uploads and matched the original hashes. The independent model found 14 SLRR tables with 2,028 IDs in loc, and one with 4,537 IDs in global. All 15 use sorted unsigned IDs, unique offsets, fully owned packed UTF-16LE null-terminated strings, and a 16-byte SLRH header. Each SLRR is inside a NONR allocation, inside SPOO. One stock SLRR at 0x27000 contains an extra full 16-byte padding block; this is explicitly preserved.

The new managed compiler parses a defensive copy, checks the expected source hash and expected old text, requires original SLRR and NONR byte-exact reconstruction, validates entry ordering and ownership, and reconstructs the affected string pools and lookup offsets. It preserves SLRH, IDs, table ordering, label text, entry metadata and observed extra padding. It requires the enclosing NONR allocation to have exactly its original extent after reconstruction. Every outer spool offset/size, SSIC/SSLP, BINF and unrelated bytes remain unchanged. The final package is reparsed, all translations and table identities are compared, and the result is cross-checked against the existing dependency decoder.

Growth budget in the original loc tables is 138–3,894 bytes per table (886 bytes in the table containing ID 236686, EXIT); global offers 1,236 bytes. These are aggregate UTF-16 byte budgets, not per-entry limits. Shorter edits may also be refused if canonical repacking would shrink the enclosing NONR allocation. Arbitrary streamed growth and changes to the SSIC allocator remain unverified and are not permitted. Empty strings can be represented, but actual native display behavior is untested.

## Editor workflow

1. Tools → Edit localization package…
2. Select a copy of the original `loc.sp` or `global.fchunk`.
3. Search for a numeric ID or text; select a row. The original, current staged text and original table growth budget are displayed.
4. Edit Replacement, then click Stage replacement. Repeat as needed or revert selected replacements.
5. Compile and export new copy… writes a verified separate output (existing files are never overwritten). An export is all-or-nothing with respect to the original source; staged edits are retained on failure.
6. To preview, use Clear assets then Add assets to load the intended dependency set, replacing the original localization file with the edited file. Do not load both versions. GUI project history remains separate. No automatic dependency swap or integration with GUI undo/redo is introduced here.

Keep original formatting placeholders (e.g. `%S`) and control markers where required. The compiler validates binary representation and Unicode encoding, not runtime message formatting, shaping, or font glyph coverage. Unicode translation storage is supported, not direct Unicode CResText literal creation.

## Independent verification

`evidence/localization-v0931-oracle.json` records both original hashes, all 15 table capacities, and 11 exact binary output hashes (no-op, unchanged replacement, Unicode growth, shorter translation, multi-edit and extra-padding table edit). Each positive case was independently reparsed, all IDs and unrelated strings compared, outer directory and unchanged regions verified, and reversed back to the original bytes. Oversize replacements were rejected in both packages. The independent Python verification script is not included in the repository or needed to build it.

The C# regression group `Localization package reconstruction` compares managed outputs against those independent hashes, checks inverse reconstruction, preserves source bytes, and exercises wrong hash, stale or unknown ID, duplicate ID, NUL, malformed UTF-16, oversize and tampered package rejection. It has NOT been executed: the current environment lacks a .NET SDK. Windows compilation and stock Driver.exe acceptance are pending. Archive verification does not imply C# or in-game correctness.

## Windows checkpoint

Build with `powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1`.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -AdOnly -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('Localization package reconstruction','Stored text compiler')"
```

Optional focused test: edit ID 236686 (`EXIT`) in a copied loc file to `EXIT TEST`, export to a new name, reopen and inspect it, and manually replace the localization dependency in the editor. Test on a backed-up game installation only after managed verification; actual game loading, font coverage and all spool runtime behavior are not yet certified.

## Next

v0.93.2: sorted insertion of new numeric IDs, collision detection across selected packages, capacity accounting including SLRC growth and verified table ownership. Then v0.93.3: localization workspace/language selection, reference integration and glyph coverage. Avoid moving outer spools without recovering their allocator metadata. Further preview refinement and ordinary text creation latency are intentionally deferred.
