# v0.94.0 — Resource manager: private sprite texture authoring

Baseline: exact v0.93.4. This is the first resource-manager milestone, not completion of the full resource/object-authoring domain. Retail PC AD only. The existing native D3D9 renderer, localization code, journal trust/replay implementation and underlying texture/sprite compilers are unchanged.

## Workflow

1. Open an authenticated retail GUI package, choose a page and select a 2D sprite (`CObjectSprite`) in its hierarchy.
2. Open **Resources**. The browser starts with the selected sprite's texture UID when known. Clear the search to browse other textures. The selected object is the fixed editing target for this invocation; picking a resource does not change it.
3. **Use selected texture region on target…** lists registered source sprite regions in the same AD block which reference the chosen texture UID. Choose the exact authored UV region; the existing private appearance compiler forks the target resource and retains its geometry and transform. An unresolved/conflicting texture UID is refused. Textures without registered same-block source regions cannot be assigned by this operation.
4. **Import DDS on target…** reads a bounded DDS file, validates the header/payload and asks for confirmation. It uses the existing `textureImportV530` operation to allocate a private texture, still-image and sprite resource. A unique default private resource name can be changed. Only legacy single-level DXT1/3/5 2D DDS, up to 512 KiB, is supported. Import requires a supported local donor texture on the selected object. Imported UVs cover the entire image. Other consumers and original DDS bytes are preserved by the existing compiler checks.
5. The browser closes when a step is prepared, and the workspace commits it via the same managed journal pipeline as other edits (or stages it if advanced queue mode is enabled). A failed compile is not published. Undo/redo, journal serialization and independent export replay are unchanged. Reopen Resources to see the revised inventory. The file on disk is not overwritten by these actions.

## Inventory

Texture and font details show dependency file paths, texture ownership and working-package uses. The new **Materials** category enumerates decoded MACO records per owning package, material UIDs, record offsets, pass counts, technique and effect IDs, and parameter counts. A material catalog that cannot be decoded is reported separately rather than hiding all other resources. This is a read-only inventory, not native shader equivalence or generalized material authoring. Identical material IDs across files are listed separately, not silently merged. Existing DDS export remains strict across all occurrences of the UID.

## Verification

The new `ResourceBrowserAuthoringTests.Run` group constructs the same journal operations from the browser-facing helpers as two existing independent reference cases (v0.53.0 DDS import and v0.50.0 shared sprite isolation). It checks exact output hashes, independent replay, private consumer isolation and invalid DDS/name/object/texture identity rejection. The existing compiler, texture import and private appearance tests are retained. The fixtures were independently inventoried from their actual CHNK structures: 248 texture occurrences, 25 material records and 90 material passes across FrontEnd, Online, Permanent, SinglePlayer and Fonts. See `evidence/v0.94.0-resource-inventory.json`. These counts are binary inventory only, not rendering or managed compiler validation. The 8×8 sample DDS is extracted from the retained reference fixture for focused testing, not required by the app.

No .NET SDK or C# compiler is available in this environment; the new managed tests, Windows build and stock-game validation have not been run. No new dependencies introduced. Archive integrity and patch equivalence verified separately.

## Windows acceptance

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -AdOnly -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('Resource browser private sprite authoring','Independent DDS texture import and sprite binding','Non-text placement and isolated sprite appearance')"
```

Select Main Menu / logo for region assignment (the previous independent fixture copies the region from AchievementsTrophies / Spr.ps3Trophy_1_counter, texture `80125a8608ade02a`). For private import the retained first reference fixture uses `Spr.block` on page offset 5743492 (0x57A384); the exact page label can be found from the hierarchy or managed fixture. Test import on an eligible sprite, then undo and redo, reopen Resources, and check the new texture UID. Verify an invalid DDS is refused. Native runtime acceptance is separate.

## Remaining resource work

General texture replacement across all consumers, cross-package registered image transfer, arbitrary DDS formats/mips, generalized material editing in the ordinary property inspector, font atlas authoring, persistent resource dependencies and generalized creation/performance are not part of this release. Existing advanced material/mesh tools remain available. No unsupported resource layouts have been relaxed to make the new UI appear permissive. Next: integrate material/mesh editing, then investigate font authoring and object creation. Existing limitations of localization preview and page-state evaluation remain unchanged.
