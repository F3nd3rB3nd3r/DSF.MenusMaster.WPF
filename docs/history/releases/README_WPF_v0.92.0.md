# v0.92.0 — Bounded revision cache and history restoration

Implementation candidate from exact v0.91.0 release archive. Primary scope: retail PC AD. No Native renderer or existing binary operation implementation changes. No new runtime or build dependencies.

## Windows evidence supplied for v0.91.0

User reported ordinary keyframe edits approximately 2 seconds (previously approximately 4 seconds), text creation 3.5–4 seconds, and undo nearly 6 seconds. Screenshot: keyframe edit 2→3 transactions, 1,803 ms total; append 1,193 ms (0 prior transactions replayed, dependency 0 ms, preparation 199 ms, compile 753 ms, finalize 241 ms); package parse 235 ms, hierarchy 192 ms, timeline 177 ms. Undo 6→5 transactions: 5,991 ms total, independent replay 5,201 ms. This confirms warm append and the remaining history bottleneck. Prior v0.87.3 screenshot record was 5,000 ms total, 4,271 ms append; comparison is observational, not a controlled benchmark.

## Implementation

- Compiler-owned LRU cache: up to eight exact immutable journal strings and verified private binary revisions, with an aggregate 192 MiB budget for binary arrays plus UTF-16 journal payloads. Includes active revision, not an additional active binary copy. Typical 29.4 MB FrontEnd package allows six cached revisions; large packages allow fewer. Small object overhead, transient compiler allocations, original package, workspace bytes, and the separate journal-text history are excluded from this budget. No parsed mutable Package is retained by the cache.
- Append uses its existing active verified predecessor path. Only fully verified success publishes a new revision. History restore checks the exact journal string in the authenticated original instance. Cache hit reauthenticates external donor dependencies, clones bytes for caller, and promotes that revision to active. Cache miss independently replays all transactions and caches the result. Old/abandoned branches may remain in LRU until evicted; editor redo entries are discarded as before and exact identity prevents aliasing a new branch. No disk cache or serialization format change.
- Journal import (`RestoreManagedJournal`), independent `ReplayProjectJournal`, save and export still perform full replay, not cache-backed verification. Cache restoration is a separate API used by ordinary undo/redo only.
- AD transaction ceiling 12→64, for ordinary and replay paths, with the original 64 aggregate journal-operation cap, 16 atomic sequence operation cap, 4 Mi-character journal, 1 Mi-character append step, and 128 MiB package size limits unchanged. AB authenticated source retains 12. Journals exceeding 12 transactions may not replay in pre-v0.92 versions. Journal history text storage remains separately bounded by the maximum transaction count and journal size, but does not deduplicate prefixes yet.
- Workspace timing summary and JSON profile record hit/miss, replayed transactions, replay/dependency duration, cached revision count and accounted bytes. Total restore phase includes copying, lookup and any replay. Original revision zero uses existing editor reset path (no cache needed).

## Tests added/extended (not executed here)

- Warm undo/redo and returned binary mutation isolation; exact-string tamper rejection and branching after undo.
- Proof metadata retained during cached history restoration; deletion protection remains.
- Cached history reauthenticates atomic donor dependencies; missing and modified donors rejected, restored donor allowed.
- Authenticated FrontEnd fixture: 13 consecutive edits, recent revision hit, independent replay byte equality, oldest revision evicted and cold replay reseeding, branch after eviction, preflight rejection above 64 transactions. Exact 64-edit throughput and memory stress still need validation; the existing aggregate operation cap remains.

## Windows validation

Build: `powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1`

Run: `powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -AdOnly -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('ManagedJournalAuthoringTests.Run','Cross-package static visual and resource remapping')"`

In the editor: make at least 13 consecutive keyframe edits; undo/redo several recent edits; branch after undo; export diagnostics JSON. Test a deep undo to an evicted revision (may still be slow), save/export and verify independent replay. Test text creation separately; no direct single-transaction optimization in this release. The v0.93 milestone targets parsing, compiler preparation/finalization and workspace refresh.

Expected diagnostics on warm history: `History: cache hit · 0 transactions replayed · replay 0 ms`. The previously measured non-replay undo time was 790 ms; this is a projection for warm history, not a guaranteed or measured v0.92 latency.

No .NET SDK or Windows runtime available in this environment. Only static source/diff, resource hash and archive checks performed. Windows build, new managed tests, actual latency, memory stress and stock-game validation remain pending.
