# SC1 — Generalized structural ownership (read-only foundation)

Baseline: RC5 viewport profiles. Retail PC only. This stage adds a structural inventory and subtree boundary planner; it does not add a new binary mutation or relax any existing compiler guard. SDF 171 remains outside structural authoring. The C++ ABI is unchanged (`0x0002000C`).

## Implementation

`Core/StructuralOwnership.cs` builds a page graph from the actual SDF relocation and class tables, not from guessed object-address ordering. One `AdGraph` per SDF is reused by `ReadAllStructuralOwnership`. `ReadStructuralOwnership(sdf,page)` reads a single page. Snapshot identity contains the package SHA-256, SDF and page offsets. Each object records UID, class, name, parent, child offsets, known extent, outgoing relocation slots, incoming slots (including interior targets within the known extent), named private-field candidates, and registration memberships. The five registration kinds are root list, name index, scene member, render group member and saved state. Incoming references outside those known slots are kept as unclassified, not discarded.

The existing bounded sprite recipe establishes a 196-byte class profile for `CObjectSprite`; this is used as the known full profile extent, not as evidence that every sprite is cloneable. Other object classes are represented by a 64-byte common header plus individually recognized fields. The model never estimates a full allocation by subtracting adjacent addresses. The exclusive-span test requires the expected class (where typed), exactly one inbound reference from the indicated slot to the start, no interior class markers and no relocation slots inside. This is serialized ownership evidence only, not a proof of runtime lifetime or an exhaustive allocator map. Name and known 2D matrix/size fields are covered; resource nodes are links, not private copies. Raw outgoing references for incomplete object classes are necessarily partial. Unknown or invalid fields are not authorized for copying.

`StructuralPage.InspectSubtree(root)` returns deterministic descendant offsets, known private spans, internal/registration/external incoming edges, internal/known-external/unresolved/invalid outgoing edges, incomplete extents and blockers. The plan is diagnostic; even no blockers does not authorize compilation. Registration repair, allocation creation, UID/name uniqueness, scene channels, saved reset values, and resource remapping are still required. Existing `SpriteStructureCompiler`, registered-button compiler and project journal compiler are unchanged.

The workspace action **Inspect structural ownership** reads the current working revision, including staged edits. Select an object in the hierarchy first to include a subtree report; otherwise the whole page is reported. The report can be exported as JSON. No package writes are performed.

## Independently audited original reference

A separate raw-binary reader walked original CHNK directories, SDF headers, class and relocation tables, page object records and linked registration lists. It authenticated original inputs against the existing manifest and generated `evidence/sc1-ownership-reference.json`, with a deterministic SHA-256 per page over sorted object identity, incoming slots/targets, registration slots/kinds and candidate spans. It checked the root list against parent topology and required exactly one name-index and saved-state record per object. The audit was rerun and reproduced the same totals. It did not execute the C# implementation.

| Metric | Count |
|---|---:|
| AD packages | 6 |
| AD blocks | 12 |
| AD pages | 297 |
| Objects | 20,372 |
| Root objects | 7,709 |
| Child objects | 12,663 |
| Sprite class extent profiles | 5,480 |
| Other objects with incomplete extent | 14,892 |
| Incoming references within known extents | 155,576 |
| Incoming interior targets within known extents | 0 |
| Exclusive name/matrix/size span candidates | 137,668 |
| Root-list memberships | 7,709 |
| Name-index memberships | 20,372 |
| Scene memberships | 32,559 |
| Render memberships | 42,570 |
| Saved-state memberships | 20,372 |
| SDF 171 blocks outside scope | 2 |

No alias was observed in the tested candidate fields, which is not a claim about all allocations or resource ownership. All 297 reference pages had matching root topology and complete name-index/saved-state membership. The 155,576 references include other edges beyond the five membership classes, and should not be confused with a complete SDF relocation inventory.

## Acceptance and next stage

The new managed acceptance group checks all 297 page fingerprints, counts, registration consistency, subtree partitioning, inbound ranges, synthetic boundary classifications, and rejection of unknown roots/cycles/SDF 171. Run:

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- 'E:\DSFResources' "$PWD" --structural-ownership-only
```

The complete suite now contains 75 groups. C# compilation/execution and Windows UI validation are pending; no SDK or Windows runtime is installed here. Rendering code and binary compiler recipes are unchanged. Next: SC2, build a clone plan for a constrained subtree with explicit class extent and list/index repair profiles; reject unsupported external references. Do not treat SC1 as arbitrary cloning support.
