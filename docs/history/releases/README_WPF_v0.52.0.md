# v0.52.0 — Cross-SDF static visual transfer

Section C begins cross-SDF transfer within one ordinary retail PC FCHUNK package. The new journal operation `crossSdfTransferV520` and Authoring > Copy root across SDF command copy bounded static visual roots to a different AD (173) SDF. All existing journal operation names and compiler behavior are preserved. No new runtime or native renderer dependency is introduced.

## Supported profile

- Root CObjectEmpty2D/CObjectSprite hierarchy; up to 128 members, depth 8, 32 children per parent. Existing ownership, mask, activation and structural restrictions apply. The selected source is not removed.
- Private object/name/matrix/size/reset allocations are copied into destination-local addresses. Every serialized class index is translated via its exact class name in the destination footer. Destination menu/page/container references, hierarchy pairs, root and saved chains, M/D render groups and name/UID indices are rebuilt. New UIDs are allocated in the destination block.
- Only Main memberships and bounded numeric visual constants are permitted in the source; no native controls, action graphs, secondary scenes, keyed tracks, string-valued channels, text, mesh, or arbitrary unknown dependencies are transferred. Existing compatible destination controls/scenes remain registered.
- Existing sprite resource binding is accepted only if a unique destination registered sprite has the same exact resource name, known 108-byte sprite record and 56-byte still-image record with identical scalars (including UV and color data), still-image name/path and 8-byte texture UID. Known relocations are resolved semantically, not compared as addresses. The package must have a unique texture with that UID. The original UV is preserved even if degenerate; no new UV edit is authorized by this transfer. Image and sprite resources remain destination-shared; no new texture or resource is imported.
- Every untouched SDF is checked byte-for-byte, including its footer, even when the file offset shifts. The rebuilt target is reparsed and its ownership, reset values, hierarchy, resources and registrations are checked. The package class table is not extended. Source-authentication and transaction rollback are unchanged.

## Independent proof and limits

Four independent binary cases use the two AD blocks in authenticated retail GUI_FrontEnd.fchunk (offsets 20029472 / 28655648). The exact class indices differ between blocks. Two cases transfer from ChapterSelect in the second block into empty PC_Reset in the first; two transfer from AchievementsTrophies / ChallengePopup in the first block into populated PopupBackground in the second. Both sprite cases remap the `block` resource, same still-image path and texture UID `00125ad726b24c29`, from node 556420 to 6799884 or the reverse. Original source SDF bytes remain identical. In the reverse direction, source SDF absolute file offset shifts by 4096 bytes; semantic source identities remain unchanged. The two independent reconstruction runs produced identical four reference hashes. Each fixture covers one leaf (sprite or container); nested hierarchy and constant-track support are implemented but not independently demonstrated here. The selected target `start` in the second block was not used because historical empty-page closure validation rejects it; use a compatible populated destination instead.

## Windows validation

This environment lacks the .NET SDK and Windows runtime; the C# source and managed tests have not been compiled or executed here. Use the usual build, then only the new group rather than all 119 tests:

```powershell
dotnet build .\DSF.MenusMaster.sln -c Release
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -Resources 'E:\Games\Driver San Francisco Hook Test' -Group 'Cross-SDF static visual transfer'
```

The new acceptance test compares four independent output SHA-256 hashes, tests named atomic resolution and explicit address journal operations, checks source and target identity, and tests same-SDF/text rejection. It does not repeatedly rebuild a growing journal. Previous outstanding v0.50.2, v0.50.9 and v0.51.0 managed cases remain outstanding unless separately reported. GPU/game execution is not asserted.

## Next

Extend this initial profile with independent resource import/fork and additional visual classes (text/font and mesh/material), then broader cross-package transfer and SplitScreen authoring. Full page transfer across SDFs is not implemented. Class indices and pointer addresses are now separated from semantic identities, which is the prerequisite for those later capabilities.
