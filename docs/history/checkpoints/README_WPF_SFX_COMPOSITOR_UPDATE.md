# WPF checkpoint — original SFX shaders and bounded composition

Scope: retail PC Menus Master editor, existing stages 236–245. Source checkpoint only; Windows build, GPU validation, and native game acceptance remain outstanding. This does not complete the entire WPF migration. No original game assets were changed or bundled.

## Windows build and acceptance

Extract this entire archive into a fresh directory, rather than overlaying another WPF checkpoint. Prerequisites remain .NET 10 SDK, Visual Studio desktop C++/Windows SDK, CMake and Node.js 22+. Run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

Launch `build/app/DSF.MenusMaster.Editor.exe`. Open the original retail GUI_FrontEnd.fchunk and use Find dependencies in folder or Add dependencies. Load Fonts.fchunk, loc.sp, global.fchunk, SfxSprite.fchunk (69,632 bytes; SHA256 1688e2c7865f7f5a399970b12340723413eea8fa51ea1f4a0249bb414265c651), SfxMisc.fchunk (5,111,808 bytes; SHA256 aec519cfabde5d625d4dfe4fe859021b7bbf6e1bcec427d21cc8a11a41621111), plus gui.sp and EBoard.sp for dynamic browsers. Both sprite pairs also exist in the authenticated Misc file, so the exact Sprite file is not strictly required for those two pairs. Other asset versions are not silently trusted. SfxParticles, SfxSplinegadgets and WWiseCollisions are not needed for this implementation.

1. Select the original Main Menu, press Authored Main end pose, select button1, retain Retail host values. Save GPU PNG before/after enabling Experimental original shaders and Render.
2. Select ChallengeBrowser. Use the same authored pose and fixture on both sides of any comparison. Save the Dependency / render report and the GPU PNG with shaders off/on.
3. Run GPU self-test and save the complete JSON. With authenticated FrontEnd and both SFX resources, 66 cases are configured (38 creation, 12 basic/copy/resolve, 7 mesh, 4 captured 3D, 4 captured 2D and 1 filter-chain). Unsupported GPU modes or driver failures must remain failures, not be interpreted as visual parity. The report counts actual executed cases; a group-level failure can reduce the count.
4. Test Offscreen final copy off/on. It should preserve RGB pixels, since it is a separate same-size target and a point copy, not a bloom effect. Recreate GPU device manually and verify that the same page can be rendered again. This is not a proof of automatic recovery from all device-loss scenarios.

## Implemented source changes

- Exact original 2D sprite vertex/pixel shader loading from SfxSprite or SfxMisc; matching whole-file SHA-256, GPUS/GPCI association, stream SHA-256 and shader instruction boundaries. Ordinary unmasked, standard-alpha textured 2D packets (sprites and bitmap text) get a candidate path. Normalized XY positions, identity page matrix, linear wrap filtering, mip LOD bias -0.5, LEQUAL/no depth writes, source-alpha blending. The masked and other unsupported draw paths retain existing fallbacks. Captured sRGB variant and exact native scheduling not yet reproduced.
- Authenticated original 3D shader pair also obtainable from SfxMisc; previously verified 3D candidate behavior preserved. Both shader paths are opt-in. The loader exposes 17 captured effect pairs from SfxMisc, but does not execute all of them during ordinary menu preview.
- Optional separate X8 GUI render target followed by point StretchRect to the WPF presentation surface. No world geometry or complete HDR scheduler in this mode.
- Isolated GPU tests for same-size RGB target copy, separate GUI target, 2x MSAA A8R8G8B8 clear/resolve/readback, and a real two-pass original downsampling + Gaussian shader chain using a synthetic constant RGB input and FP16 intermediate. The last checks filter execution, not visual equivalence to the game's full post-processing.
- Manual native device recreation, clearing viewport texture cache. Expanded diagnostics include candidate shader counts and copy mode.

## Capture investigation

The original DSF_MM_Captures(9).zip contains 16 complete frame traces and shader/blit sidecars. Audit validates ZIP CRC, frame sequence, sidecar boundaries, no dropped rows, shader FNV and SHA-256 identities, successful draw/blit return values. 1,661 draws, 20 unique VS/PS pairs, 34 distinct programs, 383 contiguous target/clear segments, 29 recorded StretchRect operations. 19 pairs (1,193 draws) match original assets byte-for-byte; the 20th pair is recovered directly from capture bytecode. VS F8D4699A (1312 bytes) and PS A8829705 (1520 bytes) reference minimapRoad.fx, covering 468 draws on the initial 1024x720 A8R8G8B8 2x MSAA pass. VS parameters g_ObjectToScreen and g_vecLockedZoneParams; PS g_samProgressionMap and g_vec4LockedZoneColor. Not ordinary Menus Master sprites. No bytecode is redistributed in the report.

2D pair AB61FBE9/B3A294A7: 167 native draws, all captured c0 matrices identity; mip bias -0.5. 138 standard color draws, 29 stencil producer draws. 3D pair 457596DD/139B9A67: 278 native draws. 13 frames contain the same ordered 31 HDR draws (same shader pair and target dimensions/format per step), including luminance reduction, temporal processing, bloom extraction, 13 Gaussian draws and final composition. Exact first-frame vertex constants and target descriptions are preserved in evidence/capture-pipeline.json. Pixel shader constants, texture-to-surface aliasing, source scene pixels and native world inputs remain unproven. The four-texture sprite shader samples four L8 textures, not an ordinary single texture.

Mesh effect 3d53b8e264000000 has identical bytecode in FrontEnd, Online, Permanent, SinglePlayer, FilmDirector and Garage. SplitScreen has the same UID but different bytecode, so this is not sufficient grounds to generalize mesh binding. Existing authenticated FrontEnd mesh material restrictions are retained.

## Headless verification

56/56 focused cases passed: 9 new SFX integration, 11 prior captured shader, 11 material, 20 renderer and 5 compiler tests. XAML source contract: 43 names and 45 event handlers passed. The SFX tests verify 17 captured pairs / 34 streams, exact sprite pairs in both assets, dependency discovery ambiguity, unchanged fallback packet geometry and original hashes. Main Menu: 163 packets, 1842 vertices, 138 candidate 2D. ChallengeBrowser: 891 packets, 6789 vertices, 161 candidate 2D and 568 candidate 3D. MediaSelect: 212 packets, 2385 vertices, 58 candidate 2D and 89 candidate 3D. PC_Settings: 115 packets, 1944 vertices, 88 candidate 2D. Stage 225 journal byte parity remains preserved. These tests are not Windows GPU tests or actual C# compilation. See evidence/sfx-compositor-verification.json.

Reproduce capture audit with Python 3 (original capture archive supplied separately):

```powershell
python Tests/audit-capture-pipeline.py "PATH\DSF_MM_Captures(9).zip" evidence/captured-shader-asset-catalog.json --out build/capture-pipeline.json
```

The build script `-Resources` optional argument expects a fixture directory containing the authenticated original files; it invokes managed parity and headless tests, including the new integration cases when SFX files are available.

## Acceptance gates, no new stage numbering

236–240: latest Windows build, GPU diagnostics and real recovery checks. 241–245: verify candidate GPU bindings, match native color/mask/sRGB state, reconstruct target dependencies and remaining pass constants, compare state-matched native pixels. The SFX integration and bounded copy/filter chain are implemented but the full compositor is not complete. 246–255, 231–235 and 256–260, 261–270, 271: existing layout/init/logic, independent C# parity/compiler, full button registration, native game validation remain open. No new action authoring, C# compiler feature or registered button clone was completed in this pass. Node.js compatibility backend remains necessary. Do not equate 20/20 recovered shader pairs or 56/56 headless cases with 100% renderer/branch completion.
