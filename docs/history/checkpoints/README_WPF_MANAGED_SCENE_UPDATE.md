# Managed authored scene, mask, layer and activation update

**Baseline:** DSF_MenusMaster_WPF_Managed_Render_Preparation_Update.zip. Scope: PC retail AD (SDF 173) packages, experimental managed 2D preview. No production export, renderer ABI, C++ shader, or game asset changes.

## Source changes

- `Core/RenderScenes.cs`: read-only scene metadata, numeric static channels, shared/private single-value float envelopes, bounded integer operation tracks; keyframe shapes TCB, Hermite, linear, step and Bézier; pre/post reset, hold, repeat, oscillation, offset repeat, linear extrapolation. Numeric sampling uses the reference evaluator's double arithmetic; transforms and color application retain the established float32 boundaries. Duplicate conflicting writes are excluded rather than arbitrated.
- `Core/RenderGeometry.cs`: optional numeric overrides for position (0/1), anchor (4/5), rotation (25), scale (34/35), blend operation and ARGB (57–61). Menu-wide tint still takes precedence. The existing stored-only API is preserved. Unsupported numeric channel 53 is rejected at draw time; it did not occur in the audited supported original tracks.
- Authored D-list expansion and the four typed zone lists (`+D8/+DC/+E0/+E4`), zone selection flag `0x400`, highest mask bit, sprite-only producers, ordinary-zone order and camera events. Camera projection is not implemented. Unsupported/repeated references and unmatched mask bits trigger a bounded stored-order fallback without mask/stock projection. This is the reference candidate scheduler, not proof of game-effective stencil semantics.
- Optional background/page/foreground traversal uses exact unique case-insensitive same-SDF page names; cycles and recursion limits are reported. Cumulative vertex budget is 400,000. Background and foreground remain in stored pose when the selected page is sampled. Cursor layers are not included.
- `Core/SceneActivation.cs`: scalar reference-count diagnostic, with initial zero scene counters, gate/flag checks, idempotent transitions, shared membership, float32 multi-scene value combination and conflict exclusion. No native callbacks or live state. Preview offers an opt-in single-scene membership filter; the core supports explicit scene sets.
- `Editor/ManagedPreview.cs`: options dialog for legacy stored-only preview or scheduled 2D preparation; optional background/foreground layers, scene/frame selection and scalar membership visibility. It does not replace the ordinary editor viewport or export backend. The existing native D3D9Ex candidate renderer receives the drawing/applied mask bits. Frame selection is a static sample, not continuous animation playback.

## Executed independent/reference checks

Six authenticated original packages, 297 AD pages. The JavaScript oracle and independent Python raw relocation-table walk matched 3,389 scenes, 52,520 supported numeric tracks, 152,531 key records and 17,391 scheduled events (17,378 draw entries and 13 camera events). 41,923 of the supported tracks are animated; 10,597 are static. A further 10,574 authored tracks remain outside this 2D numeric reader (including 3D and resource/dynamic channels).

- 9,431 scene frame samples / 150,054 values matched the independent Python numerical evaluator within 1e-10 relative or absolute tolerance. All 502 additional synthetic numeric cases across 45 tracks matched; these include extrapolation and rejection behaviors absent or rare in the original data.
- 138 authored mask zones, 403 producer and 696 consumer references. 296/297 page schedules structurally resolved; 14 unmatched references across eight pages. Only 288/297 pages have both structural resolution and no unmatched mask reference. `GUI_Online/Online` has five repeated references and remains rejected. These are authored-list occurrences, not actual GPU draw counts.
- Activation reference covered all 297 pages, 3,384 eligible ordinary scenes, 226 two-scene cases, 523 selected scene transitions and 523 deactivation transitions. Independent Python raw state hashes matched all 297 activated states and all 523 deactivated states. The combined 2D reference oracle contains 8,888 channel values and 50 conflicting writes. The combined values and conflict handling are managed test targets, not executed managed parity.
- Actual production-worker output captured for 18 cases (nine pages, stored and sampled frame), across six packages, with 1,946 2D packets / 66,024 vertices; 48 producer packets and 32 consumer packets across cases. A second generation matched the entire JSON oracle byte-for-byte. This is reproducible reference evidence, not a C# comparison or framebuffer test.
- `Tests/source-contract.js`: passed (73 named controls and 62 handlers); new JS scripts syntax-checked, Python scripts byte-compiled.

## Tests on Windows or any machine with .NET 10 SDK

All managed tests are authored but not executed here. The .NET SDK, Windows WPF and Direct3D execution are unavailable in this environment. Full historical regression suite not rerun. Run the new managed tests with original inputs, not modified assets:

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-scene-only
```

Metadata, envelope and activation only (six original menu packages, no external font assets needed):

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-scene-metadata-only
```

Strict draw packet checks only (six menu packages plus Fonts.fchunk, loc(2).sp and global(2).fchunk):

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-scene-packets-only
```

Normal build: `powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1`. The full parity run also invokes the new scene suite. On first Windows run, report the exact failing case if any; reference evidence does not establish that the C# implementation builds or matches yet.

## Remaining boundaries

Camera-based 3D geometry, automatic Main/selection wrapper timing, host/dynamic fixtures, generalized resource callbacks, complete native state arbitration, inherited color, actual stencil and framebuffer composition, original shader constants and runtime validation remain outstanding. Managed scalar activation is not a game state machine. Production rendering preparation and export still use the reference backend until parity is established. Persistent cloned button label visibility is unchanged.
