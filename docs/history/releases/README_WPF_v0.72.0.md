# v0.72.0 — AD typed native callback expansion

Base: v0.71.0. New development targets SDF 173 only. AB and SplitScreen compatibility remain deferred. No game resources are distributed. Source candidate: managed compilation and native execution were not performed here.

## Independent stock audit

The six authenticated AD menu packages contain 12 SDF blocks, 297 pages, 1,338 registered buttons, 18,732 command events (3,409 populated, 15,323 without a header), and 9,732 serialized command items. The new offline census independently traverses registered input lists, event chains, standard command items and native descriptor names/arity, literal arguments, relocations and private pristine cache allocations. It counts only command-event literal profiles with first integer 1; the full action inventory, global actions and nonliteral expressions are not included in the callback count.

| New literal callback profile | Observed event records | Screened stock donors with local targets |
|---|---:|---:|
| GoBackPage(1,1,0) / GoBackPage(1,1,1) | 67 | 67 |
| PlayMenuScene(1,string[,string]) | 147 | 145 |
| ButtonSelect(1,0,zone,list,button), five-argument signature | 647 | 646 |
| SetCurButtonList(1,0,zone,list) | 135 | 133 |
| Total | 996 | 991 |

42 back calls have tuple [1,1,1]; 25 have [1,1,0]. Both are retained exactly, without assigning a semantic meaning to the flag. The screened counts are candidate donor counts (including an exact source allocation profile, a valid local target and at least one independently screened empty event on the page), not executed managed compiler operations. The independent census is not a full mirror of every managed guard. The six-/eight-argument ButtonSelect signatures, parameterized DoAction, arbitrary UserMessage and native game callbacks without understood argument layouts remain unsupported for typed insertion.

## Implementation

`Core/TypedEventCompiler.cs` extends typed literal authoring from six function names to ten. The existing journal operations and authenticated private allocation compiler are reused; previous supported signatures and valid output hashes are not intentionally changed. New profiles:

- GoBackPage: three integer arguments, only the two observed tuples, exact donor values retained. No presumed page stack or native return semantics.
- PlayMenuScene: two or three arguments; the named wrapper must resolve uniquely on the destination page; optional qualifier empty or exact current page name.
- ButtonSelect: five arguments, context 1, input 0, zone 0–3 retained from donor. List and button name must resolve uniquely, case-insensitive ambiguity rejected, exact stored spelling required.
- SetCurButtonList: four arguments, same input/zone rules; exact unique registered list.

The existing compiler continues to require authenticated original/replay-verified input, a verified descriptor, a supported source allocation, private cache chains, safe target command storage, and complete reparse. No arbitrary machine-address callbacks or fabricated descriptors. Both typed event insertion and typed local-action workflows use the expanded profiles; independent output witnesses cover same-page empty event seeding only. Named action creation, append, cross-page reuse and changed string targets use the existing paths but have not been independently tested for the new signatures. The page-logic transfer compiler explicitly retains its previous signature scope, so complex cross-page logic copying does not silently acquire untested new behavior. No changes to the managed interpreter or native renderer: back stack and list switch runtime execution are not simulated by this release.

`Editor/WorkspaceLogicPane.cs`: existing typed event and local-action dialogs show the new signature templates and updated argument guidance. The new read-only `ValidateTypedCallbackArguments` preflights destination argument semantics before closing the dialog; structural eligibility still enforced by journal compilation. The UI continues to accept JSON arrays; no new native control class or generalized hit area/registration compiler was introduced.

## Verification

Six independently reconstructed complete ordinary CHNK outputs were reparsed: both back tuples, both PlayMenuScene argument counts, ButtonSelect and SetCurButtonList. Original payload preserved outside the one event-owner field; newly appended item, expression, atom array, cache chain and command header checked. Witnesses with exact SHA-256 and length: `evidence/v0.72.0-typed-callback-witnesses.json`. The offline audit and reconstruction ran twice with byte-identical reports. No modified game files are included. The new managed suite checks all six exact expected output hashes, argument identity, missing/invalid targets, authentication and journal replay. It is registered but unexecuted. Source candidate; no .NET SDK, PowerShell, WPF, GPU or in-game testing performed here.

AD acceptance scope: 139 of 141 registered groups (previously 138 of 140). Run on Windows when testing resumes:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -AdOnly -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('AD expanded typed native callback authoring','Typed native button event authoring')"
```

Separate offline verification archive includes the Python scripts and audit report; extract outside the repository. Run `python -B audit_ad_v072.py --repo PATH --resources PATH --output audit.json` and `python -B verify_ad_v072.py --repo PATH --resources PATH --audit audit.json --output witnesses.json`. Python is not a build or application dependency.

## Remaining work

Native page stack, active list and input dispatch semantics need actual runtime validation. Conditional/parameterized action generalization, generalized control registration, complex callback transfer and direct native callback authoring remain bounded. Next milestone v0.73.0: animation and cross-package dependency completion. Keep those unfinished logic tasks in the backlog; do not treat this release as complete native execution support.
