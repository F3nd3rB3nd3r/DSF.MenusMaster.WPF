# v0.34.0 — Registered navigation buttons and independent event commands

## Scope

Retail PC SDF 173 only. Builds on v0.33.0 (mixed-class subtree duplication and resource forks). No native ABI change (0x0002000C), no ASI, no JavaScript/Node/Python runtime dependency. This update adds a bounded generalized navigation-button compiler, not a fully general button, hit-area or action assembler. Source implementation and managed acceptance cases are present but **not compiled or executed** in the available environment.

## New functionality

- `Core/RegisteredNavigationCompiler.cs`: `InspectNavigationButton`, `CompileNavigationButton`, `ReadEmptyButtonEvents`. Register a new `CbuttonPage` against an existing, unbound, same-page visual matching an eligible donor's class. Supported visual classes are CObjectText, CObjectSprite, CObjectMesh2D and CObjectEmpty2D. Destination must be unique in the same SDF. Preserves the donor and visual object data. Appends to the donor list, with independent strings, 14 fresh command-event records and (where required) a new auxiliary record.
- `Core/ActionAppendCompiler.cs`: `CompileEmptyButtonEvent` independently initializes an eligible empty command event with a bounded same-page literal donor callback, preserving the existing append path. Allowed calls: PlaySoundEvent, SceneStart, SceneStop, SetObjectVisible, subject to existing ownership/target guards. Scene/object targets are not automatically redirected to clones. Shared authored string/function references remain shared; mutable expression, atoms, item, command header and supported caches are independent.
- `Core/ProjectJournalCompiler.cs`: authenticated standalone `navigationButton` and `seedButtonEvent` steps. Existing `actionInsert` can append after initialization. Old Settings-specific `buttonProof` remains separate. Current journal accepts sequential steps, not multiple structural operations in one step.
- `Editor/ManagedInspectorWindow.cs`: Create page button and Initialize button event tabs. Open the page inspector, select an eligible donor and unbound visual, enter unique name and destination, compile/stage. Reopen inspector on compiled revision to initialize an empty event and then use Append command. The toolbar's old Create button is relabeled Settings button proof to distinguish the workflows.

## Independently audited original structures

Six SDF 173 packages / 12 blocks, original registered button inventory: 951 CButton, 146 CbuttonPage, 123 CbuttonSlider, 110 CbuttonBackPage, 8 CbuttonTxtInput = 1,338. Earlier preliminary count of 145 navigation buttons is superseded by 146.

47/146 navigation donors pass the bounded profile and have at least one potential unbound visual in the independent scan. The remaining 99 fail the first applicable guard: 52 button layout, 22 list shape, 14 visual, 8 input mode, 3 private +0x74 profile. This is donor eligibility, not 47 runtime-tested buttons. A passing donor is not a guarantee of visual usability.

| Offset / structure | Verified bounded serialized profile |
|---|---|
| CbuttonPage | 212-byte serialized extent, not native runtime sizeof |
| +0x04/+0x08 | name pointer and packed length/flags (high 16 bits include NUL) |
| +0x0C | bound visual pointer |
| +0x10 | event chain |
| +0x70 | supported input mode 0/1 |
| +0x74 | verified private 4-byte zero storage |
| +0xC0 | owning button list |
| +0xC4/+0xC8 | destination string pointer and packed length/flags |
| list +0x48 / +0x58 | array pointer and low-16-bit count, high word preserved |
| page +0x114/+0x118 | auxiliary count and pointer array |
| auxiliary record | 328 bytes, one button reference at +0; eight 0x7FFFFFFF words +0x84 through +0xA0; other words zero |
| CbuttonParamCommand | 24 bytes; kind 9 at +4, event ID +8, owner +0xC, next +0x10, command pointer +0x14 |
| command header | 20-byte bounded profile: first item +0, CMenu reference +0xC, count +0x10 |

Only verified layout profiles are permitted. The compiler deliberately creates the 14 independent command events (IDs 0–13) empty, and does not inherit donor selection animation, color, area or other event records. No assertion is made about native meanings of all IDs. Old button list array relocation slots are retired and a new array registered. Original registered list order is preserved and new button appended.

## Executed independent reference reconstruction

Seven original-package navigation fixtures (`evidence/v0.34.0-navigation-reference.json`):

| Package / page | Destination | Visual class | Count before→after | Auxiliary |
|---|---|---|---|---|
| FrontEnd / Main Menu | ChapterSelect | Text | 8→9 | yes |
| FrontEnd / BonusContent | Main Menu | Mesh2D | 7→8 | no |
| FilmDirector / FootageEditor | FootageEditor_TrimMode | Sprite | 7→8 | no |
| Online / options | volume | Text | 4→5 | no |
| Online / Competitive_Lobby | PC_Settings | Text | 9→10 | yes |
| SinglePlayer / PauseMenu_Options | PauseMenu_Options_Subtitles | Text | 6→7 | no |
| Online / icon_select | profile | Empty2D | 1→2 | no |

Additional navigation references: a second-generation Main Menu button (9→10) using the first new button as donor; a SinglePlayer PauseMenu_Options mixed subtree clone followed by registration of its new text object. The attempted Online Empty2D group clone did not qualify as a button visual, and was not emitted. Total 9 successful navigation reconstructions (126 fresh event records, 135 newly typed button/event records). First-generation outputs added 640–1044 SDF payload bytes per button. The second generation added 1052 bytes.

All nine independent outputs reparse with the expected registered button, destination, class and relocation sets, order, empty events and auxiliary registration. Original donor and event records remain byte-identical; only two original words (button array pointer/count) or four (including auxiliary array pointer/count) change; unaffected outer chunks remain byte-identical. The old retired arrays are left in payload as unreachable bytes, with relocation slots removed.

Three sequential independent command reconstructions on the first new Main Menu button (`evidence/v0.34.0-event-reference.json`): initialize event 2 with PlaySoundEvent (112 added bytes, no caches), initialize event 1 with SceneStop (200 bytes, two independent caches), append PlaySoundEvent to event 2 (92 bytes). Each reparses with copied expression/atoms/cache ownership and unchanged donor storage. Actual callback execution not tested. Both historical action append fixture hashes were independently reproduced exactly (`v0.34.0-action-append-regression.json`); the managed path remains unexecuted.

## Verification and limitations

- Added `Tests/RegisteredNavigationTests.cs`, integrated into full acceptance and `--structural-registered-navigation-only`. Cases compare exact reference SHA-256, verify independent event identities, donor preservation, sequential replay, cloned visual binding, second generation and rejection of duplicate/bound visual, unknown destination, occupied events and unauthenticated input. 83 total acceptance groups. None executed in C# here.
- No dotnet/csc/mcs/mono installed; Windows WPF, D3D9Ex and retail game unavailable. All successful tests above are independent Python binary reconstructions using original input bytes, not C# compiler output. Native ABI unchanged. No game-ready runtime claim.
- Navigation-only buttons do not automatically create a visual, hit area, selection animations or color states; choose an existing unbound visual or first clone an eligible subtree. Existing stock startup/scene logic may hide or otherwise affect the selected visual. No generalized action/branch authoring, no arbitrary native callbacks, no cross-SDF navigation, no button-containing subtree duplication yet.
- Historical `CompileDirectPageLink` only changes the destination pointer; packed string length update was not added to that older path in this milestone, preserving its historical fixtures. New button creation writes both pointer and correct packed length; safe subsequent different-length retargeting is a separate follow-up. Avoid relying on old retarget operation for newly authored buttons until this is addressed.
- Structural operations remain separate journal steps. Multiple structural operations in one transaction (with intermediate identities and atomic validation), broadening supported button profiles and safe retargeting are next priorities. Do not equate raw candidate eligibility with runtime correctness.

## Build and acceptance (Windows)

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --structural-registered-navigation-only
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1 -Resources 'E:\DSF Resources'
```
