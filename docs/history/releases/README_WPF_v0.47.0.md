# DSF MenusMaster WPF v0.47.0 — typed native callback authoring

## Scope and version decision

v0.45.0 remains the managed-validation baseline. The environment has no .NET SDK, PowerShell, Windows or D3D9, so the planned v0.45.x compilation corrections and v0.46.x runtime-validation milestones could not be completed. This release intentionally advances the separately planned v0.47.x logic-authoring work; it does not mark the skipped validation gates complete. PC retail SDF 173 only; the native renderer and ABI are unchanged.

## Implementation

`Core/TypedEventCompiler.cs` adds `CompileTypedButtonEvent`, which initializes an eligible empty command event or appends to a verified private linear event chain. `ActionAppendCompiler.cs` reuses the historical allocation, ownership, relocation and reparse checks with an optional typed argument planner. Existing journal operations retain their original code path and serialized allocation order. `typedButtonEvent` is an additional standalone journal operation, also available in named atomic sequences. `WorkspaceLogic.TypedEventStep` guards stale revision, template and event selection. The WPF Logic pane has an **Author typed callback…** dialog with a same-SDF template-page selector, explicit template loading, prefilled JSON argument array and compile/stage action. The existing journal remains the final authority; the dialog does not execute native callbacks.

| Callback | Observed literal layouts admitted | Target guard |
|---|---|---|
| PlaySoundEvent | int, string | Sound observed on the template page with matching signature |
| DoAction | int, string | Unique existing local/global action name |
| SceneStart | int, string | Unique authored scene on the destination page |
| SceneStop | int, string; int, string, string | Unique destination-page scene; optional page argument empty or destination name |
| SetObjectVisible | int, string, int; int, string, int, int | Unique local object; visible argument 0/1; opaque flag retained |
| ChangePage | int, string; int, string, string, int; int, string, string, int, int | Unique exact same-SDF page; optional menu string empty; opaque flags retained |

All calls require observed context mode 1. Integers must be JSON numbers representable as signed Int32; strings must be printable ASCII, at most 120 characters. Other integer flags are preserved from the template. The selected callback is not inferred from arbitrary executable addresses. The compiler copies the observed descriptor reference, creates independent item, expression, atom and pristine cache allocations, and creates a new aligned NUL-terminated string for every changed string argument. Unchanged string arguments retain their existing shared references. The string storage is separate from target page/object/action names. Existing source command atoms and caches remain untouched; target chains must remain linear, with owned headers/tails. Existing event creation, append, and cross-page sound journal formats are not redefined.

## Independent evidence

All independent reconstruction fixtures were produced using the original authenticated FrontEnd resource and a separate Python relocation/CHNK rebuild; Python is not shipped or used by the editor runtime. The managed code was not executed.

* Six standalone typed seed references: `DoAction(1,"start")`, `PlaySoundEvent(1,"Menu_select")`, `SceneStop(1,"Main","")`, `SetObjectVisible(1,"Msh.yellowBarUnderline",0)`, `ChangePage(1,"AchievementsTrophies")`, `SceneStart(1,"savingAnimation")`. The template for the last call is a local action, rather than a button event. All six cross page boundaries within the same SDF, change the target string and preserve the original donor bytes.
* Five-command reference sequence: seed DoAction, then append sound, stop scene, visibility and navigation into the same event. First output overlaps the standalone reference; four additional distinct hashes.
* Generated-page reference: replay the six historical v0.39.0 page creation/copy/first-button operations; initialize a visibility event on V039_First, initialize a separate navigation event targeting V039_Second, then append visibility for V039_Label2 using the newly generated visibility command as a same-page template. All three typed outputs reparse and all six historical prefix hashes match. This is a nine-operation atomic fixture.
* Two historical action-append outputs independently replayed and reproduced exact hashes.
* Original command inventory audit: 3,627 literal occurrences among selected callback families in registered button events, of which 3,441 have the accepted argument-type shapes. These are counts of occurrences before private-storage/context/target checks, not 3,441 verified writable commands. Separate local-action scan found 3 SceneStart(int,string) and 184 SceneStop literals (16 two-argument, 168 three-argument).

Total: 13 distinct new typed reference outputs (6 standalone, 4 additional appends, 3 generated-page outputs). Independent parser checked new argument values, private storage allocation, relocation/class table integrity, cache chain, donor preservation, and event header/chain registration. All typed references in this release are FrontEnd; other packages contributed to the literal signature audit but have not received new full typed reconstruction tests.

## Acceptance and usage

95 managed groups registered (previous 94 retained). The added group checks exact output hashes, typed argument reparsing, stale revisions, protected/missing donors, invalid argument types/targets, atomic journal replay, generated-page replay and failed-draft isolation. All are authored but not executed.

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --typed-event-only
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -Resources 'E:\DSF Resources'
```

Reusable JSON: `Tests/fixtures/v0.47.0-typed-event-sequence.json` and `Tests/fixtures/v0.47.0-typed-event-generated.json`. All reference hashes and original template identities are in `evidence/v0.47.0-typed-event-*.json`.

## Outstanding

No .NET compilation, managed acceptance, WPF interaction, native callback execution or in-game testing has occurred in this environment. No claim is made that the game will execute the new callbacks correctly. This is typed template-based authoring, not a general expression assembler. Variable references, branching, arbitrary callback signatures, new local/global actions, argument expressions, hit-area creation and non-navigation button creation remain open. Cross-SDF templates remain prohibited. The next logic priority is independent local action creation/registration and explicit action-to-event binding, while the managed and in-game validation gates remain highest priority overall.
