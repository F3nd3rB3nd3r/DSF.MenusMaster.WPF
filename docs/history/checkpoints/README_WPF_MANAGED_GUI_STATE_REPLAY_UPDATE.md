# Managed GUI state replay update

The GUI material inspector now exports the original named state slots, the forced device-reset sequence and ordered candidate pass replays. The normal viewport, native renderer ABI (0x00020008), existing material selection and HDR diagnostics are unchanged. No JavaScript runtime dependency added.

## Authenticated retail executable findings

Driver.exe SHA-256: C79987B0548F7130337C3F295C8FE269E120CEDDAD55C1159E6F5CBC6AA26616.

* 0x00BB7CF0 calls 0x00BB79D0 at 0x00BB7D17; the latter initializes 30 exact hash-to-slot pairs using 0x00BB7900. 0x00718E40 retrieves the stored slot by hash. Slots 7, 17, 18 and 19 have dispatch cases but no named entries in that initializer.
* 0x00BAA1F0 stores the lookup result and value in a 16-byte material entry and type 7 plus hash in the associated 8-byte descriptor. 0x00BC3330 uses the same lookup when updating the integer parameter record. 0x00BC36D0 iterates the material entries; its type-7 branch at 0x00BC3722 calls 0x00BAF700 at 0x00BC3730.
* 0x00BAF700 stores the value at [this+0x218+slot*8] and sets the dirty byte at [this+0x21C+slot*8], even if the value is unchanged. 0x00BC4A10 selects the effect via 0x00BAF670, applies parameters via 0x00BAF6F0, then calls the flush wrapper 0x00BAF7E0. The latter calls the effect commit at 0x00BC29E0 when present, then the state translator at 0x00BC2200 (call at 0x00BAF7FC), then two sampler-state flushes at 0x00BC38E0. The earlier 0x00BC2210 address is an internal instruction, not the function entry.
* 0x00BC2200 dispatches 34 slots in increasing numeric order through the jump table at 0x00BC27C0. It clears processed dirty flags. Alpha comparison and alpha reference share a dispatch branch which clears both dirty flags. Depth comparison and enable share a branch but do not clear one another. Explicit blend-operation writes occur even when blending is disabled. A dirty blend-enable slot emits both enable registers and, if enabled, both blend operations.
* 0x00BBC310 forcibly queues 15 state assignments; 0x00BBC940 invokes this reset, a separate sampler reset, then the flush wrapper. It sets engine culling to 0 (D3D NONE), unlike the earlier material defaults (engine 2). It still enables depth writing, unlike the captured ordinary mesh draws. This is a separate reset operation, not evidence that every GUI draw uses that reset. Float scissor defaults use +/-FLT_MAX sentinel bit patterns and sRGB defaults to zero. Fill-mode table at 0x00E9862C maps 0,1,2 to 3,2,1.

## Implementation

`Core/GuiStateReplay.cs` exposes 30 named slots and supports 24 bounded integer slots. The API accepts explicit engine and device seeds, queues supplied updates and returns ordered writes, final engine values and device values without mutating inputs. It does not fabricate inactive register values. Float bias/scissor and four unnamed slots are intentionally excluded. The inspector reports candidate replays from the material-default seed, not a reconstruction of actual per-draw GUI overrides. Technique selection remains unresolved. The viewport and renderer are intentionally unchanged.

## Verification

`Tests/verify-gui-state-replay.py` independently reads PE bytes, reconstructs the slot map and jump table, authenticates 21 instruction anchors, 15 caller links, 30 name registrations and 30 map insertions, 15 forced-reset writes, four scissor sentinel defaults and sRGB default. It replays 122 material passes (686 overrides, 808 D3D writes) and 13 targeted state fixtures (72 writes). Oracle regeneration is byte-identical. The previous material audit was rerun and reproduced byte-identically; 11 material and 9 SFX reference regressions passed. The managed parity tests have been authored but not executed; .NET and Windows GPU are unavailable here. No in-game testing. Full historical renderer suite not rerun.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build-ManagedOnly.ps1
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-gui-state-replay-only
```

Next: identify GUI-specific state overrides at the caller side of the material application path and correlate those with the captured depth, blend and stencil profiles. Do not substitute static candidate snapshots for native execution.
