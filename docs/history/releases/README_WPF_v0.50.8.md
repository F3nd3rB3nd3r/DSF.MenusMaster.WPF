# v0.50.8 — Legacy action scope and material diagnostics

Maintenance release; no feature development or compiler/renderer changes. Includes v0.50.7 fixture ordinal fixes.

## Confirmed action-trace fixture error

The authenticated GUI_FrontEnd reference (SHA256 f122dea701d468424bdb07a44262aed5c2da11f34ed1688b97418853be279d28) was independently parsed. In SDF 20029472, page 5720740 (`Main Menu`), `recordButton` is registered in the CMenu global action list at relative offset 10396 (0x289C), not in the page-local action list. The legacy test looked only for local actions. `managed-action-oracle.json` independently records both the missing-index and explicit-index-2 cases as `global:10396`, matching the old trace expectations. The helper now selects the explicitly named scope, requires a unique selectable entry, verifies the exact global reference identity, and retains all original behavior assertions.

## Combined material baseline: diagnostic only

The reported exception does not include actual draw, vertex or mesh counts. Original expectations (163 draw packets, 1842 vertices, 17 original mesh shader candidates) and all remaining assertions are preserved. When the counts differ, the test now prints actual/expected totals, dependency inventory and conflicts, per-layer and per-object packet totals, mesh material and mask identities, and all omissions. The assertion still fails if any reference count differs. No change has been made to the renderer or historical expected values; the material discrepancy is unresolved pending Windows execution.

## Retest just the two reported groups

```powershell
& .\Validate-Managed.ps1 -Resources 'E:\Games\Driver San Francisco KEEP IT ORIGINAL' -Group @('Legacy action trace sequence','Legacy combined material baseline')
```

Run only after the previous run finishes. The cumulative patch is relative to v0.50.6; it includes v0.50.7 changes. It may also be overlaid on unmodified v0.50.7. No original game assets are modified. The .NET SDK and PowerShell are unavailable in the preparation environment; no managed compilation or test execution was performed.
