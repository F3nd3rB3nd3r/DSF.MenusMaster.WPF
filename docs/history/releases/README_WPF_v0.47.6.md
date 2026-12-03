# v0.47.6 — Automatic native control configuration

Baseline: `DSF_MenusMaster_WPF_v0.47.5.zip` (retail PC SDF 173). This is a source milestone with independent binary reconstruction, not managed or in-game validation. The native renderer ABI is unchanged (`0x0002000C`).

## Objective and result

The normal authoring workflow now expresses intended behavior rather than asking the user to select a binary donor. `Place native control…` in the Logic workspace accepts Button, Page navigation or Back, an unused compatible existing visual, a unique name and a destination only for page navigation. An optional observed native sound preset is available. If multiple compatible existing input lists exist, the author selects the intended list; for a single list or an empty compatible page the factory resolves it automatically. This milestone does not create an object on the canvas from nothing: the visual must already exist. The later integrated visual toolbox can call the same factory after creating a visual in an atomic transaction.

| Intent | Native class | Navigation configuration |
|---|---|---|
| `button` | `CButton` | 196-byte observed record; 14 fresh command events; no arbitrary donor logic |
| `page` | `CbuttonPage` | 212-byte record, unique same-SDF page-name reference and packed length; index generated from array position |
| `back` | `CbuttonBackPage` | 200-byte record, observed scalar 1 at +0xC4, no fabricated destination and no explicit navigation callback inserted |

## Automatic profile resolution and input registration

`Core/NativeControlFactory.cs` centralizes profile discovery, deterministic selection and authenticated compilation. It reuses `PlanNavigationButton`, `PlanFirstNavigation`, `CheckIndependentNavigationList` and `PageRebuild` instead of copying older manual experiments. All profiles use the original native control classes. A same-page donor on the intended list is preferred. For a compatible empty page, the factory selects an observed 176-byte list profile from the same SDF. For a compatible already-populated list, a different native class can be taken from another page/list provided both lists match the strict independent-list profile, category and auxiliary mode. The destination's array and registry are extended; the donor's list and callbacks are not imported.

For an empty page, the most frequent eligible (category, auxiliary mode) pair for the selected visual class and requested control class is chosen; ties are broken by category, mode, page offset and donor offset. For a populated list, the most frequent compatible mode among preferred same-list templates is used. These are deterministic defaults based on observed serialized layouts, not established semantic mappings for all native input categories. Multiple eligible existing lists require a choice rather than silently selecting the wrong list. Unsupported, duplicate, stale and already-bound visuals fail closed.

All newly created controls have fresh private command event records. Corrected page navigation writes `button+0xBC` as the list index (0 for a first button). Ordinary and Back controls retain the corrected behavior of v0.47.5. The advanced inspector's two interactive navigation creation paths now also emit the new operation. Old `navigationButton` and `firstNavigationButton` journal operations deliberately retain their previous bytes, including the previous donor-index copying. Four historical v0.34 reference hashes were independently reproduced before comparing the corrected scalar. Historical journals with invalid stored indices remain replayable but a list containing a mismatch is protected from new factory additions; no automatic legacy migration is claimed.

## Native setup versus optional feedback

The ordinary retail GUI audit covered 1,121 registered controls of these three classes (excluding other button classes and the streamed wrapper). All 106 BackPage records had scalar 1 at +0xC4. The standard command-item audit found explicit `GoBackPage` in three BackPage controls and `ChangePage` in none. The three exceptional controls contain complex command sequences. 103 had no explicit `GoBackPage` in the examined standard command items; eight had no decoded standard-item callback. This is evidence for choosing the native class rather than automatically adding an extra navigation call. It does not prove Back/ESC routing or game execution.

Secondary visual binding at +0x78 was absent in 622/1,121 records. 498 had a sprite reference and one had a text reference. This establishes that a secondary binding is optional in many original layouts; it does not establish that it is always a hit area or give its geometric behavior. The factory uses the known primary-visual profile and does not fabricate a secondary visual or native hit-test rectangle. List category and opaque focus/state scalars are preserved from the observed profile; detailed focus routing and actual input activation remain unverified. 26 records with mode 257 remain outside the bounded 0/1 mode profiles.

The scan also counted 588 `CbuttonParamAnimList` records across the three classes, including 586 with the common 3/4-reference layout. Independent scene creation, arbitrary animation binding and detailed selection/deselection event semantics are still outstanding. They belong with the animation authoring milestone, not a series of per-button workaround patches.

### Sound preset

When explicitly enabled, `sound:true` selects a strict single-item native event-2 `PlaySoundEvent(1, string)` template from the requested class in the same SDF. For Back the observed name must be `Menu_back` (case-insensitive comparison while preserving exact serialized spelling); for ordinary/page controls it must be `Menu_select`. The audit found these names on original controls, but the serialized event ID is not a proven physical input mapping. The preset reconstructs private command/header/expression/atom storage using the existing compiler. No GoBackPage, ChangePage, DoAction or object-targeted callback is imported. If no verified preset exists, it is disabled; a requested unavailable preset fails atomically. Plain controls have no implicit callbacks. The three independent preset references use Main Menu/page, ordinary and Back controls. Native animation feedback is not automatically cloned from unrelated objects.

## Journal API

The new versioned operation is `nativeControlV476`. Address-based example (integers below are placeholders):

```json
{"nativeControlV476":{"sdf":0,"page":0,"kind":"back","visual":0,"visualName":"Text.Back","name":"CustomBack","destination":-1,"list":-1,"sound":false}}
```

`destination:-1` is required for ordinary and Back controls. A page control must have a unique same-SDF destination. `list:-1` requests automatic resolution, otherwise the specified list must be eligible. `sound` is optional and defaults to false. Named atomic form omits binary donors and uses names:

```json
{"sequence":[{"named":{"block":0,"page":"CustomPage","op":"nativeControlV476","kind":"back","visual":"Text.Back","name":"CustomBack","sound":true}}]}
```

A named page control adds `"destination":"TargetPage"`; a named operation does not choose among ambiguous existing input lists. Address-based UI can select the intended list. The operation remains atomic, including the optional sound compilation. Historical operations retain their original semantics.

## Independent verification

- 12 new plain-control reference outputs: same-list ordinary, navigation, Back, empty-list ordinary, navigation and Back, with and without auxiliary mode (across FrontEnd, FilmDirector and Online).
- Two dependent mixed-control workflows (ordinary → Back, page navigation → ordinary) on previously empty pages; the second control is registered on the existing list using a matching foreign layout. Both indices and independent event storage were reparsed.
- Three native sound reference outputs, one per class; only one observed sound call is seeded.
- Four legacy navigation output hashes reproduced exactly by independent reconstruction, and four new corrected hashes generated with the proper stored index.
- Source tests added for deterministic resolution, named replay, rejection/rollback, exact reference hashes, mixed atomic operations and compatibility.
- All 13 original resources checked against the previous recorded digests. Source archive file inventory and CRC are checked separately.

The independent verification scripts are shipped separately and use Python only for research. The editor remains C#/WPF and the existing C++ renderer; no Python, JavaScript or HTML runtime dependency has been introduced. The independent oracles reconstruct the bytes directly and do not execute the C# implementation. No .NET SDK, Windows WPF runtime or game is available in this environment. No claim is made that the 105 registered managed acceptance groups passed.

Windows focused acceptance:

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --native-control-only
```

Full validation:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -Resources 'E:\DSF Resources'
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

## Remaining work

Do not treat prior manually modified GUI runtime symptoms as engine defects. Correct automatic registration is now the primary path, but native mouse/controller hit testing, focus, back-stack and ESC behavior must still be verified in the retail game. Creation uses compatible existing visuals, not drag-and-drop visual generation. Unsupported native layouts (including slider/text input, mode 257, secondary bindings as new authoring targets, and streamed `menusmaster.sp` structural writes) remain protected. The next development direction is v0.47.7 slider and text-input creation, followed by integrated visual presets/toolbox and independent animation authoring, not additional custom Back-button workarounds. The reserved managed/Windows/in-game validation milestones are still outstanding.
