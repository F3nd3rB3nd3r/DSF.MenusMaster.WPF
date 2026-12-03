# v0.75.0 — AD round-trip and release hardening

Source release candidate, based on v0.74.0. Retail PC AD/SDF 173 is primary. AB/SplitScreen compatibility remains preserved but deferred.

## Independent reconstruction evidence

All 12 required AD resources were authenticated. The six AD menu packages contain 12 SDF blocks. The independent Python oracle selects private CMatrix2D records in each block (13 edits, including two in the single-block menusmaster.sp). Classes: five CObjectEmpty2D, four CObjectMesh2D, four CObjectText. It reconstructs the fixed position and matrix flag words, records every cumulative SHA-256, verifies unchanged bytes outside the selected 12-byte extents and unchanged relocation/class tables, and reverses the edits to byte-identical originals. These are independent fixed-edit references, not executions of the managed compiler, scene propagation, structural growth, or native game behavior.

The five ordinary outer GUI FCHUNKs and their 11 nested SDFF containers also independently reconstruct with no changes and match their original bytes. menusmaster.sp has a streamed outer CHNK (PCKG, PCKG, SPOI, SSIC). Ordinary structural repacking deliberately rejects it. Fixed-size changes are possible; streamed growth/repacking remains a primary AD backlog item. No streamed structural changes are introduced here.

## Managed hardening

- `Package.VerifyAdOrdinaryRepack` exposes the existing ordinary no-change repacker as a read-only authenticated AD diagnostic. It verifies both the outer and all inner containers. Streamed containers remain rejected.
- `VerifiedProjectPublication.Publish` replays the journal and compares exact package bytes before saving. Both files are staged in their respective destination directories, flushed, and read back before publication. A normal failure during publication attempts to restore already-published files from backups, or remove newly created outputs. If rollback fails, the exception names the affected destination and recovery backup; backups are retained. Individual writes use same-directory move/replace. This is **not** a crash-atomic multi-file transaction, does not protect against concurrent external modifications, and does not resolve hardlink/symlink aliases. WPF retains its path-based original/dependency/donor checks and now applies them to both project outputs and requires the original package extension.
- Save Project, Export Package and Export Journal use the new path; no journal format or historical compiler output changes. Draft export and standalone proof paths retain their existing behavior.
- New acceptance group `AD cumulative roundtrip and verified project publication`: tests cumulative prefixes, sequential/atomic equality, replay, reverse-to-original, unchanged byte ranges, no-op repacking, draft rejection/restore and history, paired and individual publication, invalid destinations, mismatch rejection, and locked-sidecar rollback on Windows. The exact managed tests are not executed here.

## Validation and release gate

142 AD groups registered (144 aggregate). Registration is not a pass. The independent audit was run twice, byte-identical. All six release overlay transitions from v0.69.0 through v0.75.0 were independently checked for archive integrity, unchanged retained files, and exact patch reconstruction. No managed SDK, PowerShell, WPF, GPU or in-game execution was available here. Do not treat this as a runtime-certified release.

For Windows, extract the full archive into a clean directory, or apply the patch only over exact v0.74.0. First run the selected accumulated regression groups:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -AdOnly -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('AD cumulative roundtrip and verified project publication','AD expanded 2D duplication and terminal ownership','AD expanded typed native callback authoring','AD typed animation values and transfer dependencies','AD discrete activation and text alignment preview','Atomic structural sequences and safe retargeting','ManagedPendingEditsTests.Run','ProjectJournalTests.Run','ProjectJournalTests.RunStructure')"
```

Then use the full AD gate, without `-Group`:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -AdOnly -Resources 'E:\Games\Driver San Francisco Hook Test'
```

Retain build/validation/<run>/run.json, build.log, acceptance.log, acceptance.json (if created) and resources-resolved.json. After the managed gate, build WPF/native renderer and check representative edited menus and actual game behavior. The full aggregate AB gate is not required for primary AD completion.

## Offline reproduction

Extract the separate offline tools **outside the repository**. They are not build/runtime dependencies. Python 3.9+:

```
python audit_v075.py --repo /path/to/repo --resources /path/to/originals --output roundtrip.json
python verify_release_chain.py --archives /path/to/archives --first 69 --last 75 --output release-chain.json
```

The first command expects original upload filenames as listed in the resource manifest. The second requires all full archives and subsequent patch archives in that range. Compare with bundled references.

## Remaining primary work

Section F's five planned increments have now been delivered, not all capability requirements. Priority: run managed acceptance and repair failures; then general-purpose creation/deletion/reparenting; generalized control registration, parameterized logic and callbacks; shared animation ownership, new integer/string channels and full animated transfers; streamed AD SP structural repacking; model-backed 3D cameras, alternative material passes, partial mask schedules and native scene semantics. Windows and game testing are mandatory before describing the editor as release-ready. AB is not a primary release gate.
