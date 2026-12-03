# RC4 — Camera depth boundaries and viewport consistency

## Scope
Continue RC3, keeping C#/C++ only. No new camera format reconstruction, shader bytecode changes, authored draw-order changes, binary editing changes, or claim of original-game depth lifetime. Original game resources are not redistributed. The Windows build and managed execution remain pending.

## Implementation
- `Core/GuiViewportDepth.cs`: inspect prepared camera runs, their entry and exit boundaries, depth ranges, textureless packets and shader candidates. Count packets with a vertex nearer than candidate overlay depth 0.5. This is a conservative diagnostic, not pixel coverage or visibility.
- `Editor/D3DViewport.cs` and `Native/renderer.cpp`: move the existing prepared entry-clear flag to an explicit depth-only dispatch operation before shader selection, texture skip and fixed-function fallback. Strip the clear flag before the individual draw, and pass zero to the old original 3D shader clear parameter. This prevents a skipped first textured packet from losing the depth boundary, or a retry from clearing twice. The original 15 nonempty reference camera runs all start with an untextured packet, so this is a robustness fix for edited/dynamic content, not a reproduced stock-page GPU defect. Legacy direct draw APIs and their flags remain available for the isolated GPU tests.
- Require camera flags, mode 2 and no stencil bits for the original 3D shader path; ordinary mesh/2D shader dispatch requires ordinary flags. Requested but unexecuted 3D candidate counts now include shader initialization or texture upload failures, rather than only failed draw calls. This does not make fallback and original shader arithmetic identical.
- New opt-in **Clear camera depth before returning to 2D (editor policy)** preserves color and stencil while resetting only depth at camera-to-ordinary transitions. Default off. It can change composition where nearer camera geometry would otherwise reject a later depth-tested draw. Not proven to match native reset timing. It is not applied between camera runs without an intervening ordinary draw.
- **Compare camera depth isolation** in the WPF workspace prepares one packet and compares retained depth versus exit clears on the same direct render target with identical geometry/shaders. Reports changed pixels and executed clear counts, and requires complete readbacks. Enable bounded camera zones and choose a preview with a camera-to-ordinary transition. The report establishes editor behavior, not game parity.
- Diagnostic JSON includes the run inventory, reset indices and the selected policy; actual frame profile reports entry/exit reset counts. Existing RC1/RC2/RC3 material and layer options remain available, including A8 target. Default entry reset behavior is preserved for successful draws; exit isolation is optional. No SDF 171 authoring change.

## Evidence and findings
`evidence/rc4-camera-depth-audit.json` independently summarizes the archived legacy camera and shader reference packets and captured render-state profiles. All 16 camera poses (15 nonempty, 1 empty) have the expected clear-marker pattern. 8,416 packets and 50,820 vertices; 7,088 original shader candidates and 1,328 untextured packets. Only one packet has a vertex with depth below the candidate overlay depth 0.5: MissionBrowser `transIn`, frame 5, packet index 10, object 5006112, depth range 0.3748373686–0.5216438904. All 15 nonempty reference poses begin with an untextured packet. Depth ranges alone do not prove any occlusion; coverage, alpha/texkill, ordering and other states matter.

Capture consensus (not a new capture): all 303 ordinary mesh, 138 ordinary 2D sprite and 278 ordinary 3D sprite draws use ZENABLE=1, ZFUNC=4 (LEQUAL); only 3D sprite draws have ZWRITEENABLE=1. The existing editor's original 3D shader path already matches these depth flags. Fixed-function fallback and the opt-in mesh profile retain their existing separate policies; exact native depth reset timing remains unknown.

## Verification
Executed: 13 original input hashes; camera packet/reference audit; capture-profile depth consensus; source checks for clear-before-dispatch and single-clear flag handling; all 32 required native export names matched to source; XML parsing; no JS/Python/runtime dependency files. Existing RC1/RC2/RC3 portable C++ guards compiled with warnings as errors and executed (6, 1, 48 accepted, 68, 122, 2030 malformed rejected respectively). These are not Windows renderer execution tests. All previous evidence and compiler files preserved byte-for-byte.

Added but not executed: `ManagedGuiDepthViewportTests` (synthetic entry/exit/repeated/missing/empty/invalid-depth and capture-consensus tests), and the existing `ManagedCameraTests` now also checks depth runs against all 16 original camera poses. Six GPU checks added for depth-only clear preserving color/stencil, rejecting use outside frame, and shader-to-fixed-function depth transitions. No .NET SDK, Windows SDK or Direct3D execution environment is available here. The native acceptance runner contains 73 groups; 2 historical regression mappings remain partial.

## Build and validation
Rebuild both components, ABI `0x0002000C`.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- 'E:\DSFResources' "$PWD" --managed-gui-depth-viewport-only
```

Use `--managed-camera-only` for full camera reference comparisons, and `--acceptance-report "$PWD\rc4-acceptance.json"` for the whole suite. Run the existing **GPU material tests** workspace action with authenticated shader dependencies to execute GPU comparisons. To inspect the new behavior choose a supported camera page (e.g. MissionBrowser, ChapterSelect, ChallengeBrowser), enable the bounded camera zones, and export diagnostics. MissionBrowser transIn frame 5 is the specific candidate depth case; whether that prepared run has a later ordinary draw and whether the resulting pixel differences match game output must be tested separately.

Next: RC5 — consolidate rendering controls, diagnostic output and validation workflow before structural compiler development. Do not inflate fidelity estimates without actual framebuffer evidence.
