# v0.33.0 — Mixed subtrees and resource ownership

Retail PC SDF 173 only. Baseline v0.32.0. No native renderer/ABI changes (0x0002000C), no new runtime dependencies. The managed changes are source implementations, not executed managed tests.

## Implementation

- Extend `cloneGroup` for bounded mixed Empty2D/sprite/mesh2D/text subtrees. Root must remain a nonempty Empty2D. Same-parent and page-root duplication are supported; existing hierarchy, animation, reset and M/D registrations remain mandatory. Limits: 128 objects, depth 8, 32 children, 1 MiB added payload.
- `CObjectMesh2D` observed serialized extent 212 bytes; `CObjectText` 316 bytes. These are allocation profiles, not runtime `sizeof` claims. Mesh and text resources are shared by default. Text's font node remains shared, while its sizes and 16-byte private state at +0xE8 are copied. The resource pointer at +0xBC and text font pointer at +0xC0 retain the original registered resource identity.
- A separate text registry at the page object container +0x1C is rebuilt. The packed word at +0x20 contains a low-word zero-prefix count and high-word text count. Preserve existing text/3D-text membership/order, insert each duplicated text after its donor and retire the original array relocations. The planner requires exact membership and unique array ownership. Audit covered 284 nonempty page containers (including containers without a text array).
- `forkResource` adds a new resource node and registered CResText or CResSprite metadata, and rebinds exactly one selected 2D object. The resource node (40 bytes), sprite (108 bytes) and text resource (56 bytes) use bounded profiles. Preserve and reconstruct type-specific and global name-hash indexes; insert into the original typed linked list. Existing global cross-type hash collisions are not silently expanded. New collisions and ambiguous source registrations reject. Text buffers are copied independently; sprite UVs are copied while the image remains shared. Runtime logic that replaces the binding is not rewritten. Existing UV and stored-text editing operations work against the newly allocated resource; journal replay is designed to authenticate each step. Explicit separate fork is chosen instead of automatically cloning shared resources, to avoid needless copies and unpredictable resource identity changes.
- Inspector: check eligibility and known serialized consumer count, enter a unique resource name, fork selected object. Subsequent edit is a separate transaction. No arbitrary mesh geometry/image/font duplication yet.

## Offline evidence

Independent planner: 1,433 new-scope mixed-class candidates; 1,065 passed (900 mesh-only among new classes, 99 mesh+text, 66 text-only among new classes). The 368 rejected candidates are retained in the evidence with categories, e.g. unsupported activation, reset, animation and list profiles. This is candidate eligibility, not 1,065 reconstructed or runtime-tested outputs. Seven mixed subtree references reconstructed and reparsed, total 101 objects, 16 text registrations, 2,602 private object/reset allocations, 100 float tracks, 270 keys. Largest 58 objects at depth 3. Five fork references reconstructed and reparsed, then independently edited: two sprite UV cases, narrow text, wide text, and a text object in a newly duplicated mixed subtree. Source resource and other serialized consumers remained unchanged. One wide text donor had 36 known consumers. Full source and expected output SHA-256 values are in evidence JSON. Original binaries were not modified.

## Acceptance

Windows with .NET 10 SDK and the original source resources:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --structural-resource-ownership-only
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1 -Resources 'E:\DSF Resources'
```

82 acceptance groups defined. The new managed suite checks reference hashes, identities, journal replay, isolated edits, duplicate-name rejection and unauthenticated export rejection. The old negative test for `credits_6_null` is replaced by a still-rejected reset-profile donor because the former mixed group is now eligible. The environment has no .NET SDK, C# compiler, WPF/D3D runtime or retail game execution: no C# compilation, managed suite, UI/GPU or in-game pass is claimed. Independent Python tooling was external to the repository; no Python or JavaScript runtime source was added. The original structural ownership diagnostic still uses its conservative generic profile for unsupported classes; the new eligibility methods use dedicated checks.

## Next

v0.34.0: generalized registered button creation and safe event/logic references. Mixed subtrees still exclude buttons, 3D members and unknown reference layouts. Keyed integer/string animations, unsupported registration/reset profiles, cross-page transfer and multi-operation structural transactions remain open.
