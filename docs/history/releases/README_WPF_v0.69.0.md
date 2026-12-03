# v0.69.0 — Resource and composition recovery (candidate)

Base: v0.68.0. This release reconstructs the interrupted v0.69.0 work from the last complete repository. Previous unsaved edits were unavailable. No native renderer files or original resources have been altered or redistributed. Managed compilation, WPF, GPU and in-game validation are deferred; this is a source candidate, not a validated Windows build.

## Independently reproduced inventory

`tools/audit_resource_composition.py` parses the retail CHNK and SDF4 graphs, checks the original 13-file SHA-256 manifest, and inventories 7 packages, 14 SDF blocks, 330 pages and 25,992 owned objects. The output was reproduced byte-for-byte twice.

- 7,935 textured sprite bindings: all 7,935 have an available UID and a unique payload under local-preferred resolution across the supplied manifest. This is serialized dependency availability, not draw or pixel coverage. There is one divergent UID globally, but no ambiguous binding among these 7,935 consumers under local preference.
- 1,802 explicitly textureless sprite bindings; 16 unbound sprites, all with zero stored native size and no sprite resource. Do not assign arbitrary resources to placeholders.
- 6,340 text objects (2D/3D); 28 reference absent font hashes: `Buttons` (26) and `Agency FB 30pt numbers only` (2). All three available font definitions have a single unique atlas in the supplied assets. No substitute fonts are invented.
- All 177 nonempty authored background/foreground names resolve uniquely within the same SDF, without proving native layer activation, compositing, or stencil lifetime.
- One out-of-range UV consumer: SDF 171 `SS_23_performance_stats_overlay` / `Spr.SS_23_win_jones`, object 1057144, resource 1169296. Minimum V = -0.00390599994. Preserve it until sampler address mode is established.
- 2,565 physical serialized SDF 173 `SetObjectResource` call atoms. These are call sites, not executed action counts or coverage of successful projections.
- 510 textured SDF 173 resources with positive authored 2D consumer dimensions: every one has exactly one observed positive size pair. The legacy inventory adds 117 (627 total). These are resource identities within each SDF, not globally distinct textures. 41 synthetic source/destination test candidates across pages have different observed dimensions and texture UIDs; they are not claims of authored action pairs or managed execution.

## Experimental 2D action resource switch projection

The existing transactional action interpreter already exposes `ActionEffects.Resources`. The legacy path projects certain textureless 3D resource assignments only. A new opt-in policy in the selected SDF 173 page's `PrepareScheduledDrawAudit` projects a bounded subset of 2D writes into prepared geometry. It uses the destination `CResSprite` and authenticated action catalog identity; destination texture, UVs and vertex colors are read from that resource. Geometry is derived from unanimous positive stored native-size observations from existing 2D consumers of the destination within the same SDF. No new native sizing algorithm is claimed.

In the WPF **Trace action** flow, choose **Project bounded 2D action resource switches (experimental)** in the preview options. It defaults off. The resource projection is selected-page only; the original page object list is never mutated. Bounds, vertices, and draw texture are prepared together. Original behavior remains the default; the existing browser/3D path remains separate.

Guards: normal unmasked leaf sprites in a valid historical schedule; no recovered mask schedules, producer occurrences, constraints, unsupported transform profiles, ambiguous geometry, invalid/missing UV or texture, scene size/scale writes or unresolved/conflicting scene samples. Unsupported targets retain stored bindings. A result diagnostic distinguishes a projected resource candidate from an explicitly retained original; emitted packets remain subject to normal geometry and visibility gates. An unresolved texture or geometry never replaces the source binding. The policy does not alter action ordering, runtime activation, native callbacks, serialized FCHUNK bytes, or shader semantics.

## Validation

- Offline independent audit executed twice and byte-identical.
- New managed acceptance group: `Bounded 2D action resource switch projection`. Tests use synthetic completed action effects referencing authenticated stock resources, not invented claims of actual callback execution. They exercise opt-in/default draw parity, changed destination texture and quad, unrelated draw parity, immutable source objects, cache isolation, missing donor fallback and resource identity protection. Not executed here.
- Historical v0.68.0 acceptance coverage was 117/138; this adds one registered group (117/139 historical coverage, 22 pending, plus modified-path regressions). No new managed pass credited.
- Windows validation deferred as requested. The environment has no .NET SDK, so build success is not asserted.

## Remaining work

Native resource switch sizing and resource/action ordering; missing font assets; the one out-of-range UV sampler case; actual model-backed camera composition; remaining mask semantics and native scene activation. The 177/177 layer names do not prove pixel accuracy. v0.70.0 should review capability and evidence coverage across the full editor rather than treating inventory counts as native renderer completion.

## Independent reproduction

From the repository root, with the original 13 files in a directory (original uploaded names or unnumbered equivalents):

```powershell
python .\tools\audit_resource_composition.py --resources 'E:\DSF-resources' --output .\resource-audit.json
```

Compare the output with `evidence/v0.69.0-resource-reference.json`. When Windows testing resumes:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('Bounded 2D action resource switch projection')"
```
