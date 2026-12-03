# v0.49.0 — Integrated visual toolbox

Roadmap **B**, following independent scene/channel creation, native animation bindings and endpoint timing updates in v0.48.2. The goal is to create visuals and native controls together, with the binary setup performed by the editor rather than by the user. No new runtime or external dependencies, and no experimental ADD implementations are merged.

## Implementation

The persistent hierarchy pane now offers **Text, Sprite, Container, Mesh, Button, Page link and Back**. The placement dialog chooses an eligible source style from the same SDF, a unique object name, native root coordinates, and a private literal label for text-based styles. A native page link also takes a destination page; a Back control uses the existing native BackPage profile. Optional control settings are an observed sound preset, input list selection when needed, and a horizontal select/deselect feedback offset. The latter creates two distinct scenes, each with a reciprocal linear two-key position curve from frame 0 to 10, and binds native animation events 0 and 1. No activation-event meaning is invented.

The new `placeVisualV490` operation is a single authenticated journal edit. It chooses the already supported same-page duplication or cross-page copy implementation, copies a static leaf root at its original position, then translates the base matrix, private reset values and private constant position tracks together. Text and sprite metadata are forked before applying a new label. The actual texture or font remains shared; mesh resource authoring remains a separate task. For buttons, the native factory resolves a compatible registration profile and creates fresh command events. Existing objects, registration and input lists are checked. Intermediate bytes are not committed: failure in any substep rejects the placement. Legacy group duplication retains its previous eligibility rules and serialization; leaf duplication is enabled only through the new high-level operation. No new versioning convention is introduced.

### Files
- `Core/VisualToolboxCompiler.cs`: placement model, eligibility, automatic construction and postconditions.
- `Core/GroupDuplicationCompiler.cs`: opt-in static leaf duplication for the toolbox; unchanged historical default.
- `Core/ProjectJournalCompiler.cs`: new journal dispatch.
- `Core/WorkspaceAuthoring.cs`: descriptive draft label.
- `Editor/WorkspaceVisualToolboxDialog.cs`, `Editor/ManagedWorkspaceViewport.cs`, `Editor/ManagedWorkspace.cs`: persistent palette, placement dialog and selection of the created object.
- `Tests/VisualToolboxTests.cs`, `Tests/Program.cs`: six reference cases in one new acceptance group.

## Independent verification

A separate Python reference generator reconstructed a static text style on the original authenticated `GUI_FrontEnd(10).fchunk`, SHA-256 `f122dea701d468424bdb07a44262aed5c2da11f34ed1688b97418853be279d28`. The page is `BonusContent` (SDF 20029472, page 5742228); the style is `Text.BonusContent_Title` (5358176). The new visual `V490_CustomBack` is a private text object at native root position (0.25, 0.375), label `RETURN`. Every reference starts from the same original; variants are not cumulative. The original source visual retains its binding and UID. The reconstructed output was reparsed, and the relocation/class tables and untouched original words were checked at each reconstruction stage. The generated button index is 7 in all control variants.

| Variant | Independent result |
|---|---|
| Standalone text | Reconstructed |
| Native Back | Reconstructed |
| Back + observed Menu_back preset | Reconstructed |
| Ordinary button | Reconstructed |
| Native page link | Reconstructed |
| Page link + two reciprocal selection scenes | Reconstructed |

See `evidence/v0.49.0-visual-toolbox-reference.json` for exact SHA-256s, intermediate output hashes and object/resource/button offsets. The source-level tests assert matching output hashes, resource isolation, preservation of existing objects, button identity, navigation/sound and scene bindings, exact journal replay, stale revision rejection and duplicate placement rollback. These C# tests are registered but **not executed** here. The independent Python generator is optional offline research tooling and is not included in the editor runtime.

## Validation and limitations

- The environment has no .NET SDK, Windows WPF runtime or game. No managed build or acceptance test pass, actual GUI screenshot, rendering or in-game behavior is claimed.
- Only the same-page static text style was independently reconstructed end to end in this version. Sprite, mesh, container, cross-page style placement and empty-page input creation are source implementations composed from existing bounded compilers, not new independent end-to-end proofs.
- Style selection is not arbitrary asset creation. Only static standalone leaf profiles are listed, and some profiles may be rejected by final ownership/registration checks. A compatible style in the same SDF is required. Animation presets also need compatible scene/channel/event profiles. A destination with multiple compatible input lists requires explicit selection.
- This is a persistent palette with a placement dialog and numeric native coordinates, **not yet** direct canvas drop placement. The existing viewport transform tools can move an authored object after placement. Multi-object selection, arbitrary hit areas, new textures/materials and full 3D/resource authoring are not covered by this release.
- The new control's native behavior and animation playback are subject to runtime validation; no PS3Install or eManual workaround has been added. ADD01–86 evidence remains reference material only.

Focused Windows managed acceptance:

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --visual-toolbox-only
```

Full validation is unchanged:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -Resources 'E:\DSF Resources'
```

## Next

v0.49.1: actual viewport placement and coordinate inversion, editable visual style controls, and an integrated placement workflow for an independently created page. Then broaden to structural/resource authoring (C) and matched game capture rendering (D), rather than returning to isolated low-level logic improvements. Managed and actual game validation remain cross-cutting gates.
