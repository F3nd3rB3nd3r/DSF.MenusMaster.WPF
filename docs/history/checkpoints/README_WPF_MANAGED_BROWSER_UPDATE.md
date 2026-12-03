# Managed dynamic browser and artwork checkpoint

## Scope

Continuation of the Managed Action Update. The managed-only WPF workspace now contains a read-only dynamic browser planner for the exact retail PC FrontEnd `ChallengeBrowser` and Garage `ItemBrowser` profiles previously implemented by `Reference/src/menu_dynamic165.js`, `menu_spool152.js`, and `menu_action_catalog.js`. The production/legacy editor remains unchanged. This is not a game progression simulator or save parser. C# and WPF have not been built or executed in the development environment.

## Implementation

- `Core/ManagedBrowser.cs`: independent SPOI/UIDL/SPOL image chain validation, exact name hash, verified identity resolution, explicit vehicle/challenge entries, localization and price formatting, count/index validation, nine-item image window, authenticated profile planning, recursive card visibility, list overrides, bounded `showArrows` interpretation, header/text joins and compatible textureless panel resource selection.
- `Core/BrowserCatalog.json`: embedded static catalog derived from the verified reference source and two exact original menu profiles. 146 vehicle entries, 36 challenge entries, 391 named image entries. This is data, not a JavaScript runtime. Exact source SHA is required for the two browser profiles. The catalog is not a generalized replacement for arbitrary modified menus or a live mission database.
- `Core/RenderGeometry.cs`, `Core/RenderCamera.cs`: project fixture text, hidden objects, compatible panel resources and spooled texture UIDs into the bounded 3D preparation path. Compatible textureless 3D sprite resource assignments from completed ordinary action traces are also projected; other resource assignments and numeric channel writes remain unsupported/trace-only. Browser pose is isolated from other scene/activation options. No package writes or native callbacks.
- `Editor/ManagedBrowserWindow.cs`, `Editor/ManagedWorkspace.cs`, `Editor/ManagedPreview.cs`: **Dynamic browser** dialog, explicit JSON items, selection index and standalone managed preview. Example state is illustrative; it does not represent actual user progress. Current UI is JSON-based, not a full native interactive carousel.
- `Core/DependencyDiscovery.cs`: auto-selects only a unique authenticated retail `gui.sp` (79,419,392 bytes; SHA-256 `aadb62925387307af7e2bc5091d5e583823e553c23d4e71c5dd6bb71936da11f`). Use Add assets if discovery is ambiguous. It also requires matching Fonts, loc and global packages for meaningful text output.

## Supported dynamic profiles

| Package | Page | SDF/page | Authored slots | Eligible panel bindings |
|---|---|---|---:|---:|
| GUI_FrontEnd.fchunk | ChallengeBrowser | 0x131A020 / 0x57A10C | 20 | 148 |
| menusmaster.sp | ItemBrowser | 0x22E020 / 0x1A91A8 | 20 | 132 |

The nine-image window is clamped around an explicitly selected zero-based item index. Missing or locked artwork is hidden unless the verified placeholder can be resolved. One Garage panel format (`Spr3D.browserPanelBG%d_UL`) remains omitted by the original bounded reference profile. Manufacturer labels are projected only for homogeneous manufacturer lists and a unique authored label resource. Unknown challenge prices require explicit input; internal mission names are not asserted to be display names.

## ChapterSelect and MissionBrowser

The exact user-targeted FrontEnd ChapterSelect (0x131A020 / 0x57A738) and MissionBrowser (0x131A020 / 0x574E58) are NOT supported by the legacy dynamic fixture planner. Their stored and authored camera preparation is available from the previous checkpoint. The prior action oracle records both `start` traces stopping at `GetTextResource('', 'ChapterBrowser_Chapter1')`. ChapterSelect's trace reached `populateItems` via nested action execution; there are also unresolved `ChangePage` and `ContextGetButton` cases in the earlier oracle. This is evidence of a shared initialization dependency, not proof of the invisible-label root cause or native page failure. The alternate ChapterSelect in a different SDF block is not the same target. Further work needs verified text getter semantics, native chapter/mission state and page lifecycle transitions; do not infer unlock/save state from unrelated challenge or vehicle catalogs.

## Executed verification

- 12 successful real reference fixture plans (six per browser).
- Independent Python: all 921 spool rows, 829 catalog name hash occurrences, 685 audited catalog-to-spool identity joins; 40 card roots, 40 header joins, 80 title/detail joins, 280 panel joins, two carousel identities; 72 entry joins, 2,929 hidden-object occurrences and 54 dynamic texture bindings across 12 fixtures. Python reused reference action visibility results; it did not independently execute the VM.
- Six end-to-end production JavaScript worker reference cases: 1,682 draw packets and 33,684 vertices; exact dynamic report matched for each. Packet hashes store float32 x/y/z/rhw/u/v plus ARGB, normalizing negative zero. They are parity targets, not C# or GPU output results.
- Nine historical reference action trace regressions passed.
- Eleven static managed-only source/reference checks passed, including unchanged ChapterSelect clone and redirect binary hashes. Existing XAML source contract passed (73 named controls and 62 handlers). Static delimiter checks are not a C# compiler.
- The full historical renderer suite was not rerun. No C# runtime parity or Windows WPF/GPU validation was executed; .NET SDK not available here.

## Build and validate

Extract the full archive into a fresh directory. On Windows, use the .NET 10 SDK, CMake, MSVC and Windows SDK prerequisites described in earlier reports.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build-ManagedOnly.ps1
.\build\app-managed\DSF.MenusMaster.Editor.exe
```

Open the exact retail FrontEnd or Garage `menusmaster.sp`, discover/add matching `gui.sp`, `Fonts.fchunk`, `loc.sp` and `global.fchunk`, select the supported browser, then choose Dynamic browser. This mode is offline and read-only; it does not create edited FCHUNKs.

New Node-free parity commands:

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-browser-metadata-only
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-browser-only
```

The first command compares catalog/spool identities and all 12 plans plus rejection tests; the second adds six strict draw-packet cases. Both require the retail fixtures, including gui.sp. Evidence files are `evidence/managed-browser-oracle.json`, `managed-browser-independent.json`, `managed-browser-packets.json`, `managed-browser-source.json` and `managed-browser-action-regression.json`. Original game files are not included in the archive.

## Remaining JavaScript dependencies and validation

The new managed-only workspace now covers the two existing dynamic browser fixtures in source, as well as previous rendering, authoring and interpreter functionality. Legacy full editor still uses the reference worker. Full menu lifecycle, general native data provider/callback emulation, ChapterSelect/MissionBrowser host fixture, unsupported numeric channel projection, arbitrary resource binding and generalized hierarchy creation remain incomplete. Native framebuffer composition and Windows runtime parity remain major blockers. No completion percentage increase claimed for unexecuted C# code. Original ChapterSelect test FCHUNKs unchanged.
