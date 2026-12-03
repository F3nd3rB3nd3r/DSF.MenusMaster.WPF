# v0.55.1 — Cross-package missing sprite and texture import

## Scope
Extends v0.55.0 (exact destination resource reuse) with a separate, opt-in `crossPackageImportV551` operation. One authenticated original donor root sprite can be transferred when its sprite and still-image names and its original texture UID are absent from the recipient. The existing v0.55.0 operation is unchanged. The importer requires the previously verified texture-only DRSP/MDXN/PCKG layout and the `00125ad726b24c29` anchor; only FrontEnd destinations have been demonstrated. Source textures are copied byte-for-byte, not recompressed or converted; the original donor UID is retained, with a conservative whole-destination byte collision guard. This is not arbitrary DDS importing or native UID generation. Existing destination resources and texture bytes are preserved. No new dependencies are needed.

## Implementation
1. Authenticate donor path and SHA-256 using the existing original-package whitelist. Verify the source sprite, still-image metadata, private UID/path allocation and registry ownership.
2. Translate the three typed record classes to destination-local class indices. Append image and sprite nodes to their typed resource chains. Rebuild both typed indexes and the shared global index once, keeping the original names, scalar metadata, image path, UID and UV data.
3. Append the donor's original DXT1/3/5 DDS to the existing texture group using the validated container writer. Check original texture inventory and every SDF entry for preservation during the renderer repack; resolve the destination block by ordinal after relocation.
4. Reuse v0.55.0's static transfer and exact resource checks on the intermediate verified package, including byte-identical DDS comparison. This stage preserves unrelated objects and registrations. No original file is written. The journal stores the donor path and hash; Save and Export also protect the new donor operation. The donor must remain accessible at the recorded path.

## Offline reference cases
| Donor package | Source root | Original texture UID | DDS bytes | Destination |
|---|---|---|---:|---|
| Online | Spr.locked_player_icon_1 | 80f26d258c69592d | 4,224 | FrontEnd / PC_Reset |
| SinglePlayer | Spr.Background_Challenger | 60125f1a53b1762d | 262,272 | FrontEnd / PC_Reset |
| Online | reminder_star | 001260b0e012fb29 | 262,272 | FrontEnd / PC_Reset |

Each reference uses the original authenticated inputs. The independent Python reconstruction generates resource registration, renderer expansion and final output SHA-256 values; all three cases reproduced byte-identically on a second run. The third fixture retains a cropped atlas region (rather than replacing UVs with full image coordinates). Two other candidate roots were rejected by the offline static-transfer profile. The reference file is `evidence/v0.55.1-cross-package-import-reference.json`.

## UI and validation
Open the destination page; Authoring > Import root from package, choose the source root, tick **Import missing sprite, image and original DDS (experimental)**, and compile. Leave the checkbox unchecked for v0.55.0 exact-match reuse. The probe actually stages the import in memory, so it can be slow. The operation is atomic: a failed profile does not modify the source or destination.

New focused acceptance group: `Cross-package missing sprite and texture import`. It checks independent output digests, original texture data, UVs, imported object identity, root registration, input preservation, donor overwrite guard, replay and invalid source cases. Managed compilation, managed execution, WPF/GPU and in-game loading were not executed here. User requested deferring Windows testing. Existing 117 groups have cumulative historical passes (previous full run + v0.54.2 targeted retest); seven new groups from v0.51.0 onward remain pending, including this one. Do not equate offline reconstruction with native compatibility.

## Limits and next step
No merging of conflicting resource names, reuse of an already-existing texture with a missing sprite record, multiple imported dependencies in a hierarchy, missing mesh/material/shader imports, keyed animation/native command transfer, or AB/SDF171 authoring. Other destination renderer layouts are protected rather than guessed. Next: broaden missing-resource resolution (existing image/texture reuse and multiple sprite dependencies) or proceed to animated subtree transfer and SplitScreen authoring.
