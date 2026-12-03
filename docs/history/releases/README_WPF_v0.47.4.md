# v0.47.4 — Main FrontEnd logic coverage

Baseline: v0.47.3 (686 files). Retail PC, SDF 173. Source changes and independent binary reconstruction; no managed compilation, WPF execution or in-game validation in this environment.

## Main FrontEnd registration

The primary FrontEnd SDF at `0x131A020` has 372 original variables. The previously protected relocation at payload slot `0x90CF4` points to `0x61737E`, metadata displacement 6906 (record 345, byte +6), inside the packed name-length field for `PC_current_list_type`. The nearby `CChannelAnimatorString` class and `(not a channel)` marker form part of the observed fingerprint; the semantic purpose of the interior reference remains unknown. The compiler now preserves its displacement when moving metadata and verifies the fingerprint after rebuilding. No other unexplained interior metadata pointer is accepted. Independent checks show both registrations preserve original values, the exact four bytes at the alias target, and all 1,655 live value references plus both metadata references. Retired arrays are checked for live incoming relocations. Subsequent branch workflows repeat the expansion, including newly authored references.

This extends registration coverage from 10/12 to 11/12 original SDF 173 blocks. The streamed `menusmaster(6).sp` wrapper remains excluded from ordinary CHNK reconstruction. This is profile coverage, not game validation or overall editor completion.

## Bounded integer expressions

New journal operations `setIntegerExpressionCondition` and `branchIntegerExpression` accept a named action, `clauses` (one or two objects with `variable`, `comparison`, `right`), `join` (0, 15, 16) and, for branches, `trueCount`. The right operand is a signed integer or a named integer. The compiler emits private 48- or 112-byte postfix atom arrays, resolves exact same-menu names and retains original action ownership. `CExpressionItemIf`/`CExpressionItemGoto` create terminal branches with both sides nonempty. The existing managed decoder interprets 13 as !=, 14 as ==, 15 as AND and 16 as OR; native execution is not established.

Observed shapes: single literal comparison, single variable-to-variable inequality, selected two-literal AND and OR shapes, and two mixed variable/literal gate shapes. The 17 observed action/branch profile entries include 41 compound action conditions and 207 compound branch conditions. The whitelist is context specific, rejects variable-to-variable equality and unobserved combinations, and deliberately excludes nesting and generalized expression construction. Use the new **Author integer expression…** dialog in Logic. A target must be an eligible literal-true Manual action (and a linear private command list for branches). Append callbacks first. Named journal operations and revision checks are included.

## Literal action-cycle guard

`ReadLiteralActionCallGraph` inspects serialized same-page local/global action references. A new typed local `DoAction` call is rejected if its destination already reaches the source through literal calls. Existing conditional paths are conservatively included; ambiguous names contribute all possible edges. Dynamic, unresolved and foreign-page calls are not proven safe, and the guard does not cover legacy retargeting or native/event-driven dispatch. Existing safe journal outputs should remain byte-identical; a previously accepted recursive typed local call may now be rejected on replay (intentional protection). The reference fixture reconstructs three actions and A→B→C, with three proposed cycle-closing additions for managed rejection testing. The independent graph trace establishes the path, not execution of the C# rejection guard.

## Independent evidence and managed acceptance

- `evidence/v0.47.4-main-variable-reference.json`: two registrations and all ten historical v0.47.3 registration hashes reproduced.
- `evidence/v0.47.4-expression-audit.json`: 17 observed shape records.
- `evidence/v0.47.4-expression-reference.json`: five action gates, four terminal branches; 36 truth table cases, including 16 branch path traces; all four branches survive an additional registration.
- `evidence/v0.47.4-cycle-reference.json`: safe call chain and proposed cycle rejections, two historical shell/action hashes reproduced.
- `Tests/LogicCoverageTests.cs`: two new registered managed acceptance groups (101 total), checks independent byte hashes, journal replay, named operation mapping, decoded conditions, pointer/alias preservation and rejection/rollback. The previous negative assertion for Main FrontEnd registration is deliberately replaced with the now-supported inventory check. No managed test has been executed here.

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --logic-coverage-only
```

Run `--named-variable-only` as well, then the complete `Validate-Managed.ps1` suite on Windows. The native renderer is unchanged (ABI `0x0002000C`). No new application scripting runtime dependencies. The optional Python reference scripts are delivered separately and do not belong to the editor runtime.

## Next

Move to general CButton / CbuttonBackPage creation and input registration, preserving the existing navigation and action interfaces. String/float authoring, nested branches, streamed wrapper reconstruction, comprehensive managed and runtime checks remain outstanding. No overall completion percentage is inferred.
