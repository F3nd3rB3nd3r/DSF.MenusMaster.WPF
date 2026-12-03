# Managed visual layout and framebuffer comparison update

Baseline: `DSF_MenusMaster_WPF_Managed_Lifecycle_Integration_Update.zip` (420 archive entries). All previous managed lifecycle, Chapter labels, Mission pose and dynamic browser features are retained. The existing legacy editor and native renderer ABI remain available. No game packages have been modified.

## Managed visual layout

The standalone workspace's **Visual move** button is replaced by **Visual layout**. It supports the existing stored-pose move, six viewport alignments (left/center X/right/top/center Y/bottom), and uniform local authored scaling using a lower-right outline handle. Horizontal and vertical alignment proposals can be combined in a single position transaction. Move retains optional pixel snapping and the numerical inverse-transform solve. Resize preserves the sign of both authored axes and rejects zero, nonfinite, constrained or out-of-range scales. Its centered outline is a guide, not a reconstruction of the object's actual pivot or descendant motion. Resize is restricted to privately writable 2D fields, and the compiler remains responsible for complete ownership, scene and reset validation. Animated/shared scene transforms are protected. A rejected scene propagation must be resolved explicitly (for example by choosing base-only edits); the application does not silently drop it.

`Core/LayoutInteraction.cs` contains the bounded scale calculation. `Core/ManagedInspector.cs` exposes `ManagedResizeScale`. The workspace compiles a proposed transaction in isolation using `AppendManagedJournal`, reparses the rebuilt package, and prepares its exact stored-pose geometry before showing a candidate preview. The transaction is committed to workspace/history only after a complete submitted GPU frame and explicit confirmation. Cancel and failures do not change the journal or current package. This is not a continuous live resize renderer. Rotation, arbitrary axis resize, multi-object layout, 3D manipulation and animated pose editing remain outside the profile.

## Framebuffer comparison

**Compare framebuffer** runs the same managed prepared packet and selected shader profile through the existing native direct-target and separate GUI render-target/final-copy paths. It captures two X8R8G8B8 readbacks from the same D3D9Ex device and displays them side by side. Reports include RGB-only hashes, changed pixel count, maximum per-channel error, mean absolute channel error across all RGB samples, and the inclusive bounding rectangle of changed pixels. The unused X byte is excluded. Draw, upload and original-shader/fallback counts are included, and differing profiles are explicitly flagged. Incomplete frames (including omitted texture uploads or missing draw packets) are rejected for comparison and visual edit confirmation; the existing PNG export can still save a rendered partial frame.

The comparator is CPU-only (`Core/FramebufferComparison.cs`) with a WPF comparison window (`Editor/ManagedFramebufferWindow.cs`). Native shader code, blending rules and ABI are unchanged. Matching editor framebuffer paths would not establish pixel parity with Driver.exe. Identical counts are only a diagnostic guard and do not prove identical shader eligibility per object. Real GPU runs, original game framebuffer comparison, and world/HDR/video pass reproduction remain outstanding.

## Verification executed in this environment

- 12 reference scale cases generated across the six authenticated retail PC packages: six base-only, six with private static scene scale propagation. 36 verified float writes in total (24 base, 12 scene). Independent Python reconstruction matched all 12 output SHA-256 hashes directly from original binary records.
- 16 reference alignment cases generated from previously eligible prepared object corners across all six packages, covering all six alignments. Independent Python reconstruction matched all 16 output hashes; largest observed corner-translation residual about 0.00007043 pixels. The fixtures use reference object corners, not a claim that every WPF draw bound equals those corners.
- 16 prior movement cases independently re-audited, with all output hashes matching.
- Six synthetic framebuffer comparisons independently checked, including identical RGB, X-only changes, single-pixel change, opposite-corner changes, whole-frame changes and sparse mixed changes. No C# comparator or GPU execution was performed.
- Static managed source/publish configuration checks: 11/11; XAML source contract: 73 named controls and 62 handlers; native source ABI contract: 21 expected exports. The two existing ChapterSelect test FCHUNK hashes remain unchanged.
- New managed parity suite tests scale calculations, 12 scale journal hashes/replays, 16 alignment calculations and reference journal hashes/replays, six direction formulas, bounds/rejection tests and six synthetic CPU readback comparisons. It is authored, not executed. Alignment math uses a numerical tolerance and compiler hash tests use the reference float32 positions separately.

## Build and test

Windows with .NET 10 SDK, CMake and Visual Studio C++ toolchain:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build-ManagedOnly.ps1
.\build\app-managed\DSF.MenusMaster.Editor.exe
```

Dedicated Node-free, GPU-free parity tests (original six menu packages required):

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-visual-layout-only
```

The `-Resources` option of `Build-ManagedOnly.ps1` includes the new test suite. The ordinary `Build.ps1` remains available for the legacy editor. The .NET SDK and Windows D3D runtime are unavailable in the current environment; no C# compilation, WPF execution or native GPU comparison was performed. Historical full renderer suite not rerun. Reference scripts are packaged as test oracles only and remain excluded from managed-only publishing.

## Recommended next steps

1. Run managed build and focused parity on Windows, then compare actual pages using fixed-function and original-sprite-shader profiles separately. Export comparison JSON for a masked page, a camera page and Main Menu.
2. Add verified rotation/matrix authoring and actual candidate re-rendering during visual manipulation, then broaden 3D authoring.
3. Use GPU comparison evidence and game capture data to address native composition differences rather than claiming shader accuracy from CPU data alone.
4. Continue generalized structural hierarchy authoring and native menu lifecycle dispatch. The existing invisible custom-button issue is not fixed or modified here.
