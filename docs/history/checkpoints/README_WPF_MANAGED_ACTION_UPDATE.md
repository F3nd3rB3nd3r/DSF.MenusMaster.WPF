# Managed action interpreter and retail host fixture

This update continues the independent C# WPF workspace, replacing the bounded JavaScript action-trace dependency with a managed implementation. It does not replace the game runtime or execute native callbacks. The original full editor/reference implementation remains available for comparison. No .NET SDK, C# compiler, or Windows GPU is available in this environment; the new managed implementation and its parity tests have not executed.

## Implementation

- `Core/ManagedActionCatalog.cs`: relocation-aware local/global action records, conditions, linked command chains, branch destinations, postfix atoms, named/anonymous variables, menu/page data lists, resource nodes, button command events, object identities, scene wrappers. Only uniquely named actions and identified events are offered in the viewer. Repeated global catalog entries are page occurrences, not unique declarations.
- `Core/ManagedActionInterpreter.cs`: explicit JSON fixtures; postfix scalar expressions, reference reads/writes, arithmetic, comparisons, assignment, IF/GOTO, nested local/global actions. Mirrors the bounded `menu_action152.js` model, including allowed data-list operations, formatting, object visibility/text/resource/channel effects, button flags, scene/sound/message requests. Unsupported callbacks and invalid context stop evaluation. No native dispatch. Per-run limits: 20,000 atoms, 2,000 commands per chain, 20,000 total commands, 10,000 calls, recursion depth 12, bounded fixture sizes. Success effects are local; failures retain calls/trace/request diagnostics but discard projected state.
- `Editor/ManagedActionWindow.cs`: searchable action/event selection, JSON fixture input, run trace, save JSON, optional completed-effect preview. Workspace permits traces from an authenticated original or its hash-verified edit journal. Each trace starts from serialized state, not the previous run. Direct page button destinations are metadata, not executed navigation.
- `Core/RenderGeometry.cs`, `Core/RenderCamera.cs`, `Editor/ManagedPreview.cs`: selected-page projection of explicit hides and text-resource overrides for supported 2D and 3D text. Explicit true does not resurrect objects excluded by scalar scene membership. Other effects (resource assignments, numeric channel writes, button flags, scene requests) are trace-only; no live sequencing, native selection repair, action scheduling or dynamic texture spooling. Text resolution and glyph layout still use the existing bounded managed rendering profiles. No original package or journal writes.
- `Core/ManagedRetailHostFixture.cs`: authenticated retail FrontEnd/Main Menu only. Matches the existing reference's partial fixture: version string `1.04.1114` and disabled developer label/button. Validates original SHA, exact page, version resource, original text, dev label, variable, start command signatures and button. Executable SHA is historical evidence, not a check of the user's current executable. The fixture is a separate explicit preview action, not an execution of native startup. It rejects the modified ChapterSelect package.
- `Tests/ManagedActionTests.cs`: complete C# parity test entry point, including 97 real traces, 297 inventory pages, 10 synthetic checks, retail host fixture and stock/ChapterSelect start comparisons. Not executed here.

## Executed evidence

All six authenticated AD PC packages were swept with the original JavaScript catalog/interpreter and independently audited from their binary relocation/class tables using `Tests/verify-managed-actions.py`:

| Item | Count |
|---|---:|
| Pages | 297 |
| Global action occurrences (repeated per page) | 6,615 |
| Local action occurrences | 1,957 |
| Button-command event occurrences (including empty events) | 18,732 |
| Command occurrences | 107,666 |
| Variables (repeated per page) | 98,521 |
| Data-list occurrences | 1,777 |
| Resource node occurrences (repeated per page) | 348,630 |
| Wrappers | 3,405 |
| Buttons | 1,338 |
| Selectable action/event occurrences | 27,250 |
| Real reference trace cases | 97 |
| Completed under reference model | 26 |
| Stopped under reference model | 71 |
| Reference evaluated atoms | 4,638 |
| Reference calls | 628 |
| Traced command identities verified in authored chains | 827 |

The 71 stopped traces are intentional parity targets for the bounded evaluator, not failed tests of C#. Many request native-only callbacks (ButtonSelect, ContextGetButton/List, ChangePage, GetTextResource, SetDataListItem, etc.) or require missing context. The Python audit verifies counts, ownership, branch bounds, trace membership and transaction invariants; it does not independently execute the VM. Full C# execution remains pending.

Successful reference traces produced 116 visibility writes, 13 text writes, 27 channel-write groups, 12 named variable changes and 4 button-state effects. No successful sprite rebind occurred in the selected traces. The historical action-trace regression passed 9/9 cases. Static source and binary hash checks passed 11/11; XAML source contract passed for 73 controls and 62 handlers. Static source checks are not a build.

## ChapterSelect investigation

The reference interpreter evaluated the Main Menu `start` action with `{ "variables": { "enableDevMenu": 0 } }` for stock FrontEnd and the already generated ChapterSelect clone. Stock: 42 calls; clone: 43 calls. The resulting explicit visibility writes are identical (challenge_new true, story_new true, Text.dev_menu false). No explicit visibility or text effect targets any of the six cloned hierarchy objects. This narrows the diagnosis but does not prove that the label remains visible: native activation, reset, selection events, resource lifetimes, or callbacks outside the bounded interpreter are not modeled. No modification to either user test FCHUNK was made.

## Build and test

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build-ManagedOnly.ps1
.\build\app-managed\DSF.MenusMaster.Editor.exe
```

Open the original authenticated package; select a page; choose **Trace action**. Search for `start`, `pageIn`, `recordButton`, or a button command event. Set explicit JSON fixture if needed (e.g. `{"variables":{"enableDevMenu":0}}` or `{"index":2}`). Run, inspect the trace, and optionally preview completed effects. The **Retail host fixture** button is limited to the exact original FrontEnd Main Menu.

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-action-only
```

This test needs the six original packages but does not launch Node.js or initialize GPU. The ChapterSelect output is reconstructed via the packaged managed journal fixture. `Build-ManagedOnly.ps1 -Resources ...` also runs this suite along with earlier managed suites. Do not treat authored test counts as executed C# results. The legacy `Build.ps1` remains available.

## Outstanding work

Native host context, dynamic browser data/texture fixtures, navigation state machine, multi-action lifecycle sequencing, general callbacks, resource/channel projection, visual resizing/rotation, generalized hierarchy duplication, native renderer/Windows validation and persistent custom label issue are still open. This batch reduces the JavaScript dependency for offline action traces and the exact retail host fixture, not the entire native menu runtime. Keep overall subjective completion at ~94% pending actual managed builds and parity. Full historical renderer suite not rerun.
