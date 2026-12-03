# Managed lifecycle requests checkpoint

This update continues the managed browser checkpoint. The managed-only workspace now offers an opt-in, read-only sequence of authored actions sharing one transactional state, localized text reads, bounded selection/carousel/navigation requests, and conservative numeric channel projection. The original single-action mode retains its prior behavior. Native callbacks are not dispatched; neither a successful trace nor an offline preview establishes native game behavior.

## Build and test on Windows

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build-ManagedOnly.ps1
.\build\app-managed\DSF.MenusMaster.Editor.exe
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-lifecycle-only
```

The focused managed parity command needs the authenticated FrontEnd package and dependency files listed in `evidence/managed-lifecycle-oracle.json` (Fonts, loc, global); original filenames and numbered uploads are recognized. No Node or GPU is required for this parity command. The Windows build and C# parity were not executed here.

## Offline workspace

Open the original FrontEnd package with its dependencies; select the ChapterSelect page in SDF `0x131A020`, page `0x57A738`. Open Trace action, enable the bounded GetTextResource model and the separate lifecycle-request option. Select `start` and run the trace. To inspect its navigation request, queue `start` followed by `goToMissionBrowser` and run. The trace records the resolved target, not a native transition. Preview completed effects is read-only. MissionBrowser is page `0x574E58` in the same SDF. For actions using an animation index, supply an explicit valid fixture (e.g. `{"index":0}`). Each new trace starts from serialized state; up to 32 queued actions share state within that trace. Unsupported operations abort the sequence and discard projectable effects. A successful trace also does not commit binary changes.

`GetTextResource` resolves a uniquely identified text resource, its encoding, and localized ID from the original dependencies; read-after-write uses transactional text. Only terminal standard-command forms are modeled. `ButtonSelect`, `ButtonSetCarouselRange`, `ButtonSetAnimationIndex`, and `ChangePage` validate the supported authored shape and record requests. Actual selection callbacks, animation dispatch, page changes, native return values, and real progression are outside the model. `ButtonGetAnimationIndex` in request mode needs an explicit bounded fixture. Numeric projection supports bounded 2D and 3D channels; conflicts favor authored scene values, and unresolved scene conflicts block new writes. 3D dimension/scale changes are trace-only.

## Evidence

- `managed-lifecycle-oracle.json`: 22 experimental extended JavaScript reference cases, 13 completions and 9 bounded stops. All eight request-enabled cases complete. The test-local extension does not alter the production JavaScript interpreter.
- `managed-lifecycle-independent.json`: 3 dependency hashes, 6,565 localization records, 10 text resource identities, 1,695 traced command occurrences, 11 request identities/bounds, 5 native entry signatures and 4 getter call anchors verified directly against original files. This is a structure/identity audit, not a second VM execution.
- `managed-lifecycle-action-regression.json`: 9 prior reference regressions passed.
- `managed-lifecycle-source.json`: 11 static checks passed, including original experiment file hashes.
- `ManagedLifecycleTests.cs`: authored strict managed trace comparisons, state/atomicity, projection and rejection tests; not executed here.

The FrontEnd ChapterSelect start trace resolves CHAPTER 1–5, sets the stored-fixture mission-completion label to 2, records five alpha writes (three 1.0, two float32 0.4), and requests selection of item4Field. MissionBrowser startup sets CHAPTER 1, completed-mission label 1 and `/5 MissionBrowser_Mission_Amount_Label` (the last is still a literal placeholder), and requests the authored carousel range 0–4. These counts reflect serialized state, not the player's actual save. The other ChapterSelect in SDF `0x1B54020` still stops at SetDataListItem. The original ChapterSelect experimental game packages are unchanged.

The exact PC Driver.exe hash used for static verification is C79987B0548F7130337C3F295C8FE269E120CEDDAD55C1159E6F5CBC6AA26616. Native entries checked: GetTextResource 0xB12BF0, ButtonSelect 0xB1C200, ButtonSetCarouselRange 0xB1EC30, ButtonSetAnimationIndex 0xB1F2F0, ChangePage 0xAFC7F0. Getter calls at 0xB12EA3, 0xB12EBB, 0xB12F14, 0xB12F21 were checked statically. No native execution is implied.

## Remaining

Managed compilation and Windows GPU validation are outstanding; no full historical renderer regression sweep was performed. The managed-only path does not require JavaScript at runtime by design, but the legacy editor and test oracle remain in source. Generalized lifecycle dispatch, live game host data, scene arbitration, generalized hierarchy creation, and native composition remain incomplete. The disappearing-label root cause is not resolved. Retain the prior subjective overall ~94% estimate until actual managed/runtime validation is available.
