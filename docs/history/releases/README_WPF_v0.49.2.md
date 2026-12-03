# v0.49.2 — Multi-scene placement and animation-aware group movement

Section B, integrated visual authoring. Builds on v0.49.1, with numeric versioning. The changes address editor configuration and ownership, not native runtime workarounds. The ADD01–86 handover remains supplemental evidence only.

## New placement profile

`placeVisualV492` retains the placement fields of `placeVisualV491`. Both fixed and named journal forms are supported. The prior `placeVisualV490`, `placeVisualV491` and `copyToPage` retain their bounded destination profiles.

Cross-page static leaf placement now accepts a populated destination containing a leading unique Main scene and additional compatible playback scenes. The compiler checks the complete scene chain, scene indices, page ownership, named playback wrappers and timing nodes. All scenes share the page container and animator registry; their owner sets and the registry's complete membership are validated across scenes. Only the Main scene receives the copied object's membership. Existing secondary scene records, member nodes and animation allocations are checked word-for-word after copy. Input lists and direct links must remain unchanged. The new placement operation continues to allocate the selected visual and private resource metadata, then registers its native control and optional feedback scenes in one transaction.

This is not arbitrary cross-scene copying: the donor must still be a verified static leaf root; animated donors and unknown destination layouts remain protected. Empty destinations still require the audited single-Main blank-page profile. Non-Main wrapper and float-animation ownership restrictions are retained. The WPF style picker and placement confirmation both select the new profile.

## Group movement

Choose **Move group** in the viewport manipulation selector after selecting 2–16 objects with Ctrl+click or the hierarchy group toggle. Render a complete stored pose, enable manipulation, drag the group outline, and apply. The group union and member identities are validated before proposing the same pixel delta for each object. The existing per-object transform solver converts the delta to authored coordinates. The proposal is revision-bound and cleared when group membership changes. Preview Candidate and staged/committed journal behavior are retained.

For independent roots with Propagate scene/reset enabled, `groupMoveV492` writes one bounded fixed-size transaction with private base matrices, saved reset axes, static position tracks and private linear float position keys. The same operation is used for propagated direct root translation and root-only alignment/distribution. It verifies private saved value/curve ownership, rejects shared holders, non-linear affected keys and divergent/missing reset axes, and preserves key times, holder timing, input registration and class/relocation tables. Only position channels 0 and 1 are affected. Objects with parents use the existing bounded layout compiler. Uniform group resizing and rotation are not implemented. Base-only editing remains an explicit option and does not promise to preserve animation offsets. The older layout journal format is unchanged.

## Independent reference

Original `GUI_FrontEnd(10).fchunk`, SHA-256 `f122dea701d468424bdb07a44262aed5c2da11f34ed1688b97418853be279d28`, SDF 20029472. Create `V492_AnimatedPage` from `PC_Reset`; static source style `BonusContent / Text.BonusContent_Title`.

| Placement | Native class | Index | Scenes after placement | Existing secondary allocation snapshots checked during copy |
|---|---|---:|---:|---:|
| V492_Open | CbuttonPage | 0 | 3 | 0 |
| V492_Title | — | — | 3 | 22 |
| V492_Return | CbuttonBackPage | 1 | 5 | 22 |
| V492_Confirm | CButton | 2 | 5 | 44 |

Each animated control has separate reciprocal selection/deselection position curves. The new navigation button targets the existing page at offset 5740964. The new page itself is not linked from an existing page in this fixture. The three placements after the first animated button are the key regression: existing scene allocations, wrapper registration, private holders/keys, and input registration are preserved during static cross-page copy. Full independent output SHA-256 after the four placements: `58b82831d262ec3c0e59e64fa6643c6f9ec9eb07c3a14044e7afe9d8601c5fba`.

Then translate the first three roots by authored +0.0625 X / +0.125 Y. The independent fixed-size edit changed 26 words: six base coordinates, six reset values, six static position values, eight key values. Both animated buttons retained their original frame timing and the existing fourth object was unaffected. Class/relocation order, input registration and file size remained unchanged. Final SHA-256 `d317935ac90d40731ef9e3283a96cc72e7380049c3e74f143d38987eda77a202`. 33 distinct stage hashes including blank page, placements and translation. See `evidence/v0.49.2-multi-scene-reference.json`.

The new managed acceptance group checks named workflow reconstruction hashes, preservation of earlier scenes, native class/identity, historical one-scene profile protection, translation keys and timing, replay and rollback. Existing workspace tests receive group bounds, common delta and rejection cases. These tests are registered but not executed here. The .NET SDK, WPF and game runtime are unavailable. Offline reconstruction is not evidence that the actual C# implementation compiles or that the game loads the resulting FCHUNK.

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --multi-scene-placement-only
```

## Remaining work

B's core toolbox, placement and group movement paths are now implemented within bounded profiles. Styling and non-text placement coverage, group rotation/resize, complete native input behavior, slider and text-input construction, and actual execution are outstanding. The new independent integration fixture uses only one original text style and one FrontEnd SDF. No broad sprite/mesh/container placement verification is claimed. Rather than extending B indefinitely, move to C (generalized structural/resource authoring): ownership and page transfer, populated-page duplication, resource creation and cross-SDF/SplitScreen profiles. D (visual reproduction) and the cross-cutting managed/native validation gate remain outstanding. No JavaScript/Python/HTML runtime dependencies or native renderer changes are introduced.
