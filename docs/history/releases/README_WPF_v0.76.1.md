# v0.76.1 — AD fixed-footprint leaf reparenting

Source release candidate, based on the exact v0.76.0 archive. AB compatibility is deferred.

## Implementation

`HierarchyReparentV761.cs` introduces `InspectHierarchyReparentV761` and `CompileHierarchyReparentV761`. A supported AD 2D leaf can move from a nonterminal position in an existing nonempty `CObjectEmpty2D` child list to a different existing nonempty group on the same page, before an existing child. The source must retain its terminal child; the destination may not exceed 32 children, and the moved leaf's resulting depth is bounded to eight. All involved lists must contain supported common 2D classes and have valid private hierarchy pairs. The page root inventory and full graph reachability are checked.

Only four pre-existing relocated pointer words are changed: the source predecessor/head, destination predecessor/head, moved leaf's next sibling, and object parent (+0x3C). The reparse checks identities, all child chains, root order, class and relocation tables, and untouched byte ranges. Neither render order nor saved state, animation, resources or controls is rewritten. Local transforms are preserved, not world-space transforms; inherited activation and native scene/control semantics can change and remain unvalidated. This is intentionally a bounded experimental operation rather than a replacement for the existing growth-based hierarchy compiler.

The `reparentLeafV761` operation is exposed through raw structural journals and named atomic journals. WPF adds **Reparent leaf (fixed-size)…** to the hierarchy context menu, listing screened destination groups and insertion positions. Existing journal formats and operations are retained. The operation refuses AB, root/terminal objects, subtrees, empty destinations, same-parent moves and insertion after the terminal.

## Independent verification

All six authenticated AD packages, twelve SDF blocks, 297 pages and 20,372 objects inspected. The independent graph-level screen finds 3,026 eligible leaf objects across 57 pages, of which 2,845 belong to multi-scene pages. There are 293,343 candidate object/parent pairs, not individual insertion positions or managed successes.

| Package | Candidate objects | Binary witnesses |
|---|---:|---:|
| FrontEnd | 168 | 2 |
| Online | 1594 | 2 |
| SinglePlayer | 605 | 2 |
| FilmDirector | 595 | 2 |
| Permanent | 0 | 0 |
| menusmaster.sp | 64 | 2 |
| Total | 3026 | 10 |

The separate Python research tool (not shipped inside the runtime repository or required by the app) reconstructs head and interior destination insertions. Ten witnesses passed reparse and exact binary reversal; eight are ordinary GUI FCHUNK cases and two are streamed SP cases. All examples move the first source child. The result is repeated byte-identically. Witnesses in different packages can share stock names or layouts; they are not ten unique page profiles. The oracle checks only binary structure and does not validate game behavior.

The new managed acceptance group `AD fixed-footprint leaf reparenting` is registered, with independent SHA-256 fixtures, rejection checks, byte-span checks, named and raw journal parity, replay and reverse edits. It is not executed because .NET and PowerShell are unavailable. AD gate: 144 registered groups; aggregate: 146. No new Python or JavaScript runtime dependencies. Existing research helpers and native renderer unchanged.

To run the offline verifier, extract the separately distributed offline verification archive, then run `python audit_v0761.py --repo <repo> --resources <original files> --output <reference.json>`. It uses the repository's existing audit_graph.py. For managed validation on Windows use `powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\\Validate-Managed.ps1 -AdOnly -Resources 'E:\\Games\\Driver San Francisco Hook Test' -Group @('AD fixed-footprint leaf reparenting')"` or run the entire AD gate without -Group. Do not treat this release as runtime certified.

## Remaining structural work

Generalized deletion, new object creation, moving complete subtrees, root/terminal moves and empty-parent moves are not expanded. Streamed AD SP structural growth is also still pending. These restrictions are independent of AB compatibility.
