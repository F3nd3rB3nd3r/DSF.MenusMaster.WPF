# Managed material and composition checkpoint

Scope: retail PC, independent managed WPF workspace. In-game correctness is deferred. This is a source update, not a compiled Windows release.

## Implementation
- `Core/RenderMaterials.cs` reads MACO/MAHE/MATX/MARC/MARH/MARP material records, techniques, pass effects and raw parameter words. Original SM3 mesh shader pairs are authenticated against the six stock package hashes, GPUS/GPCI association, stream hashes and token boundaries.
- `Core/RenderGeometry.cs` emits raw index-expanded float RGBA mesh shader candidates with absolute prepared positions and selected object tint/operation. It retains the existing pre-tinted fixed-function path. A candidate requires an unmasked draw and a unique material whose serialized passes all reference the recovered effect `3d53b8e264000000`. FilmDirector's mixed fourth effect is not treated as equivalent. Modified packages are not authenticated for this path.
- `Editor/ManagedPreview.cs` exposes an optional original mesh shader profile; original sprite choices are retained. The native mesh path explicitly sets the recovered separate-alpha state. This is not a reconstruction of every original pass, depth setting or pixel constant.
- `Native/renderer.cpp` introduces mode 2: render into an A8R8G8B8 GUI texture, copy to a same-format A8 surface, then convert to the X8 presentation surface. Existing direct and X8 intermediate modes remain intact. Each copy is checked; unsupported driver conversions fail explicitly. `mm_readback_gui` allows source/copy readbacks after a successful frame. ABI `0x00020002` requires rebuilding the native DLL and managed application together.
- `Core/FramebufferComparison.cs` measures RGB differences as before and now separately measures alpha differences, alpha-only changes, maximum/mean alpha delta and RGBA hashes. The comparison window warns about missing shader executions and distinguishes RGBA copy parity from presentation RGB parity.
- Managed workspace adds Inspect materials, Compare shaders, Compare A8 target and GPU material tests. The last uses isolated native self-tests, including an A8 copy/readback check. No Node runtime is added.

## Executed offline evidence
The 297-page reference sweep identified 3,978 bounded local-only mesh draws, of which 3,228 qualify for this candidate profile; 750 do not. Independent Python binary reconstruction matched the material records, pass/parameter words, 12 shader streams and raw indexed vertex color hashes for all eligible draws (626,991 vertices). 23 eligible material occurrences out of 34; 122 passes, 904 parameter records. These counts refer to the bounded stored-pose profile, not all possible live draws. Six synthetic alpha comparison cases have expected CPU metrics. Existing capture manifest re-audit identified 16 frames, 16 A8-to-A8 final copies, 29 blits, 303 mesh draw state records, and 31 HDR steps across 13 frames. No new capture execution or game pixel comparison was performed.

Targeted historical reference regressions: 11 material and 9 SFX cases passed. Static managed-only source audit, XAML contract and native ABI export list checks passed. C# and C++ compilation, C# parity, Direct3D execution and game acceptance are not executed here. The accumulated full historical suite was not rerun. ChapterSelect test package hashes remain unchanged.

## Windows usage
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build-ManagedOnly.ps1
.\build\app-managed\DSF.MenusMaster.Editor.exe
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-material-only
```
Use a fresh build directory or rebuild all native and managed outputs. Open an authenticated original menu package and its normal dependencies. Inspect materials shows the stored pass/effect data. Preview page exposes original mesh shader and A8 copy options. Compare shaders isolates the fixed-function versus selected shader packets; Compare A8 target isolates target format/copy while holding the selected shaders constant. A8-to-A8 and X8 presentation comparisons are editor diagnostics, not comparisons against actual game output. GPU material tests produces an exportable JSON report.

## Evidence files
- `evidence/managed-material-oracle.json`: original reference sweep.
- `evidence/managed-material-independent.json`: independent binary reconstruction and synthetic alpha fixtures.
- `evidence/managed-material-regression.json`, `evidence/managed-material-sfx-regression.json`: executed targeted historical regressions.
- `evidence/managed-material-source.json`: static source audit.
- `evidence/managed-material-composition-verification.json`: summary of verification boundaries.

## Remaining work
Recover actual technique/pass dispatch and per-pass constants (including FilmDirector alternate effect), original mask materials, texture dependencies and the HDR/postprocessing target graph. Native GPU parity remains unestablished. Do not equate candidate packet counts or a successful same-format copy with visual fidelity.
