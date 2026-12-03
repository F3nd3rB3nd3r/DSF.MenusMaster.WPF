# Managed HDR native reduction chain update

The isolated HDR executor now supports an explicit forward dependency graph on one D3D9Ex device. The first managed graph implements the hypothesized luminance reduction steps 6–13 using the captured R32F dimensions and original shader pairs. No game is launched. The ordinary WPF viewport and compositor remain unchanged.

## Implementation

- `Native/hdr_chain.h`: portable HDG1 parser, embeds the existing HDP1 request format. Validates all nodes and readback extents before GPU work, limits graph to 32 nodes and 128 MiB of request/readback data, rejects cycles/forward links, duplicate input links, invalid input ordinals, incompatible texture dimensions/formats, and vertex-stage dependency links. Each link supplies one previously rendered GPU texture to a later pixel sampler.
- `Native/renderer.cpp`: extracts the common `hdr_execute` function used by the existing isolated single-pass API and new `mm_hdr_chain` API. A chain retains earlier `IDirect3DTexture9` outputs, binds them directly on the same isolated device, and releases all resources at exit. Intermediate `GetRenderTargetData` copies are for diagnostic readback only, not for feedback into the next stage. No fallback or partial success is accepted by the managed wrapper. ABI **0x00020005**.
- `Core/HdrNativeChain.cs`: builds the eight-stage graph, supplies explicit previous luminance/adaptation (defaults .75/.375), compares every red-channel pixel with the CPU R32F model, reports per-stage exact numeric and bitwise matches, maximum/mean absolute error, center and mean, and raw readback SHA-256. `HdrNativeFixture.cs` and `HdrPassLab.cs` expose private helpers for uniform pixel fixtures and full CPU target collection without changing public single-pass behavior.
- `Editor/HdrPassLabWindow.cs`: new **Run native reduction (6–13)** button accepts constant or deterministic grid fixtures. The report can be exported using the existing JSON export control. All stages run on a single isolated device. Results are not an automatic parity verdict.
- `Tests/ManagedHdrChainTests.cs`: tests exact request hashes and node layouts, 43,690 independent expected pixel values within stated tolerance, synthetic exact readbacks and isolated final-stage error, nonfinite/truncated readback rejection and invalid fixture arguments. Managed tests not executed here.

## Graph

480×270 explicit R32F source → 128×128 (6) → 64×64 (7) → 32×32 (8) → 16×16 (9) → 8×8 (10) → 4×4 (11) → 2×2 (12) → 1×1 (13). Step 13 also consumes a 1×1 explicit previous-luminance texture and supplied adaptation constant. Seven chosen texture links; two external texture uploads; eight target readbacks totaling 87,380 bytes per chain. Existing HDP1 embedded payloads for linked slots remain in the wire format for compatibility and are ignored by native execution. They are not uploaded or used for chained CPU expectations. The chain is a hypothesized dependency graph, not proven native game resource ownership.

## Build and diagnostics

Rebuild both the native DLL and managed application (ABI changed):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build-ManagedOnly.ps1
```

Open managed workspace, add authenticated `SfxMisc.fchunk`, open HDR pass lab, select constant or deterministic grid, and run **Run native reduction (6–13)**. Export JSON, including per-stage errors and readback hashes. The game is not required. Device capability/creation/upload/draw/readback failures are explicit, with node index, phase and HRESULT. The new path remains independent of JavaScript.

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-hdr-chain-only
```

This test is also included in the managed-only build's optional `-Resources` suites. It requires the authenticated original retail SfxMisc package only. No GPU or Node.js required for the focused test.

Portable native parser and independent fixture reproduction (executed on Linux):

```sh
c++ -std=c++17 -O2 -Wall -Wextra -Werror -pedantic Tests/hdr-chain-native.cpp -o /tmp/hdr-chain-parser
python Tests/verify-hdr-native-chain.py '/path/to/SfxMisc(5).fchunk' /tmp/hdr-chain-parser
```

## Offline verification

- 2 valid HDG1 graphs accepted by actual compiled portable C++ parser (16 nodes, 14 explicit links). 240 malformed graph variants rejected.
- Independent NumPy R32F expected targets: 43,690 pixels over both graphs; 42 selected actual shader-token comparisons across chained stored inputs. All passed. Two repeated runs produced byte-identical JSON and 16 full expected target buffers. Final CPU luminance constant fixture 0.9502595663 and grid fixture 1.4272699356 (synthetic).
- Existing HDP1 parser and fixture generator rerun: 31 valid requests accepted, 821 malformed rejected, 124 projected corners, 37 input fixtures, 697 CPU target samples.
- Historical material reference regressions 11/11, SFX regressions 9/9. Source native import/export contract 26 required names; XAML source contract 73 controls and 62 handlers. Static managed build and reference hashes checked. No Windows native build, C# compilation, managed parity execution or GPU execution here. Full historical regression suite not rerun.

## Remaining boundaries

The eight-stage chain is implemented at source level, not successfully executed on a GPU. The CPU arithmetic model does not establish hardware rasterization, sampling or precision parity. The graph links and previous luminance are explicit hypotheses/fixtures; GPU history persistence across frames, native resource ownership, blending, bloom/Gaussian dependencies, final tone mapping and edge processing remain pending. The intermediate GPU readbacks synchronize the device and are not intended as the optimized production path. Actual game correctness testing remains deferred. The next development direction is a bounded native Gaussian/bloom branch with explicit half-float target links, followed by tone mapping and edge composition. Windows diagnostics remain necessary for confidence in native rendering.
