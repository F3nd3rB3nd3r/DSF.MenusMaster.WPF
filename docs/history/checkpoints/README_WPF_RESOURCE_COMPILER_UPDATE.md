# WPF resource authoring and managed compiler checkpoint

Continues the Animation Authoring update within existing stages 226–271. PC-only. Localization language switching remains secondary. No original game file was modified.

## Build and use

Extract the complete archive to a fresh directory, then run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

Launch `build\app\DSF.MenusMaster.Editor.exe`. Optional `-Resources "E:\Path\To\Original\Fixtures"` runs the existing managed parity suite plus the new resource and text checks. Node.js is still required. This checkpoint has not been compiled or run under Windows.

## Resource panel

Open an authenticated original PC package or a replay-verified project revision and select a page. The Resources tab lists each serialized `CResSprite` bound to an authored 2D or 3D sprite on that page, its names, texture UID, eight UV floats and all known direct authored sprite consumers across the same SDF segment. These are shared resource edits, not changes to an individual object's UVs; runtime resource reassignment can create additional consumers. Unbound/textureless resources and invalid or protected UV data are read-only. The graph displays the committed four UV corners in normalized texture space (not a decoded texture image). For an eligible record, enter eight numbers in original corner order `U0 V0 U1 V1 U2 V2 U3 V3`, queue the edit, and compile it as a standalone transaction. The reopened viewport displays the edited resource. The project journal supports undo, redo and deterministic replay. Both triangle orientations must agree and have nonzero area, with all coordinates in [0,1]. No texture content, resource identity, geometry, animation or relocation entries are modified. Export referenced DDS saves the exact original bytes from a loaded package/dependency, refuses overwrite and rejects conflicting UID payloads. WPF controls and DDS export still need Windows interaction testing.

## Independent managed code

- `Core/SpriteResourceCompiler.cs`: independent AD sprite binding reader and guarded fixed-size UV compilation on authenticated originals. Six expected binary hashes in `evidence/resource-update.json`.
- `Core/TextResourceCompiler.cs`: independent managed bounded text allocator. Uses the existing ordinary CHNK/SDF repacker; preserves class and relocation order, verifies private original buffer ownership and all known 2D text consumers. Supports printable ASCII literals encoded in the original single-byte or UTF-16LE resource, with a larger buffer if needed. Streamed SP structural edits remain protected. Five expected binary hashes in `evidence/text-parity-oracle.json`.
- `Tests/Program.cs`: managed parity checks for both operations. The C# implementations have not yet been executed; the production compiler remains the reference worker. Python independent verification reproduces the eleven output hashes and validates the original record types and fields. Existing shared resource semantics remain unchanged.

## Executed verification

49 case records passed: 10 UV edit/replay/rejection cases, six resource inventories and two actual headless preview packet comparisons, five text allocation reference cases, eleven independent Python binary hash checks, five compiler regressions, ten action insertion regressions. Counts include negative cases and independent cross-checks, not 49 native features. XAML XML parsed and source contract checked (71 named controls, 59 handlers). Six AD packages: 297 pages, 622 distinct bound sprite resource records, 570 textured, 556 UV-editable, 392 used by more than one authored object, 7,373 direct authored consumers (1,908 3D). Each UV reference output changes 28 bytes within the 32-byte UV array; all package sizes remain identical. Main Menu Img.logo edit changes 18 of 163 draw packets (1,842 vertices unchanged). ChallengeBrowser garage_icon edit changes 31 of 891 draw packets (6,789 vertices unchanged). Bounds unchanged in both. These are headless packet tests, not Windows GPU pixel tests. Five text reference outputs cover both storage encodings. Stage 225 journal replays byte-identically. Previous action insertion regressions passed. Full renderer regression was not rerun. No new in-game or Windows tests were executed.

## Outstanding gates

Remaining: Windows build/runtime parity, full managed logic/action and structural serialization, Node.js elimination, broader resource reassignment/creation, shader GPU and compositor validation, generalized button duplication and persistent custom-button label visibility. The earlier label variants still need native test results. No new stage numbers or claims of 100% completion. The native ninth-button navigation was previously confirmed by the user; its persistent label remains unresolved. Current checkpoint does not change the renderer or the custom-button serialization profile.
