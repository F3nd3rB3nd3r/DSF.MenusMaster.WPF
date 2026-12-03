# v0.47.3 — Independent named integer variables and stateful actions

Baseline: v0.47.2 (SHA-256 `e4ad031b547eb1a02cdd8e272f26ea83b7ba89825a1d9038b15623c92db5c0ab`). PC retail SDF 173. Native renderer ABI `0x0002000C` and native source unchanged. No JavaScript, HTML or Python runtime dependency.

## Binary findings

Across the 12 original SDF 173 blocks, the menu-wide named-variable table contains 4,165 entries (3,972 integers, 137 strings, 56 floats, counted per SDF occurrence). A CMenu stores the count at +0x64, value array pointer at +0x68 and metadata array pointer at +0x6C. Value slots are 4 bytes; metadata records are 20 bytes, with name pointer +0, packed name length +4, observed scalar 1 at +8, type +12 and observed scalar/capacity +16. Type 0 is integer, type 1 string, type 2 float, following the existing managed catalog. The original scan found 1,526 local Std commands with the supported private three-atom named integer assignment layout (type 2 reference, type 1 signed literal, type 0 operator 18). The existing managed interpreter maps 18 to assignment, 13 to inequality and 14 to equality; game execution is still unverified.

Expansion allocates two new arrays, copies original rows in order and appends the new integer/value metadata/name. It reconstructs outgoing name and string-value relocations and retargets every inbound serialized reference into the old value array to the corresponding new value address (including non-expression references and the menu header). The old arrays are retired without compaction. Before rebuild, every live relocation/class entry is checked against the retired spans. After rebuild, all original entries and the new entry are reparsed; original references are checked against the exact offset mapping and original page/object inventories are preserved. References are resolved by exact variable name, not a caller-supplied pointer.

## New editor and journal operations

- `createMenuInteger`: create a menu-wide named signed 32-bit integer, including an explicit initial value. Reject duplicate names (case-insensitive).
- `appendIntegerAssignment`: append a private uncached assignment to a supported literal-true Manual action with a private linear command list. Existing commands retained. No assignment to string/float variables.
- `setNamedIntegerCondition`: replace the action's literal-true atom array with a named integer comparison (13/14). No same-page condition donor required.
- `branchNamedInteger`: wrap a private linear command list in terminal If/Goto control flow using the named integer. Choose the number of true-path commands; the remainder is false. Both nonempty; an observed terminal If/Goto layout may be borrowed from another page in the same SDF. No same-page variable or comparison donor required.

All four operations are wired into the authenticated numeric and named atomic journal paths and the WPF Logic pane. The dialog offers named integer choices and explicit signed values. Append all desired callbacks/assignments before gating or branching a linear Manual action. Existing v0.47.2 donor-based operations remain available and their default branch eligibility is unchanged. Generated variable references are relocated correctly when a second variable is registered. Structural edits in the same atomic journal use revision-relative names or resolved addresses; prefer named block/page operations when earlier edits can shift later SDF offsets.

## Independent verification (not managed execution)

- 12 SDF 173 blocks audited; 11 match the strict table ownership profile, 10 match both table and ordinary CHNK reconstruction profiles.
- 10 standalone registration reconstructions across FilmDirector, FrontEnd, Online, Permanent and SinglePlayer, with 14,120 retargeted original value-array relocation slots in aggregate (including menu array pointers; repeated SDF content counted per occurrence).
- 5 dependent workflows across the five packages: register an integer, append assignment, set condition, register a second integer. All original table entries and both generated variable references survive the second expansion (9,434 retargeted slots in the second expansions in aggregate).
- 4 named terminal branch reference outputs across FilmDirector, FrontEnd, Online and SinglePlayer, with 8 independently traced branch outcomes. ChapterSelect exercises a cross-page same-SDF branch donor.
- 1 complete generated local action workflow: exact historical FilmDirector v0.47.1 shell and action hashes reproduced, then new variable registration, assignment and condition. The expected behavior is a one-shot action that plays a sound and sets its state from 0 to 1; a second invocation with state 1 should be gated. The independent evidence verifies serialization, not game behavior. The registered managed test also requests interpreter first/second-invocation checks; not run here.
- 32 unique new binary output hashes (standalone registrations, workflow intermediate/final outputs, branch outputs and generated-action extension; excludes the reproduced historical output). No original assets or generated FCHUNKs are bundled in the source ZIP. Separate offline scripts reproduce evidence from the original authenticated resources.

## Remaining limitations / protected cases

Main FrontEnd SDF `20029472` (`0x131A020`) has one unexplained interior metadata pointer: payload slot `593140` (`0x90CF4`) targets `6386558` (`0x61737E`), 6906 bytes into the table, at byte +6 of record 345. Adjacent bytes resemble a channel-related allocation but the actual owner/semantics have not been established. The compiler deliberately rejects this table rather than guessing how to retarget that alias. FrontEnd SDF `28655648` (ChapterSelect) passes. The streamed `menusmaster(6).sp` table matches the ownership profile but its PCKG/SPOI/SSIC outer wrapper is not supported by the ordinary CHNK rebuilder. These two blocks are not supported for the new authoring operations. SDF 171 is excluded. No new local/page-specific variable table, string/float authoring, variable deletion, nested branches, assignment-only action seeding, nonlinear command insertion, indirect recursion protection, general expression construction, or runtime validation is claimed. New stateful actions are independently demonstrated on existing pages, not on newly generated blank pages.

## Windows acceptance

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --named-variable-only
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -Resources 'E:\DSF Resources'
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

99 managed acceptance groups registered; none executed in this environment (no .NET SDK, Windows runtime or Direct3D). The five new reference JSON files under `evidence` distinguish independent reconstruction from managed compilation/runtime. Historical journals and source are preserved; their managed replay remains to be run. Extract the archive into a new directory, not over an older tree.

## Next

Resolve the main FrontEnd metadata alias and validate variable registration on the Main Menu SDF before broadening variable types or input authoring. Also address indirect DoAction recursion and consider the independent scene/channel creation milestone after the logic scope is bounded. The reserved managed and runtime validation milestones remain outstanding.
