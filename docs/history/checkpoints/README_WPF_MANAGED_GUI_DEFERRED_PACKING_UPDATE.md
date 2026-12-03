# Managed GUI deferred state packing update

Baseline: Managed GUI Compiled Base Update (615 files). Native ABI remains `0x00020008`. The normal viewport, native renderer and existing FCHUNK output paths are unchanged. This batch adds a bounded C# diagnostic and independent binary/cache oracle, not a runtime renderer replacement.

## Recovered path

| Address | Role |
|---|---|
| 00BC6CD0 | Initialize 256-bucket metadata |
| 00BC6FA0 | Pack base rows into indexed destinations |
| 00BC6EC0 | Apply matching hash overlays |
| 00BC72D0 | Compare desired versus cached descriptors/payload |
| 00BC79E0 | Copy 32-byte record and append compact list |
| 00BC7460 | Assemble payload, descriptor and routing arrays |
| 00BC3790 | Submit parameter arrays |
| 00BC7400 | Invalidate groups selected by bitmask |
| 00BC7640 | Effect identity check |
| 00BC7770 | Worker invocation (initial mask 7 at 00BC77A3, then mask 1 at 00BC786D) |
| 00BC4A10 | Effect application and draw path |
| 00BC36D0 / 00BAF700 | Queue render-state value |
| 00BAF7E0 / 00BC29E0 / 00BC2200 | Commit effect and flush render-state slots |
| 00BAF830 / 00BAF850 / 00BAF8CA | Indexed submission and D3D DrawIndexedPrimitive call |

Authenticated retail executable SHA256 c79987b0548f7130337c3f295c8fe269e120ceddad55c1159e6f5cbc6aa26616. Independent verification checks 81 instruction anchors and 18 direct calls.

## Group 1 bounded packing

34 slots, stride 32 bytes. Cached records at +0x102C0 and desired records at +0x10700 relative to the worker object. For the state subset both destination indices are the state slot, so the two destinations alias. The duplicate ztestenable base rows visit the same physical entry. The descriptor-7 comparison mask is 0x0FFFFFFF for each of the first two payload words; remaining mask words are zero. The first changed effect in each worker invocation invalidates groups 0/1/2 (mask 7); subsequent changes invalidate only group 0 (mask 1). A new batch with unchanged effect does not invalidate immediately. The model uses explicit batch boundaries, a UID/SHA identity proxy (or supplied instance identity), and a caller-controlled forced invalidation for diagnostics only. It models group 1, not textures, constants or the other two groups.

The material inspector now exports packed rows, emitted states, suppressed writes, alias visits and replay examples. Ordered replay uses explicit seeds, not an actual live device state. Previous compiled-base managed test selector conversion corrected: pass the native selector directly, rather than mapping it twice. Managed tests remain unexecuted.

## Executed independent tests

Two deliberately repetitive synthetic batches spanning 3,888 sprite selections: 104,976 state-row visits, 726 emitted updates, 104,250 suppressed, 3,888 duplicate visits, two group-1 invalidations and four effect changes. These are counts for fixture ordering, NOT game performance measurements. Thirteen focused cache/alias/batch fixtures. 1,728 2D mask candidates disagree with 29 captured mask draws on ZWRITEENABLE (0 vs 1), ALPHATESTENABLE (1 vs 0), STENCILREF (nonzero vs zero). Cache suppression and state-slot aliasing alone do not account for these discrepancies. Runtime draw association, effect pointer identity and out-of-band state writes are not established. The 3D mask choices are not compared against the 2D capture.

Previous compiled-base and new packing oracles regenerate byte-identically. Historical JS material reference regressions 11/11, SFX 9/9, static workspace checks 11/11, source contract 73 controls / 62 handlers. No new JS runtime dependency. Full historical renderer suite not run. C# and Windows native compilation and GPU execution not performed here.

## Build and tests on Windows

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build-ManagedOnly.ps1
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-gui-deferred-packing-only
```

Next: identify exact GUI draw-command path, queue ordering, mesh submission and any direct device state overrides. Do not equate the diagnostic candidate states with captured runtime states; in-game correctness is deferred.
