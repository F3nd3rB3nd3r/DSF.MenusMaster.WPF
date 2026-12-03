# v0.61.0 — Bounded 2D text-scale animation preview

Baseline v0.60.0. Section D: animation and lifecycle visual accuracy. This is a bounded implementation, not native animation/lifecycle parity. No original resource or native renderer modifications.

## Implementation

- `Core/RenderScenes.cs`: opt-in `textScale` parameter on SDF 173 scene readers, class-specific channels 107/108 (`CObjectText` with typed stored font scale at +0xD4); constant type 6 and float envelope type 0 accepted. Historical default reader unchanged. `ReadAllRenderScenes` supports inspection of all additional tracks.
- `Core/SceneActivation.cs`, `Core/RenderGeometry.cs`: explicit scene and activation set sampling carry the optional channels; selected layer text metrics are rebuilt before transform and draw preparation. No propagation to unrelated background/foreground layers, no native lifecycle execution or new action-channel setters.
- `Core/TextScalePreview.cs`, `Core/RenderDependencies.cs`: positive finite scale bounds (0,10] for both stored and sampled components; missing axis retains stored component; invalid sample retains both stored components; Float32 conversion guarded. Existing external-scale behavior remains protected. The existing wrapped/unwrapped bitmap layout recomputes glyph placements and extents; unsupported sampled layout emits a diagnostic and is omitted, not asserted to match native behavior.
- `Editor/ManagedPreview.cs`: **Sample 2D text font scale (channels 107/108, experimental)**, default off and scheduled SDF 173 only. Export includes option state and diagnostic messages. `RenderGapAudit` categorizes the new diagnostics.
- `Tests/TextScalePreviewTests.cs`: six package track hashes (2,994 tracks), six layout cases / 12 endpoints, activation set path, scheduled draw comparison, synthetic interpolation and bounds/conflict checks. Test group `Bounded 2D text font-scale animation preview`. Managed execution deferred; these are authored tests, not passing test results.

## Independent evidence

`evidence/v0.61.0-text-scale-reference.json` records original binary track identities and values. All 13 original resources authenticated. Two runs produce byte-identical JSON. The new tracks comprise 1,284 constants and 1,710 keyed float tracks. Of constants, 1,264 equal the stored component; 20 differ. 1,220 keyed tracks start at the stored component, 490 differ. The existing 3D text sampler already maps 107/108 to font scale. No matching saved-reset records were found for these two channels in this audit. Evidence supports the bounded preview mapping, not native setter semantics.

2,604 tracks have positive key endpoints and both stored axes in the existing bitmap bounds; 390 remain outside that profile. Endpoint bounds do not guarantee interpolation, resolvable text, supported layout, or draw visibility. Projected raw numeric parser coverage (historical 52,520 of 63,094 plus 2,994) is 55,514/63,094 (88.0%); projected bounded endpoint count is 55,124/63,094 (87.4%). The latter is not a measured runtime rendering coverage metric.

Six unwrapped FilmDirector text objects have independent expected endpoint metrics derived from frozen historical font metrics and raw binary channel values. Example `dare_preview_text`: 138 x 98 at frame 15 (scale 2), 48.299999237 x 34.299999237 at frame 21 (scale 0.699999988). Other fixtures include mission panel counters and checklist title. The managed tests compare exact glyph count, atlas UID, text layout and sampled extent, and a prepared draw comparison. Actual GPU results are pending.

### Remaining high-frequency channels

Channels 2/3: for audited 2D sprite/text/mesh constants, 507 equal the stored constraint component, 3 differ, 578 have no stored constraint; another 1,834 tracks use a float animator. Do not treat all as object scale. Channels 37/38: 1,552 constant strings equal the current resource or font node name, 54 differ; 178 use string animators. These are resource/constraint evidence, not a reconstruction of resource switching or size semantics. All remain protected in the new sampler. 3D channel profiles and SDF 171 remain unchanged.

## Validation and next focus

Windows/.NET 10/WPF/GPU unavailable here. No managed build or test run claimed. Previous cumulative historical coverage remains 117 groups, 14 additional groups pending (131 registered). The opt-in profile does not change stock files or export behavior. Native lifecycle arbitration, out-of-range font scales, string/resource switching, other channels and actual pixel matching remain outstanding. Next planned work: bounded camera/3D reproduction and unresolved textured material families. Prioritize a follow-up on dimension and resource-name channels when evidence supports safe implementation.

Optional later test from an existing PowerShell prompt:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -Resources 'E:\Games\Driver San Francisco Hook Test' -Group 'Bounded 2D text font-scale animation preview'
```
