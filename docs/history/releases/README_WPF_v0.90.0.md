# v0.90.0 — Unified editor integration candidate

## Scope and provenance
- Main snapshot: exact v0.76.4 archive, SHA-256 `d5e50f9bb236586e5a8fc139446be1feeba81ccd0101beadb5e8a8d9fbe71ccb`.
- UI snapshot: v0.89.0-ui.1. The cumulative Editor patch was applied to the clean main snapshot using Git; all resulting Editor files matched the UI snapshot before the two version strings were changed to v0.90.0.
- No newer independent main snapshot was located. This is a unified candidate for that exact ancestor, not a merge into an unobserved newer main checkout. Do not overwrite any locally diverged branch.
- Eleven original Editor files modified, ten added. Original non-Editor source/build/evidence files unchanged. Root README updated; UI historical reports retained.
- The user confirmed compact readable menus in Light and Dark, successful text creation and generally acceptable UI in v0.89.0-ui.1. Earlier Windows checkpoints confirmed ordinary editing, undo/redo, automatic page preview/timeline loading, resources, logic navigation and responsive playback. Full final checklist, journal replay, cold/warm parity and stock-game validation are not established.

## Build and acceptance
Extract the full archive into a clean directory, then run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -AdOnly -Resources 'E:\Games\Driver San Francisco Hook Test'
```

Adjust resource path to the actual fixture location. The AD-only gate already exists in v0.76.4; its output is required, not assumed. Check startup, page preview, movement, undo/redo, animation playback, save/reopen and independent replay with a small project. Do not declare v1.0 based on this integration.

## Next: v0.91.0 — incremental trusted journal revisions (proposed)
The following are design requirements, not implemented changes:
1. Profile old replay, new transaction compile, parse and dialog time separately. Ordinary `Editor/ManagedWorkspace.cs` Commit calls `AppendManagedJournal`; the latter replays all preceding steps in `Core/ManagedJournalAuthoring.cs`. `Core/ProjectJournalCompiler.cs` implements replay, exact source and hash-chain verification, step limits and the private `journalVerified` trust marker. Do not expose a caller-controlled trust flag or accept unverified intermediate bytes.
2. Introduce a compiler-owned revision/session abstraction bound to the authenticated original and exact journal prefix, with immutable/defensively copied data and dependency identity checks where relevant. Compile a new transaction only once against its trusted predecessor; publish history only after all existing validation succeeds. Preserve existing journal schemas and full independent replay on import/export/verification. Compare incremental and replayed bytes, hashes and transaction counts for existing fixtures, and test tampered inputs, failures, branching after undo, proof and atomic edits. Do not silently relax the separate AB restrictions.
3. Address the 12-transaction ceiling only after the incremental path is validated, retaining bounded journal size, operation count, output and allocation limits. Measure longer editing sessions and history memory. Avoid an unbounded cache of full package snapshots.
4. Reduce redundant parsing and hierarchy/timeline rebinding based on measurements. Separate modal dialog time from actual processing. Recover native animation timebase and address protected transforms/rendering parity after core latency work.

## Windows evidence supplied by user
| Operation | Total | Journal append | Other timing |
|---|---:|---:|---|
| v0.87.2 fourth keyframe edit | 4787 ms | 4207 ms | parse 235 ms, hierarchy 165 ms, timeline 174 ms |
| v0.87.3 fourth keyframe edit | 5000 ms | 4271 ms | parse 248 ms, hierarchy 193 ms, timeline 225 ms, preview 58 ms |
| v0.89.0 third transaction (text creation) | 47982 ms | 6215 ms | parse 206 ms, hierarchy 165 ms, preview 177 ms |
The last total includes dialog interaction and other uninstrumented work; do not treat 47.982 s as processing time or assume all unaccounted time is dialog time. Nested profiler stages can overlap. Playback reached 23.9 FPS and 1793 rendered frames with one device creation, zero releases and zero cache clears in earlier testing. Sustained FPS and editing latencies are observations, not guarantees.

## Constraints
Retail PC AD/SDF 173 primary; preserve existing AB/SDF 171 and SplitScreen work without making it an acceptance blocker. C#/.NET 10/WPF and native C++ D3D9 renderer; no new JavaScript/Python runtime or build dependencies. Retain ownership, relocation and journal safeguards. Exports must ultimately work with stock Driver.exe without an ASI. No stock-game validation performed by this integration.
