# v0.53.0 — Independent DDS texture import

## Scope

Continue section C from v0.52.0. Add genuinely new texture bytes and resource identities rather than only rebinding an existing sprite to an existing texture. No shader or material authoring, no PNG/JPEG conversion, no native renderer changes. The implementation is for ordinary PC CHNK packages and a bounded existing image/sprite and texture-only renderer-group profile; it is not an unrestricted importer.

## Implementation

`Core/TextureImportCompiler.cs` implements `InspectImportedDds` and `CompileTextureImportV530`.

1. Authenticate the original or verified journal session. Validate legacy single-level DXT1, DXT3 or DXT5 compressed 2D DDS header, dimensions 4–2048, exact compressed block count and size, caps and import size <= 512 KiB. No volume, cubemap, DX10 or mip-chain imports. Only DXT1 and DXT5 have independent positive fixtures.
2. Fork the selected sprite metadata using the existing ownership-checked resource compiler. Do not change the original sprite/image records or their other consumers. Check the image node and CResStillImage extent, relocations, incoming references and private UID/path buffers.
3. Append a new type-8 IResNode and CResStillImage, private name/path and 8-byte UID. Insert the node into the typed chain and both sorted indexes (typed and global); register the sprite fork in its corresponding indexes. Bind only the selected object to the private sprite metadata, with full UV coordinates and unchanged geometry. Names are 1–80 ASCII letters, digits or underscores; image name is `<resourceName>_image`.
4. Construct a new TEXC with UIDC and DXTC from an actual local donor. Require exactly one donor texture and its PCKG/MDXN/DRSP/TEXC ancestry. Restrict DRSP to a texture-only group with the observed `Texture` padding label. Round-trip the original nested CHNK directories, metadata, padding labels and alignment before editing. Append the TEXC and repack ancestors with original alignments; preserve all other renderer child bodies and NONR data by construction.
5. Reparse and check the new binding, both still-image indexes, chain ordering, every original texture UID/length/content-hash tuple (including multiplicity), and original page/object identities. Confirm that the texture-container repack itself leaves every SDFF entry byte-identical to the intermediate SDF build. The initial resource-edit step changes the chosen SDF's resource registries as intended.

The candidate UID preserves the first four bytes of the donor and uses four bytes of SHA-256(name + DDS bytes) for its suffix. Reject collisions in the package textures, object bindings and decoded AD still-image records. This is a deterministic candidate, NOT a reverse-engineered native UID-generation algorithm. Cross-package UID conflicts, native asset lookups and unknown auxiliary renderer metadata are not validated by these fixtures.

## Editor and journal

In the page/object inspector, open the Sprite resources tab. Select an authored sprite resource and its consumer, enter the new private resource name and choose **Import DDS as private sprite**. The file picker reads a DDS and confirms dimensions/format. The operation retains the original object's geometry; resize separately if necessary. Donor texture must be local and in the supported texture-only DRSP. Unsupported profiles fail without committing.

`textureImportV530` is a new standalone and named-atomic journal operation. DDS data is embedded as base64 (not a machine-specific file path), so replay is self-contained against the authenticated original. Existing journal-size and transaction-count limits remain in force. Old operation names and compiler implementations are unchanged.

## Independent binary evidence

`evidence/v0.53.0-texture-import-reference.json` records two fixtures, each against the original `GUI_FrontEnd(10).fchunk`, using `ChallengePopup / Spr.block` (offset 4896716). Three stages per fixture: sprite metadata fork, independent image registration, renderer texture import. Two independent executions reproduced the same reference file. Each retains all 81 original DDS records and adds one, for 82 total. The large import moves the first SDF from 0x131A020 to 0x131E020 (+16384 bytes), retaining both SDF bodies through the PCKG repack. Original still-image UID/path ownership separately checked against source bytes. No native game resources are distributed in this repository; DDS fixture bytes are synthetic.

| Fixture | New texture | Candidate UID | Output SHA-256 |
|---|---|---|---|
| V530_Checker | 8x8 DXT1 | 00125ad740f2e6d2 | 0017f8ae575a4093b0f240206f48cf8e2d5b505f6c8e19f088414b18cf169d6c |
| V530_CheckerLarge | 128x128 DXT5 | 00125ad74fa402af | 3f8e9e70bc323c5ff3beb5c68494372050e712e1d061f62d1c3d2b3d41a7d765 |

## Focused Windows validation

Only the new group is needed for this milestone; full 120-group regression not required at every update:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -Resources 'E:\Games\Driver San Francisco Hook Test' -Group 'Independent DDS texture import and sprite binding'
```

`Tests/TextureImportTests.cs` exercises two fixtures, named atomic operation, exact output hashes, texture bytes, private binding, full UVs, native geometry, embedded journal replay and malformed/unsupported input rejections. Windows/.NET SDK unavailable in the authoring environment: the managed tests have been written but not compiled or executed. The independent Python verification is not managed execution or game validation. Verify on a separate game installation before using exports in production. No other package variants, DXT3 positive fixture, external dependency collision checks, arbitrary resource groups, material or shader creation, or streamed SP authoring validated.

## Next

Extend independent resource creation to material-aware mesh imports and broaden the audited renderer container profiles, then integrate them with cross-package transfer. The long-term goal remains PC-only retail GUI authoring, not a game emulator.
