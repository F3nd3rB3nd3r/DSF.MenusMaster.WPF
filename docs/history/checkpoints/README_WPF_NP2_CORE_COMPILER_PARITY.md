# NP2 — Native core compiler batch parity

Baseline: `DSF_MenusMaster_WPF_Native_Parity_Audit_Update.zip`.

This increment implements the two previously demonstrated journal compiler gaps. It does not change rendering, WPF controls, native C++, SDF 171 support, or the existing game package assets. JavaScript was used only in the separate retired reference environment to generate regression oracles; no JS runtime or source is included in this repository.

## Implementation

- `Core/LogicCompiler.cs`: extracts the same scalar/comparison validation into `PlanLogicLiteral` so both the single-edit compiler and journal compiler use the existing ownership/type/range checks.
- `Core/LogicReferenceCompiler.cs`: extracts the existing reference validation into `ValidateLogicReference` (string, variable and verified native descriptor choices). Single-edit methods retain their original public API and validation.
- `Core/ProjectJournalCompiler.cs`: validates each requested atom against the original expression, records changed words only, rejects duplicate atom indices and overlapping writes, and reparses the combined fixed candidate. It checks all atom offsets, types, arities, raw values, operators, references, private ownership and applicable pristine cache invariants. Mixed whole-call replacement and atom edits remain prohibited. Numeric/comparison no-ops beside real edits are permitted; an entirely unchanged transaction is rejected.
- Keyframe edits are grouped by page/curve, retain private curve ownership checks, reject repeated indices and aliased curve slots, validate requested fields and enforce strictly increasing frames on the final curve rather than intermediate key positions. Frame, value and TCB may be edited together. The final candidate is reparsed and all curve keys and four parameter words checked; the untouched fourth TCB parameter remains preserved. Existing fixed-word collision, source authentication, journal hash-chain and structural repack checks remain in place.
- No new dependencies. Existing limits (12 journal transactions, 256 fixed edit rows, 256 keyframe entries) retained.

## Reference acceptance fixtures

All six cases were successfully compiled using the retired reference implementation on the exact authenticated PC FrontEnd (`f122dea701d468424bdb07a44262aed5c2da11f34ed1688b97418853be279d28`). Independently applying the recorded expected writes reproduces all six SHA-256 hashes. This verifies the reference fixture integrity, not execution of C#.

| Case | Expected changed words |
| --- | ---: |
| Two numeric logic atoms in one expression | 2 |
| Two values on one animation curve | 2 |
| Coordinated frame moves (old frames 20/30; new 33.333332/36.666668) | 2 |
| Two key values and TCB parameters | 5 |
| Numeric and string-reference edit in one expression | 2 |
| Numeric and comparison edit in one expression | 2 |

A real legacy-authored DSF-MM-PC-225 two-transaction journal was also compiled and replayed on the reference side; both intermediate and final output hashes were independently reconstructed. Expected final SHA-256: `2235a3ab07d81f22cde70c7d084ca439cad099d659cdc740677f52a8513bd285`.

`Tests/LegacyBatchParityTests.cs` now covers these six exact output cases, generated journal replay, legacy journal replay, authored chain parity, a mixed no-op check, and eight rejection checks (empty/no-op transaction, invalid integer, duplicate key, invalid final ordering, out-of-range frame, invalid TCB, tampered journal hash, unauthenticated input). It is now part of the default test suite rather than opt-in only. Existing `--legacy-batch-gap-only` is kept as an alias.

## Run on Windows

Extract to a fresh directory. From project root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\DSFResources" "$PWD" --legacy-batch-only
```

Replace `E:\DSFResources` with the original resources directory containing the authenticated `GUI_FrontEnd(10).fchunk` or `GUI_FrontEnd.fchunk`. The command does not need the game to be running. The full suite additionally requires the other existing resource fixtures. The earlier detailed inventory gate can also be run with `--legacy-inventory-only`.

## Verification boundaries / next milestone

No .NET SDK or Windows SDK is installed in this environment; the updated C# sources were reviewed but not compiled or executed. All six expected binary outputs and the legacy journal chain were verified independently; these are not six passing C# tests. Broader equivalence for all reference combinations and other transactions is still unproven. The new acceptance gate is intentionally strict and may expose additional differences. NP2 target source implementation is ready for managed acceptance, not certified complete. NP3 remains the missing editor controls and queued workflows, NP4 restores SDF 171 browsing/preview, and NP5 closes regression/runtime gaps. Rendering consolidation remains deferred.
