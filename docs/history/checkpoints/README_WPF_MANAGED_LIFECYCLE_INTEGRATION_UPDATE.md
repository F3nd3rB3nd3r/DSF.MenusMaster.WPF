# Managed selection requests and MissionBrowser pose checkpoint

This full source archive integrates the previous managed lifecycle and Chapter labels update with the recovered, separate lifecycle-request checkpoint. Both previously authored test corpora are retained, under different filenames. The managed-only runtime remains designed to run without Node.js. The .NET SDK is absent from the development environment; no C# code or native game code was built or executed here. The original game test packages remain unchanged.

## Build and run

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build-ManagedOnly.ps1
.\build\app-managed\DSF.MenusMaster.Editor.exe
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-lifecycle-only
```

The focused test requires the original FrontEnd package, Fonts, loc and global. Numbered original uploads and standard filenames are supported by the test locator. No Node or GPU is required for the focused managed test. The complete historical renderer suite has not been rerun. Use a fresh source directory. Legacy `Build.ps1` remains available.

## Offline workspace

- **Chapter labels**: original exact primary ChapterSelect SDF `0x131A020`, page `0x57A738`; existing 45 explicit windows retained.
- **Trace action**: optionally enable the localized text getter and bounded lifecycle requests. Queue `start`, `goToMissionBrowser` on primary ChapterSelect. The JSON report and export include a typed summary of requested selection, carousel range/index and navigation destinations. Failed traces cannot produce a state summary. No native events are dispatched, and the reported requests are not effective runtime state.
- **Mission pose**: select primary MissionBrowser SDF `0x131A020`, page `0x574E58`, and choose index 0–4. This executes the authored `start` and `showArrows` within one offline context using serialized state, then prepares a forward sample of the authored `missionSelect` scene. The sample formula is the existing browser convention `float32(index * float32(280/19))`; it is not native timing. The `missionCycle` wrapper has reverse flag 1, which is intentionally not simulated by the explicit pose sample. This is a read-only diagnostic, not a fully functioning mission browser. Mission title/art and progress require additional game host data; the existing renderer only applies explicit false visibility as a filter, not force-visible scene activation.

The bounded request mode recognizes `ButtonSelect`, `ButtonSetCarouselRange`, `ButtonSetAnimationIndex`, and `ChangePage`. `ButtonGetAnimationIndex` still requires an explicit fixture, not a fabricated live index. The return value of new standalone calls is not modeled as an expression operand. The typed summary records the last requested selection per list, the last requested range and raw index per carousel, and ordered page requests. It does not claim successful selection, clamping, callback dispatch or cross-page state transfer. Existing supported single-action behavior is retained.

## Native static trace

Authenticated retail Driver.exe SHA-256: `C79987B0548F7130337C3F295C8FE269E120CEDDAD55C1159E6F5CBC6AA26616`. Ten direct call anchors and eight exact instruction-byte anchors were independently verified with PE address mapping.

| Callback / downstream path | Verified anchors |
|---|---|
| ButtonSelect `0xB1C200` | `0xB1CADB -> 0xAEC310`, `0xAEC38B -> 0xAEBEC0` |
| Selection list state | `0xAEBFD6 mov [ecx+0x3E],dx`, `0xAEBFE1 mov [eax+0x5A],cx`; further dispatch `0xAEC039` and `0xAEC121 -> 0xAEF2B0` |
| ButtonSetCarouselRange `0xB1EC30` | `0xB1F20C -> 0xAEEDE0`, event bound writes `0xB1F23F mov [ecx+0x48],edx`, `0xB1F24B mov [eax+0x4C],ecx` |
| ButtonSetAnimationIndex `0xB1F2F0` | `0xB1FA63 -> 0xAEF1C0`, `0xB1FA89 -> 0xAEF1F0`; both forward to `0xAEEE50` |
| Range clamp | `0xAEF0F7` and `0xAEF11D` compare sentinel `-12345`; `0xAEF117` and `0xAEF13D` write bounded index at `+0x28`; `0xAEF18A -> 0xB4FE50` for downstream animation path |

Selection also has native guards and dispatch calls, so the exact effective selection cannot be inferred merely from requested arguments. The actual clock and downstream native animation/selection processing are not ported here.

## Authored data findings

- ChapterSelect: button list `0x426E0` contains seven records; stored index 1; `start` requests `item4Field` at `0x380B0`, zero-based index 4. `goToMissionBrowser` requests page `0x574E58` in the same SDF. No real page navigation is executed.
- MissionBrowser: button `0x35CB4`, list `0x42B00`, animation event `0x623F00`, wrapper `missionCycle` at `0x2EE008`, scene `missionSelect` at `0x5A3C20`; stored animation index 0, carousel steps field 19, lower and upper bound sentinel -12345. Serialized startup requests range 0–4.
- All five explicit fixture indices complete in the experimental reference. Left arrow hidden at 0, right arrow hidden at 4, both visible at 1–3. Each records 67 visibility writes and three text writes. Authored card visibility shows five of eight inspected slots.
- Text outputs: `CHAPTER 1`, `1`, `/5 MissionBrowser_Mission_Amount_Label`. The last is a literal placeholder; it is not a recovered translation. No actual player save or mission image/name selection is inferred.

## Verification

- Re-audited the 59 previous lifecycle cases: 50 reference completions, 9 bounded stops; 4,326 command identities and 230 chapter-label/alpha pairs independently verified.
- Extended request corpus: 26 reference cases, 17 completed, 9 bounded stops; 12 request-enabled cases complete; 2,055 traced command identities and 15 lifecycle requests independently checked. This extends the separate 22-case checkpoint with four new index fixtures.
- Independently checked five mission fixtures and ten call/eight opcode anchors (`managed-lifecycle-integration.json`).
- Actual original worker, plain authored pose without action projection: five cases, 474 camera draw packets, 2,880 submitted vertices. Strict managed comparison is authored, not executed. The combined action+pose path has an authored smoke test, not an independent end-to-end rendering parity result.
- Nine historical reference action regressions pass. Static source contract: 73 XAML controls, 62 handlers; 11 static/reference checks pass, including original experiment SHA-256 hashes. No C# runtime parity or Windows GPU test was run.

## Remaining priorities

Complete dynamic mission/chapter host data acquisition, investigate native selection and scene dispatch after the state write, reproduce reverse timing and native carousel update ordering, then cross-page transitions. Generalized hierarchy creation, native shader composition, and WPF Windows compilation and GPU validation remain outstanding. The disappearing-label root cause is not resolved. Keep prior subjective overall ~94% completion estimate pending managed execution; this is source development, not new measured WPF runtime acceptance.
