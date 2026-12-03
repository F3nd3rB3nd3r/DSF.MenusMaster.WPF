# v0.65.0 — Indexed 3D model and boxmap investigation

Phase E — remaining capability and visual reproduction gap closure. Base: v0.64.0. This release adds a bounded, exact-stock CPU projection audit and a separate neutral local-geometry WPF inspector. It deliberately does not enable native model-backed camera composition or submit new draw packets.

## Authenticated findings

Three exact original retail PC packages were reopened and hashed. The four camera-bearing pages share the same 20 referenced packed vertices, 36 UInt16 indices, 12 triangles, both MARC passes, DXT5 image bytes, shader programs, camera parameters and independent root transforms. The fourth instance is a second SDF in GUI_Online. `evidence/v0.65.0-model-reference.json` preserves the recovered records, raw parameter words, shader declarations and instructions, direct geometry/texture offsets and candidate clip coordinates. The source packages themselves are not redistributed.

| Package / page | SDF | Page | Model offset | Camera offset |
|---|---:|---:|---:|---:|
| FilmDirector / Master | 5906464 | 4105020 | 3243972 | 3255040 |
| Online / Master | 8441888 | 4103048 | 3242316 | 3253384 |
| Online / Online | 20705312 | 3657856 | 2779556 | 2792504 |
| SinglePlayer / Master | 7712800 | 4103048 | 3242316 | 3253384 |

Each camera zone's authored lists contain one camera, no intervening list members, one CObject3D and an empty final list. The model and camera have no parent, unit scale, identity local matrix, no constraints and the same stored Euler controller order. Model pivot (6, -1.75, 2), Y rotation approximately -55 degrees. Camera pivot (-0.65, -0.188, 0), X rotation approximately -10 degrees. The stored camera values are [20, 2.4434609413146973, 1, 1, 2000], projection word 0. The second value differs from the 0.785398006439209 sprite-camera acceptance gate; its semantics are not newly proven.

## Boxmap material

- Resource: `box_ref`, material `0012218fd8b2c428`, effect `4af6eaab64000000`.
- Both passes (0x4E7019C2 and 0x81A34B93) contain identical parameter records: diffuse texture `0012218e51b2c428`, float4 tint (1,1,1,1), zero SortBias and SortMode. Their headers differ in technique identifiers; they are not presumed to be equivalent native passes.
- The 4×4 DXT5 DDS is 144 bytes; the compressed block `ffff000000000000ffff000000000000` decodes to opaque white at all sixteen texels. SHA-256 `eefe05e7bafa08cc5bc5121df04b8d602570127b6790811c57f12a2dc1503749`.
- GPVD exactly matches the packed model VDCL. The PS/VS programs (892 / 1100 bytes) are identical across the three packages, matching the prior authenticated FrontEnd shader pair. GPCH hashes and GPTS raw words can differ, so no technique-table mapping is inferred.
- VS uses position, color and UV inputs, reconstructs homogeneous position with W=1, evaluates four dot products against `g_ObjectToScreen` (c0–c3), forwards color and UV. PS samples diffuse s0, multiplies by tint c0 and vertex color. This establishes shader arithmetic, not native matrix construction, sampler/depth/raster state, material selection or runtime substitutions.

## Candidate projection and new indexed geometry path

`CameraIndexedGeometry` transforms positions, clips indexed triangles against six D3D homogeneous planes plus a positive-W guard, interpolates UV/color, triangulates the clipped polygon, and returns screen coordinates/depth/RHW. It is independent of the existing sprite quad implementation, has explicit input/output limits, and is never inserted into `PreparedDraw`.

`ReadCameraModelProjection` uses exact stock SHA gates already established in `ReadCameraModelEvidence`, checks the zone membership and pose shape, authenticates effect and texture, and evaluates the stored pose using the existing sprite-camera matrix convention. At 1280×720 all four independent reconstructions have 20/20 source vertices outside the right plane (other plane counts overlap), 12 input triangles, 0 output triangles. The smallest x−w is approximately 5.763. This is a decisive rejection of the candidate for visible stored geometry under that convention, **not proof of native invisibility**. Native model-axis conversion, host model substitution, scene/visibility, technique and depth remain unresolved.

## WPF integration

With a supported exact original package and camera preparation enabled, the existing Preview inspector now exposes model candidate counts and an `Inspect stored 3D model (local geometry)` button. It opens a separate WPF Viewport3D using the decoded indexed mesh, neutral lighting, and two rotation sliders. It does not imitate the game material, animation, camera or compositing. Workspace diagnostics JSON retains `cameraModelEvidence` and adds `cameraModelProjection` / `cameraModelProjectionError`. The diagnostic uses the stored pose at 1280×720, even if an animated or custom preview is active. New failures are reported without injecting draw packets. Other profiles are untouched.

## Verification

Offline Python independently reopened the three exact stock resources, decoded raw geometry, parsed the pass parameters and SM3 instruction streams, authenticated the texture and computed the four candidate projections. Managed test group `Indexed 3D model clipping and authenticated boxmap diagnostics` adds inside/outside/partial/invalid-index cases, stock oracle comparison and existing strict camera protection checks. No .NET SDK, Windows WPF, native GPU or in-game execution was available here. Compilation and all managed assertions remain pending, as requested. The historical acceptance count is 117 of 135 groups (18 newer groups pending, plus changed-path regression tests). Camera renderer acceptance stays 9/13, and historical material classification stays 115/122. Diagnostic investigation now covers all four model pages, not four newly rendered native pages.

Run the new group later with:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('Indexed 3D model clipping and authenticated boxmap diagnostics','Stock camera order recovery and packed 3D model diagnostics')"
```

## Next

v0.66.0: unresolved material passes. Continue effect technique dispatch and pass state research, particularly the boxmap technique and other unresolved pass shapes. To complete native model rendering, obtain a retail trace of the CObject3D dispatch / actual object-to-screen matrix and model/resource binding, paired with current scene and depth/cull state. Keep model-backed profiles protected until that evidence or equivalent static proof is available.
