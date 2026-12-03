# v0.60.0 — Layer composition and bounded stock schedule recovery

Baseline: v0.59.0. Retail PC WPF editor. No native renderer ABI changes, no game asset changes, and no new scripting runtime. Managed compilation, WPF/GPU and in-game validation are deferred at the user's request.

## Findings

The independent Python verifier reparses each original SDF 173 D-list, zone list and page ownership table. It reproduces the complete strict historical schedule (events, zones, unmatched masks and rejected references) for all 297 pages. All 13 original resources match the manifest. The nine historical fallback instances divide into two problems:

- Eight pages contain fourteen unmatched consumers. Three Master pages contain `dare_bar_fill_preview` (bit 16) and `2d_rewards_bar_back` (bit 2). Three PIP pages contain `PIP_Right` and `PIP_Left` (bit 1). FrontEnd PC_Profiles contains `2DMsh.transition_options` (bit 1), and Permanent sendingFile contains `Msh.sendingFileBarFill` (bit 2). No preceding producer is established by the current page-local schedule. We do not infer cross-page stencil lifetime, native activation, or a missing producer.
- The Online page lists five `Spr.masking_square_countdown_1` through `_5` objects in both `mask3_countdown` (bit 128; zone 3653312) and `mask7_single_countdown` (bit 64; zone 3655300). Both selected zone lists are serialized. The strict duplicate-object gate discards the later occurrences. The original sprite texture UID `00123ca70b935226`, native sizes, UVs and framebuffer mode 2 are recorded in the reference.

## Implemented behavior

`Core/PartialRenderSchedule.cs` defines nine exact original package SHA-256/SDF/page profiles and authenticates the entire recovered event sequence with a separate SHA-256 hash. The default strict scheduling API remains unchanged. Experimental recovery suppresses unmatched consumers, allows repeat occurrences only for sprite mask producers in different zones with different bits, and rejects all other unresolved schedules. Unknown or modified packages do not qualify for the recovered stock profiles.

`Core/RenderGeometry.cs` prepares by event occurrence rather than by a unique object-to-role dictionary. Shared producers retain their role at each occurrence and independent rendering geometry is not allocated. Interaction quads remain unique per object. With recovery selected, a packet-level page-local guard omits mask-test packets that have no earlier nonempty prepared write for their bit. This covers cases where a serialized producer does not survive geometry, texture or eligibility checks. It is an availability guard, not a proof of pixel coverage. The WPF option forces stencil-only layer isolation when composing multiple pages. Programmatic callers opting in must apply the same layer reset policy. Existing per-bit mask logic, blend equations and shader authentication are retained.

The preview options dialog adds **Recover partial stock mask schedules (experimental; isolate page layers)**, off by default. It requires SDF 173 scheduled preview. The diagnostics record the option, suppressed consumer identities, recovered page counts, and `gapAudit.BlendRoles` (nonempty prepared packets and vertices grouped by framebuffer mode and ordinary/write/test role). The global guard also applies to other prepared layers while this experimental option is enabled. No native blend-state or HDR reconstruction changes are made. SDF 171 remains on its original profile.

## Independent evidence

All nine recovered schedules reproduce identical reference hashes in two independent executions. They contain 8,575 retained events, including four camera events, 316 mask-write events, and 458 mask-test events. These are authored scheduling events, not measured GPU draws, unique objects, or pixels. The stock Online schedule grows from 2,149 to 2,154 retained events. The eight other profiles remove fourteen unresolved consumers in total. The original strict metadata remains unchanged (288/297 compatible); opting in makes a bounded partial schedule available for the other nine. It does not resolve the fourteen consumer masks, native cross-layer stencil lifetime, bit reuse within a page, or unverified material composition. In particular PIP and sendingFile remain incomplete, and unknown/edited packages retain the original fallback.

Independent synthetic role availability checks confirm a read before its producer and a read after an empty producer are suppressed, while repeated producers can write distinct bits and supported reads retain their blend modes. The new managed test group checks the nine exact event hashes, actual prepared packet roles and UVs, unique interaction quads, a layered FilmDirector Master fixture, rejection cases, stock identity protection and synthetic prepared mask isolation. `RenderGapAuditTests` also checks the blend-role report. These managed tests were added but not executed here.

## Validation

No Windows testing is requested at this stage. When testing resumes, from an existing PowerShell prompt run the targeted group directly:

```powershell
& .\Validate-Managed.ps1 -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('Partial stock schedule recovery and prepared mask isolation','Render gap diagnostics')
```

Historical managed coverage remains 117 passed across prior runs; 130 groups now exist, including 13 newer pending groups. The modified historical paths also require regression validation. Do not equate this coverage with current release pass rate or pixel fidelity.

## Next

v0.61.0 — Animation and lifecycle visual accuracy: decode the highest-frequency omitted channel signatures by object class, value type and actual effect. Prioritize verified numeric channels and explicit scene/host activation; keep unsupported semantics protected. Unresolved native stencil lifetime, real framebuffer blending and HDR, 3D material families, and edited-package recovery remain on the outstanding list.
