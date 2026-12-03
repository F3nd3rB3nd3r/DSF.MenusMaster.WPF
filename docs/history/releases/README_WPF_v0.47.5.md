# v0.47.5 — Ordinary and back-page control authoring

## Scope and evidence

Retail PC SDF 173 in ordinary CHNK packages, based on the exact v0.47.4 archive (`6b73fb074a2380a4e3349d323934ca3fc2d14ab9de21644b0f4a6ca4f35baa9b`). All 13 original resources were re-authenticated. No changes to the native renderer or ABI. The managed sources and acceptance groups have not been compiled or executed here (no .NET SDK, Windows or Direct3D runtime). Python research tools are separately downloadable and are not editor runtime dependencies.

## New functionality

- `generalControl` creates an independent `CButton` or `CbuttonBackPage` in a compatible registered same-page list, bound to an unused same-class visual.
- `firstGeneralControl` initializes a supported empty input zone with a private 176-byte list, name, private state, button array, zone-list array and optional auxiliary registry.
- Both reconstruct all 14 empty command event records (IDs 0–13) with private ownership; no donor callbacks, colour events, animation events, or second visual binding are inherited. Existing `typedButtonEvent` can then initialize a callback, including `DoAction` targeting a newly authored action.
- Named atomic operation resolution and WPF Logic workspace integration. The **Create ordinary / back button…** dialog offers same-page donors for populated input lists, or compatible same-SDF donor pages for empty input zones. All edits go through the existing authenticated journal.
- BackPage uses the observed 200-byte shape with its tail scalar at +0xC4 equal to 1; runtime back-stack behavior is not established by this reconstruction.
- The 196-byte ordinary button and 200-byte back button share the base layout. The existing navigation profile is still 212 bytes; its original compiler path remains unchanged in output for historical replay.

## Original resource audit

Five ordinary GUI packages contain 11 SDF 173 blocks with 1,252 registered controls. The streamed menusmaster wrapper is excluded from this authoring audit, as is SDF 171. The figures below therefore differ from the full historical 1,338-button inventory.

| Class | Original examined | Strict existing-list donors with visual candidates |
|---|---:|---:|
| CButton | 870 | 121 |
| CbuttonBackPage | 106 | 23 |
| CbuttonPage | 145 | Prior compiler, not expanded here |
| CbuttonSlider | 123 | Protected |
| CbuttonTxtInput | 8 | Protected |

69 empty destination input-zone profiles were found in these ordinary blocks. 116 CButton and 22 BackPage donor instances additionally match the strict independent input-list profile and have at least one same-SDF destination visual. These are counts of donor instances, not counts of pages or universally editable controls. Some empty pages have no visual of the relevant class.

### Stored index discovery

Every examined ordinary CButton (870/870), CbuttonPage (145/145), CbuttonBackPage (106/106) and CbuttonTxtInput (8/8) has its `+0xBC` word equal to its position in the registered array. Slider indices are more complicated (84/123 match), so the new compiler requires that all current list members match the ordinary index profile. It writes the newly appended array index (or zero for a first button), rather than copying the donor's stored index. It checks the value after reparse. Unknown scalar values outside this observed field are preserved. No nearby anomalous relocation into the first 64 KiB of payload growth was found across the 11 ordinary blocks.

Historical `navigationButton` and `firstNavigationButton` operations copy the donor's stored index, which may be different from its new list position. **This is a newly discovered correctness risk, not a confirmed native failure.** Historical byte-exact replay is intentionally not changed. A versioned corrected navigation operation and migration/test plan should follow, before claiming reliable runtime focus or selection.

## Independently reconstructed references

- 14 same-page registrations and 14 first-control registrations, spanning FilmDirector, FrontEnd, Online, Permanent and SinglePlayer.
- Four repeat-registration workflows covering both classes, with and without auxiliary registration. The second control uses the generated first control as a donor; both sets of 14 command events remain independent.
- One three-step FrontEnd workflow: recreate the historically verified `V471_Manual` action on `360StartScreen`, register `V475_Invoke` against `Text.LegalLine1`, and seed its event 7 with `DoAction(1, "V471_Manual")`. Both historical action and shell hashes match; two new dependent outputs are independently reconstructed. Event IDs are serialized IDs, not confirmed activation/input mappings.
- Reparsed relocation and class tables, original unchanged words, list order and ownership, command IDs, event owner chains, unused visuals, auxiliary array replacement, and stored index are verified in the independent scripts. No managed or native execution implied.

Evidence files in `evidence/`: `v0.47.5-control-audit.json`, `v0.47.5-control-index-audit.json`, `v0.47.5-first-control-audit.json`, `v0.47.5-control-reference.json`, `v0.47.5-first-control-reference.json`, `v0.47.5-repeat-control-reference.json`, `v0.47.5-control-workflow.json` and `v0.47.5-verification.json`.

## Managed acceptance

Two new registered groups: **Ordinary and back-page control registration** and **Dependent and generated page controls**. Historical 101 groups retained; total 103. New tests include stale-revision/unauthenticated requests, invalid/reused visuals, duplicate names, rollback, output hashes, event storage, list index, direct navigation preservation, named resolution when names are unique, and replay. `Tests/fixtures/v0.47.5-generated-controls.json` is an additional unexecuted managed integration fixture: blank page, two copied text visuals, two ordinary controls, named local action, and a typed event binding. It has no claimed independent reconstruction hash.

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --general-control-only
```

Full validation: `powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -Resources 'E:\DSF Resources'`.

## Limitations and next milestone

No arbitrary creation of input lists in occupied zones, cross-SDF control transfer, secondary visual bindings, independent hit-area geometry, keyboard/controller focus behavior, sliders or text input. Copy visuals before installing controls on a generated page; the cross-page copy destination compiler still requires empty input or its original navigation-only list profile. A compatible source donor is required; unknown fields, event dispatch, back-stack semantics and actual hit testing remain unverified. Existing controls and objects are not modified except necessary registration array/count pointers. `menusmaster.sp` and SDF 171 remain protected. The next milestone should correct newly authored navigation indices via versioned operations, audit focus/hit areas and add visual feedback event authoring before independent scene/channel creation.
