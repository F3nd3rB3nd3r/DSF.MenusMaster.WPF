# v0.47.2 — Conditional logic and terminal branch authoring

Baseline: v0.47.1, SHA-256 `206590a2788289b5fe4e55ea4b11ff78f0a39e479e83190188aa0e5568b20c94`. Retail PC SDF 173 only. All 13 original resources were recovered and matched their historical digests. Native renderer ABI and native files are unchanged.

## Recovered structure and coverage

The independent scan of original local action records found 412 Manual actions: 239 literal-true, 135 type-2 variable / integer / comparison opcode 13, seven of the same form using opcode 14, and 31 variable / variable / opcode 13. The existing managed interpreter maps 13 to inequality and 14 to equality; these runtime semantics were not independently executed in the game. The 142 variable/integer donors passed the bounded condition-expression profile; six original pages also contain compatible literal-true targets (13 targets total). Eight original targets match the stricter terminal branch profile. Original inventory includes 527 local actions with If or Goto nodes, spanning 228 serialized class-sequence shapes. These are counts of occurrences, not coverage of all possible logic.

A Manual action condition is a private 28-byte expression with a 48-byte array of three 16-byte postfix atoms. Header relocation slots +0 and +16 point to the atom array and menu context; count +12 is 3. Cache fields +4 and +8 remain zero in this profile. Atom 0 is type 2 with an observed relocated variable reference; atom 1 is type 1, signed 32-bit literal; atom 2 has type 0, comparison opcode 13 or 14. No fabricated variable registrations are introduced. A same-page template is required; variable reference is retained, not an arbitrary address.

The command branch structure is a single linked list, not two command list objects. A 20-byte `CExpressionItemIf` links to the first true-path command (+4), a private expression (+12), and the first false-path command (+16). A 16-byte `CExpressionItemGoto` is placed after the true-path slice, with +4 linking to the first false-path command for serialization and +12 zero/no relocation for terminal execution. The original managed interpreter uses the If branch when false and Goto branch when encountered; independent pointer traversal confirmed the two slices for all new branch references. The count includes both control-flow items. Both sequences must be nonempty.

## Editor workflow

1. Open a supported page and load its Logic workspace. Create a named Manual action or select an existing literal-true Manual action. Add all intended callbacks while the command list is still linear.
2. **Set local action condition…**: choose a same-page observed condition template, signed integer and comparison opcode; this gates the entire action, retains its commands and replaces the private literal atom reference with a newly allocated array.
3. Alternatively, **Split commands into if / else…**: choose an eligible linear action with at least two commands and a same-page condition template, then choose the number of true-path commands. Remaining commands form the false path. The whole-action condition remains literal true; both paths terminate.
4. Review the staged candidate and export through the existing authenticated journal flow. The WPF controls are implemented but not executed here.

The existing named and numeric atomic journal routes now include `setLocalCondition` and `branchLocalAction`. Both operations use exact page/action identity, private storage guards, relocation metadata checks, and post-rebuild reparse. Unknown cache profiles, unobserved variable references, duplicate/ambiguous targets, malformed chains, nonterminal branch donors and unsupported operands are rejected. Existing v0.47.1 create and append operations are unchanged; append callbacks before applying either new operation. Neither new operation rewrites the original comparison donor. The original literal-true atom is left as unreferenced retired bytes after a condition replacement; no compaction is attempted.

## Verification

- 6 independent condition reference outputs across FilmDirector, Online, SinglePlayer; both opcodes exercised, positive and negative signed integers.
- 6 independent terminal if/else reference outputs across the same three packages; both outcomes traced for each. Existing payload words outside explicit writes are unchanged, relocation and class tables reparse, and original CHNK repack round trips exactly for these cases.
- 98 managed acceptance groups registered (96 historical, two new). New tests include output SHA-256 comparisons, independent journal replay, named operation mapping, stale/unauthenticated revision rejection, invalid profiles and draft rollback. A create-then-condition workflow is registered for managed execution, not independently reconstructed in this release.
- No .NET SDK, Windows WPF runtime or D3D9/game execution available. **Managed compilation and tests were not run. No game compatibility claim.** Prior managed acceptance remains outstanding.

Focused validation on Windows:

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --conditional-action-only
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -Resources 'E:\DSF Resources'
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

Evidence: `evidence/v0.47.2-condition-audit.json`, `evidence/v0.47.2-condition-reference.json`, `evidence/v0.47.2-branch-reference.json`, `evidence/v0.47.2-verification.json`. The separate offline Python verification tools reproduce the reference output hashes from the original assets; they are not runtime dependencies of the editor.

## Remaining work

Generalized expressions (variable-variable, logical combinations, caches, additional types), named/global variable registration and assignment, cross-page binding for named variables, condition removal/replacement after authoring, nested/nonterminal branches, and additional command insertion in nonlinear lists remain outside this profile. Indirect DoAction recursion remains unimplemented; historical journals and the literal-true template API are unchanged. Generated blank pages lack same-page observed variable/branch donors; the new profile does not make arbitrary new blank pages condition-capable yet. The FrontEnd, Permanent and menusmaster packages have no original reference outputs for these new operations; this is not a claim that the packages are generally unsupported. Proceed with v0.47.3 variable registration and broader conditions, then v0.48.x independent animation scenes/channels. Reserved managed and Windows/game validation milestones remain outstanding.
