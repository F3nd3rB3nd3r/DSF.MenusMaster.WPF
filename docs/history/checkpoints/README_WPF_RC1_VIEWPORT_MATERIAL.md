# RC1 — Viewport material integration

Baseline: NP5D Integration Parity. The dedicated offline native migration phase is closed for further source work; 69 existing acceptance groups are retained and are NOT certified passing. This is the first rendering consolidation checkpoint. No additional HDR or renderer-cache reverse engineering was performed.

## Changes

- `Core/GuiViewportMaterial.cs` constructs six ordinary 2D blend profiles from the authenticated SfxSprite/SfxMisc material, verified Normal pass, compiled GPPM/MARP state base, dynamic blend/test/scissor layers and recovered state translation. Source package hashes and resource identities are checked. The translated blend values are attached to the preview packet, with an explicit set of eligible packet indices. No change to prepared vertices, draw order or authored packages.
- Eligibility is limited to SDF 173, unmasked, textured `CObjectSprite` or `CObjectText`, flags zero, no 3D or mesh descriptor. Ambiguous page/object identity, SDF 171, camera geometry, stencil producers/consumers and textureless draws do not enter the new path. Other recovered shader and fixed-function paths are retained.
- The C++ ABI adds `mm_draw_sprite2_material` (ABI `0x00020009`). Only the six whitelisted translated state tuples can be submitted. It binds the existing authenticated 2D shader pair and applies the RGB and separate-alpha blend states. The renderer rebinds the previous states on each subsequent legacy draw. It does NOT apply unverified mask state, complete native material state, sampler reconstruction, cache state, or HDR composition.
- The previous shader path only accepted standard-alpha textured ordinary 2D draws. The new path offers all six blend modes with the recovered pair, including the formerly fixed-function nonstandard modes. This may change depth behavior for nonstandard modes because they now follow the existing bounded original-2D depth policy. This is explicitly experimental; the actual native dispatch and pixel output remain unverified.
- The WPF workspace and preview options expose **Recovered normal 2D material blend (experimental)**. Default is off. Existing recovered shader preference remains on by default. The profile is also available for dynamic and authoring candidate previews using the shared workspace preference. Preparation and GPU diagnostics report eligible, submitted and fallback counts. If the authenticated dependency is absent, no new material packets are submitted.
- Ordinary preview now also exposes **A8 GUI target + same-format copy (experimental)**, mutually exclusive with the separate X8 copy. The same renderer path was previously available only in diagnostics. WPF presentation and PNG export remain X8 RGB; this is not the native HDR graph. Existing framebuffer comparisons continue to isolate their selected output target and account for newly eligible material packets.

## Recovered blend table

| Mode | RGB operation | RGB factors (source / destination) | Alpha |
|---|---|---|---|
| 0 | Add | One / One | SrcAlpha / InvSrcAlpha, Add |
| 1 | Subtract | One / One | SrcAlpha / InvSrcAlpha, Add |
| 2 | Add | SrcAlpha / InvSrcAlpha | SrcAlpha / InvSrcAlpha, Add |
| 3 | Add | InvSrcAlpha / SrcAlpha | SrcAlpha / InvSrcAlpha, Add |
| 4 | Blending disabled | SrcAlpha / InvSrcAlpha (inactive) | Separate alpha disabled |
| 5 | Add | DestColor / Zero | SrcAlpha / InvSrcAlpha, Add |

## Verification

Executed here: authenticate all 13 original NP5 resource inputs; independently translate 24 archived ordinary unmasked 2D state rows (2 source packages x 6 modes x 2 scissor selections) and compare all six native guard rows; verify the two original 2D material chunk hashes; compile and execute the portable C++ guard (6 accepted and 68 rejected); check 28 required native exports against C++ definitions, XML parsing, native-only source contract equivalent static checks, prior evidence preservation and archive integrity. The reference translation reuses the previous independent oracle; it is not a new game capture or a native execution trace.

Added but NOT executed: C# material authentication and eligibility tests; 18 new GPU pixel comparisons (RGB at center/outside, and same-frame legacy state restoration), conditional on the original 2D shader pair being available. Full Windows C# and native DLL compilation, GPU readback, pixel comparison against the game, and all prior managed acceptance tests remain pending. No new in-game testing. The existing two partial legacy mappings remain open.

## Windows usage

Extract to a clean directory and rebuild the native and managed projects together (ABI changed).

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

Open retail PC FrontEnd with the original `SfxSprite.fchunk` or `SfxMisc.fchunk` plus usual resources. Enable recovered shader and material preferences, choose **Render workspace**, and optionally use the A8 target. Repeat with recovered material disabled using the same pose. Export workspace diagnostics for packet counts and GPU status. The existing **GPU material tests** action includes the six new mode fixtures when the shader pair is available.

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- 'E:\DSFResources' "$PWD" --managed-gui-viewport-only
```

Full acceptance runner now includes 70 groups. Continue to retain NP5D baseline for comparisons. The next development should address a concrete viewport problem (e.g. compare prepared and displayed mask behavior, or integrate verified material pass options for ordinary meshes), not further renderer-cache investigation. Windows acceptance would be especially useful before enabling experimental profiles by default.
