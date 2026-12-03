# v0.68.0 — Strict mask schedule gap closure

Baseline: v0.67.0, retail PC WPF editor. This release extends serialized scheduling, not native stencil lifetime or pixel parity. No original game packages, native renderer code or shader ABI changes.

## Independent stock audit

The verifier authenticates seven original packages against `managed-scene-oracle.json` and `np4-splitscreen-reference.json`, reconstructs every D-list, selected zone-list occurrence, mask role and historical gate, and checks all 330 historical event sequences. SDF 173: 288/297 historical strict compatible. SDF 171: 31/33 historical strict compatible. All eleven prior rejection cases investigated; their complete event hashes and missing-consumer candidates are in `evidence/v0.68.0-mask-closure-reference.json`.

### Lossless SDF 173 Online occurrence extension

The stock Online page (SDF 20705312, page 3657856) lists five sprites in two distinct authored mask zones. The historical unique-object gate rejects the second occurrence. The already-authenticated v0.60 event recovery has **zero** suppressed consumers. This release explicitly separates it from the eight partial profiles that suppress consumers. It also checks nonempty serialized producer availability; all 2,154 events are retained, compared with 2,149 previously retained events and five rejected occurrences. The two zones write bits 128 and 64, respectively. The historical API remains byte-compatible in event results. The new `ReadOccurrenceAwareRenderSchedule` reports the extension for this exact stock identity only. Extended structural compatibility is projected to 289/297 (97.31%); native visibility is not certified.

`PrepareScheduledDrawAudit(..., recoverExactOccurrences: true)` enables this branch without the partial recovery option. Scheduled WPF previews request it automatically; other historical profiles retain their previous behavior. The exact branch does not delete authored events, but prepared consumers are still suppressed if no earlier producer survives geometry or scene eligibility. If multiple pages are composed, WPF requests page-local stencil isolation. Programmatic callers must use the same isolation policy. The previous explicit partial recovery remains available and takes precedence when selected.

### Eight unresolved AD pages

The 14 missing reads divide into 3 reads whose bit has a later local zone, and 11 reads with no local zone. No explicitly earlier background layer has a matching nonempty producer in these cases. `dare_bar_fill_preview` precedes its bit-16 zones; `2d_rewards_bar_back` has no bit-2 zone in the three Master copies. The three PIP copies, PC_Profiles and sendingFile have no local mask zones. Do not invent a producer, move a zone or clear the mask bit. Existing v0.60 partial profiles remain unchanged.

### Legacy SDF 171 Online

The earlier audit reports 55 unmatched reads among 2,443 authored events: 39 have no local zone and 16 have later or inactive matching local zones. Its explicit background page is Master (itself historically rejected); all 55 have at least one candidate matching bit in its earlier background chain. Bit equality alone is not evidence that these masks belong to the same semantic objects or that native stencil survives page transitions. No cross-layer inheritance is enabled.

One additional unmatched consumer, `Spr.mission_panel_bar (4)`, reads bit 2 after an empty mask zone. Historical scheduling marked a bit available after the zone even when it emitted no write. The new bounded legacy path requires an accepted serialized producer event before making a bit available. The independently recovered partial schedule retains 2,387 of 2,443 events (29 mask writes, 28 mask reads), suppresses 56 unresolved reads, and has the event SHA-256 `368b15e4b459f5476f025ffe9366546551570ce9ab8e6202ba243c0c83dc4fa1`.

`ReadLegacyPartialRenderSchedule` and `PrepareLegacySplitScreenAudit(..., recoverPartialSchedules: true)` are limited to the exact stock SplitScreen package (partial profile only on Online in SDF 6836256). The legacy preview dialog adds **Recover stock Online partial mask schedule (experimental)**, off by default. Composed layers are isolated; all prepared reads are checked for a preceding nonempty write in their own layer, not pixel coverage. Legacy rendering remains fixed-function; no new native execution behavior. Other legacy pages preserve their default preparation. Modified packages cannot select this recovery profile.

### Legacy SDF 171 Master

The historical gate rejects the `ZB.3d_text_willpower` group: the group has `Cam` and `Dummy_Vehicle`, while the zone wrapper contains only `Cam`. Raw D-list reconstruction independently identifies two additional conflicts (`minimap_mask_P1` and `minimap_mask_P2` appear as ordinary draws before zone `SS_minimap_mask_P1` writes bit 2), and two historically unmatched reads. Requiring a nonempty accepted producer adds four missing reads to this raw candidate. This is not a valid recovery profile. The historical fallback remains protected; no camera/member substitution or repeated ordinary-to-write policy has been invented.

Across the audited inventory the nonempty producer criterion changes missing-read counts only for these two legacy pages (four additional raw Master reads, one additional Online read). No SDF 173 historical count changes from that criterion alone.

## Verification

The independent verifier was executed twice and its JSON results matched exactly. The new managed acceptance group checks all 330 frozen event hashes, one lossless AD profile, the legacy 56-read suppression and event hash, preparation/isolated layer spans, stock identity protections and modified package rejection. Existing historical tests and evidence remain retained. Managed compilation, managed test execution, Windows WPF, GPU and in-game validation are deferred. The reported historical coverage is not a current release pass rate.

When Windows testing resumes:

```powershell
& .\Validate-Managed.ps1 -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('Lossless mask occurrences and guarded legacy schedule recovery','Partial stock schedule recovery and prepared mask isolation')
```

Offline verification: `python verify_mask_closure.py --resources <directory-with-original-numbered-filenames> --evidence <repository>/evidence --output <reference.json>` (use the bundled `audit.py`).

## Next

v0.69.0 — remaining resource and composition gaps. Prioritize actual unresolved render omissions, resource binding and layer/activation evidence, then v0.70.0 comprehensive implementation coverage audit. Native stencil lifetime, AB Master camera and repeated ordinary/write semantics, and model-backed camera execution remain outstanding. Do not equate extended structural coverage or partial availability with complete visual fidelity.
