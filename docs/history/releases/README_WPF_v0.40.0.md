# v0.40.0 — Hierarchy movement and recursive deletion

## Implementation

- `Core/HierarchyEditingCompiler.cs`: bounded same-page hierarchy editing for CObjectEmpty2D, CObjectSprite, CObjectMesh2D and CObjectText. Supports root and sibling ordering, root-to-child, child-to-root and child-to-child moves. Destination parent must be an eligible Empty2D outside the subtree; insertion index is zero-based after removing the source. Local transforms and render order are preserved; world-space pose and draw order are not edited.
- `moveHierarchy` and `deleteHierarchy` are new raw/named structural journal operations; historical `delete` is unchanged. Atomic sequences, draft previews and replay use the same guarded compiler.
- Recursive deletion updates hierarchy links, page name index, render groups and indexes, scene memberships, saved/reset state, text registry, animation tracks and animator/holder registrations. A shared holder is kept when a surviving animator references it. Resource registrations remain shared. Retired relocation/class slots are removed and checked against all remaining live metadata references. Raw retired payload is not compacted.
- WPF inspector adds hierarchy preflight, move/reparent (parent name and insertion index), and confirmed recursive deletion. Workspace/inspector hierarchy follows serialized preorder when available; other profiles use the existing fallback.

## Independent binary verification

Original authenticated retail packages plus earlier reconstructed prefixes were used in an external independent binary builder. Outputs were reparsed and checked for expected hierarchy and registrations, preserved unrelated CHNK bodies, surviving object identity and local pose, and live references not pointing into retired spans.

| Workflow | Operations | Objects removed |
|---|---:|---:|
| Generated shells and repeated copies | 13 | 12 |
| Animated new page and recopy | 5 | 1 |
| Large animated mixed hierarchy | 4 | 68 |
| Second SDF text group | 3 | 22 |
| Original shared-holder deletion | 1 | 1 |
| Button-bound protection | 6 | 1 |
| Child deletion (head and only child) | 8 | 2 |
| Keyed root reordering | 5 | 0 |
| Total | 45 | 107 |

Seven moves: three root reorder, one child reorder, one root-to-child, one child-to-root and one child-to-child. Nine deletion operations removed 107 objects (84 text, 15 mesh, six Empty2D, two sprite), 138 tracks (56 float), and 53 orphan animation holders; three shared holders were retained. 3,665 allocation spans were retired across the deletion operations, including replaced registrations. The largest removal comprised 68 objects and 47 float tracks. Original `UniqueKey_PleaseWait` provides the shared-holder case. A button-bound visual was rejected by the independent ownership guard; an unbound visual was moved and removed with the existing button record intact.

Exact operation hashes and counts: `evidence/v0.40.0-hierarchy-edit-reference.json`. Example sequence: [v0.40.0-move-and-delete.json](../examples/v0.40.0-move-and-delete.json).

## Safety boundaries

Requires the verified SDF 173 single-Main-scene destination profile and supported allocation/animation/registration layouts. Bounds: 128 subtree members, depth eight, 32 children per node. Rejects final-object removal, external relocated incoming references (including button-bound visuals), unsupported ownership, cycles and invalid insertion positions. Opaque name-based/runtime references cannot be proven absent by relocation auditing; game validation is still required. Retired payload is not reclaimed; missing allocation boundaries can restrict subsequent edits. No destructive cross-page movement, arbitrary input/logic transfer, world-pose preservation or draw-order authoring is claimed.

## Managed acceptance and build

Added `Tests/HierarchyEditingTests.cs` and acceptance filter (89 groups total):

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --structural-hierarchy-editing-only
```

Tests cover exact prefix hashes, move order, surviving identities and poses, removed inventory, navigation preservation, invalid/cyclic movement, button-bound protection, last-object protection, atomic draft rollback and replay. These managed tests were **not executed**: .NET SDK, Windows/WPF and GPU runtime unavailable in this environment. No in-game testing performed. Native ABI remains 0x0002000C. Normal `Build.ps1` usage is unchanged. Extract into a fresh directory.

## Next

v0.41.0: unified visual authoring workspace. Consolidate hierarchy, inspector, selection, preview and queued structural operations into a coherent workflow before expanding unsupported binary profiles further.
