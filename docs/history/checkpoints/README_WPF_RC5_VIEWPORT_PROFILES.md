# RC5 — Shared rendering profiles and execution diagnostics

This update consolidates RC1–RC4 into the normal C# WPF workspace. No additional shader reconstruction, authored geometry modifications, HDR reconstruction or native renderer changes. ABI stays `0x0002000C`. The default path is still the RC4 original-shader candidate path, with optional material and isolation policies off. All profiles remain experimental until Windows/GPU execution is checked.

## Profiles

| Workspace profile | Original shaders | Ordinary and masked material profiles | Target |
|---|---|---|---|
| FixedFunction | No | No | Direct X8 |
| OriginalShaders (default) | Yes, authenticated only | No | Direct X8 |
| RecoveredMaterials | Yes, authenticated only | Yes, where eligible | Direct X8 |
| RecoveredA8 | Yes, authenticated only | Yes, where eligible | A8 + same-format copy + X8 presentation |

`Core/ViewportRenderProfile.cs` defines the four presets and scope rules. `ManagedPreview.Choose` initializes its per-preview controls from the workspace profile; all existing advanced controls remain available. Overrides are local to that preview, not persisted as workspace defaults. Dynamic browser, chapter, mission, visual layout and transform-candidate actions use `ApplyProfile` without changing their existing geometry/scene selection. No preset enables the editor-specific stencil or camera-depth isolation policies automatically. Those remain explicit per-preview options. A8 is not an HDR implementation. SDF 171 remains read-only fixed-function, and unsupported mesh profiles are suppressed. Selecting a different workspace profile invalidates the old viewport. The preview options dialog is scrollable for smaller screens.

## Execution accounting

The RC4 mesh and sprite2 fallback counters counted failed native draw calls but not shader initialization failure or skipped textured packets. RC5 uses one `ViewportExecutionPlan.Read` implementation for preview preparation, D3D dispatch accounting and framebuffer comparisons. It counts nonempty packets, mesh/2D/3D descriptors eligible for the selected available shader families, material subprofiles and reset boundaries. The counters called `MeshFallbacks` / `Sprite2DFallbacks` / `Sprite3DFallbacks` in existing JSON now mean requested prepared candidates not executed, not necessarily successfully drawn by the fallback. Material counts are nested in shader counts; don't add them again. Fixed-function draw count excludes the successful original shader draws. Shader initialization failure or missing texture cannot be hidden by a visually complete fallback frame. This does not certify candidate visibility, pixel correctness, or the coverage of unauthenticated resources.

The preview diagnostic now contains `baseProfile`, `requestedSettings`, `effectiveSettings` (scope-filtered), `shaderAvailability`, `executionPlan`, the existing detailed preparation diagnostics and shader identities. GPU `coverage` contains expected/executed counts, readiness, geometry completeness, candidate coverage completeness, fixed-function draw count and the actual target. The workspace export is schema 2; modal previews also have **Export preview diagnostics**. Framebuffer comparisons include the prepared report and both sides' execution coverage; baseline and comparison must both execute their intended prepared path. A complete geometry frame and a complete prepared shader dispatch are separate outcomes. If original resources are missing, the shader availability report and preparation omissions still matter even if the remaining prepared fallback path executes completely. Comparison dialogs intentionally force their target policy independent of the workspace target selection; the reported actual targets make this explicit.

## Windows acceptance and visual validation workflow

1. Extract into a fresh directory. Build via `powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1 -Resources 'E:\DSFResources'`. Supply the correct resource directory. Save `build/np5-acceptance.json` (74 independent managed groups). No game launch needed.
2. Launch `build/app/DSF.MenusMaster.Editor.exe`, open original FrontEnd and discover or add the authenticated dependencies. Run **GPU material tests** and save `managed-gpu-material-tests.json`.
3. For each case below, keep the same resource set, pose, layers and camera choices. Render `OriginalShaders`, export JSON and PNG, then render `RecoveredMaterials` and export matching files. Optionally compare `RecoveredA8` with the same pose. Use distinct filenames. Record the exact page identity and scene/phase from the report; do not compare different poses. The fixed-function profile is an additional baseline, not the game reference.

| Package / page | Pose | Validation focus |
|---|---|---|
| FrontEnd / MainMenu | Combined authored Main, phase 1 | Original mesh / text / normal blends; compare captured mesh material |
| FrontEnd / ChallengeBrowser | Stored or one fixed dynamic fixture | Shader availability, camera descriptors and masks; hold fixture index constant |
| FrontEnd / MissionBrowser | transIn, frame 5, bounded camera enabled | Candidate depth interaction; compare camera depth isolation if transition exists |
| Online / vehicle_select | Stored scheduled pose with layers | Missing-producer diagnostics and optional stencil isolation (not proven native policy) |
| SplitScreen / Master | Stored read-only | SDF 171 restriction and legacy fallback |

4. Use **Compare shaders**, **Compare captured mesh material**, **Compare A8 target**, **Compare camera depth isolation** as applicable, save their comparison JSON. A comparison requiring absent candidates is not a valid test. Record expected vs executed counts, texture upload failures, missing dependencies and reset counts. For a real game reproduction comparison, capture the same game page at the same resolution and equivalent pose separately. Editor-to-editor differences alone do not measure native parity.

## Verification

The new acceptance test `ManagedViewportProfileTests` covers four presets, 128 profile/scope combinations, expected dispatch counts, missing texture or shader-family cases, disabled shader baseline and mismatched execution/reset cases. Run it independently:

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- 'E:\DSFResources' "$PWD" --managed-viewport-profiles-only
```

This test is implemented, not executed here: the .NET SDK, Windows SDK and D3D9Ex runtime are unavailable. Existing portable C++ guard tests were recompiled and executed (55 accepted, 2,220 malformed rejected). The RC4 native renderer and existing evidence are unchanged. Static checks and original resource hashes are recorded in the accompanying verification JSON. No fidelity estimate increase is justified without native execution and real framebuffer validation. Two partially mapped legacy integration suites remain open.

## Next

Conclude the dedicated rendering consolidation sequence at RC5 at source implementation level. Continue with the generalized structural compiler (object duplication, hierarchy creation and relocation/resource ownership) while treating the missing managed/Windows/GPU execution as an explicit validation backlog. If a Windows build or the acceptance run identifies regressions, fix those before expanding structural editing. Do not equate this checkpoint with completed rendering parity.
