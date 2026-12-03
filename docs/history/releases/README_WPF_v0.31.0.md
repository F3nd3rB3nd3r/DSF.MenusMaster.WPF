# DSF MenusMaster WPF v0.31.0 — Independent group animation duplication

**Status: implemented source checkpoint; independent binary reference verification completed; managed execution and game validation pending.**

Baseline: `DSF_MenusMaster_WPF_SC2B_Group_Duplication_Update.zip` (v0.30.0), SHA-256 `620886f9a7a9e1b2b3f5ac619404b9993977cfd947d52c7c45b4415bba3e4115`. Original inputs were recovered from the file library; all six SDF 173 packages were audited. SplitScreen SDF 171 remains read-only. This milestone deliberately does not revisit the rendering consolidation or introduce a native ABI change (`0x0002000C`).

## Implementation

`cloneGroup` now accepts a bounded, authenticated flat root `CObjectEmpty2D` with 1–32 `CObjectSprite` leaves when its original object, registration and animation allocation profiles are proven. The operation retains the existing root list, name index, render and saved-state reconstruction and remaps scene membership to the new objects. Every supported constant track is allocated independently: type 5 integer, type 6 float and type 7 fixed 48-byte ASCII string (only observed channel/flag profiles). Every supported keyed float track receives its own animator, holder, holder value, envelope and doubly-linked key list. Shared original holders are explicitly split per cloned track, rather than allowing changes to propagate back into donors or between clones. The existing page-level animator registry and menu-level holder list are extended; the manager count is incremented. The compiler reparses the result and checks original object identities, hierarchy, scene memberships, list order/counts, pointer relocation metadata and scalar preservation.

The WPF eligibility dialog now reports animation track/key counts and shared-source-holder count. Root X/Y in the clone dialog changes the stored matrix and reset value, not authored animation values; copied tracks can override the root's base position during playback. Children retain their local poses. Resource references remain shared. Channel 58 (sprite alpha in the existing renderer) is now supported by the private-curve inspector and key value/frame/TCB/key-structure paths, with authored alpha values restricted to [0,1] for value edits and insertions. The existing no-argument global animation inventory keeps its historical channel set for regression compatibility; an explicit overload includes alpha. Clone operations remain journal-authenticated and separately replayable.

## Original binary evidence

12 SDF 173 blocks, 297 pages, 63,094 scene tracks were examined. 46,575 distinct float animator instances reference 14,090 distinct float holders/envelopes. Each unique float envelope had one incoming relocation reference. Of 14,090 holders, 7,490 had two incoming references, 6,600 had more than two (maximum 437 incoming references). Incoming references include registration links; these are not counts of envelopes or keys. Keyed integer (481 tracks) and string (178 tracks) profiles were observed but not enabled. Constant tracks: 13,270 type 6, 883 type 5, 1,707 type 7.

| Record or field | Observed serialized profile |
|---|---|
| Scene member | 16 bytes; +4 object target, +8 first track, +12 next member |
| Track | 24 bytes; +4 animator, +8 constant value, +12 channel ID, +16 type, +20 next track |
| Constant storage | 4 bytes for types 5/6; 48 bytes for bounded type 7 profile |
| Float animator | 40 bytes; +4 next registry entry, +16 menu, +20 holder |
| Scene +0x18 | Pointer to 12-byte animator registry; +0 holder manager, +4 head, +8 observed zero |
| CMenu +0x4C | Pointer to holder manager; +0 list head, +4 count |
| Holder | 24 bytes; +0 private 4-byte value, +8 next holder, +12 envelope |
| CAnimEnvelopeFloat | 28 bytes; +4 first key, +8 last key, +12 key count |
| CKeyFloat | 44 bytes; +4 next, +8 previous, +12 frame, +20 shape, +24 value; other scalar parameters preserved |

These are bounded serialized allocation profiles, not runtime `sizeof` claims. The complete per-package eligibility and owner distributions are in `evidence/v0.31.0-animation-eligibility.json` and `evidence/v0.31.0-animation-ownership-audit.json`.

## Independent verification

A separate Python reference reconstruction (development-time only) rebuilt six packages from authenticated original input bytes. The affected SDF was reparsed; original payload words outside explicit registration updates were preserved, class/relocation tables and object list/name indexes verified, scene/list memberships and copied animation scalar/reference values checked. A one-word mutation of cloned animation data was independently reconstructed for each of the five non-static cases, preserving the original donor word and all other bytes. These reference hashes are expected results for the managed acceptance suite, not a claim that C# produced the results.

| Package / page / group | Objects | Constants | Float tracks | Keys | Shared source holders split |
|---|---:|---:|---:|---:|---:|
| FrontEnd / eManualDetails / Screenshots | 12 | 0 | 0 | 0 | 0 |
| FilmDirector / FootageEditor / Null_selected | 2 | 1 | 1 | 2 | 0 |
| FilmDirector / FootageEditor / Null_deselected | 2 | 0 | 1 | 2 | 1 |
| Online / Info / player5_dummy | 3 | 19 | 0 | 0 | 0 |
| Online / Master / null_tutorial_blast | 24 | 18 | 135 | 541 | 30 |
| Online / Online / null_qualifying_star_weapons | 4 | 7 | 22 | 75 | 5 |

The old static reference output hash was reproduced exactly (`c98f002847e21920f0790ffe7a8d5b012711a0dd6824f08ede5846f0e5f5a2d1`). The large Online Master reconstruction adds 107,800 payload bytes and has independent output hash `d85adec81f6dd51e0d349a0fc0ded3dfdb25824531c98819ebd316f1b2c2e81b`. The complete six SHA-256 references, allocation maps, mutation hashes, and registration counts are in `evidence/v0.31.0-animation-duplication-reference.json`.

Preliminary independent eligibility scan: 53 bounded flat-group candidates; 31 pass geometry/registration checks, 24 pass the animation profile (23 animated and 1 static). Rejections: 13 list profile, 4 activation, 3 render membership, 2 missing scenes, 7 envelope profile. These are candidate counts for this scanner, not a comparison with the earlier broader 111-group preliminary filter. Only the six named cases have been independently rebuilt, and managed runtime acceptance is pending.

## Build and acceptance

Extract the complete archive to a clean directory. Build from Windows with .NET 10 SDK, Windows Desktop Runtime, Visual Studio C++ desktop workload, Windows SDK, CMake and PowerShell:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

Run the focused managed acceptance group from the repository root:

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --structural-animation-duplication-only
```

The focused test covers six expected binary SHA-256 hashes, copied ownership, deterministic replay, unauthenticated rejection, exact clone-only mutation bytes, two alpha-edit journal references, invalid alpha rejection and second-generation animated clone replay. Run all 80 acceptance groups with:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1 -Resources 'E:\DSF Resources'
```

The current Linux environment lacks .NET, WPF, Direct3D and retail PC game execution. Consequently no managed build, acceptance execution, Windows/GPU rendering or in-game validation is claimed. Source archive comparison and static dependency scan succeeded; all baseline files are retained. Historical evidence and docs remain unchanged except the main current-version README.

## Scope and next work

Do not treat this as unrestricted structural authoring or a validated game release. Keyed integer/string animation, nonconforming envelopes/track layouts, arbitrary authored logic, nested groups, standalone animated sprite duplication, cross-page transfer and new page creation remain unsupported. The profile keeps existing 1 MiB append budget, 256 tracks per scene membership, 2–128 strictly ordered keys per float envelope, and existing group registration guards. Animation allocation copying covers supported float channel IDs, whereas general key authoring remains limited to existing transform channels and sprite alpha. Constant channel editing is not introduced by this milestone; the raw independent mutation is an isolation proof only. No ASI is introduced; stock game execution remains unverified.

Next: v0.32.0 nested subtree duplication using a recursive structural plan, explicit depth/size guard, private allocation remapping and complete parent/sibling/scene/render/save registrations. Extend coverage of the rejected animation envelopes and individual animated sprites only where required by verified layouts. Retain the independent reference corpus and first establish managed execution of v0.31.0 on Windows.
