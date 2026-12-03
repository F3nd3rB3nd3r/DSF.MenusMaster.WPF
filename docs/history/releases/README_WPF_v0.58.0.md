# v0.58.0 — Rendering gap audit and preview diagnostics

Section D starts from v0.57.0. No authoring, packet preparation, native D3D9Ex dispatch, shader eligibility, material, or composition behavior has been changed. This checkpoint makes preparation gaps measurable and prioritizes future changes; it is not a pixel reproduction improvement or a native runtime certification.

## New application diagnostics

- `Core/RenderGapAudit.cs` summarizes the exact prepared frame using the existing `ViewportExecutionPlan`. Nonempty packets are divided into intended shader and intended fixed-function dispatch, without double-counting material subpaths. Descriptors are separate from planned dispatch and are not GPU execution evidence.
- Selected-page class counts include inventory objects, distinct objects with nonempty packets, packet counts and vertices. Text glyph packets do not inflate object counts. Absence of packets is **not** automatically a failure (e.g. empty text, interaction shapes, container nodes, visibility, clipping).
- Per-page packet groups include camera and stencil counts. Identity resolution is confined to the selected SDF/version; grouping is by contributing page identity, not a reconstruction of ordered layer spans. Unresolved packet identities are counted separately.
- Original preparation messages are grouped by reason and categorized; raw text and multiplicity are retained. The categories are diagnostic hints, not proof of cause. Offset-only messages do not receive guessed page/object identities. Projection information is separate from omissions.
- Existing workspace/standalone preview summaries show intended shader vs fixed-function packet counts. **Diagnostics → Export workspace diagnostics** (or standalone **Export preview diagnostics**) includes the structured `gapAudit` record alongside the existing preparation and GPU coverage data. No additional parse, render, or GPU probe is needed. Actual GPU dispatch remains the separate existing native coverage report.
- `Tests/RenderGapAuditTests.cs`: synthetic accounting, scope, repeated glyphs, empty packets, unknown identities, diagnostic preservation, profile toggling and rejection checks. Group `Render gap diagnostics` (not executed here).

## Evidence audit

`evidence/v0.58.0-render-gap-audit.json` contains 297 SDF 173 page rows, 33 SDF 171 historical page summaries in aggregate, source SHA-256 digests, raw omitted-track signatures and examples, schedule fallback identities, material-state and HDR evidence counts. The independent Python audit authenticates all thirteen original resources, reparses each SDF 173 page/scene/track list, matches every previously supported track by identity and channel, and checks each scene's omitted count against the frozen numeric-profile oracle. Two independent executions reproduced exactly the same JSON. Packet counts and material/camera cases are aggregated from frozen reference files, not newly executed C# or rendered pixels.

| SDF 173 metric | Count |
|---|---:|
| Pages | 297 |
| Scenes | 3,389 |
| Raw numeric-profile track population | 63,094 |
| Supported in historical numeric profile | 52,520 |
| Omitted in historical numeric profile | 10,574 |
| Local-only stored packets | 7,892 |
| Stored packets with localization/fonts | 47,547 |
| Local-only / dependency diagnostics | 7,470 / 1,472 |
| Historical ordinary 2D original-shader descriptors (dependency profile) | 39,658 |
| Historical stored mesh candidates / rejected candidates | 3,943 / 35 |
| Pages requiring schedule fallback | 9 |
| Camera profiles accepted / rejected | 8 / 5 |

The 83.24% historical numeric track coverage is not current all-mode animation support or a visual quality score. Some omitted 3D channels are already supported by the optional camera-aware path. Track counts include repeated common content across packages, and the same channel number may have different semantics by class/type. Six IDs (2, 107, 108, 3, 37, 38) account for 7,986/10,574 historical omissions; the largest families are 2D sprite scalar channels, text scalar channels 107/108 and string/reference channel 37/38 families. Do not assign semantics from numeric IDs alone. The 39,658 and 3,943 candidate counts are from different historic stored oracles and must not be added as an exact shader-dispatch coverage measure.

SDF 171: 33 pages, 277 scene identities, 17,280 historical composite stored packets, 534,306 vertices, 32 supported schedules and one rejected schedule; one schedule has unmatched references. These composite counts include layer repetition and are not directly comparable to the local SDF 173 counts. The current SDF 171 viewport intentionally forces fixed-function mode. Existing 36/36 historical managed packet parity cases do not prove GPU fidelity.

## Next priorities

1. Material/shader path: identify the remaining fixed-function candidates by actual prepared frame and recovered profiles; investigate the 35 historical rejected mesh candidates, unresolved pass families (7 of 122 captured material passes), and blend modes without claiming native GPU fidelity.
2. Layer composition: reproduce the exact 9 SDF 173 fallback pages, 14 unmatched schedule references and 5 rejected reference entries; compare mask producers, consumers, and actual native captures before changing reset policies. The frozen HDR graph includes 31 steps, 29 copies and 13 bloom records; the full viewport is not the native HDR graph.
3. Animation: map class/channel/type semantics for the six dominant omission families using raw data plus native observations; verify projected output before expanding the sampler. Prioritize commonly visible menu objects and distinguish intentional runtime-only tracks.
4. Camera: target the five rejected camera pages, then dynamic text, transforms and projection. Existing optional camera profiles cover only a bounded subset.
5. Performance: use timings of the actual preparation and rendering paths, and reuse immutable data where safe. Do not replace native capture comparison with a historical packet count.

## Validation

No .NET SDK, Windows WPF, or GPU execution in the current environment. Windows testing is deferred per request. Historical cumulative acceptance: 117 passed, 11 pending of 128 registered groups, not a fresh run of this version. All previous test oracles and source files are retained. For later selective validation:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -Resources 'E:\Games\Driver San Francisco Hook Test' -Group 'Render gap diagnostics'
```

The independent verification script is supplied separately and has no runtime dependency in the application.
