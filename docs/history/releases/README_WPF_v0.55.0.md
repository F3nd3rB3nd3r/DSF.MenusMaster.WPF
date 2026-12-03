# v0.55.0 — Cross-package static visual and resource remapping

Baseline v0.54.2. The user's Windows run confirmed that the five targeted maintenance groups passed (0 failures), build succeeded with zero warnings/errors and 13 original resources matched. Historical managed coverage is 117 of the previous 122 groups across runs, not a full fresh v0.54.2 run. The five v0.51.0–v0.54.1 groups remain unexecuted in managed acceptance. This release adds one group (123 total).

## Implementation

`Core/CrossPackageTransferCompiler.cs` adds a hash-bound external original donor profile. The destination uses its own `AdGraph`, class table, page, menu, container, indexes, UIDs, and resource registries. `CrossSdfTransferCompiler.cs` now explicitly reads donor allocations from the donor package, not the destination byte array. Same-package v0.52.0 behavior uses the same package as both arguments. No native renderer change.

Supported bounded static root profiles are `CObjectEmpty2D` and `CObjectSprite`, including the existing recursively checked hierarchy and Main constant-track profile (only individual roots independently tested here). Sprite matching requires exact resource name, scalar data, UV values, still-image identity/path/UID, authenticated typed/global registry membership in both packages, unique texture UID and equal complete DDS payload bytes. Missing resources or mismatched identities are rejected; this is resource **remapping**, not automatic import of new renderer dependencies. The source file is opened read-only; all compilation is performed into a new destination byte array. Untargeted destination SDFs are compared byte-for-byte, and existing destination page/object inventory and scene registrations are validated after rebuilding.

## Editor workflow

1. Open an authenticated original destination package and select an eligible AD SDF 173 page.
2. Authoring → Import root from package. Choose an authenticated original `.fchunk` or `.sp` donor.
3. Select the donor page and root, enter a new name, check the selected profile, compile the transaction.
4. Review the result and export a separate destination package. Save/Export reject the recorded donor path, including a donor nested in an atomic transaction.

Journal operation `crossPackageTransferV550` records `donorPath`, `donorSha`, `sourceSdf`, `sourcePage`, `object`, `name`, `destinationSdf`, `destinationPage`, `newName`. The donor path must be absolute and accessible on every replay. The recorded SHA must be a recognized original digest and match the actual file. Journals are not self-contained across computers; missing donor resources are deliberately not silently substituted. Existing journal formats remain unchanged. Named atomic shorthand is not implemented for this new operation; explicit operations can be used inside atomic sequences.

## Independent verification

Four separate reference transfers, all single roots into empty destination pages:

| Donor | Root | Destination | Output SHA-256 |
|---|---|---|---|
| FrontEnd / ChapterSelect | Spr.block | SinglePlayer / PC_DeviceLostPage | `5a640789de3df6406c640d201a5e4f226aa78cbfc727c36543fc7f5bfa1aeb87` |
| Online / backgroundMain | black_background | FrontEnd / backgroundMain | `33bdd5c6b295ad51dc375530e43a8c4caec432ac665f2afb1cd862d40e158335` |
| SinglePlayer / backgroundMain | black_background | Online / Blank | `eed8dfdd1c9adba6013c58df81fb93d9fb701e89323193a34e762b5b05960632` |
| FrontEnd / ChapterSelect | buttonPromptHolder | Online / Blank | `4c98730e7a4cf900b895885e3ec12e955907d5b4a24248f9df1e947e912afecd` |

Python independent serializer verified source and destination resource registries, matching texture payload SHA, class translation, private allocations, destination root insertion, destination untargeted SDF preservation, and deterministic repack. Two independent executions reproduced the same four output SHA values. Re-ran the four v0.52.0 independent reference cases; the full reference JSON matched exactly. No managed test or Windows WPF/GPU or native game execution in the development container. `Tests/CrossPackageTransferTests.cs` includes four managed reference cases, one replay, file preservation, exact texture equality and five rejection checks; the checks have not yet been executed.

## Focused Windows validation

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -Resources 'E:\Games\Driver San Francisco Hook Test' -Group 'Cross-package static visual and resource remapping'
```

To additionally check the existing cross-SDF regression without a full test run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('Cross-package static visual and resource remapping','Cross-SDF static visual transfer')"
```

## Boundaries and next work

No new source sprite, still-image, texture, mesh or material dependency is imported automatically. Only exact existing destination resources can be reused. Native logic, text/font transfer, mesh transfer, keyed/secondary animations, cross-version AB SDF 171 structural authoring remain protected. Populated destination and nested hierarchy/constant-track profiles reuse the existing guarded implementation but have not been independently demonstrated across packages in this release. The next step is destination-side creation for missing sprite/image dependencies, then transfer of compatible mesh/material chains and SplitScreen authoring. In-game correctness is unverified.
