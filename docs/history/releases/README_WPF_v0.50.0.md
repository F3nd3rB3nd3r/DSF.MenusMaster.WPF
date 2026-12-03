# v0.50.0 — Non-text construction and private sprite appearance

Section C of the A–D roadmap: generalized structural and resource authoring. Baseline v0.49.2. Numeric versioning; no new native or scripting runtime dependency.

## Implementation

- `placeVisualV500` extends the existing toolbox with an explicitly requested cross-page empty-container shell profile. The source must be a validated static root `CObjectEmpty2D` in the same SDF. Only the root's independent allocations, reset values, Main membership and render registrations are copied. The copied hierarchy pointer is cleared; source descendants are not copied or reparented. The old operations retain their original semantics. Ordinary sprite and mesh placement already existed; this release supplies independent non-text reference fixtures rather than claiming to newly implement those classes.
- `privateSpriteAppearanceV500` creates a fresh registered sprite metadata node for a single 2D sprite, then selects the image binding from a verified same-SDF authored sprite and writes an explicit nondegenerate UV quadrilateral. The source sprite and image must be in both typed and global resource registries. It preserves the target's native size, pose, tint and all unrelated fields. It uses the existing resource-fork compiler, never mutates the shared source metadata and does not import a new image or DDS. Even an already-private object is forked, because one authored consumer does not establish that native code never references its prior resource by name. Old resource records remain registered.
- The persistent visual toolbox uses the new placement operation. The inspector's Sprite resources tab now exposes private appearance selection, source image lookup and independent UV editing. Named atomic journal replay is supported for both operations; failed operations do not publish partial output.

## Recovered structure and correction

`CObjectEmpty2D` has an observed 172-byte allocation. `+0xAC` is exactly outside this allocation. The original C# activation check already short-circuits the non-container branch; the initial independent candidate scan incorrectly applied that non-container check to containers. The original group compiler is byte-identical to the v0.49.2 baseline. No historical compiler fix is claimed. The actual new feature is copying a verified root shell without its original child list. The original PS3_TrophyHolder has eleven direct children and a following allocation word of 22, not a container activation field.

Sprite metadata uses `IResNode` type 1, `CResSprite` extent 108 with its image-node pointer at `+0x2C` and eight float32 UV values at `+0x30..+0x4C`. The still-image node is type 8. The image itself remains shared. The independent compiler reconstructs the type/global sprite index entries and then changes only the fresh sprite's image reference and UV fields.

## Independent evidence

The dependent FrontEnd fixture creates `V500_ResourcePage` from `PC_Reset` and places three objects in order:

| Kind | Original page / visual | Authored X,Y | New object offset |
|---|---|---|---:|
| Sprite | BonusContent / Spr.thumbnail_sprite_large_4 | 0.25, 0.25 | 6915348 |
| Mesh | AchievementsTrophies / scrollArrowTop | 0.5, 0.5 | 6930156 |
| Container shell | AchievementsTrophies / PS3_TrophyHolder | 0.75, 0.75 | 6930956 |

The sprite then changes from image UID `10125adf0cd2e829` to `00122b08838e2829`, and subsequently receives a private crop with corners 0.125 and 0.875. The other objects retain their bindings. The original eleven container children remain on their original page. The new container has no children.

Two additional independent original-resource cases preserve the other consumers of shared metadata: `grain_mark_white` in FilmDirector (two original consumers, one remaining on the original resource) and `logo` in FrontEnd (three original consumers, two remaining). The historical v0.33.0 sprite-fork reference hashes were reproduced for both. These are independent Python reconstruction results, not executed managed tests. The scripts are separately distributed as research tools and are not an application runtime dependency.

References: `evidence/v0.50.0-visual-resource-reference.json` and `evidence/v0.50.0-shared-appearance-reference.json`.

## Managed acceptance

One new registered acceptance group (115 total) checks named placement, legacy leaf restriction, source hierarchy preservation, private image/UV identity, geometry preservation, shared-consumer isolation, replay and invalid-region rollback. Run on Windows with .NET 10:

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --visual-resources-only
```

The SDK and Windows runtime are unavailable in the authoring environment; managed compilation, acceptance, WPF execution and in-game loading/rendering were not executed. The independent binary reconstructions provide reference hashes only. Archive CRC and exact byte comparison are checked during packaging. The new profile does not make arbitrary resources or populated pages portable across SDFs.

## Remaining C priorities

- Broader destination ownership profiles, including additional input control types.
- Populated-page duplication and button-containing subtree transfer with independently remapped local actions, input registrations, scene links and private resources.
- Same-page populated-container shell placement and general reparenting compatibility for newly authored roots.
- New texture/material/mesh asset creation, cross-SDF transfer and SplitScreen SDF 171 structural authoring.
- End-to-end managed/runtime validation. Section D remains the rendering and composition phase.

Use a new extraction directory rather than overlaying an older repository.
