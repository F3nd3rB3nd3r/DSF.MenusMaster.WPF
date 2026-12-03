# v0.36.0 — Blank-page creation and bounded cross-page copying

## Scope and status

This update adds two managed structural operations to the retail PC SDF 173 editor: `blankPage` and `copyToPage`. The C# implementations, WPF dialogs, journal integration and managed acceptance cases are present. Independent binary reconstruction is successful; managed compilation/execution, Windows GPU and game execution have not been performed. This is the first bounded page-authoring implementation, **not** unrestricted page cloning or object transfer.

## Recovered empty-page graph

The six original supported retail packages contain 297 pages in 12 SDF blocks. Thirteen pages have no registered objects; eleven match a fixed graph of 41 private allocations (1,828–1,952 bytes depending on string lengths). Two `start` pages in FrontEnd and FilmDirector have additional graph content and are rejected. The independent graph descriptor audit matched all 41 role descriptors in the C# source against each of the eleven original donors.

Eligible original donors:

| Package | Page names |
|---|---|
| GUI_FrontEnd | backgroundMain, ForegroundMainOnWhite, PC_DeviceLostPage, PC_Reset |
| GUI_Online | Blank, Competitive_Lobby_Player_List, Free_drive, Pause_Menu_Player_List, PC_DeviceLostPage |
| GUI_Permanent | PC_Reset |
| GUI_SinglePlayer | PC_DeviceLostPage |

Observed serialized roles (payload-relative, not native runtime sizeof):

| Structure | Field | Observed role |
|---|---|---|
| CMenu | +0x1B0 | Page count |
| CMenu | +0x1B4 | Relocated page array |
| Page (316-byte span) | +0x00 / +0x04 | Page name / packed length |
| Page | +0x24 | Input zone |
| Page | +0x30 / +0x34 | Source path / packed length |
| Page | +0xAC | Object container |
| Page | +0xB8 | Shared CMenu reference |
| Page | +0xC4 | Scene-list reference |
| Page | +0x11C | Saved-state list |
| Scene list | +0x00 / +0x04 | Page name / packed length |

The fixed role graph is not arbitrary pointer chasing: every private allocation is checked for its observed boundary, expected relocation slots and exact inbound owners. Shared menu, menu+8 data and envelope-manager references remain shared. All unknown scalar state is preserved from the selected donor; no native callback meaning is inferred. The original background/foreground/cursor names are inherited, so an empty object inventory does not imply a visually blank screen.

Creation allocates the independent graph, changes the two page-name strings and source path (`Pages\\NAME\\NAME.xml`), updates their packed lengths, and reconstructs the menu page array with the appended page. The old array's relocation entries are retired; its bytes remain in the payload. Every original page identity, object identity, and unrelated CHNK body is preserved in the independent verification. The eleven standalone reconstructions add 1,972–2,196 payload bytes apiece, 63 net relocations and no new typed class records. Only the original menu page count and array pointer are modified in the old payload.

## Cross-page copy

Copies one root hierarchy from a different page in the same SDF 173 block into an independently audited empty target. The source remains intact. Supported member classes: `CObjectSprite`, `CObjectMesh2D`, `CObjectEmpty2D`. The operation uses the existing group ownership checks and additionally verifies target graph, resource identity and matching render subgroup keys. Each member receives a new global UID, unique new name, cloned private object/reset/matrix/hierarchy data and remapped page/container/parent references. Registered sprite/mesh resources remain shared. Destination root membership, name index, M/D render memberships, render tails and UID indexes, saved-state list and Main scene memberships are reconstructed. Only channel-free or supported constant Main tracks (float, integer, fixed string) are permitted; keyed animators and other scenes are rejected. No input/button records are transferred.

The preliminary source scan found 583 potential roots across four packages (FrontEnd 171, Online 257, SinglePlayer 117, Permanent 38). Seven are multi-object roots. These are preliminary filtered candidates, not a fully validated eligibility count; each actual operation must pass stricter resource and destination checks. Six full standalone copies were independently reconstructed and reparsed:

| Source page / root | Objects | Constant tracks |
|---|---:|---:|
| MissionPopup / Msh.PopupPanelBGBorderWide | 2 | 19 |
| ChallengePopup / Null_Selected | 2 | 0 |
| PC_Settings_Audio / Spr.Guide_Icon (Online) | 2 | 0 |
| socialMedia_AutomaticUpdates / Msh.yellow_underline_left | 2 | 0 |
| Map / Spr.PauseMap_Feather_right | 1 | 0 |
| Competitive_Lobby / Esc_background | 1 | 0 |

Totals: 10 copied objects (six meshes, two sprites, two Empty2D), 19 constant tracks, nine scene memberships and 20 render memberships. Independent reparse checks source identity, target hierarchy, resource references, indexes, saved-state and scene memberships, private allocation remapping and constant isolation. The 19 copied constant values were individually mutated in separate proof buffers without altering the source value bytes. These are binary checks, not game playback tests.

## Atomic sequence and workspace integration

The sequence compiler now permits an explicit `blankPage` operation to append exactly one page to its selected SDF; all previously registered page identities/order and other block counts are checked. Name-based `copyToPage` can reference the newly created destination. Workspace selection across revisions follows existing identities and treats an undone new page as absent.

The WPF workspace adds **Create blank page** and **Copy root to empty page** actions, available through the existing authenticated commit/queue workflow. Select a donor empty page first; create a unique ASCII name (1–80 letters/digits/underscores). Then select a source page, choose a root and eligible empty same-SDF target, and enter a new root name. Copy content before adding external navigation references, because the strict empty-shell profile rejects external ownership. The existing navigation editor can then retarget a supported button to the new page. [v0.36.0-create-page-copy-navigate.json](../examples/v0.36.0-create-page-copy-navigate.json) is an example of a single atomic sequence.

Two independently rebuilt sequences, five total operations, are included:

1. PC_Reset → create V036_New_Menu → copy the MissionPopup panel hierarchy → retarget Main Menu button5 to V036_New_Menu.
2. PC_Reset → create V036_First → create V036_Second from the newly appended shell.

The final hashes and every intermediate hash are recorded in `evidence/v0.36.0-page-sequence-reference.json`. Managed tests will check replay, draft prefix hashes, duplicate-name rollback, invalid names, unsupported empty donors, same-page copies, populated target rejection and preserved source identities.

## Limitations and next work

- An empty shell is not a full clone of an arbitrary populated menu page. Its existing layer names and opaque data are inherited.
- The destination must be empty and pass the exact ownership and allocation-boundary profile. A previously appended page may no longer pass the profile after a later page-array retirement removes its allocation boundary. The last-created shell is covered by the second-generation fixture.
- One root hierarchy per empty destination; merging additional roots into populated destinations is not supported. No move/delete-source operation, cross-SDF imports, text transfer, keyed scenes, button transfer, new input containers or arbitrary callbacks.
- Existing resource data remain shared. Forking/editing them is subject to the existing resource compiler safeguards.
- Static source inspection and independent reconstruction do not establish C# byte parity; all managed tests must execute on .NET before accepting it. Windows WPF and native in-game validation are outstanding.

Next: v0.37.x generalize target registration merging, then keyed scene transfer and text registration; enable multiple copied roots and explicit destination scene policies before attempting complex page cloning or new button-zone registration. Do not remove ownership checks to broaden eligibility.

## Build and verification

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1

dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --structural-page-creation-only
```

Full acceptance: `powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1 -Resources 'E:\DSF Resources'`. The suite now contains 85 acceptance groups (source wiring only; not executed here). Native ABI remains 0x0002000C. Evidence: `v0.36.0-blank-page-reference.json`, `v0.36.0-cross-page-copy-reference.json`, `v0.36.0-page-sequence-reference.json`, and `v0.36.0-verification.json` in `evidence/`. All original baseline files are retained; no Python, JavaScript, Node.js or HTML runtime dependency added.
