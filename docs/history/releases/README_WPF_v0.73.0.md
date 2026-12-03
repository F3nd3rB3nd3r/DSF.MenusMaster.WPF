# v0.73.0 — AD typed animation value authoring and transfer dependency preflight

Section F, third development increment. Base v0.72.0. Retail PC AD only. AB and GUI_SplitScreen compatibility are preserved but not expanded.

## Independent binary inventory

Six AD menu packages were authenticated by the existing v0.67.0 SHA-256 reference. The full stock AD animation census (297 pages in 12 SDF blocks) includes the typed tracks already supported by the historical numeric preview, not just the previously omitted payloads. Of 3,249 integer/string tracks, 2,791 (85.9%) pass the independent value ownership and shape checks. Eligible tracks contain 3,899 individual value slots.

| Kind | Tracks | Eligible tracks | Eligible values |
|---|---:|---:|---:|
| Integer constant | 883 | 883 | 883 |
| String constant | 1,707 | 1,707 | 1,707 |
| Integer keyed | 481 | 80 | 147 |
| String keyed | 178 | 121 | 1,162 |
| Total | 3,249 | 2,791 | 3,899 |

Rejections: integer ownership 394; string ownership 35; unsupported string key shapes 22; integer envelope behavior 7. These are first-failure screening counts, not native execution results or measurements of overall animation authoring coverage. In particular, a rejected ownership profile need not imply one unique shared holder per track.

## New editor capability

`Core/TypedAnimationValueCompiler.cs` implements `InspectTypedAnimationValuesV730` and `CompileTypedAnimationValueV730`. The versioned `typedAnimationValueV730` journal operation accepts SDF/page/scene/object/track identity, key index (-1 for a constant), kind, expected current value and replacement. It preserves all existing key times, shape fields, class and relocation tables, and package extent; the output is reparsed and all values in the chosen track are compared. Integers accept canonical signed int32 decimal; string edits accept printable ASCII of exactly the current nonempty value length. No string storage extension or guessed capacity, no arbitrary pointer writing. Keyed tracks require a private holder and envelope, registered animator, and intact key links. Rejected tracks are inspectable with the first reason. The compiler does not resolve or validate the runtime meaning of a changed string or integer: some strings name resources/locale data and integer channels may require specific enums. Raw values must be chosen by the author with that context. New typed channel creation, key insertion/removal, timing changes, shared holder forking, and preview/native execution are outside this increment.

WPF: select an AD page, then Authoring > **Edit typed animation values**. Choose a scene/object/track/value record and enter a replacement, submit through the existing journal transaction and optionally export the eligibility JSON. Prior float authoring, raw payload inspection and other journal operations remain unchanged.

## Transfer dependency preflight

`InspectAnimatedTransferDependenciesV730` reports selected members, primary registered controls, scene memberships, external scene members, constant/keyed/string/integer tracks, shared-holder tracks, tracks outside the existing static Main transfer profile, and destination texture UID multiplicity. UID presence alone does not establish exact texture equality or resource identity; existing transfer compiler remains the authority. External membership in Main alone is not a failure. The WPF external package import dialog's **Check selected transfer profile** now shows these counts before attempting the existing static/merge eligibility check. It does not truncate scenes or invent missing registrations. This increment does not implement full cross-package animated hierarchy or logic transfer.

An independently derived witness: FilmDirector Master, `null_MP2_icon` (offset 3524444, SDF 5906464, page 4105020), destination SinglePlayer PC_DeviceLostPage. Three selected objects, zero primary controls, one scene `mission_panel_2_points`, six keyed tracks, all six with shared holder references, and four external members of the same scene. Every one of the six tracks is outside the static Main profile. Existing transfer rejection is preserved. Exact fixture: `evidence/v0.73.0-transfer-dependency-witness.json`.

## Verification

The independent Python audit was executed twice with identical output, and a third time with the same page/object membership filter used by the managed reader. Four independently reconstructed value edits (one per kind) retain source byte identity outside the exact value span, same length, same relocation list and class map, and pass the independent graph reparse. Witness hashes are recorded in `evidence/v0.73.0-ad-animation-reference.json`. Example replacements are binary test values, not proof that the changed target names exist or that the game will execute them correctly. The read-only animated transfer dependency witness was reproduced twice. No modified game files are included. The two offline scripts are distributed separately; neither is needed for C#/WPF/C++ build or runtime.

New managed group: `AD typed animation values and transfer dependencies`. It compares the full independent census, exact output hashes, journal replay, stale/no-change/out-of-range/unauthenticated rejections, existing static transfer profiles and the animated witness. Managed tests, WPF, PowerShell and game validation have not been executed: the environment does not provide the .NET SDK or Windows runtime. Source candidate. AD acceptance scope increases from 139 to 140 of 142 registered groups; pending groups are not counted as passed.

Windows focused validation when testing resumes:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -AdOnly -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('AD typed animation values and transfer dependencies')"
```

Offline verification: extract the separate archive outside the source tree and run `python -B audit_v073.py --repo PATH --resources PATH --output audit.json` and `python -B verify_transfer_v073.py --repo PATH --resources PATH --output transfer.json`. These use the existing hash-bound offline parser in `tools/audit_graph.py`.

## Next

v0.74.0 — remaining AD visual fidelity gaps (model-backed camera profiles, material dispatch, masking and dynamic composition). The v0.73.0 milestone is an implementation increment, not full animation/transfer closure. Keep keyed/string channel creation and private envelope cloning, scene and native callback remapping across packages, resource closure, and full round-trip/runtime validation in the backlog. AB remains deferred.
