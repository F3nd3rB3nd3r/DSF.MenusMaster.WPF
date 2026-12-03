# Managed HDR pass laboratory and explicit reduction fixture

Baseline: `DSF_MenusMaster_WPF_Managed_Stencil_Composition_Update.zip` (486 files). All previous files retained. No in-game testing, no changes to native renderer or ABI (`0x00020003`), no new runtime JS dependency.

## Implementation

`Core/HdrPassLab.cs` authenticates the exact retail SfxMisc, the previous capture manifest and extracted shader program spans. Matches each of the 31 HDR steps to byte-identical vertex/pixel pairs; does not claim unique effect or technique selection. The new bounded SM3 CPU evaluator directly decodes the original DCL, DEF, register types, source swizzles and modifiers, destination write masks, straight-line arithmetic and pixel texture sampling. External float register reads are audited from executable operands, not only CTAB. Unbound registers, nonfinite written lanes, unsupported instructions and mismatched texture inputs reject evaluation. The register inventory for unsupported programs is partial. No implicit PS constants: supported steps 0, 1 and 13 need explicit c0; no captured PS register blocks exist. Other supported steps use embedded definitions and captured VS registers. Texture sampling is an explicit single-level RGBA float diagnostic with point or linear filtering selected from MINFILTER; anisotropic, mip and precision behavior are not emulated. Explicit normalized vertex position/UV samples are not recovered native vertex buffers or rasterization. No D3D target conversion, blending, HDR exposure history, stencil or depth behavior is simulated by the lab. Raw shader output is preserved; only preview display clamps RGB.

27/31 steps (9/13 distinct pairs) are in the bounded evaluator profile. Steps 14 and 28 require vertex texture sampling, step 29 requires explicit LOD sampling and uncaptured pixel constants, step 30 includes explicit LOD and control flow. They remain listed, but disabled for evaluation. This is diagnostic source implementation, not GPU rendering parity.

`EvaluateTextureInputs` accepts explicit float buffers at captured slot dimensions, rejects missing, extra, wrongly sized or nonfinite inputs. `ExecuteReductionFixture` explicitly links steps 6–13 (slot 0 only, with an explicit 1x1 previous-luminance texture at step 13). The chosen graph is a descriptor-based hypothesis, not a reconstruction of actual surface ownership. Captured VS constants and target dimensions are used: 480x270 input, 128x128 -> 64x64 -> 32x32 -> 16x16 -> 8x8 -> 4x4 -> 2x2 -> 1x1. All intermediate buffers remain RGBA float rather than native R32F conversion. Two fixture patterns use previous luminance .75 and explicit adaptation .375.

`Editor/HdrPassLabWindow.cs` adds **HDR pass lab** to managed workspace. Add original `SfxMisc.fchunk` dependency. Choose a step and fixture, edit explicit missing PS constant JSON, evaluate a 32x18 normalized grid, inspect/export raw samples including texture read coordinates, values and clip position, or execute the explicit reduction fixture and export per-stage statistics. It is not attached to the normal compositor. No GPU is required by this tool.

## Executed offline checks

`Tests/verify-hdr-pass-lab.py` independently reads actual authenticated shader bytecode and executes supported instruction tokens with NumPy float32, also checks each result against separate closed-form operations using the sampled texels. 31 step inventories, 27 eligible steps, 324 sample cases (6 UV coordinates x 2 patterns x 27 steps), 324 closed-form comparisons, 1,680 texture reads. Four-tap average (step 2), five-tap reduction (6–12), seven weighted taps (15–27), luminance conversion (5), explicit adaptation (13), two clear-like constant passes (0–1) and combination/copy (3–4). Steps 0 and 1 have no pixel texture reads despite bound texture. Repeated oracle run byte-identical. Captured point/linear level-zero sampling approximation, not GPU pixel parity.

Vectorized independent closed-form reduction chain evaluates 2 x 8 stages / 43,690 intermediate float sample pixels. 42 selected output points also compared to both authenticated vertex/pixel token evaluators. Final synthetic values: constant fixture 0.9502595663, grid fixture 1.4272699356. These are fixture outputs, not recovered game luminance. Oracle `evidence/managed-hdr-pass-oracle.json` includes exact inventory, samples, reads, and full stage statistics. Managed parity tests consume this oracle, including rejection cases. C# tests authored but not executed.

Executed historical material regression 11/11, SFX 9/9, XAML static source contract 73 controls / 62 handlers. Native C++ source byte-identical to previous archive. No .NET SDK, Windows native compiler or GPU available in environment. Full historical renderer suite not run. Existing ChapterSelect test FCHUNKs not modified.

## Build and test

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build-ManagedOnly.ps1
.\build\app-managed\DSF.MenusMaster.Editor.exe
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-hdr-lab-only
```

The focused HDR lab test needs original retail `SfxMisc.fchunk` (or `SfxMisc(5).fchunk`) only. It requires neither Node nor GPU initialization. The full suite and managed build with `-Resources` include the new suite. Next work: obtain missing captured PS constants and vertex texture state; explicit-LOD and final antialiasing shader interpreter support; native GPU isolated pass execution and real target/sampler ownership evidence. In-game correctness is deferred.
