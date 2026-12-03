# DSF Menus Master WPF — renderer and dependency update

**Supersedes the original WPF migration preview.** The previous Stage 225 HTML and compiler remain the binary reference. This checkpoint is a Windows source build, not a precompiled executable. The user demonstrated the previous WPF executable running on Windows with a working D3D9Ex viewport. The updated source cannot be compiled or rendered in this Linux environment (no .NET SDK, Windows SDK or D3D9 runtime). Do not confuse headless packet verification with a GPU image comparison.

## Why the first screenshots looked incomplete

The supplied Main Menu screenshot reported 0 dependencies, 29 draw packets, 4 DDS textures, 1,038 vertices, and 13 omitted text/font-metric records. The exact original FrontEnd reproduces that draw/vertex count with no external dependencies. The original bitmap-font and localization dependencies restore 12 text objects; one stored empty text is not an error. The WPF page list also had an inherited pale foreground on a light default control background. Raw stored poses can contain elements that native initialization would hide. The previous application allowed out-of-range frames to fail rather than clamp them.

## Build and first run

Extract the full archive into a **new folder**, not over a running application. Keep the existing working build as a control. Use the same Windows prerequisites that built the first version:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
.\build\app\DSF.MenusMaster.Editor.exe
```

1. Open a copy of the exact retail `GUI_FrontEnd.fchunk` (29,372,416 bytes, SHA-256 `f122dea701d468424bdb07a44262aed5c2da11f34ed1688b97418853be279d28`). Unique recognized dependencies beside the opened file are added automatically. Use **Find dependencies in folder** to search a game-resource root, or **Add dependencies** to select `Fonts.fchunk`, the desired language's `loc.sp`, and `global.fchunk`. If there are multiple localization packages, the discovery does not guess. Manually selecting one version replaces a prior matching canonical dependency; use Clear dependencies to start over. Optional `gui.sp` and `EBoard.sp` artwork packages are discovered but not auto-loaded, to avoid loading ~87 MiB every time unnecessarily. Original game assets are not bundled.
2. Select **Main Menu**. The editor now defaults to the supported authored Main pose (phase 1), with stored authored pose available as a separate choice. Choose an explicit `button1` selection animation to preview Story highlighting; these are authored selection scenes, not live button activation. Frame values are clamped to the selected scene's actual bounds. The render report includes dependency counts, localization IDs, font atlas omissions, authored pose/fallback reasons, and shader probe output if available.
3. Switch to Stored authored pose for direct manipulation. Select an object, drag or edit its local position/scale, and queue. The preview updates immediately on commit without changing the source. Compile and reopen to write the actual binary. Undo/redo remains transaction-based. For non-layout edits (logic/navigation/structural) the preview still refreshes after compilation, not at every queue operation.
4. Open ChallengeBrowser or the Garage `ItemBrowser` in `menusmaster.sp`. Load `gui.sp`, `EBoard.sp`, `Fonts.fchunk`, `loc.sp`, `global.fchunk`. In **Browser data**, use the sample JSON and change the zero-based selected index. This is the Stage 165 coordinated explicit fixture, including image, text, state and visibility updates. It requires the authenticated original and does not change the FCHUNK or simulate save progression. The original locked image placeholder and one Garage panel format remain unresolved; internal challenge names are not asserted to be localized titles.
5. On the authenticated FrontEnd, render a page then click **Probe original shaders**. The application extracts and independently hashes the two original SM3 effect pairs, invokes `CreateVertexShader`/`CreatePixelShader`, immediately releases the shader objects, and reports the HRESULTs. It **does not bind these shaders to draw calls**. The runtime 3D pair `457596DD/139B9A67` remains unmatched to a recovered effect. The matched mesh pair `B1BAB43B/BDD42AB1` is known from Stage 106 captures, but the original vertex declarations, constant values, and pass scheduling must be mapped before replacing the fixed-function path. This diagnostic is deliberately separate from rendering.
6. Use **Dependency / render report** to save JSON and send it with a screenshot of Main Menu (authored Main phase 1, button1) and ChallengeBrowser if anything still looks wrong. The report contains local dependency paths; review it before sharing if those paths are private.

## Verification performed in this checkpoint

- `Tests/renderer-update.js`: 20/20 cases, including exact dependency-free screenshot counts, restored text metrics, authored Main pose plus seven explicit selection animations, frame clamping, repeated drag, exact clearing, six coordinated browser fixture states, and conservative dependency discovery.
- Main Menu with dependencies: 6,565 localized strings, three font atlases, 1,842 stored-pose vertices and 163 draw packets; authored Main pose 1,074 vertices, 104 packets, eight text objects and no omitted paths in this sampled state. This is not a visual fidelity percentage.
- All seven PC package inventories and all 15 rendering packet tests completed in the broader rerun. The combined layout/logic/navigation transaction and structural clone completed with the same hashes as the first migration. The run hit an execution timeout during subsequent journal checks; `evidence/headless-update.log` is deliberately retained as a partial log, not a complete passing run.
- `Tests/compiler-update.js`: 5/5 focused checks: existing Stage 225 journal replay byte-identical; unchanged base-position compiler oracle; tampered journal, untrusted source and invalid destination rejected. The newly generated two-step journal round-trip is covered by the original migration test, not newly completed in this interrupted broader rerun.
- Four shader bytecode streams verified directly from original game bytes (exact SHA-256, shader model 3 version, instruction boundaries and END token). `evidence/shader-probe-oracle.json` is extraction evidence, not a Windows GPU probe result.
- XAML files are well-formed XML; all declared event handler names found in the C# source. No C# or C++ compiler validation has been performed for this update.

Run the new headless tests (with the original seven PC resources plus dependencies, including gui.sp and EBoard.sp):

```powershell
node .\Tests\renderer-update.js 'D:\DSF_Resources' .\build\renderer-update.json
node .\Tests\compiler-update.js 'D:\DSF_Resources' .\build\compiler-update.json
dotnet run --project .\Tests\DSF.MenusMaster.Parity.csproj -- 'D:\DSF_Resources' "$PWD"
```

The native parser/position-export parity tests also now check the four shader spans; this C# test is still awaiting a Windows run. The GPU texture cache reuses uploaded DDS textures by content-addressed asset path, with a conservative eviction threshold; its performance and device-loss behavior have not been tested on Windows.

## Outstanding stages (not a completed 271 release)

| Stages | Current checkpoint | Outstanding |
|---|---|---|
| 226–235 | Initial WPF build and FrontEnd import demonstrated on user PC; new UI styling, dependency discovery, shader source extraction | Rebuild new source; run independent C# parity on seven packages; full C# migration |
| 236–240 | D3D9Ex rendered real geometry/textures on user PC; restored dependency loader; GPU texture cache source | New GPU output and device-loss validation |
| 241–245 | Authored activation/selection, browser data, and exact shader-creation probe implemented | Actual game shader execution, declaration/constants and full multipass composition, state-matched native comparison |
| 246–250 | Queued layout preview, repeated drag and scene projection verified in headless tests | Windows interaction checks, resizing handles, snapping and full animation timeline |
| 251–260 | Stage 225 logic/navigation/compiler behavior retained; compiler oracle and partial regression verified | Full C# port; new Windows export tests |
| 261–270 | Existing bounded sprite/text operations retained | Full functional button/hierarchy cloning; no new registered button in this update |
| 271 | Prior Windows viewport demonstrated | New Windows build/GPU validation and game-load validation; stable release pending |

Do not treat this as an end-to-end full button-creation release. Prioritize a state-matched native render, shader binding evidence, compiler migration and finally structural button duplication. Preserve the Stage 225 journal and source checks.
