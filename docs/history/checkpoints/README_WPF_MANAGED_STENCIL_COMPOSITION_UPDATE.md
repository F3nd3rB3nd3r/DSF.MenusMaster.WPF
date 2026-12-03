# Managed stencil shader and captured HDR composition update

Baseline: `DSF_MenusMaster_WPF_Managed_Shader_Pass_Update.zip` (472 source/evidence files). All original paths retained. No in-game testing performed. No .NET SDK, Windows D3D9 headers/toolchain, or Windows GPU available here; the new managed/native implementation is source-only pending compilation and execution.

## Rendering implementation

- `Core/StencilShaderPlan.cs`: validates single authored mask bits (1 through 128), picks the uniquely authenticated mesh material pass `0x6814338E` for a consumer, retains the actual effect UID, rejects ambiguous/malformed pass records. Three exact serialized `rs_` parameter subsets are supported: `rs_cullmode=0` and `rs_stencilfunc=2`, those plus `rs_alphablendenable=1`, or those plus `rs_alphafunc=6` and `rs_alpharef=32750`. Raw serialized state values are NOT cast directly to D3D9 enums.
- `Core/RenderGeometry.cs`: adds an optional stencil shader plan to eligible prepared 2D packets. Textured standard-alpha sprite/text producers or consumers retain their authored role; masked meshes retain unquantized original shader color vertices and the selected material identity. Unsupported producers, untextured masks, and nonstandard blend modes retain the previous fixed-function path. Existing ordinary shader candidate flags and geometry remain unchanged. Authored schedule fallback remains unchanged.
- `Native/renderer.cpp` and `Editor/D3DViewport.cs`: two new native exports, `mm_draw_masked_mesh_shader` and `mm_draw_masked_sprite2_shader`. ABI `0x00020003` (previous `0x00020002`); rebuild DLL and app together. Ordinary exports are preserved. Shader mask operations reuse the editor's existing per-bit reference/read/write mask, ALWAYS + REPLACE for producer, EQUAL + KEEP for consumer, color writes disabled for producer, alpha threshold 1 for producer, depth disabled for 2D masked draws. Ordinary shader/fixed-function paths re-establish their normal state. Original shaders remain opt-in in the managed preview; the previous fixed-function fallback is retained. The capture records do NOT establish native bit mapping, producer alpha/depth behavior, scene resets or effective pass dispatch, so this is not native stencil parity.
- `Editor/GpuSelfTest.cs`: new Windows-only tests for overlapping mask regions, mask rejection, ordinary state restoration and transparent original-shader producers. These have NOT been executed. Existing material inspector exposes authenticated stencil-test material records.

## Offline verification

Executed `Tests/managed-stencil-oracle.js` against actual production reference worker, with dependencies Fonts, loc and global. Selects up to three resolved masked pages per package by authored masked entries. 13 selected pages in five packages; Garage has no matching resolved mask pages. 17,439 masked draw packets / 149,289 vertices; 17,425 candidate packets / 149,205 candidate vertices. 194/208 distinct page/object occurrences per case qualify (not 17,425 separate objects). Most sprite-test packets are individual glyphs on eManualDetails. 32 sprite-write, 17,340 sprite-test, 53 mesh-test, 14 fixed-function-only packets.

Executed independent `Tests/verify-managed-stencil.py`: six original package hashes, raw MACO/MARC/MARP identities, 27 authenticated stencil-test passes (11 base two-state, 5 three-state, 11 four-state), all 297 schedules / 17,391 scheduled events and candidate identities, raw indexed mesh joins. Worker geometry/glyph counts are reused, not independently rendered. Exhaustive software bit-policy truth table: 4,096 write cases and 32,768 read tests, SHA-256 `d035ebfb7f1ee215a9791a32f639355f54c12ad8e840c3e1c005243f881f87fb`.

Capture evidence: 29 draws with original sprite pair AB61FBE9/B3A294A7 have stencil enabled, D3DCMP_ALWAYS (8), D3DSTENCILOP_REPLACE (3), color write mask zero, reference zero, full write mask and alpha test disabled. This establishes that the same shader pair can be used for stencil drawing, but cannot prove authored nonzero mask bit mapping. The new candidate deliberately follows the editor policy, not these unproven native semantics.

## Captured HDR composition inspector

`Core/CapturedCompositionGraph.cs` reads the existing embedded, hash-checked capture manifest and exact original retail SfxMisc package. New **Inspect captured HDR** workspace tool exports a read-only JSON report. Requires SfxMisc as selected dependency. All 31 ordered HDR steps match original program pairs by exact VS+PS SHA-256 (13 distinct pairs); only 1 step has a unique effect UID, the other 30 have duplicate byte-identical effect variants. Shows target dimensions/formats, observed frame/row, candidate earlier matching surface descriptors, CTAB declared sampler names, vertex constant blocks, sampler state and captured draw render state. There are 29 directly observed blit edges (16 same-format A8 final copies), distinct from descriptor-only joins. Of 61 bound slots, 35 have pixel-shader CTAB declarations, 26 do not, and none of the declared slots is missing. 98 descriptor-match candidates across all slots, 52 across declared slots. No candidate texture-pointer-to-surface edge is asserted to be proven, including unique descriptor matches. HDR pass execution, input texture ownership, exact effect selection, actual active sampler use and native render-target allocation remain unresolved. No new postprocessing shader execution is introduced.

Executed independent `Tests/verify-captured-composition.py`: authenticated raw SfxMisc shader program byte spans and captured CTAB declarations, independently generated report. New C# parity test consumes the report and the stencil oracle; it has not been executed.

## Build and verification

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build-ManagedOnly.ps1
.\build\app-managed\DSF.MenusMaster.Editor.exe
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-stencil-only
```

Use the original six menu packages, Fonts.fchunk, loc.sp, global.fchunk, SfxMisc.fchunk. For original sprite shader rendering also select SfxSprite.fchunk or authenticated SfxMisc. In **Preview page**, enable authored mask/zone ordering and original shader options; inspect the stencil candidate summary and compare shaders. Run **GPU material tests** to exercise masked shader paths. The original build script is retained. Managed-only mode does not start Node.js; JS oracle is for historical reference/testing only.

Executed targeted material (11/11) and SFX (9/9) historical reference regressions, source XAML contract (73 controls, 62 handlers), native source ABI (24 required exports), 11 static/reference checks including both ChapterSelect binary hashes. No actual C# compilation, native DLL compilation, Windows GPU execution, complete historical renderer suite or native gameplay testing. No change to prior ChapterSelect FCHUNKs. Next: isolate HDR sampler/target identity and reconstruct verified pass constants and format transitions; validate actual D3D9 material paths separately from gameplay.
