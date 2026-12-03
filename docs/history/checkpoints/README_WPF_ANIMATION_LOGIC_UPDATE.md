# WPF completion checkpoint — animation, action tracing and managed compiler

This update continues the PC-only stages 226–271 from the SFX compositor checkpoint. It is a full source replacement; extract into a fresh directory. Stage 225 HTML remains the reference. No original game package is modified by this release. Windows compilation and GPU/game tests have not been performed for this checkpoint.

## New functionality

- **Animation** tab: select an eligible scene/object/curve/key and edit the existing frame and value. The curve is sampled in preview, and edits participate in combined transactions, re-import and deterministic journal replay. The guard accepts only authenticated AD 2D transform curves (channels 0, 1, 34, 35) with private tracks, animators, envelope holders and keys, verified relocation shape, finite values and strictly increasing frames. Shared curves, new/deleted keys, 3D curves and unknown formats remain read-only. Value range ±32 and scene frame bounds are enforced. Interpolation shape is unchanged.
- **Action trace** tab: select an authored action or button command scope, supply explicit JSON fixtures, and compare original vs queued logic/navigation. No native callback is executed and no file is written. Incomplete execution is reported at the first unsupported callback; partial effects are not committed. Main Menu start reaches ButtonEnable; full native menu initialization remains incomplete. Direct page button navigation is reported as metadata, not executed.
- **Managed animation compiler**: `Core/AnimationKeyframeCompiler.cs` implements an independent guarded AD reader and fixed-size keyframe writer. The production WPF editor still uses the Stage 225-derived headless worker. Do not switch to the new managed code until Windows parity passes. The C# parity test is extended with six independently verified oracle cases.

## Verified results (Linux / Node / Python)

- 297 pages, 15,796 parsed animated position/scale tracks, 3,433 eligible private curves, 9,000 existing keys across six original PC packages.
- Ten keyframe tests: edited Main Menu logo X curve first key frame 0 -> 1 and value -1.333971977 -> -0.5; five changed bytes confined to two intended words, same file size, successful reparse. Combined layout/navigation/keyframe output and deterministic replay passed. Shared curves, invalid frame ordering/bounds and invalid values rejected. Clearing preview restores exact packets.
- Seven action trace tests including Story sound argument substitution, explicit fixture checks and unsupported callback stopping.
- Six independent Python binary oracle checks: authenticated original hash, SDF4 AD class/relocation evidence, independent fixed-word patch and exact output SHA-256. These are **not executed C# parity tests**.
- Five compiler regression tests, including unchanged Stage 225 journal replay.
- 51 renderer/material/SFX regression cases (20 + 11 + 11 + 9).
- Source consistency: 51 named WPF controls and 50 event handlers.

Detailed results are in `evidence/keyframes-update.json`, `evidence/action-trace-update.json`, `evidence/keyframe-parity-oracle.json`, `evidence/keyframe-oracle-independent.json`, and `evidence/*regression-animation.json`. Prior evidence remains historical. New journals containing keyframes require this version or a later compatible version; the original Stage 225 editor does not implement that operation.

## Build and verification

Use Windows with the .NET 10 SDK, CMake, Node.js 22+, and Visual Studio C++/desktop workloads. Extract fresh, run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

To additionally execute the managed/reference parity and headless tests using the original fixture directory:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1 -Resources 'E:\path\to\original-fixtures'
```

The fixture directory must contain the authenticated original PC assets (matching the supplied hashes); see the previous checkpoint and `Tests/Program.cs` for names and requirements. Start `build/app/DSF.MenusMaster.Editor.exe`. Open the original FrontEnd and dependencies. Test Animation on the Main Menu logo/in_start curve, compile and export a copy, and test the Action trace on an existing Story button command. Save the GPU self-test JSON as requested in the previous checkpoint.

## Remaining gates

- Windows: latest source build, C# runtime parity, WPF interactions, GPU diagnostics/device recreation, state-matched native visual comparison.
- Renderer: exact shader constants, full page layering, complete HDR/pass composition and native initialization.
- Editor: structural keyframe changes, more animation channels, arbitrary action insertion and native execution semantics.
- C# migration: full parser/resource and compiler parity; Node remains required.
- Structural editing: complete button hierarchy/scene/resource registration and actual in-game behavior; detached clone only.
- Stage 271: real game load and activation validation. No stage is declared complete solely because its source exists.
