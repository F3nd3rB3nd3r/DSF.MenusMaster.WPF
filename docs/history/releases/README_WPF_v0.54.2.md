# v0.54.2 — Acceptance stabilization

Maintenance patch over v0.54.1, preserving all new authoring functionality. The uploaded completed Windows run was from the 117-group baseline (before v0.51.0–v0.54.1), with 113 passes and four failures. All original resources matched, and managed compilation reported zero warnings/errors. The five later feature groups have not been tested by that log. The 117 reported durations sum to 5,134.387 seconds (~85.6 minutes).

## Corrections

- **Legacy combined material baseline:** v0.50.9 correction is already present; no further changes here. The log still used the older 18/17 expectation. Rerun the corrected test.
- **ManagedStencilTests.Run:** full report equality had become stale after adding `BloomAccumulations` to `CompositionCaptureReport` and extending its scope string. The 13 stencil poses had passed before this mismatch. The new `managed-captured-composition-v0542.json` retains the 31 historic steps and 29 copies, and includes 13 six-draw bloom runs independently reconstructed from the authenticated capture manifest (frames 2285 through 6305, rows 62–67, target 480×264 format 113). Old report remains byte-identical. Full equality is still required; no shader, geometry or renderer code is modified.
- **ManagedLifecycleTests.Run and ManagedLifecycleRequestTests.Run:** original FrontEnd ChapterSelect has two `populateItems` registrations, global 10716 (0x29DC) and local 8412 (0x20DC). The legacy `Selectable` filter excludes both because of their shared name. The exact local ID was therefore rejected before command execution. `RunSequence` now resolves a unique entry ID from `Entries` and executes its actual condition and commands, while internal `DoAction` retains the historical last-registration name lookup. Duplicate IDs and invalid entry kinds are still rejected. The chapter label preview now uses the authenticated local entry directly. The legacy action picker and its reference counts remain unchanged. Five additional synthetic regression checks are included in ManagedActionTests; expected lifecycle traces are untouched. Both tests report the actual interpreter error and last command/callback if another mismatch occurs.

## Focused Windows retest (five groups only)

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -Resources 'E:\Games\Driver San Francisco Hook Test' -Group 'Legacy combined material baseline','ManagedStencilTests.Run','ManagedActionTests.Run','ManagedLifecycleTests.Run','ManagedLifecycleRequestTests.Run'
```

The previous reported durations for these five groups sum to 8.731 seconds, excluding resource preflight/build and any additional paths exercised after the failures are resolved. No full-suite rerun is necessary at this point. Later v0.51–v0.54.1 feature groups remain pending managed validation.

## Verification limits

Source corrections and original binary/capture identity were checked independently. The 97 legacy action reference traces contain no expected ambiguous-entry rejection. No .NET SDK, Windows WPF, GPU or game execution is available here, so the corrected managed tests have not run. This patch is a targeted correction, not a declaration that all remaining tests pass.
