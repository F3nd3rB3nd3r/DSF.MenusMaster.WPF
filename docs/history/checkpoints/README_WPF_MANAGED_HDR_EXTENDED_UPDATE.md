# Managed HDR extended update

Baseline: Managed HDR Pass Lab Update (493 files). This is a PC-only WPF source update; no game package is modified. Native renderer ABI remains 0x00020003 and native source is unchanged. The new functionality runs in the independent managed workspace, with JavaScript retained only for reference/regression purposes.

## Implementation

`Core/HdrPassLab.cs` now recognizes all 13 authenticated captured HDR shader pairs in its bounded CPU profile (31 captured steps, previously 27). New SM3 operations: TEXLDL (explicit LOD zero only), FRC, DEFI, REP/ENDREP, IFC/ELSE/ENDIF and BREAKC. Structured jump maps are checked, repeats are limited to 32 iterations per REP, and execution is limited to 4096 instructions per sample. Unsupported operations and missing/unexpected fixture inputs reject. Separate vertex sampler fixtures are required for steps 14 and 28: uniform float4 colors, not aliases of captured pixel texture slots. The actual vertex texture binding is not recorded. All samples use an explicit single-level texture; general mip sampling, GPU precision, derivatives, and native filtering remain unsupported. The vertex luminance-control varying is now exposed. Step 29 performs saturated RGB luminance edge detection; step 30 executes the four bounded eight-iteration edge searches and area-map sampling. The fixtures for missing pixel constants, area map and vertex texture colors are synthetic, not recovered native state.

`Core/HdrTargetFormat.cs` provides an optional software target-format round trip for A8R8G8B8 (21), R5G6B5 (23), A16B16G16R16F (113) and R32F (114). Model choices: nearest-even UNORM rounding and clamp, IEEE binary16 conversion with finite-only guard, R32F samples modeled as (R,0,0,1). Native hardware rounding, dithering, sRGB, blending, partial precision, and format capability are unverified. Target distribution: 2 A8R8G8B8, 1 R5G6B5, 18 A16B16G16R16F and 10 R32F. The reduction experiment now optionally converts the source and each of the eight target stages to the software R32F model. The raw RGBA experiment is preserved by default. Texture-to-surface ownership links are still a hypothesis, not a proven native graph.

`Editor/HdrPassLabWindow.cs`: separate vertex fixture JSON, suggested (explicit synthetic) PS fixtures for edges, full/striped edge-map textures, optional software target display/JSON trace, loop and texture trace metrics, and converted reduction chain option. This is diagnostic only and is not wired into the production GPU compositor. A supported opcode profile does not mean every arbitrary fixture succeeds; nonfinite results, unknown LOD or unsupported operands reject.

## Executed independent tests

- Exact original SfxMisc authentication and 31-step token inventory. All 13 pairs supported in the bounded profile.
- 84 new Python structured-block shader sample cases: 24 each for steps 14 and 28, 12 for step 29, 24 for step 30. 743 texture reads, including 623 explicit LOD-zero reads, 48 VS texture reads, 7,866 executed instructions, 353 loop iterations, 447 conditional comparisons and 56 taken breaks. 60 closed-form pixel arithmetic comparisons, and 48 independent VS luminance control checks. Step 30 uses token/structured control-flow evidence, not an independent closed-form equivalent.
- All 324 earlier samples replayed through the new Python structured evaluator and matched original output, positions and texture reads; original oracle retained byte-identical.
- 80 independent format fixtures (20 each), plus two R32F reduction experiments (16 stages and 43,690 intermediate pixels); red statistics agree with the previous raw float experiment. This is model arithmetic, not captured GPU output.
- Historical material reference regressions 11/11; SFX reference regressions 9/9. Source checks 11/11 and XAML contract 73 controls / 62 handlers.

Managed tests cover the old corpus, new instruction inventory and cases, output and VS factors, stage and LOD reads, execution counts, explicit fixture rejection, software formats and converted chains. These C# tests were authored but **not executed**. No .NET SDK / Windows SDK / GPU available here; neither managed nor native code compiled. Full historical renderer suite and in-game validation were not performed. No changes to either ChapterSelect test package.

## Build and tests

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build-ManagedOnly.ps1
.\build\app-managed\DSF.MenusMaster.Editor.exe
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-hdr-lab-only
```

The focused managed parity command needs original retail SfxMisc.fchunk only. Open the managed workspace HDR pass lab and select steps 14, 28, 29 or 30; the displayed sample is synthetic, not game artwork. Next: isolated GPU pass execution and target-format readbacks, native texture identity capture, and full compositor graph integration.
