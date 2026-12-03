# Managed HDR native pass executor

Baseline: Managed HDR Extended Update (503 files). This checkpoint adds an isolated D3D9Ex pass executor and CPU-to-GPU readback diagnostic. It does **not** integrate the native game HDR chain into the menu viewport. Windows compilation and GPU execution are still pending; the portable C++ request parser was compiled and executed on Linux.

## New functionality

- `Core/HdrNativeFixture.cs`: authenticated original SM3 pair, captured target dimensions and format, captured external VS constants, explicit missing PS constants and separate uniform vertex sampler fixtures. Pixel textures are synthetic and packed into captured formats before sampling. The HDP1 request is little-endian, length-bounded, and carries shader code, register rows and texture descriptors/data. CPU expectations use quantized inputs and target-format storage conversion, with up to 25 pixel-center samples per pass. The report retains individual CPU/GPU channel values, absolute errors, maximum and mean error, and SHA-256 of the entire packed target readback.
- `Native/hdr_fixture.h`: shared portable request parser validates sizes, shader token boundaries, unique register/texture slots, finite register values, texture formats and padding. The managed loader authenticates shader identity; the native parser checks structural validity, not cryptographic identity.
- `Native/renderer.cpp`: isolated `mm_hdr_pass` entry point, SM3 and texture/render-target capability checks, system-memory staging uploads, separate pixel and vertex sampler bindings, explicit constant uploads, fullscreen quad and D3D9 half-pixel position correction, actual target-format allocation and pitch-aware readback. The first step's Y orientation is handled explicitly. Diagnostic state disables blending, depth, stencil, alpha testing, sRGB and dithering. No fallback is substituted for unsupported formats or shader creation failures; phase-specific HRESULT is reported.
- `Editor/D3DViewport.cs` and `Editor/HdrPassLabWindow.cs`: each GPU fixture creates and destroys a separate D3D9Ex context. The existing managed workspace's HDR pass lab can execute one selected pass or all 31 sequentially, with synthetic fixtures and exportable reports. CPU-only paths are retained. The normal viewport and compositor remain unchanged.
- Native ABI bumped to `0x00020004`; rebuild both the application and native renderer together.

## Reproduction

Build on Windows with the existing .NET/Windows C++ prerequisites:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build-ManagedOnly.ps1
```

Open the managed workspace, add the authenticated retail `SfxMisc.fchunk` dependency, and open **HDR pass lab**. Choose a fixture pattern. Run **Run selected native GPU pass** or **Run all 31 GPU passes (suggested fixtures)**. Export JSON. Batch completion counts successful draws/readbacks; it is not an automatic parity verdict. Actual game captures are not required for this diagnostic. The original source SHA-256 is `aec519cfabde5d625d4dfe4fe859021b7bbf6e1bcec427d21cc8a11a41621111`.

Managed-only focused test (authored, not executed here):

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-hdr-native-only
```

Portable C++ parser and independent fixture generator (executed on Linux):

```sh
c++ -std=c++17 -O2 -Wall -Wextra -Werror -pedantic Tests/hdr-fixture-native.cpp -o /tmp/hdr-fixture-native
python Tests/verify-hdr-native-fixtures.py '/path/to/SfxMisc(5).fchunk' /tmp/hdr-fixture-native
```

## Verification

- 31 independently generated HDP1 requests, covering all 13 shader pairs and four captured target formats.
- 124 projected quad corner checks, 37 input texture bindings (35 pixel and 2 explicit vertex fixtures), 697 CPU target sample expectations.
- Portable C++ parser: 31 valid requests accepted, 821 malformed request variants rejected. Compiles warning-free with strict C++17 flags. Not the Windows D3D9Ex renderer build.
- Managed tests target exact request hashes, texture identities, sample locations and CPU expectations, synthetic packed readback metrics and invalid input rejection. Not executed here.
- Historical material reference regressions 11/11; SFX reference regressions 9/9. Source checks 11/11; native source ABI contract 25 required exports; XAML source contract 73 controls and 62 handlers.
- All previous archive paths retained. No in-game testing, complete historical regression run, Windows native compilation, managed compilation or real GPU execution performed.

## Boundaries and next step

All 31 passes have isolated native execution **source and test plans**, not 31 successfully executed GPU passes. Synthetic sampler textures are not captured game textures; missing pixel constants and vertex texture colors are explicit fixtures. Level-zero point/linear filtering, disabled blending and software quantization are deliberate diagnostic choices. GPU partial precision, filtering, render-target conversion and hardware capability differences may produce errors and require Windows validation. The native texture-to-surface graph, native material technique selection, and full composition order remain unresolved. Next development: a bounded native R32F reduction chain retaining previous targets as actual GPU input textures, followed by Gaussian/bloom composition and proven dependency mapping. In-game correctness is deferred.
