# v0.63.0 — Rendering performance and caching

Baseline v0.62.0, retail PC. This is a source-level performance implementation, not a measured frame-rate improvement. Windows compilation, managed acceptance, WPF/GPU and in-game validation remain deferred. No game assets or native renderer files were modified.

## Repeated-work audit

The primary FrontEnd SDF at 20029472 contains 427,269 relocation/class records in the archived authenticated inventory. Rebuilding the graph for ten preparations of that same SDF would process 4,272,690 records; retaining it would require the first 427,269 and avoid 3,845,421 subsequent record visits (90% of graph construction visits in this illustrative workload). This is not a timing or total-frame-speed estimate. All fourteen inventoried stock SDF blocks are below the new 500,000-record retention limit. The ordinary Fonts/loc/global dependencies total 2,506,752 source bytes. File contents are still read each time; repeated parsing and catalog merging can be avoided.

## Implemented

- `Core/Package.cs`: file-open parsing takes ownership of the fresh file buffer rather than immediately cloning it. Public `Parse(byte[])` continues cloning caller-owned bytes. All original size and CHNK validation gates remain in place.
- `Core/RenderPreparationCache.cs`: revision-scoped, synchronized reuse of one render relocation graph, one mesh catalog, ordinary and stencil material-pass lookups, bounded decoded meshes, and one selected page's decoded scene definitions. The public authoring/compiler graphs and publicly returned mutable mesh/scene records remain separate. Only private sampling consumers reuse scene definitions; frame values, transforms and projection are still calculated for every request. Scene keys include SDF, page, version, camera/text-scale policies, and ordered object offset/class pairs. Directory changes invalidate resource caches. Graph identity includes SDF and legacy mode; the constructor's block guard is repeated on hits. New parsed revisions have independent caches.
- `Core/PreviewDependencyCache.cs`: one ordered dependency snapshot; every access rereads the source bytes and compares them exactly, not by timestamp or filename alone. Changed/missing files cannot be served from a stale snapshot. A different main revision rebuilds the merged dependency set, while unchanged dependencies may be reused. Duplicate/conflict resolution and local texture preference remain the existing `RenderDependencySet` implementation. The editor treats the snapshot as read-only; callers must not mutate returned package or dependency metadata.
- `Editor/ManagedPreview.cs`: workspace, timeline and modal previews share the bounded dependency cache. `renderPerformance` diagnostics expose elapsed CPU preparation, dependency preparation, audit/shader preparation, texture materialization, and cumulative cache counts. The timer excludes GPU dispatch and some final diagnostic/bounds construction. The draw packet schema, shader selections, DDS file byte validation and native upload path are unchanged. Cache use is on by default; set `DSF_MM_DISABLE_RENDER_CACHE=1` in the environment before launching the editor to use uncached preparation. Core tests may set `Package.RenderCachingEnabled=false` and `PreviewDependencyCache.Enabled=false`.

## Retention policy

| Cache | Bound |
| --- | --- |
| Render relocation graph | One SDF graph per package, up to 500,000 relocation/class records |
| Mesh catalog and material pass dictionaries | One ordered directory revision |
| Decoded mesh payloads | 256 entries / estimated 16 MiB, clear on overflow; oversized entries bypass retention |
| Scene definitions | One page/policy; 2,048 scenes, 20,000 tracks, 100,000 keys, 100,000 memberships, 20,000 object identities |
| Dependency snapshot | One main revision, up to 32 dependencies and 128 MiB of combined source bytes |

Limits describe retained cache contents, not total process heap usage. Transient allocations are not counted. The cache doesn't approximate time, alter vertices or reuse finished frame packets. DDS export continues validating existing disk bytes; native D3D9Ex already has a texture-upload cache. Final text layout and dynamic texture overrides remain fresh, including action/scene-driven changes. Full frame caching, GPU scheduling, texture decompression, disk I/O avoidance and aggressive glyph-layout reuse are deliberately deferred until state keys and invalidation can be verified.

## Verification

The repository adds `Revision-scoped render caching and exact prepared packet parity` to the managed acceptance catalog. The group compares complete serialized prepared audits with caching disabled and enabled on the authenticated FrontEnd, covering stored meshes, different animation frames, layer and camera composition, viewport/profile changes, explicit clearing, public mesh result isolation, stock camera recovery and SDF 171. It also checks dependency cache hit counts, same-size/same-timestamp file replacement, dependency order, main revision identity, disabled mode, count-budget bypass and missing-file behavior using temporary files. Actual execution is pending; no managed pass or performance result is asserted.

Historical managed acceptance count: 117/133 (88.0%); 16 newer groups pending, plus historical regression testing. The historical 117 are not newly re-run in v0.63.0. No new visual profile coverage is claimed. The 9/13 bounded cameras and the four model-backed protection guards remain unchanged.

When resuming Windows validation, the focused group can be run with:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('Revision-scoped render caching and exact prepared packet parity')"
```

Compare the same page, options, resolution and frame sequence in fresh editor sessions with and without `DSF_MM_DISABLE_RENDER_CACHE=1`; use repeated runs and export workspace diagnostics. Report preparation timings and GPU frame performance separately. Check working set as well as elapsed time.

## Next

v0.64.0 — Integrated editor usability. Integrate the existing bounded preview options and diagnostics into consistent workspace profiles; preserve strict defaults for unvalidated rendering features. Remaining visual fidelity work includes CObject3D/boxmap execution, destination_marker and dynamic camera membership. Do not equate render coverage or avoided parser work with native pixel fidelity.
