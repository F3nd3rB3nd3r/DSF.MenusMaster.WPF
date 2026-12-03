# Managed HDR bloom / additive composition update

Baseline: Managed HDR Chain Update. This checkpoint implements a bounded native graph for captured HDR steps 14–27 (bloom threshold, multiresolution Gaussian filtering, upsample and accumulation). It does not change ordinary viewport rendering or establish game framebuffer fidelity. It adds no JavaScript runtime dependency.

## Capture evidence and decisions

- Authenticated `SfxMisc` source and embedded capture manifest remain unchanged. `CapturedCompositionGraph.Read` now reports six-draw FP16 accumulation runs: in all 13 captured HDR frames there is a 480×264 format 113 surface at rows 62–67 with six draws of pair `0x40194C7E/0x5F91AEC4` and no intervening clear. In the archived manifest the destination is `0x052C5C60`. This also appears as the step 15 output surface in the first captured frame.
- Pass 22 has alpha blending disabled. Passes 23–27 enable alpha blending and separate alpha blending, with ONE/ONE and ADD for both color and alpha, all channels writable. The five additive draws really do target the same surface in the capture; which sampled texture object owns which earlier output surface is still inferred. The native diagnostic uses a same-format seed copy into a new target for each accumulation pass to preserve immutable earlier snapshots; this is a deliberate diagnostic implementation difference from the observed in-place destination reuse.
- Passes 14 and 15 have anisotropic MINFILTER=3 in the capture (step 14 MAG=3, step 15 MAG=2). The bounded sampler profile uses clamp and linear level-zero filtering, not anisotropic reproduction. Other Gaussian passes use linear filtering. No claim of exact native sampler behavior.
- Pass 14 uses explicit synthetic vertex/pixel luminance `.25` and pixel c0 threshold `.125`; not recovered game constants. Source is a 960×528 synthetic FP16 texture. No native reduction-to-bloom link is claimed. Both constant and deterministic grid fixtures are supported.
- Gaussian weights are recovered from shader embedded constants. The output of each pass is rounded to FP16 storage. The fast CPU filter uses captured offsets and seven taps and checks three points per pass against the original managed token interpreter when executed. Python independently did these checks now.

| Step | Output | Sampled source step | Accumulation seed |
|---|---|---:|---:|
| 14 | 480×264 | external | — |
| 15 | 480×264 | 14 | — |
| 16 | 240×135 | 15 | — |
| 17 | 240×135 | 16 | — |
| 18 | 120×67 | 17 | — |
| 19 | 120×67 | 18 | — |
| 20 | 60×33 | 19 | — |
| 21 | 60×33 | 20 | — |
| 22 | 480×264 | 21 | — |
| 23 | 480×264 | 20 | 22 |
| 24 | 480×264 | 19 | 23 |
| 25 | 480×264 | 18 | 24 |
| 26 | 480×264 | 17 | 25 |
| 27 | 480×264 | 16 | 26 |

All targets are A16B16G16R16F (113). Branch inputs 23–27 reuse the same observed texture pointer as the input of steps 21, 20, 19, 18, 17 respectively; the table's source-step attribution is a hypothesis, not a proven texture/surface mapping. Step 22 starts a six-contribution accumulation chain. Each fixture includes 13 sampled GPU links, 5 seed links, 3 external texture uploads (source, PS luminance, VS luminance), 1,098,600 output pixels and 8,788,800 output bytes.

## Implementation

- `Core/HdrNativeBloom.cs`: managed preparation, capture evidence checks, FP16 CPU image model, exact wire request identities, full-buffer per-channel comparison, raw hashes, center and mean. Raw readback rejects nonfinite channels or incorrect layout. Two fixture modes; pattern 0/1 only.
- `Native/hdr_chain.h`: backward-compatible HDG1 parser plus HDG2. HDG2 node adds a seed ordinal (`UINT_MAX` for overwrite). Seed must refer to an earlier matching FP16 target. Existing sampler dependencies remain forward ordered and descriptor checked. Native target ownership stays per node.
- `Native/renderer.cpp`: isolated native same-device path optionally seeds the new target via same-format `StretchRect`, enables separate color/alpha ONE+ONE ADD, checks FP16 postpixelshader blending capability, preserves previous GPU texture snapshots. No CPU re-upload of linked GPU data. No fallback on device failures. Intermediate readbacks remain synchronizing diagnostics; embedded upload payloads for linked textures are redundant and ignored.
- `Editor/HdrPassLabWindow.cs`: Run native bloom (14–27), JSON diagnostic export. `Editor/D3DViewport.cs` executes on a dedicated device; no partial-result acceptance. The ordinary viewport is not changed.
- `Tests/ManagedHdrBloomTests.cs`: exact HDG2 wire identities, independent sample and mean expectations (numeric tolerance for float/half rounding), synthetic full-buffer comparison and rejection. Authored, not executed here.
- `Tests/verify-hdr-native-bloom.py` and `Tests/hdr-bloom-native.cpp`: independently generated wire bytes, vectorized CPU image model, original shader-token comparisons, actual portable C++ parser validation. Independent report in `evidence/managed-hdr-native-bloom-oracle.json`.

## Executed offline evidence

- 2/2 valid HDG2 requests accepted; 268/268 malformed variants rejected by compiled C++17 parser with warnings as errors.
- 28 nodes, 26 sampled dependencies, 10 seed dependencies; 13/13 captured accumulation runs.
- 2,197,200 FP16 intermediate pixels generated independently (8,788,800 channel values); 84/84 pre-blend token/closed-form sample checks; repeated oracle byte identical.
- Constant final center RGBA = (1.5, 3, 4.5, 1.0419921875); grid = (5.625, 4.5, 3.75, 2.998046875). These are explicit synthetic CPU outputs, not GPU readbacks or game colors.
- Previous HDG1 reduction parser: 2 accepted, 240 rejected, 42 token comparisons and 43,690 expected R32F pixels. Previous HDP1 parser: 31 accepted, 821 rejected; 697 CPU target samples.
- Historical reference material 11/11 and SFX 9/9; static source 11/11 and 26 required native ABI exports. Both original ChapterSelect experimental outputs retain their hashes.

## Build and tests

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build-ManagedOnly.ps1
.\build\app-managed\DSF.MenusMaster.Editor.exe
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-hdr-bloom-only
```

Native renderer ABI is now `0x00020006`; rebuild managed and native together. The focused managed suite only needs the original authenticated `SfxMisc.fchunk`. It is also registered in the managed-only `-Resources` suites. Existing HDG1 requests remain valid.

No Windows C# or Direct3D compilation was available here, no native GPU execution was performed, no game tests were performed, and the full historical renderer suite was not rerun. Actual FP16 blending/copy/filter capability and numerical GPU parity remain unverified. Next: connect reduction to bloom using explicit vertex and pixel sampler links, add the tone-mapping/edge chain (28–30), recover actual source textures/area map/constants, and then integrate with ordinary viewport only after validation.
