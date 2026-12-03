# v0.76.2 — AD fixed-footprint group reparenting

Source release candidate, based on the exact v0.76.1 full repository. AB compatibility remains deferred.

## Implementation

`HierarchyReparentV762.cs` adds a new, separate bounded operation for moving an entire nonterminal `CObjectEmpty2D` subtree between existing nonempty `CObjectEmpty2D` parent groups on the same AD page. The source group must retain its terminal child; insertion is before an existing child. The full page hierarchy and root registration are verified first. Every descendant must be one of the four supported common 2D classes. A subtree may contain at most 128 objects, each child list at most 32 objects, and the resulting absolute depth must not exceed eight. Destinations within the subtree are excluded explicitly to prevent cycles. The destination group must have room for the incoming object. Source and destination links must be existing, verified private hierarchy slots.

The compiler changes just four relocated 32-bit pointer words: the incoming source link, incoming destination link, moved root next-sibling pointer, and moved root parent pointer. Every descendant retains its address, parent within the subtree, hierarchy node, and child order. The reparse verifies all page objects, class/relocation tables, original root order and untouched byte ranges. Animations, saved-state records, resource bindings, controls and independent render lists are not rewritten. Their bytes and identities are preserved, not their native runtime behavior. Inherited transforms and visibility may change; world-space placement is not preserved.

New raw and named atomic journal operation: `reparentGroupV762`. WPF exposes **Reparent group (fixed-size)…**; prior leaf, sibling and growth-based operations are preserved.

## Independent verification

Six stock AD menu packages authenticated against the existing SHA-256 manifest, 12 blocks, 297 pages, 20,372 objects. The independent graph screen identifies 198 supported nonterminal group roots across 17 pages, including 194 on multi-scene pages, and 16,473 eligible object/destination-parent combinations (not individual insertion positions or managed successes). Largest screened subtree: 71 objects. The scan excludes 272 candidate descendant destinations and 2,066 candidate destinations exceeding the depth bound, counted over otherwise group-profile candidates for eligible roots. These are combination counts, not object counts.

| Package | Group roots | Parent combinations | Witnesses |
|---|---:|---:|---:|
| FilmDirector | 15 | 1,209 | 4 |
| FrontEnd | 37 | 698 | 4 |
| Online | 117 | 13,232 | 4 |
| SinglePlayer | 29 | 1,334 | 4 |
| Permanent | 0 | 0 | 0 |
| menusmaster.sp | 0 | 0 | 0 |
| Total | 198 | 16,473 | 16 |

The independent oracle produces 16 distinct full-package output hashes from nine source subtrees, including head, interior, non-first-source-child and nested subtree profiles. All reparse successfully and reverse to the exact original bytes. Largest reconstructed subtree: 71 objects. The audit was repeated with byte-identical JSON. No eligible streamed SP group witness exists under these particular bounds; the historical leaf operation remains available for supported SP leaves. The independent tool does not run C# or the game.

Managed acceptance group `AD fixed-footprint group reparenting` is registered with exact hashes, changed-word checks, descendant/depth rejection, replay, reverse edits and named journal parity. AD gate: 145 registered groups; aggregate: 147. .NET SDK and PowerShell are unavailable, so managed compilation, acceptance, WPF and in-game validation are pending. Python is used solely in the separately distributed research verifier, not in the application or its build.

Offline verification: extract the separate offline archive and run `python audit_v0762.py --repo <repo> --resources <original files> --output <reference.json>`. On Windows run `powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -AdOnly -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('AD fixed-footprint group reparenting')"` or the whole AD gate without `-Group`.

## Remaining structural work

Generalized deletion, new object creation, terminal and root movement, empty destination parents and cross-page animated transfers are still restricted. Do not equate subtree relocation with full structural authoring closure. Terminal/empty cases require a separate relocation-slot or allocation reconstruction proof, because null links are not interchangeable with already-relocated non-null links. Next: investigate bounded deletion and terminal/empty-group restructuring, including dependency ownership and relocation-table updates. No AB work was added.
