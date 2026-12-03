# v0.93.0 — Existing localization resource authoring

Baseline: exact v0.92.1. User confirmed the new page-state and explicit button-state previews work sufficiently for now. No rendering, history, native runtime or performance changes are included here.

## Implementation
- Shared `StoredTextAuthoring` syntax validator accepts the existing printable ASCII literal profile or canonical decimal `ID:<uint32>` references. Malformed, overflow, noncanonical and empty labels remain rejected.
- `CompileStoredText` retains the source text encoding, original ownership checks, resource identity, reconstruction and consumer reparse verification. The existing journal operation and schema are unchanged. Replay does not depend on a particular preview language or machine's localization files; ID syntax is checked in Core, and existence/conflicts are checked by the ordinary editor dialogs against loaded dependencies.
- Visual toolbox supports localized labels for eligible newly created text, generic buttons, page buttons and back buttons; it still forks the text resource and retains all native control checks. The legacy registered-button proof pathway is unchanged.
- Searchable existing-ID picker in the creation dialog and managed object inspector. It excludes conflicting IDs and displays the resolved text for the loaded dependency set. Missing or conflicting manually entered ID references are rejected in these dialogs. The inspector still warns about shared text consumers; use resource fork first for a private edit.
- Resource browser shows canonical stored localization references, counts and current-page object selection. This excludes dynamic callback references and noncanonical legacy references.
- Updated version metadata and added regression cases to existing Stored text compiler and Integrated visual toolbox placement groups.

## Evidence and validation
Independent binary traversal of the recovered, hash-matching retail PC packages confirms 2,028 IDs in loc(2).sp across 14 tables and 4,537 IDs in global(2).fchunk. ID:236686 resolves to EXIT without conflict in the recovered FrontEnd and Online test dependency sets. See evidence/v0.93.0-localization-reference.json. This verifies input format and fixture identity, not managed compiler execution or stock game rendering. The C# tests cover canonical syntax, narrow/wide stored reference round trips, direct versus journal compilation, independent replay, localized text creation and localized native button creation. The existing literal reference parity cases remain intact. No .NET SDK is installed in this environment; C# build, managed test execution and Windows/stock game tests remain pending.

## Windows testing
Build: `powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1`

Managed validation: `powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -AdOnly -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('Stored text compiler','Integrated visual toolbox placement')"`

Load localization dependencies as usual, then Create object > Text > Choose localization resource; search EXIT or 236686. Create and preview; repeat with a button, edit via managed object inspector, undo/redo, and export/replay. Verify the selected font can render the translation. A missing label may also be caused by page-state visibility, callback overrides or font coverage, not just localization.

## Scope and next work
This is the first localization authoring milestone, not a complete localization editor. Existing localization packages remain read-only; no new identifiers, modified translations, direct Unicode literals, language switching or localization package rebuilding yet. Native execution and font coverage remain unverified. Next investigate table ownership, pool aliasing, group metadata, safe rebuilding and multi-language consistency; do not assume arbitrary pool resizing is safe. Further preview refinement and text creation speed are deferred per user priority.
