# v0.55.2 — Cross-package sprite dependency merging

Adds `crossPackageMergeV552`, a versioned managed journal operation and the corresponding **Authoring → Import root from package → Merge existing and missing sprite dependencies (experimental)** option. Unchecked retains v0.55.0 exact-match transfer. v0.55.1 remains a single-root missing-only operation, with its previous restrictions and allocation order preserved.

## Implementation

- Traverse the selected root's serialized container/sprite hierarchy, bounded by the existing hierarchy limits and 32 distinct sprite dependencies. Deduplicate by donor resource node, in depth-first encounter order.
- Reuse an existing sprite only after exact metadata, image, UV and DDS matching. A conflicting or ambiguous name is not a request to create a duplicate.
- When the sprite is missing, reuse an exact existing still-image record if present. Verify the record's scalar metadata, ownership, path and original texture UID. If only an exact DDS is present, create the missing image and sprite registrations without adding another DDS. If all dependencies are missing, use the existing bounded stock-texture import profile.
- Each staged result remains private to the operation; after all dependencies are prepared, invoke the existing static cross-address-space compiler. Preserve donor authentication and overwrite protection for the new journal operation, including inside atomic sequences.
- Existing source and destination package identities, original texture data and non-target SDFs are protected. New texture imports retain original stock UIDs.

## Offline reference

The independent Python serializer executed four individual root transfers, sequentially into the same original FrontEnd PC_Reset page. Two independent executions reproduced all four hashes. Three sprite resources, one image and one texture were added; the fourth transfer reused the third transfer's exact resource. Original texture count 81 → 82. The managed test uses a single four-operation journal transaction rather than repeatedly replaying the growing journal.

| Root | Donor | Added sprites | Added images | Added DDS |
|---|---|---:|---:|---:|
| Spr.uplay | Online | 1 | 0 | 0 |
| Spr.PauseMap_Feather_Bottom | SinglePlayer | 1 | 0 | 0 |
| Spr.locked_player_icon_1 | Online | 1 | 1 | 1 |
| Spr.locked_player_icon_1 (second root) | Online | 0 | 0 | 0 |

Final reference SHA-256: `9bc9522d0438e1da1317f886201c88225594c815470487fa1f6b8c9e32e9f438`.

The reference is `evidence/v0.55.2-cross-package-merge-reference.json`. The offline verifier is separate from application runtime. The managed test checks final SHA/length, object identities, resource counts, exact donor DDS/UV, repeated sprite sharing, original preservation and rejection of incorrect donor digest/empty name. No managed execution claimed.

## Scope and limitations

This is not arbitrary cross-package importing: only the existing static AD container/sprite profile is supported. The four-root offline sequence does not independently verify multi-child traversal in one operation or the existing-texture/missing-image branch. Two exploratory candidate roots did not pass the offline profile and were excluded, not treated as successful transfers. Missing texture insertion still requires a supported destination texture group. Text, mesh/material dependencies, keyed animation and native command transfer across packages are not covered. The donor remains path/hash-bound for replay. No native renderer changes or JavaScript runtime dependencies.

Managed compilation and tests deferred per user request; latest historical validated baseline is v0.54.2 (117/117 previous groups cumulatively). There are now 125 managed groups, 8 newer groups pending. WPF/GPU and in-game validation are separate. Do not equate offline reconstruction with managed or runtime success.

Optional later focused test (PowerShell):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -Resources 'E:\Games\Driver San Francisco Hook Test' -Group 'Cross-package sprite dependency merging'
```

Next recommended work: animated individual subtree transfer and SDF 171/SplitScreen structural authoring; further resource variants should be prioritized only where they unblock those goals.
