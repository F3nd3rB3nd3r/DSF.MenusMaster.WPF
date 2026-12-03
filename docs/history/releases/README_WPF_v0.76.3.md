# v0.76.3 — AD balanced relocation reparenting and structural phase freeze

Source candidate; exact v0.76.2 baseline. Primary retail PC AD only. AB remains deferred. This closes the planned 0.76.x development phase, not universal structural authoring.

## Implementation

`HierarchyReparentV763.cs` and `reparentV763` (raw and named atomic journal) permit same-page cross-parent moves of supported leaves or groups with existing private hierarchy pairs. Terminal source children, appends, and empty destination parents with pre-existing private pairs are admitted if exactly one relocated pointer becomes null and one null pointer becomes non-null. The former relocation table entry is replaced by the latter. No allocation, class-table change, relocation count change or package growth. The operation validates the complete parent/child/root inventory, subtree exclusion, depth (8), subtree size (128), child count (32), private slot shape, source and destination identity, and reparses the output while checking every unrelated byte. The original source must be authenticated or journal-verified. Existing v0.76.0–2 operations and historical journal replay remain unchanged.

The WPF hierarchy menu adds **Reparent terminal / append / empty group…**; only eligible insertion positions are offered. The relocation ordering policy is experimental: all 12 stock relocation lists are unsorted, but that does not prove that replacing an entry in place is accepted by the native loader. Local transforms, animations, control registrations and render lists remain byte-identical; inherited behavior may change. No world-space placement guarantee. No universal deletion, new pair allocation, root movement or cross-page transfer is introduced.

## Independent evidence

All six authenticated AD packages, 12 blocks, 297 pages and 20,372 objects inspected. 3,489 movable roots (606 groups, 2,883 leaves) across 63 pages, 84,021 screened source/destination-parent combinations, using head insertion for terminal sources and append for nonterminal sources. These are conservative screening counts, not managed acceptance or exhaustive insertion-position counts. They overlap earlier profiles and must not be added directly.

| Profile | Screened parent combinations | Independent witnesses |
|---|---:|---:|
| Nonterminal to existing tail | 67,603 | 5 |
| Nonterminal to empty group | 8,186 | 4 |
| Terminal to existing head | 7,990 | 6 |
| Terminal to empty group | 242 | 4 |
| Total | 84,021 | 19 |

All 19 independent binary reconstructions reparse, preserve unaffected bytes, and reverse byte-identically by restoring the changed words. Includes two streamed SP witnesses and all six packages. Maximum witnessed subtree 25 objects. The oracle ran twice with byte-identical JSON. This does not execute the C# compiler, WPF, or the game. Managed inverse-operation and named-journal checks are registered, not run.

## Validation

New acceptance group `AD balanced relocation reparenting`. 146 AD groups, 148 aggregate, registered. .NET SDK, PowerShell and Windows native runtime unavailable; managed build and tests remain pending. No new native renderer code or game binaries distributed. Extract complete source into a clean directory, or overlay the patch on exact v0.76.2. Extract independent Python oracle separately from source; Python is not a build/application dependency.

```
python -B audit_v0763.py --repo PATH --resources PATH --output reference.json
```

Windows:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -AdOnly -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('AD fixed-footprint sibling reordering','AD fixed-footprint leaf reparenting','AD fixed-footprint group reparenting','AD balanced relocation reparenting')"
```

Then use the full AD gate without `-Group`.

## Structural freeze

0.76.x expanded sibling order, same-page leaf moves, subtree moves and bounded terminal/empty-group cases. Generalized deletion, independent object creation, new hierarchy-pair allocations and root-list moves remain restricted; growth-based SP reconstruction remains unresolved. Do not spend another increment on minor structural profiles before actual Windows testing or a concrete editing workflow exposes a blocker. Keep these limitations in the backlog, not hidden behind a completion percentage.
