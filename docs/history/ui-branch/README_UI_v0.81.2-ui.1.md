# v0.81.2-ui.1 — Draft feedback and RGB texture thumbnails

Incremental base: v0.81.1-ui.1; common upstream: v0.76.4.

## Windows feedback

User screenshots of v0.81.0-ui.1 after deleting the rejected offline script establish editor launch, categorized inspector, editable stored-pose mode, move proposal, texture/font thumbnails, mesh reference browsing and creation of `Hellobello`. The screenshot reports 66 objects instead of 65 and one committed transaction, no staged edits, and Queue edits unchecked. This is a working-revision commit, not proof of disk save or in-game validity. Discard/Commit draft did nothing because there was no draft; both methods had an early silent return. Actual draft commit/discard with pending rows and resize remain untested. Stored-pose diagnostics show 0 localization strings, consistent with unresolved or unloaded localization in that session (exact cause not established).

## Changes

- Transaction panel explicitly indicates immediate-commit versus queued editing when empty. Draft row removal requires a selection, and draft buttons require pending edits. Menu commands retain explicit no-draft messages. The generic command wrapper restores prior status (or Ready) after a silent no-op, instead of leaving Working indefinitely. Queue mode, transaction compilation/replay, undo history, and journal serialization are unchanged.
- Read-only texture thumbnail decoder accepts legacy 24/32-bit RGB layouts with distinct byte-aligned masks; optional alpha when declared, row pitch respected when present, no unsupported format guessing. More diagnostic header details on refusal. Existing DXT1/3/5 path retained. The failed screenshot's 512x256, 524416-byte DDS is consistent with a 128-byte header and 32-bit top mip, but its actual masks/flags have not been inspected. This change may fix that class of texture; export a failed DDS if it still refuses. No native renderer change.
- No new Python or runtime dependencies. No changes to Core, Native, Tests, evidence, tools, or build scripts.

## Focused Windows checks

Use a disposable package/project. Enable Queue edits before creating a new text object; confirm staged count > 0, discard and confirm object disappears. Repeat, commit and check staged count returns to zero and Undo removes the committed object. Revisit the 512x256 manual screenshot resource and try a previously working compressed thumbnail. If a thumbnail fails, send the new error or export the original DDS. Verify the app builds and launches. This is a focused hotfix, not milestone F.

## Verification limits

Independent source/archive checks and synthetic RGB mask/pitch model only; no C# compilation, Windows UI execution, or game testing in this environment.
