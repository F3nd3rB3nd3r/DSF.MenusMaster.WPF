# WPF material and retail host initialization update

Source checkpoint extending the WPF renderer/dependency update. The user demonstrated the previous Windows build and successful dependency loading. This update has **not** been compiled or run under Windows; D3D9 shader execution and readback remain Windows validation tasks. Stage 225 remains the binary compiler reference. No new structural button duplication or full C# compiler port is included.

## Build and test

Extract the full ZIP into a new directory, preserving the previous working build. Use the same prerequisites and build command:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
.\build\app\DSF.MenusMaster.Editor.exe
```

Open the exact retail PC FrontEnd package (SHA-256 `f122dea701d468424bdb07a44262aed5c2da11f34ed1688b97418853be279d28`). Load Fonts.fchunk, loc.sp, and global.fchunk (optional gui.sp and EBoard.sp for browser artwork). Select Main Menu. Click **Authored Main end pose**, choose `button1` in the selection list. Keep **Retail host values** checked. The checkbox only affects the combined Main pose of the authenticated FrontEnd. It projects verified values from the supplied retail executable, not the live game or its full initialization action. Uncheck and render to inspect the uninitialized authored state. Raw individual scenes remain unchanged.

First render with **Experimental original mesh shaders** unchecked, export **GPU PNG** and **Dependency / render report**. Then enable the checkbox and click Render; export both again. Note the `original mesh draws` and `fallback draws` counts. If shader creation/draw fails, the status reports the result and the corrected fixed-function tint fallback is used. A successful shader creation alone does not demonstrate correct pixel output. The native PNG button reads the actual X8R8G8B8 D3D9 render target, without WPF selection overlays. No game files are modified by these preview options.

## Verified native host values

Retail executable SHA-256 `c79987b0548f7130337c3f295c8fe269e120ceddad55c1159e6f5cbc6aa26616`. Disassembly and byte dumps in `evidence/retail-host-native.txt`.

- `006FFCB1` calls `0040A760`; the getter returns `00DD6480`, the ASCII literal `1.04.1114`.
- `006FFCBA` pushes `Txt.PC_VersionNumber` (`00E2317C`); `006FFCBF` calls `006CA570`, which looks up a resource (type 2), accesses its +1C pointer, and calls the resource's +BC virtual method with the returned text when its guard succeeds.
- `006FFCC9` pushes zero and `006FFCCB` pushes `enableDevMenu` (`00E2316C`); `006FFCD2` calls the host's virtual +18 method. The exact host dispatch body is not resolved in this update.
- Main Menu `start` action at SDF-relative 22236 has literal true condition. Command 1626420 calls `SetObjectVisible(1,"Text.dev_menu",enableDevMenu)`; command 1626436 calls `ButtonEnable(1,0,1,"Button list","Button9",enableDevMenu)`.
- The bounded fixture authenticates resource/variable/action/command/button identities; updates `Txt.PC_VersionNumber` resource 5837116 and hides object 5423588. Explicit selection of disabled button 210540 is rejected while fixture active. Stored text and FCHUNK bytes are untouched. It does not execute the rest of `start`, initialize the game, implement parent visibility generally, or determine the version of a different Driver.exe.

## Mesh material correction and original shader candidate

The WPF mesh path previously forwarded raw vertex RGBA, bypassing the Stage 225 diagnostic material math. The new fallback uses the six mesh tint equations and sampled object color/opacity. Add/subtract saturation at vertices remains an approximation when clipping occurs inside triangles. Material tint mode is not framebuffer blend mode. Five stored Main Menu meshes have positive raw vertex alpha but zero effective alpha, and now submit transparent vertices. 18 tint draws in the raw Main pose; 17 qualify for the experimental shader path.

`Reference/mesh-materials.json` is derived from the exact Stage 25 effect/pass catalog, restricted to materials whose serialized passes all reference `3d53b8e264000000`. The worker only prepares shader candidates for the authenticated original FrontEnd, an eligible decoded 24-byte XY/RGBA mesh, a known material, resolved color, unit extra opacity and no stencil producer/consumer role. It emits unquantized float XY/RGBA and tint constants alongside the fixed-function fallback. The Windows backend adds a FLOAT2 POSITION / FLOAT4 COLOR declaration, original SM3 vertex/pixel shader objects, reconstructed screen-space projection (VS c0..3), PS boolean branch selectors b0/b1, sign-only branch selectors c2..4 and tint c5. This reproduces the six recovered branch equations; the original preshader's exact constants, full pass ordering, shader binding on sprites/text/3D, and render-target composition are NOT recovered. This is opt-in, authenticated material-restricted and not equivalent to replaying the native renderer. The original effect bytecode spans (18124/1692 PS, 19840/1004 VS) are authenticated by the existing C# reader.

## Verification

- `Tests/material-update.js`: 11/11 cases on supplied assets, including original screenshot state, five zero-alpha meshes, 17 shader candidates, geometry/tint parity, authored Main pose, Story selection, retail host values, guard/isolation, original executable call-site bytes, six branch equations, shader scope guards, exact shader hashes, unchanged source. GPU and C# execution are not claimed.
- `Tests/renderer-update.js`: 20/20 earlier focused regression cases rerun after material correction (before adding the optional host fixture; new host tests separately verify isolation). Covers dependency counts, seven selection animations, frame clamping, repeated drag, exact preview clearing and all six browser fixtures.
- XAML parses as XML and all 40 event handler names found in C#; this is not a Windows build.
- Run tests: `node .\Tests\material-update.js 'D:\DSF_Resources' .\build\material-update.json`. The executable test runs if Driver.exe/Driver(5).exe is supplied, requiring the exact supported hash. No original game packages or executable are bundled.

## Remaining migration work

Stages 226–240: Windows compilation of new checkpoint, C# parity, GPU and device recovery validation. Stages 241–245: execute original mesh shader candidate on Windows, compare GPU pixels with fixed function and native captures; native shader/material bindings for sprites/text/3D, complete activation, masks, framebuffer composition. Stages 246–260: remaining interactive manipulation, animation timeline, fully native C# logic/compiler migration and binary parity. Stages 261–270: registered full hierarchy/button cloning (no new progress here). Stage 271: verified in-game behavior and release validation. Do not equate packet preparation or a native shader candidate with complete visual fidelity or full stage completion.
