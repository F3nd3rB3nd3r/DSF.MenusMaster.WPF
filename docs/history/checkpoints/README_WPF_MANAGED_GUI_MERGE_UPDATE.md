# Managed GUI parameter overlay and sprite binding update

Retail PC only; no JavaScript runtime dependency added. Native ABI remains `0x00020008`. The ordinary viewport and existing stencil policy are unchanged.

## Native investigation

- `006BBAD0`: ordered technique lookup, first match, last requested hash/index cache, fallback ordinal zero. The managed model requires a nonempty explicit table; serialized MARC order is a candidate, not established runtime memory order. Cache starts empty in the diagnostic.
- `007159C0` / `00715B20` sprite submission via `+0xC` virtual method. Constructor chain `715F32 -> 698950 -> 699910`, vtable `E17E38`, concrete method `699CA0`, `699CD2 -> BB42E0`; `BB43A6 -> 6BBAD0`, `BB43B3` selected pass pointer; `BB4402 -> BB5A50`, `BB5B4C -> BB5710` deferred 32-byte queue record. `BB5B07` copies list metadata. Consumer `BB6507 -> BC4C80`, `BC4D7F -> BC4A10`, `BC4A59 -> BAF6F0`, `BC4A63 -> BAF7E0`.
- Deferred worker `BC7950 -> BC7770`, `BC7841 -> BC7640`, `BC7764 -> BC6CD0` builds low-byte buckets with full-hash comparison and head insertion. `BC7855 -> BC6FA0` copies base list, `BC72A3 -> BC6EC0` overlays a secondary list, `BC72B8 -> BC6EC0` overlays queued lists in ascending order. `BC6EC0` only updates existing hashes, copies 16 payload bytes plus descriptor into two destinations, and ignores misses. `GuiParameterMerge.Overlay` models logical entries and provenance with explicit base list, not the native packed pointer layout. Runtime base hash membership and exact selected pass expansion are still unresolved. No claim that every dynamic template survives.
- `7159EC` / `715BEB` bind `g_texSprite` (hash A7BF28C0) through BA9FD0, `715A0E` binds the 2D matrix (6BC524AE, renderer +38B8, 16 words), `715C0F` binds 3D matrix array (C948E9FA, +7504, count +7D08 floored to two). Four original GPCH chunks are individually authenticated. CTAB links are PS sampler 0 and VS c0–c3 (2D) or c0–c127 (3D, 32 matrix capacity). The actual runtime matrix values are not recovered by this audit.
- Both 2D GPPM copies specify `rs_zwriteenable` value 0; both 3D copies specify 1. This agrees with 138 captured ordinary 2D draws and 278 ordinary 3D draws, not proof of the complete runtime state merge.
- Across 3,888 combinations of selected Normal/Mask pass and dynamic template, no named state overlap exists: 432 Normal and 3,456 Mask combinations including repeated irrelevant selector choices. Reversing these two unrestricted lists cannot account for the mask discrepancy. Nonzero write templates request nonzero stencil reference, alpha function 6 and depth writes disabled; 29 captured mask draws show reference zero, alpha testing disabled and depth writes enabled. The explicit base membership filter is a possible contributor, not proven explanation.

## Usage

`Inspect materials` now reports authenticated sprite effect bindings, serialized-order lookup examples, two-order state-union diagnostics and a synthetic explicit-base overlay example. None of these changes the native renderer or normal preview policy.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build-ManagedOnly.ps1
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-gui-merge-only
```

Independent Python oracle `Tests/verify-gui-merge.py` verifies 33 native byte anchors, 20 direct call targets, four original GPCH effects/eight register bindings, 96 overlay fixtures with 1,440 input rows, 20 lookup steps and 3,888 state-union comparisons. Repeated generation is byte-identical. Targeted Node material/SFX regressions passed 11/11 and 9/9. Managed suite authored, not executed. No Windows native build, GPU validation, or in-game tests; full historical suite not rerun.

Next: recover the compiled base parameter-list membership and descriptor/type expansion for GUI effects, trace mesh submission, resolve stencil reference/alpha/depth differences before adopting a native viewport state policy.
