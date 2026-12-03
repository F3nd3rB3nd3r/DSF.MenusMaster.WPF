# SC2 — Verified hierarchy links and child sprite duplication

## Scope
This is the first actual structural authoring expansion after SC1. The existing root-leaf sprite compiler and registered-button recipe are unchanged. The new compiler accepts eligible **child-leaf CObjectSprite** donors, inserts a sibling immediately after the source under the same parent, gives the clone a unique name and UID, copies private data, and updates registration lists/indexes. It is not a general subtree compiler.

## Binary findings
`object + 0x3c` is the parent reference. `object + 0x50` is an optional privately owned 8-byte node. Its first word references the first child, its second word references the next sibling; absent relocation slots must be zero. Following the sibling chain from the first child reconstructs the exact direct child set for each audited object. Every nonnull sibling remains on the same page. This is not a contiguous child pointer array.

Independent raw audit: 12 AD blocks across six packages, 297 pages, 20,372 objects, 11,369 exclusively owned pair nodes, 9,092 nonnull same-page next-sibling edges. No mismatch in the original corpus. The per-block ordered hierarchy hashes are frozen in `evidence/sc2-hierarchy-reference.json`.

## Implementation
- `Core/StructuralHierarchy.cs` reads and validates the serialized pair graph against page objects and parent topology; preserves actual sibling ordering.
- `Core/ChildSpriteCompiler.cs` implements a strict plan and binary writer. It allows optional verified private matrix/size fields at +0x90 and +0xb0, rejects unclassified object relocations or inbound references, requires known activation/mask/reset profiles, validates complete page name/root/saved membership, and accepts only channel-free scene memberships (possibly multiple) with exactly M/D render memberships. It preserves the original resource node, page, menu and parent pointers. It copies private data and adjusts local pivot position, pivot flags and reset X/Y; other cached matrices are copied as stored. It handles terminal child/saved/scene nodes, but terminal render list members remain protected. It validates complete package reparse, all original object identities, child ordering, list order and the cloned private allocations. Source is immutable.
- `Core/ProjectJournalCompiler.cs` adds `structural.options.op = "cloneChild"`; prior clone/delete output compatibility is preserved because the original compiler is unchanged.
- `Editor/ManagedInspectorWindow.cs` routes eligible child sprites to the new operation. Child deletion is not offered. `Editor/ManagedWorkspace.cs` includes ordered hierarchy and the selected child clone plan or rejection in ownership JSON.
- `Tests/ChildSpriteDuplicationTests.cs` includes all original hierarchy hashes, four exact expected reconstructed binary hashes, journal replay, clone identities and negative cases. The full runner has 77 groups.

## Offline reference results
Independent Python reconstruction (research only; no Python or JS scripts shipped) generated four complete ordinary CHNK candidates and reparsed the rebuilt containers. All original object identities and unaffected SDF blocks were preserved, all child chains matched parent topology, private fields were remapped, and source packages reproduced exactly before edits. The cases are 05_screenshot and terminal 19_screenshot (FrontEnd eManualDetails), Spr.WhiteSquare (Permanent socialMedia_AccountLogIn), and mp_2_heartometer_critical_back (FilmDirector Master, three channel-free scenes). Exact SHA-256 values are in `evidence/sc2-child-duplication-reference.json`. A preliminary raw structural filter found 129 possible child donors including two streamed donors, but that is not a certified compiler eligibility count; full managed checks and ordinary container checks are stricter.

## Limitations
No .NET SDK, Windows WPF runtime or game runtime is available here. The C# implementation, its journal replay and editor integration have not been executed. Independent reconstructed binary fixtures are not outputs from the C# implementation. Native runtime registration behavior remains unvalidated. SDF 171 and streamed SP structural writes are protected. Cloning arbitrary groups, interactive button subtrees, animated scene tracks, masks, deletion of child objects, cross-page moves, and independent resources remain unresolved. Later layout editing of a child clone does not yet have generalized reset propagation (the historical root recipe is unchanged); choose the desired local position at duplication. Existing shader and renderer code is unchanged. ABI 0x0002000C.

## Windows acceptance
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- 'E:\DSFResources' "$PWD" --structural-child-duplication-only
```
