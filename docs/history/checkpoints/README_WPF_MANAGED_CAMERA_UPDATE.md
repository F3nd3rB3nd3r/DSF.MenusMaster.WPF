# WPF managed camera preparation update

## Scope
Continues the managed scene update (Stages 231–245) with a bounded read-only 3D camera preview. The normal editor still uses the JavaScript reference preparation and production compiler; the separate managed preview is experimental. No game FCHUNK or ChapterSelect button experiment was modified. No Windows/.NET build, C# runtime parity, GPU execution, or in-game validation was performed in this environment. No claim of full shader or framebuffer fidelity is made.

## Implementation
- `Core/RenderCamera.cs`: typed retail PC AD camera/object reader, topology guard, separated-axis matrices, parent inheritance, Euler rotations, perspective projection, homogeneous clipping, XYZRHW depth and interpolated UV/color, 3D sprite and bitmap glyph quads, bounded numeric scene overrides, local quad shader candidates. The profile follows the existing reference's single camera, single zone, authored list, 16:9 perspective convention. Unsupported topology is diagnosed rather than silently interpreted.
- `Core/RenderGeometry.cs`: optional camera events in authored draw schedule; existing 2D path is default. Extends prepared vertices with depth and reciprocal W and adds optional original-sprite packet metadata. Shared vertex budget and guarded fallback remain.
- `Core/RenderScenes.cs`: opt-in supported numeric camera channels; existing 2D profile unchanged. 3D scalar scene-membership simulation is not supported.
- `Editor/ManagedPreview.cs` and MainWindow: independent managed preview options for camera zones, authenticated original sprite shaders, and the existing separate GUI target/final-copy path. These options default off. Enable authored mask/zone ordering and 3D camera zones to preview a camera page. Choose a scene/frame if desired; leave scalar activation disabled for 3D. Load original SfxSprite/SfxMisc as dependencies for optional shader candidates. No changes were made to native C++ framebuffer implementation.
- `Tests/ManagedCameraTests.cs`, `Tests/Program.cs`: managed metadata, math, track, vertex and candidate shader parity tests. Authored, not executed here.

## Executed independent/reference verification
Six original retail PC menu packages inspected; 13 camera-bearing pages, 8 accepted by the reference topology. Five rejected: FilmDirector Master, FrontEnd ChallengeBrowser_OLD, Online Master and Online, SinglePlayer Master. The accepted pages are FrontEnd CategorySelect_Background, ChallengeBrowser, ChallengeSelect_OLD, ChapterSelect, MediaSelect, MissionBrowser; Garage CategorySelect_Background and ItemBrowser.

- 1,976 raw typed 3D records and world matrix records, including 1,488 sprite and 268 text records; 1,963 zone list entries; 8 projection matrices independently verified.
- 16 production worker poses; 8,416 camera packets and 50,820 submitted vertices. Reference adapter matched worker output; independent Python projection and homogeneous clipping reproduced every submitted vertex, including 104 clipped packets. Selected MediaSelect sample produced zero camera draws and is retained as a zero-output fixture.
- 19 scenes, 1,494 numeric tracks (1,016 animated, 478 constant), 1,936 keys, 57 sampled frames and 4,482 values independently checked.
- ChapterSelect: 73 3D object records, 38 supported numeric tracks; stored and Main@40 each yield 120 camera packets/720 vertices in reference output.
- Two authenticated original SFX sources, four 3D shader stream hashes and 7,088 candidate shader packet hashes independently checked. This validates preparation candidates, not execution of shaders or blending.
- XAML source contract: 73 named controls and 62 handlers passed. The full historical regression suite was not rerun.

Raw reference/independent evidence is in `evidence/managed-camera-*.json`, and generators and audits in `Tests/*managed-camera*`. The combined verification JSON gives evidence hashes and execution limitations. Original game assets are not included.

## Build and tests on Windows
Extract to a fresh folder. Build from the project root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

Run the new dedicated managed parity tests:

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-camera-only
```

For metadata/math/track checks without external font dependencies:

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-camera-metadata-only
```

Full camera parity requires original six AD packages and Fonts, loc, global resources. The test runner compares stored candidate shader hashes without GPU initialization or Node.js. The shader preview additionally needs authenticated SFX packages. See existing build/scene reports for fixture names and legacy test requirements. Compile and run before promoting the managed path.

## Remaining limits
The new profile does not cover the five rejected camera pages, arbitrary cameras or orthographic projection, arbitrary 3D hierarchy/mask semantics, dynamic resource dispatch, host callbacks, full runtime lifecycle, generalized 3D manipulation, original shader multipass/framebuffer fidelity or GPU output. Automatic menu startup and selection/deselection timing remains reference-backed. The persistent custom-button label visibility issue remains separate and unresolved. Managed C# parity and native validation remain outstanding.
