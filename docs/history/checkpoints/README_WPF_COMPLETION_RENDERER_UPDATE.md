# DSF Menus Master WPF — captured 3D shader and detached hierarchy checkpoint

This full source archive supersedes the Build and Stage Update. It continues the existing stages 226–271, not a new numbered milestone. The user successfully ran the preceding Windows build. This exact revision is not compiled or GPU-tested here: the current environment is Linux without .NET SDK, WPF, or the Windows D3D9 runtime. The complete Stage 225 browser-free Node compatibility backend remains in use. No game files or proprietary shader streams are distributed by this update; the editor reads the authenticated original assets from the user's installation.

## Windows acceptance

Extract the complete archive to a **new directory**, close the previous editor, then run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

Start `build/app/DSF.MenusMaster.Editor.exe`. Open the exact retail PC FrontEnd package (SHA-256 `f122dea701d468424bdb07a44262aed5c2da11f34ed1688b97418853be279d28`). Load original Fonts.fchunk, loc.sp, global.fchunk, and **SfxSprite.fchunk** (69,632 bytes; SHA-256 `1688e2c7865f7f5a399970b12340723413eea8fa51ea1f4a0249bb414265c651`). The latter is the numbered `SfxSprite(3).fchunk` in the research fixture. Discovery auto-selects only a unique authenticated SfxSprite file; an explicitly loaded incorrect version remains a non-shader dependency. Optional gui.sp and EBoard.sp are needed for coordinated dynamic artwork. Do not mix Xbox or prerelease assets into the retail PC reference.

1. Run **Run GPU self-test**. It uses a separate 64×64 target, not the current viewport. With both exact FrontEnd and SfxSprite available, 26 cases are configured: nine framebuffer/stencil/depth checks, six original shader creation checks, mesh setup and six mesh branch checks, captured 3D pair setup and three pixel checks (modulation, texkill, depth). Save the JSON report. With missing shader dependencies, the report explicitly identifies omitted shader groups. A setup failure can cause dependent tests to fail; that is not a pass.
2. Select ChallengeBrowser. Render the individual Main scene at frame 80, first with **Experimental original shaders** off and then on. Export both GPU PNGs. The checkbox remains opt-in: actual Windows constants, declaration and output are not yet verified.
3. In the Browser data tab, use a valid challenge fixture rather than judging raw stored Garage placeholders as live game data. For example, with gui.sp/EBoard.sp available: `[{"mission":"DowntownSprint","price":0},{"mission":"TheFreewayRun","price":1200},{"mission":"ChinatownDrift","state":"locked","price":1000}]`, index 1. This is a deliberately explicit offline state, not the native player save or current game state. Raw stored poses remain accessible.
4. Save Dependency / render report if any geometry remains incorrect. The packet now records omitted object names, classes, offsets and reasons, non-drawable counts, interaction bounds and original 3D shader candidates.
5. For C# parity, run `dotnet run --project .\Tests\DSF.MenusMaster.Parity.csproj -c Release -- 'D:\DSF_Resources' "$PWD"` with the exact seven original PC package fixtures and dependencies. `Build.ps1 -Resources 'D:\DSF_Resources'` also runs the headless and detached checks, and the captured-shader test if SfxSprite is present. The shader extraction parity test is new; Windows execution has not been performed here.

## Renderer audit (236–245)

The raw ChallengeBrowser Main frame 80 screenshot is reproduced with 891 draw packets and 6,789 vertices. The old 55 omissions are split into 49 mesh records and one sprite with no bound resource / zero stored dimensions, plus five textureless constrained sprites with transparent authored tint. These five are candidate selection rectangles (mask_for_select, Right_Garage, Left_Garage, back_area, reset_area); their outlines are available on tree selection, not inserted as visible artwork. They are not asserted to be native hit-testing geometry or to remain unbound at runtime. Unsupported geometry count is zero for this particular authored state, not a global guarantee. The original fallback draw packets are preserved exactly.

The original shader pair used in 278 Stage136 captured GUI 3D draws is present in `SfxSprite.fchunk`, GPUS resource UID `be184b1a64000000`. The authenticated stream identities are:

| Stage | File offset | Bytes | Captured FNV-1a | SHA-256 |
|---|---:|---:|---|---|
| VS 3.0 | 34376 | 3204 | 457596DD | 83b37204b7978a5aa66446aff49beee8eda1434b6fbe04cc1b54c49520c8ba32 |
| PS 3.0 | 33640 | 712 | 139B9A67 | 92426d75c8d106196363a215540148631a24acf47b251758ee68200fb4a35ea9 |

The VS takes local xyz plus a matrix index in POSITION0.w, UV and color. The candidate binds one quad per draw with index zero and reconstructed matrix rows in c0–c3, including the preview's existing half-pixel convention. The PS multiplies texture and interpolated vertex color and discards alpha below 0.05. Native states include depth/write LEQUAL, SRCALPHA/INVSRCALPHA, stencil off, alpha test off (shader discard), no culling, sRGB off. The candidate is bounded to existing supported camera profiles and textured sprites/glyph quads; original batching, complete matrix-table reconstruction, texture residency and multipass composition remain unfinished. The fixed-function path is retained for unverified passes. There is no new verified 2D text/sprite native shader binding.

Actual preparation results: ChallengeBrowser 568/891 candidate packets; CategorySelect_Background 568/628; MediaSelect 89/212; ChapterSelect 112/320; ChallengeSelect_OLD 1032/1294. Coordinated three-item challenge fixture index 1 has 54 candidates and three authored cards. The exact shader bytes are extracted at runtime; only hashes/offsets and source are packaged. No native GPU pass is claimed.

## Detached button hierarchy and animation (261–270)

The exact original Settings button detached proof now connects its cloned header to six independently named visual objects, including independent transforms, size data, an area record, and three two-word child descriptors. It preserves compatible shared mesh/sprite/font resources, but explicitly leaves the new text resource and unverified text private state (+0xE8) unset. The root descriptor's external continuation is also unset until insertion order is proven. It must not be used as an actual game object yet.

The detached scene graph additionally copies 10 scene items across Main, OUT, in_start, button5_select and button5_deselect, all 22 tracks (18 private static values and four animated channels), and ten CKeyFloat records. Channel, key and target links are independently re-parsed; external animator/holder registry links and scene tails are deliberately not published. Selection wrappers are not registered. The accumulated detached graph contains 7,128 bytes, 331 relocation entries, 101 class entries; visual-only accumulated graph is 5,544 bytes, 236 relocations, 83 class entries. Original source hash remains unchanged; five negative cases reject invalid donor/name/destination or mismatched detached state. No modified game file with this ninth button was emitted.

Remaining structural requirements: independent registered label resource, private text state extent, external parent traversal, page lookup and render-list insertion, saved/reset records, animator/holder registries, scene item lists, new named scenes and wrappers, final button/auxiliary arrays, complete relocation and runtime checks. These experimental detached modules are intentionally **not connected to the production exporter**. Never apply the detached pointer arrays manually.

## Executed tests

- `Tests/sprite-shader-update.js`: 11/11 new focused tests, including exact capture pair identity, matrix slot/half-pixel preparation, omission audit, five pages, dynamic fixture, dependency ambiguity and source hash preservation.
- `Tests/material-update.js`: 11/11 regression cases.
- `Tests/renderer-update.js`: 20/20 regression cases.
- `Tests/compiler-update.js`: 5/5 cases including byte-identical Stage225 journal replay.
- `Tests/button-detached.js`: header, visual and scene detached graph reparse and five rejection tests; no registration/native execution.
- `Tests/source-contract.js`: 42 named XAML controls, 44 event handlers checked. Both XAML files parse as XML.

Results are in `evidence/completion-verification.json` and individual JSON/log files. Earlier reports are historical. The complete historical suite, C# runtime parity, latest Windows compilation, GPU self-tests, device recovery and in-game validation are not newly executed here.

## Completion gates (unchanged stage numbering)

| Batch | Advance in this checkpoint | Still open |
|---|---|---|
| 226–230 | Prior build confirmed on Windows; current XAML preflight passes | Build/run exact new archive |
| 231–235 | Authenticated shader-resource extraction added to C# parity suite | Executed C# parity, remaining resource/scene/action migration |
| 236–240 | Captured 3D shader GPU diagnostic source | Windows pixel tests and device recovery |
| 241–245 | Exact native 3D pair identified, candidate GPU binding, 55 omissions classified | Actual GPU result, remaining 2D shaders, material pass scheduler and compositor |
| 246–250 | Transparent region candidate tree-selection outlines | Interaction/3D manipulation and animation validation |
| 251–255 | Existing logic/navigation preserved | Full callback and initialization semantics, general authoring |
| 256–260 | Reference compiler regressions and byte parity replay pass | Full independent C# compiler, Node removal, executed C# parity |
| 261–270 | Detached six-object and 22-track graph | Complete registration and exported functional button |
| 271 | Verification instructions and evidence | Actual game validation |

The WPF branch is not 100%. This is a verified source checkpoint, not a finished production editor. The next renderer decisions need the actual Windows self-test and GPU images; other independent compiler/registration work remains possible but unfinished. Do not advance to new numbered stages until these acceptance gates have been closed.
