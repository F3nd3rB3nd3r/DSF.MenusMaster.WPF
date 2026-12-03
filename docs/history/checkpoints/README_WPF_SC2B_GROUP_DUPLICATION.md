# SC2B — Flat root-group duplication

## Scope

Source checkpoint extending SC2. Introduces a bounded `cloneGroup` journal operation for a root `CObjectEmpty2D` with 1–32 direct `CObjectSprite` leaves. All members must satisfy strict ownership, activation, mask, class, reset, render-list and channel-free scene membership checks. Ordinary authenticated SDF 173 CHNK repacking only. No JS, Node, Python runtime dependency, no native renderer changes, no change to ABI `0x0002000C`. Not a claim of arbitrary subtree support or in-game validity.

## Binary findings

Across six original AD packages and 12 SDF blocks, all 1,758 `CObjectEmpty2D` objects have their next known class/relocation-target boundary exactly 172 bytes (`0xAC`) after the object start. This is serialized allocation evidence, not a native runtime sizeof assertion. The independent audit found no other relocation fields inside these records beyond `+04,+0C,+10,+3C,+50,+7C,+80,+84,+88,+8C,+90,+94,+A0`; fields may be absent. The new group compiler requires this boundary, validates complete relocation slots and rejects unresolved inbound/outbound links. The SC1 historical ownership fixture is unchanged (it remains conservative for non-sprite extents); the separate Empty2D reader reports the new evidence.

A preliminary shape/channel scan of ordinary GUI packages found 111 groups with at most 20 members consisting of Empty2D/sprite classes, of which one had exclusively channel-free scene memberships on all members. This is a preliminary filter, not universal eligibility. The independently verified group is `Screenshots` on `eManualDetails` in `GUI_FrontEnd(10).fchunk`, SDF 28655648, page 459696, root 381088. It has eleven direct sprite children. The original root has flags `0x4005`, two M/D render memberships, and reset channels 0,1,25,34,35. It is not safe to assume arbitrary groups have this profile.

## Compiler operation

* Plan the ordered root and all direct leaves; reject unknown classes, nested groups, aliased or unproved private fields, additional inbound references and animated tracks.
* Allocate independent object records, names, private matrices/sizes, saved-state records and reset values. Assign monotonically increasing unique block UIDs. Root receives the chosen name; children receive `name_1` through `name_N` in original sibling order. Names and name hashes must not collide.
* Remap all internal parent, first-child and next-sibling pointers; share original menu/page/container and sprite resource nodes deliberately. Only the root's stored/reset local X and Y are modified, while all child local values are copied unchanged. The effect on live world transforms and visuals is not validated.
* Insert the new root immediately after the source root in the root list. Add each clone's scene/render/saved membership immediately after its corresponding donor entry, preserving both original and clone relative order. Batch each affected render UID index and page name index once; increment scene counts by the number of additions. This insertion policy is a bounded editor choice, not a confirmed native authoring requirement.
* Repack only the affected SDF. Validate original word preservation outside explicit writes, metadata, full package/page identities, original hierarchy, clone identity/private ownership, exact membership order and post-clone eligibility before returning any bytes. Journal replay uses the same transaction with original SHA authentication. No raw unverified intermediate can compile.

## Reference results

Independent Python binary reconstruction (outside repository/runtime) re-parsed the complete result and verified both SDF blocks, original hierarchy, name index, root list, clone sibling order and every affected scene/render/saved list. Original CHNK repacks exactly before mutation. The reference case contains 12 new objects, 248 independently allocated member spans (excluding new hierarchy/list/index allocations), 12 scene entries, 24 render entries, 12 saved-state entries and one root entry. Page count of objects: 214 -> 226. SDF payload: 585348 -> 597624 bytes (+12276); full FCHUNK: 29372416 -> 29388800 bytes (+16384). Output SHA-256 `c98f002847e21920f0790ffe7a8d5b012711a0dd6824f08ede5846f0e5f5a2d1`. Original resources are not distributed. Reference hashes/data only are bundled.

## WPF usage

Open authenticated FrontEnd, select `eManualDetails`, select `Screenshots` and open Inspect page / selected object. Use Check group duplication eligibility, then choose a unique group name and X,Y. Duplicate group submits one existing authenticated journal transaction. The structural ownership report includes the group plan or rejection reason. Preview, undo, staged draft and export use existing pathways. Resource sharing is intentional; independent resource cloning is future work.

## Acceptance

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- 'E:\DSFResources' "$PWD" --structural-group-duplication-only
```

The two new groups compare exact Empty2D boundary hashes across 12 original AD blocks and compare the C# group output to the independently generated full binary SHA. They also check replay, repeated cloning of a replayed group, child hierarchy, copied position matrix ownership, preserved local pose, invalid names/positions, empty and child-as-root rejection, and unauthenticated output rejection. Total acceptance groups: 79. **C# compilation and execution are pending** (no SDK in this environment). WPF, renderer and game behavior are not tested here.

## Remaining work

Generalize nested groups, mixed class extents (text, mesh, 3D), animation channel ownership and track remapping, reference-aware resource duplication and structural operations across pages. Do not remove the guards without additional verified data. SC3 resource ownership/remapping can proceed next, or animated subtree planning can be tackled first because the channel-free constraint substantially limits real original group eligibility.
