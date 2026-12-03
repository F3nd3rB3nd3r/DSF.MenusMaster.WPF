# v0.67.0 — Extended animation channel reproduction

Section E, milestone 3 of 6. Base: v0.66.0. PC retail SDF 173 (AD), no Xbox compatibility changes.

## Findings

Independent Python decoding authenticated all seven original menu packages against the NP5 inventory. Six contain AD pages; the SplitScreen AB file contributes no AD tracks. Across the 297 historical AD pages, 63,094 raw records reconcile to 52,520 historical numeric tracks, 2,994 text-scale tracks, and 7,580 formerly omitted tracks. All 7,580 remaining records have a decoded typed payload in the independent audit:

| Kind | Tracks |
|---|---:|
| Float constant | 2,060 |
| Float envelope | 3,096 |
| Integer constant | 212 |
| Integer envelope | 327 |
| String constant | 1,707 |
| String envelope | 178 |
| Total | 7,580 |

5,695 are numeric and 1,885 are strings. The full stock AD inventory is characterized at the raw-payload level (63,094/63,094); the historical numeric preview baseline remains 55,514/63,094. These measures are not comparable to native rendering coverage. Keyed integer envelopes include changing values previously outside the stable-integer subset. String channels 37 and 38 contain 1,880 of 1,885 records; the others use channels 91 (4) and 173 (1). Payloads can be inspected without claiming resource substitution, interpolation semantics or native execution.

Channels 2 and 3 account for 3,032 tracks across owner classes. Within 2,772 sprite float tracks, 2,223 have a stored constraint and 549 do not. 2,014 pass the independent stored/endpoint range and same-item scale-overlap screen. Of those, 50 are textureless leaves with zero native size; the implemented preview additionally requires positive stored extents, the existing stock geometry profile, a prepared native transform and conflict-free sampling. These are candidate track counts, not counts of successfully rendered objects. Constraints use a normalized viewport size representation in the existing renderer.

Example: FilmDirector Master, scene `dare_prompt`, `Spr.masking_square (2)`, channel 2, track 563036. The stored X constraint is 0.101562999; frame 12 = 0.101562999, frame 22 = 0.273438007. At width 1280 these correspond to approximately 130 and 350 pixels of local constraint width before transforms and composition. The stored Y constraint is 0.041667. This fixture has unresolved strict scheduling, so it tests decoded samples, not final viewport parity.

## Implementation

- `Package.ReadAnimationChannelEvidence` / `ReadAllAnimationChannelEvidence`: read-only typed payloads outside the historical numeric + text-scale renderer profile. Checks bounded strings, type/class consistency, key counts, linked-list integrity and finite numeric parameters. Unsupported record kinds stay explicit. Strings expose authored values and key times, not an interpolation or resource-switching policy.
- `SpriteDimensionPreview`: optional channels 2/3 for textureless, zero-native-size leaf sprites with positive stored constraints. Preserves stored dimensions if sampled values are nonfinite/out of bounds or overlap scale channels 34/35; no writes to package. Requires existing stock geometry eligibility and native transform, and excludes action/browser projection. Existing sampling and cache paths carry a separate opt-in flag; default is off, including all composition presets. Existing native renderer untouched.
- WPF workspace: select an AD page, then `Inspect animation payloads` for a read-only JSON view and export. Advanced scheduled preview: enable `Sample bounded textureless sprite dimensions (channels 2/3, experimental)` and select an authored scene/frame. If strict schedule falls back, stock geometry remains protected. Diagnostics record skipped dimension samples. No new resource-switching logic or AB animation changes.
- Acceptance group `Extended animation payload evidence and bounded sprite dimensions`: package identity, per-package typed payload hash, all 7,580 track counts, dimension safety and authored endpoint tests. It has not been executed in this environment.

## Verification

Offline audit rerun produced byte-identical JSON. Original packages authenticated by SHA-256 and length. All raw typed records have deterministic per-package SHA-256 digests in `evidence/v0.67.0-animation-reference.json`. Managed compilation, test execution, WPF, GPU and in-game validation are deferred. Historical managed acceptance: 117/137, 20 newer groups pending plus regression of modified paths. This release adds one group; it does not mark that group passed.

## Next

v0.68.0 — strict mask schedule gap closure (SDF 173: 288/297 strict; SDF 171: 31/33). Investigate unmatched mask producers/consumers and authored ordering without broadening the renderer by guesswork. Remaining 3D camera and alternative material native dispatch stay protected pending live evidence.
