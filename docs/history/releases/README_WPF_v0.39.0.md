# DSF MenusMaster WPF v0.39.0 — Independent page input and navigation

Baseline v0.38.0; native ABI unchanged (`0x0002000C`). All historical source files and evidence retained. This is a source implementation with independent offline binary reconstruction, not a compiled or in-game validated release.

## Implementation

`firstNavigationButton` creates a first registered navigation button on a page with the supported empty input-zone profile, from a different page's verified same-SDF `CbuttonPage` donor. It allocates a new 176-byte list, private name and 16-byte state, button record, empty string storage, 14 fresh command events, one-entry button/list arrays, and the optional 328-byte auxiliary registration with its own array. The list shares only the established menu-state reference and points into its own page's zone category. The category (0 or 1 in the sampled donors), button mode and exact scalar profiles are preserved, not reinterpreted as input-device semantics. The destination visual must match the donor's class, belong to the destination and not already be bound. The destination page name must be unique in the same SDF. No donor callbacks, hit areas or selection animations are transferred.

The 176-byte list profile has relocation slots at +0x00, +0x0C, +0x1C, +0x48 and +0xA8. The packed count is at +0x58; 117 original single-button lists all had zero high bits. A private 16-byte list state matches `[1,0,0,0]`. The +0x1C pointer targets menu+0x50. A 24-byte input-zone header points to four 20-byte category records; the selected category's count (+4) and array (+8) are initialized. The list's +0xA8 reference points back to the selected category, so the 80-byte allocation has exactly two expected owners after initialization. This interior reference is explicitly checked when content is added later. The numbers are observed serialized extents, not claimed native class sizes.

`seedPageSoundEvent` imports a strictly verified existing uncached literal `PlaySoundEvent(1,string)` from a distinct same-menu page into an empty command event. The new header, expression, item and atom array are independent. Shared callback descriptor and existing sound string references remain shared. This does not support arbitrary logic, page-specific scene or object callbacks, or inferred meanings of event IDs. Prior same-page event behavior remains unchanged.

The destination-copy planner now accepts the supported one-list navigation-only input profile (up to 64 registered navigation buttons) on populated pages, with exact registration and zone ownership validation. No existing button, event or list bytes are rewritten by the copy. Button-bound source objects and unsupported input configurations remain protected. The previous animation timing, resource and structural restrictions still apply.

The WPF inspector has two new tabs: **First button on page** (donor, preflight, compatible visual, destination, unique name) and **Initialize sound from page** (empty event, donor page, compatible command candidates). Both integrate with the existing atomic journal. Newly created lists support the existing same-page **Create page button** operation and can serve as cross-page templates. [v0.39.0-two-navigable-pages.json](../examples/v0.39.0-two-navigable-pages.json) provides the full named atomic sequence.

## Original audit

The independent inventory examined 297 original pages, 1,338 registered buttons and all 47 previously eligible navigation donors. All 47 match the additional list profile: 44 category 1 and 3 category 0; 23 auxiliary and 24 non-auxiliary; 41 text, four mesh, one sprite, one Empty2D. 74 original pages have the exact compatible empty input header and categories (61 populated, 13 empty). The other 223 fail the header/zone/initialization checks. This is an input-profile audit only, not a claim that all 74 accept every donor, have compatible visuals, or pass the cross-page hierarchy-copy planner. The 13 empty input-compatible pages are not the same criterion as the 11 fully supported blank-page donors.

## Independent reference reconstructions

| Workflow | Operations | First buttons | Additional buttons |
|---|---:|---:|---:|
| FrontEnd two generated pages, sound, further copying and original entry retarget | 12 | 2 | 2 |
| FrontEnd generated mesh page (mode 0) | 3 | 1 | 0 |
| SinglePlayer existing page (mode 0) | 2 | 1 | 0 |
| FilmDirector existing sprite page (category 0) | 1 | 1 | 0 |
| Online existing Empty2D visual (category 0) | 1 | 1 | 0 |
| Total | 19 | 6 | 2 |

Three new pages, six hierarchy-copy operations, eight new buttons, 112 fresh event records at creation, one sound initialization and one existing entry retarget were reconstructed and reparsed. Two first buttons use auxiliary mode; four do not. The six first-button payload increases range from 848 to 1,172 bytes. Both zone categories and all four supported visual classes have independent binary references. The initial 14 prefix hashes match the expanded runs. The sprite and Empty2D one-step output hashes also matched in separate runs. Both historical action-append oracle hashes were independently reproduced exactly. The new input-after-registration workflow preserves two existing button records, their list, array and event chains when a fourth text hierarchy is copied, then registers a third button on the first new page. One initialized sound event is preserved by that copy. The final deliberate retarget changes original Main Menu/button5 to V039_First; the first page links to V039_Second and back to Main Menu, and the second page links to the first. The original template records are preserved during first-button creation; the subsequent explicit entry retarget is a separate intended change.

These are independently reconstructed binary results. The C# compiler, named replay, rejection/rollback cases, and WPF UI are not executed here. The exact prefix hashes are supplied so the Windows acceptance suite can compare the actual managed implementation against the independent outputs. The independent scripts were external development tools, not runtime dependencies or included in the repository.

## Build and acceptance

The environment lacks the .NET SDK and Windows/WPF/Direct3D runtime. The new `Tests/FirstNavigationTests.cs` is wired into the 88-group managed suite. It tests prefix hashes, first-button plans and registrations, 14 fresh events per button, donor preservation, sound ownership, copy preservation, duplicate/occupied-event rejection, named atomic replay and rollback. Run on Windows from a fresh extraction:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --structural-first-navigation-only
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1 -Resources 'E:\DSF Resources'
```

Original GUI resources remain separate inputs. No JavaScript, Python, Node.js or browser runtime is required.

## Limitations and next milestone

No claim of native button activation, focus, selection, hit-testing or callback execution is made. Input-device behavior and event ID semantics are not inferred. Unsupported destination input layouts, button-containing subtree transfer, cross-SDF transfer, keyed integer/string animation and multi-scene transfers remain guarded. The first-button profile requires a compatible original or already-generated donor; it is not a general input compiler. Next: v0.40.0 — generalized hierarchy removal and reparenting, followed by unified visual authoring. Structural editing should keep reference ownership and existing registrations explicit; no broad deletion of opaque allocations.
