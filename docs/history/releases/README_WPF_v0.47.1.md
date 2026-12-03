# v0.47.1 — Independent manual local actions

This version adds guarded local action creation and typed command appending to the PC retail SDF 173 compiler. A newly generated page no longer needs to have an original action to receive one. New actions can be invoked from registered button events through the existing typed `DoAction` operation. This is a source milestone, not a validated Windows or game release.

## Implementation

- `Core/LocalActionCompiler.cs`: `ReadManualActionTemplates`, `CompileCreateLocalAction`, `CompileAppendTypedLocalAction`.
- `Core/ActionAppendCompiler.cs`: generalized private seed owner for a newly allocated local action command header; historical button/event and action append paths retain their existing fields and behavior.
- `Core/ProjectJournalCompiler.cs`, `Core/AtomicJournalCompiler.cs`: two standalone journal operations and named atomic resolution. The template action is selected by exact name in named operations; callback donor expression IDs are still explicit offsets within the current intermediate SDF.
- `Core/WorkspaceLogic.cs`, `Editor/WorkspaceLogicPane.cs`: revision-scoped authoring helpers and dialogs for creating and appending to a manual local action. The existing typed button event dialog attaches a `DoAction(1, "name")` callback to a button.
- `Tests/LocalActionTests.cs`: exact-hash, expression preservation, condition reparse, named resolution, stale revision, duplicate action and direct self-call rejection, draft isolation and replay acceptance cases. Added to the 96-group suite; not executed here.

## Recovered local action layout

All offsets below are payload-relative structure offsets, not executable addresses. Meaning of opaque scalar fields is deliberately not inferred.

| Record | Extent | Selected fields |
|---|---:|---|
| Page local action container | 20 B | menu +0x00, page +0x04, action head +0x08, page context +0x0C |
| Local action | 64 B | name +0x00, packed length +0x04, trigger descriptor +0x08, condition +0x0C, private cache +0x10, empty string +0x20, private cache +0x28, command header +0x34, container +0x38, next +0x3C |
| Manual descriptor | 12 B | profile word 0x1000000B, two existing `Manual` name references |
| Condition expression | 28 B | single literal integer-true atom, menu expression context +0x10 |
| Condition atom | 16 B | observed words `[1,1,0,0]` |
| Private action cache/state | 20 B each | two independent copies of `[0xFFFFFFFF,0,0,0,0]` |
| Command header | 20 B | private command item chain and count |

The compiler appends to the actual local action chain, or initializes its empty head. It preserves the original donor and all original actions. It shares the verified immutable trigger descriptor and menu context rather than copying the donor's timer/input trigger. The name, condition, condition atom, both private caches, empty string and command allocations are newly allocated. The seven verified action shells grow the SDF payload by 164–172 bytes, before the first command is added. Only one original pointer field is changed by a shell creation. The first command is compiled from a compatible existing literal callback template, through an internally parsed shell that never becomes an externally authenticated intermediate revision.

## Audit

All 297 original SDF 173 pages across 12 SDF blocks in six original packages matched the checked action-container profile. 58 of those containers have no local actions. There are 1,957 original local actions, 412 marked `Manual`, and 239 literal-true manual actions matching the independently audited private allocation profile. This is action-container/template coverage, not eligibility for arbitrary commands or all structural operations.

| Package | Actions | Manual | Eligible manual templates | Compatible containers | Empty containers |
|---|---:|---:|---:|---:|---:|
| FrontEnd | 344 | 89 | 89 | 92 | 14 |
| Online | 680 | 125 | 44 | 74 | 16 |
| SinglePlayer | 383 | 89 | 43 | 41 | 9 |
| FilmDirector | 328 | 60 | 16 | 37 | 7 |
| Permanent | 125 | 12 | 10 | 34 | 7 |
| menusmaster.sp | 97 | 37 | 37 | 19 | 5 |
| Total | 1957 | 412 | 239 | 297 | 58 |

Detailed per-SDF counts and template identities: `evidence/v0.47.1-local-action-audit.json`.

## Independent binary references

Six workflows, 11 new operations, seven newly registered actions, two command appends and two button-event links were independently reconstructed and reparsed. The generated-page workflow also reproduced six historical setup hashes. Five original packages have new reconstruction examples; menusmaster.sp was audited but the bounded compatible-command reconstruction search did not return a passing case. It is not marked as independently reconstructed for this operation. The two previous action-append hash fixtures were independently replayed and reproduced, which does not establish that the updated C# path runs correctly.

- Original FrontEnd: create `V471_Manual` on `360StartScreen`, append `SetObjectVisible`, initialize a button event with `DoAction(1, "V471_Manual")`, then create `V471_Second` using the first generated action as both action template and command template.
- Generated FrontEnd: recreate two pages and their content/first button (six old exact hashes), register `V471_HideLabel`, set visibility for `V039_Label`, append a sound callback, then connect the generated button through `DoAction`.
- FilmDirector: create `V471_FilmDirector` on `grain_and_scratches`.
- Online: create `V471_Online` on `backgroundMain`.
- Permanent: create `V471_Permanent` on `backgroundMain`.
- SinglePlayer: create `V471_SinglePlayer` on `backgroundMain`.

References, SHA-256, output sizes and raw operations are in `evidence/v0.47.1-local-action-reference.json`. Two final FrontEnd binaries were separately checked against their recorded final SHA-256. The independent Python verification is offline research tooling, not shipped as a runtime dependency. C# acceptance cases compare these hashes when actually executed.

## Editor workflow

1. Select the destination page and open the persistent Logic tab, then load navigation/logic.
2. Select **Create manual local action…**. Choose a same-SDF page containing a manual action template, load templates, and select one. Enter a unique ASCII action name.
3. Choose a same-SDF callback donor, load callback templates, and edit its typed JSON argument array. Submit through the existing journal/draft pipeline.
4. Use **Append callback to local action…** for further commands. The first callback is mandatory; no empty action is published.
5. Choose a registered button and its event, then **Author typed callback…**, select a `DoAction` template, and use `[1, "YourActionName"]`. The target must resolve uniquely within the page's local and menu-global action scope.

The sample [v0.47.1-generated-page-action.json](../examples/v0.47.1-generated-page-action.json) demonstrates the complete nine-operation atomic transaction. `Tests/fixtures/v0.47.1-named-local-action.json` demonstrates name-based action-template selection. The fixture packages are authenticated originals; callback IDs in these samples are specific to their exact intermediate revisions.

## Safety boundaries and remaining work

- Names must be unique case-insensitively against the destination's local and same-menu global action names; 1–80 ASCII letters, digits or underscores.
- Only the observed literal-true `Manual` trigger allocation profile is accepted. No new timers, conditions, local variables, arbitrary expressions, global actions, or non-Manual triggers.
- Typed callbacks retain the v0.47.0 restrictions. Only verified same-SDF literal templates, validated target names, and supported integer/string arguments; unknown flags must remain as observed. Appending requires a private linear command list.
- Direct recursive `DoAction` inside a newly authored manual action is rejected; indirect action cycles and runtime trigger semantics are not proven. No claim of complete cycle analysis.
- Input IDs are serialized event IDs, not inferred input mappings. Actual activation and callback behavior in the game remain untested.
- This environment lacks the .NET SDK, PowerShell and Windows/Direct3D. Neither the managed project nor the WPF dialog has been compiled or run. The independent reference outputs and static checks do not prove managed correctness. The native renderer and ABI 0x0002000C are unchanged.

Focused acceptance (when .NET 10 is installed):

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --local-action-only
```

Full validation: `powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -Resources 'E:\DSF Resources'`. Version 0.45.x managed validation and 0.46.x runtime validation remain outstanding.

Next: recover and author a bounded conditional expression and branch profile, or prioritize input/hit-area authoring and actual runtime validation before expanding further. Animation scene/channel creation is still outstanding.
