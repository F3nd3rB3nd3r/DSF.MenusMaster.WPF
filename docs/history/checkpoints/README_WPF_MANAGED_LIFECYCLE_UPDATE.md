# Managed lifecycle and chapter population update

Continuation of the Managed Browser Update, for retail PC Menus Master AD packages. The independent workspace remains Node-free by design. This checkpoint does not replace the legacy editor or claim managed runtime parity.

## New managed functionality

- `ManagedActionInterpreter.RunSequence`: up to 32 ordered actions or command events on one page, a common explicit fixture, persistent named/unnamed variable values, visibility, text, channel and resource writes across entries, and shared execution budgets. Failed sequences expose traces and the number of completed entries, but no projected effects; successful sequences remain read-only. Independent runs start from serialized values. The previous single-action API remains available, with the text getter disabled by default.
- `ManagedActionTextResources`: bounded raw ANSI/UTF-16 CResText decoding and localization via the existing managed dependency set. Explicit opt-in `GetTextResource` supports standalone terminal calls with a writable string variable destination; missing/ambiguous resources stop the trace. Earlier text writes in the same sequence are visible to the getter. Native return-value semantics are not modeled for use in expressions.
- `ManagedActionProjection`: optional bounded numeric channel writes for supported object classes (2D position, pivot/anchor, rotation, scale and color; a subset of 3D position, rotation and color). Finite float32 values only. Conflicting authored samples retain priority; unverified channels remain trace-only. This is a conservative preview policy, not proof of game update order. Applied counts describe candidate channel writes, not GPU pixels.
- `ManagedActionWindow`: queue actions/events, clear queue, explicit text-getter opt-in, export trace JSON, preview only completed sequences. All actions in the UI share a single fixture. No native calls or package writes occur.
- `ManagedChapterLabels` and `ManagedChapterWindow`: bounded five-slot ChapterSelect population tool. Open the authenticated original FrontEnd package, select the exact AD page `[0x131A020:0x57A738]`, discover/load original Fonts, loc and global assets, and choose **Chapter labels**. First displayed chapter is 1–5, unlocked count 1–9, chapterSelected remains the serialized value 1. This is explicit offline data, not saved progression. It executes the authored `populateItems` action and projects localized text, visibility and supported alpha values into a stored-pose preview. It does not initialize native input, navigate or open missions.

## Native static evidence

Authenticated retail Driver.exe SHA-256 `c79987b0548f7130337c3f295c8fe269e120ceddad55c1159e6f5cbc6aa26616`. `GetTextResource` implementation at VA `0xB12BF0`; registration strings `GetTextResource`, `MmDk::String_variable`, `pTextDest`, `Asset_Resource`, `pResourceCache` at `0xE8A730`, `0xE8A740`, `0xE8A758`, `0xE8A764`, `0xE8A774`. Verified direct call anchors `0xB12D43 -> 0xAF59E0`, `0xB12DC1 -> 0xAF5970`, `0xB12EA3 -> 0xAE2EC0`, `0xB12F14 -> 0xB44250`, `0xB12F8B -> 0xB44250`; return instructions at `0xB1306E`. The output-string argument and copy path support the bounded offline model. Native missing-resource, localization and return semantics still require runtime confirmation. Driver.exe is not bundled.

## ChapterSelect and MissionBrowser

Primary ChapterSelect SDF `0x131A020`, page `0x57A738`. Authored local `populateItems` at decimal 8412 (`0x20DC`); currentChapterState, chaptersUnlocked and chapterSelected value slots at decimal 6400324, 6400536 and 6400320. The independent audit reads the default serialized values 1, 3 and 1. Nine title resources resolve IDs 220343–220351, CHAPTER 1–8 and EPILOGUE. Default five labels: CHAPTER 2, CHAPTER 3, CHAPTER 4, CHAPTER 5, CHAPTER 6. Their alpha is 1, 1, 0.4f, 0.4f, 0.4f. The new tool supports all 45 explicit first-chapter/unlocked combinations.

The full `start` trace formerly stopped at `GetTextResource`. With the experimental model it now stops at `ButtonSelect` (command `0x196D54`, arguments `[1,0,1,"Button list","item4Field"]`) after 112 visited commands instead of 86. MissionBrowser start progresses from 5 to 7 commands, reaching `ButtonSetCarouselRange` (`0x194FD4`, arguments `[1,0,0,"blist","button",0,4]`). A distinct secondary ChapterSelect has different structures and hits unsupported `SetDataListItem`; it is excluded from the label tool. These are diagnostic stop boundaries, not in-game root causes. Full menu lifecycle, native callbacks and actual mission launch remain outstanding.

## Executed verification

- Test-only extended JS oracle: 59 sequences, 50 completed and 9 stopped. Repeated run byte-identical. Includes 45 explicit chapter window/unlock combinations and the default populate action, stock startup stops and repeated Main Menu start. This is a new bounded reference extension, not unchanged production JS behavior. Original reference sources are preserved.
- Independent Python binary audit: 5 authenticated file hashes (FrontEnd, three dependencies, Driver.exe), 6,565 localization records, 10 resource values (9 localization IDs), 4,326 traced command identities, 249 getter command occurrences, 46 chapter windows and 230 label/alpha pairs; five native strings, five call anchors and one return anchor. The audit is not a second complete VM implementation.
- Nine historical JS action regressions pass. Eleven source and reference binary checks pass. XAML source contract: 73 controls, 62 handlers. Existing ChapterSelect clone and control hashes unchanged.
- Managed C# parity cases authored for all 59 sequences, selected label tool profiles and synthetic state, rollback, getter and projection cases. Not compiled or executed here. No Windows UI or GPU output checked, no native callbacks run, no full historical renderer rerun. No claim that disappearing custom button is fixed.

## Build and tests on Windows

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build-ManagedOnly.ps1
.\build\app-managed\DSF.MenusMaster.Editor.exe
```

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-lifecycle-only
```

The focused C# suite needs the original GUI_FrontEnd, Fonts, loc and global packages. It recognizes the observed numbered filenames and their canonical equivalents. It does not need Node, Driver.exe or the GPU. The optional `-Resources` managed-only build now includes both lifecycle and browser suites; all assets for the full suite, including gui.sp and the previous SFX files, must be present. Python/JS verification scripts and their evidence are retained for offline reference only. The previous ChapterSelect test FCHUNKs are not changed.

Overall WPF estimate remains ~94% (subjective, not measured). Next: verify native ButtonSelect and ButtonSetCarouselRange, persistent data lists and page/scene navigation, then full authored lifecycle; improve native shader/framebuffer composition and general structural/visual authoring. Prioritize actual managed parity before treating any source port as production-ready.
