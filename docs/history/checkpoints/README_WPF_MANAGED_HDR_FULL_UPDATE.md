# Managed HDR graph update — luminance, bloom, tone mapping and edge processing

## Scope

Baseline: `DSF_MenusMaster_WPF_Managed_HDR_Bloom_Update.zip` (550 files). The new HDG3 diagnostic submits all 31 archived HDR nodes on the same isolated D3D9Ex device, including two descriptor-matched vertex-sampler links. This is not a game-frame replay: nodes 0/1 are independent initialization diagnostics, texture-to-surface ownership remains unproven, and missing PS constants and external scene/history/area-map data are explicit synthetic fixtures. A separate post-step-30 resolve draw is present in the captures and remains outside this graph. No ordinary viewport behavior is changed.

## Candidate graph

| Node | Source(s) | Notes |
|---|---|---|
| 0,1 | explicit constants | independent initialization diagnostics |
| 2 | external 480×270 FP16 | explicit particle fixture |
| 3 | external 1×1 R32F | .75 previous luminance |
| 4 | 2, external 1920×1080 FP16 | shared scene fixture |
| 5 | 4 | luminance |
| 6–12 | previous node | R32F reduction |
| 13 | 12, 3 | adaptation .375 |
| 14 | 4, 13 (PS), 13 (VS) | threshold .125 |
| 15–22 | previous node | Gaussian pyramid/initial upsample |
| 23–27 | 20,19,18,17,16 respectively; previous accumulation seed | separate RGBA ONE+ONE ADD |
| 28 | external scene, 27, 2, 13 (VS) | tone mapping, candidate PS constants |
| 29 | 28 | edge detection |
| 30 | 29, external synthetic 165×165 A8 area map | directional edge processing |

32 sampled links (30 PS, 2 VS), 5 additive seed links and 5 external texture bindings (4 distinct synthetic inputs; scene fixture uploaded twice). Per graph: 62,026,272 request bytes, 52,848,024 readback bytes. Linked pixel payloads are zero-filled, retained only for old HDP1 compatibility, and ignored by native execution. Vertex links use the existing 1×1 point-sampled R32F descriptor and existing native sampler binding. HDG1/HDG2 semantics are unchanged. Retained GPU textures and snapshot copies preserve earlier outputs; readbacks are diagnostic only. This is not optimized for interactive use.

Capture audit: in all 13 HDR frames pass 15 and the six-draw 22–27 accumulation use the same surface. Repeated sampled texture pointers identify the same scene input in 4/s1 and 28/s0, and the same particle input in 4/s0 and 28/s2. These observations constrain candidate edges but do not establish texture/surface identity. An additional resolve pair `0x9F53016F/0x5FABC78E` follows step 30 in all 13 frames. Authenticated PS SHA256 `4a63f6c238c2c648c2e922c403c893b147b08af385c5b54582f8bb94a855e0b7`, 2404 bytes, named `g_samDiffuseMap` (s0), `g_samAreaMap` (s1), four LRP instructions outside the current bounded interpreter. Its native constants and complete input binding evidence are not in the 31-step manifest. Step 30 is not the final display resolve.

## Implementation

- `Core/HdrNativeFull.cs`: candidate graph, input identity/extent and blend guards, full ordered target layout, per-pass conditioned CPU sample checks. CPU reference samples use decoded storage bytes of the actual previous GPU targets and additive seed. All externally supplied texels are regenerated from the exact declared fixture; samples include border and center. 697 samples per graph, per-channel differences and target hashes. Sampled nonfinite pixels and invalid output length are rejected; this is not an exhaustive nonfinite scan or a global end-to-end framebuffer comparison.
- `Core/HdrNativeFixture.cs`: optional explicit external texture generator, skip isolated samples, zero-fill linked pixel payloads. Existing callers retain the original behavior.
- `Native/hdr_chain.h`: new HDG3 magic retains HDG2 layout and permits descriptor-matched prior vertex targets. HDG1/2 still reject vertex links. Existing D3D executor already selects vertex or pixel sampler stage and retains targets. ABI `0x00020007`.
- `Editor/HdrPassLabWindow.cs`, `Editor/D3DViewport.cs`: Run native HDR graph (0–30), isolated context, no partial-result acceptance, JSON export. Normal WPF compositor remains unchanged.
- `Tests/ManagedHdrFullTests.cs`: exact wire identities and 1,394 conditioned sample expectations on synthetic per-stage readbacks; error metrics and invalid readback rejection. Authored, not executed here.
- `Tests/verify-hdr-native-full.py`, `Tests/hdr-full-native.cpp`: independent HDG3 packing, authenticated SM3 token evaluation on synthetic predecessors and strict portable C++ parser tests. `evidence/managed-hdr-native-full-oracle.json` retains samples, graph hashes and capture audits.

## Executed checks

- 2/2 full HDG3 graph requests accepted; 464 malformed variants rejected by actual compiled C++17 parser with warnings treated as errors.
- 62 nodes, 64 sampled dependencies (4 vertex), 10 accumulation links, 10 external bindings, 1,394 independent conditioned sample expectations. Synthetic predecessor outputs intentionally differ from shader expectations; these are tests of local comparison, not a rendered image or full CPU reference.
- 13/13 captured surface reuse observations; 13/13 following resolve draws.
- Previous HDG1: 2 accepted, 240 rejected; HDG2: 2 accepted, 268 rejected; HDP1: 31 accepted, 821 rejected. All three prior oracle files byte-identical after regeneration.
- Historical material 11/11, SFX 9/9, XAML source contract 73 controls / 62 handlers.

## Build and tests

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build-ManagedOnly.ps1
.\build\app-managed\DSF.MenusMaster.Editor.exe
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-hdr-full-only
```

Rebuild both the native DLL and managed application due to ABI `0x00020007`. The focused test needs the original authenticated `SfxMisc.fchunk`; the `-Resources` managed build includes it. Portable test: `g++ -std=c++17 -Wall -Wextra -Werror -O2 Tests/hdr-full-native.cpp -o /tmp/hdr-full-native` then `python Tests/verify-hdr-native-full.py /path/to/SfxMisc.fchunk /tmp/hdr-full-native`.

No .NET SDK, Windows native compiler or GPU execution in this environment. No in-game testing, no full historical renderer rerun. Actual vertex texture render-target sampling capability, format conversion, blend behavior, missing native constants, texture ownership, anisotropic filter behavior and GPU visual parity remain unresolved. Next: recover the additional resolve pass (LRP and complete binding evidence), allow explicit editor frame inputs and optimize graph resource allocation before considering viewport integration.
