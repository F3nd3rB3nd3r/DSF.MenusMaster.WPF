# NP5D — Native integration parity

Baseline: NP5C. This is a source implementation and reference-fixture checkpoint, not a successful managed build or runtime acceptance result.

## Changes

- Main Menu retail host projection is restricted to the authenticated combined authored Main pose. Raw/stored previews do not receive the overlay. Disabled developer-button selection and invalid/duplicate timing requests are rejected. The fixture is not live game host initialization.
- Restored standalone registered-button FCHUNK export in the WPF workspace, independently of the current committed journal. The exporter compiles from the original, stages in the destination directory and moves without overwriting an existing file.
- Direct navigation compiler rejects a missing/ambiguous destination explicitly rather than relying on `Single` to throw.
- Optional prepared-quad diagnostics now attempt to capture transparent textureless constrained AD sprite interaction rectangles using a separate transform pass, without adding draw packets or changing the stock render transform set. This is not game hit testing. Full omission classification is still outstanding.

## Five additional acceptance groups (69 total)

1. Main Menu raw/combined pose, seven selection choices, retail host overlay and disabled developer selection.
2. Mixed edit plus structural clone, exact reconstructed two-step journal and Stage225 replay, tampering and invalid destination rejection.
3. Fifteen historical packet smoke cases across all seven PC packages, texture resolution/DDS checks, finite vertices, camera/mask counts and original input preservation.
4. Dynamic ChallengeBrowser fixture, shader descriptors, dependency invariance and five interaction quad comparisons.
5. Standalone registered button export, exact binary identity, read-only reparse and existing-file preservation.

All are included in the aggregate runner. Run the new groups with:

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- 'E:\DSFResources' "$PWD" --legacy-integration-parity-only
```

Run all 69 with:

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- 'E:\DSFResources' "$PWD" --acceptance-report "$PWD\np5d-acceptance.json"
```

## Reference verification

- 13 original retail resource sizes and SHA-256 hashes and 57 archived script hashes matched.
- Reconstructed legacy two-step journal replayed successfully through the retired reference worker. Intermediate SHA: `7b440b1f5605f6fef803269cade5f0410f704391404643de18c53fe9a61b1a91`. Final SHA: `90816dd8015e789ab774f8edaf45533d5e571d376fcdc57bc8850c54d48801fd`. Final file length 29,376,512 bytes. The reference replay binary is not distributed.
- Fifteen archived smoke cases total 22,090 draw packets and 658,398 vertices; identities are frozen for C# comparison. These smoke totals are archived expectations, not new managed results.
- Fresh legacy dynamic fixture matches archived browser report and shader candidate count: 244 draw packets, 2,922 vertices, 54 original 3D shader candidates, five interaction quads. No EBoard dependency needed for this particular fixture.
- Crosswalk `evidence/np5d-test-crosswalk.json`: 51 directly mapped, two partial, two build checks, two superseded. Direct mapping is behavioral coverage, not assertion-for-assertion equality or a pass rate.

## Remaining gates

.NET SDK/Windows unavailable here; none of the new managed tests have been compiled or run. GPU and WPF behavior are not verified. The two remaining partial legacy scripts concern complete historical interactive/drag behavior, detailed nondrawn taxonomy, additional dynamic cases and GPU integration. Do not equate 51/53 mappings with functional parity acceptance. The C++ renderer is unchanged; this checkpoint is not general rendering consolidation. Further offline test expansion has diminishing returns until managed acceptance can be executed. Use the Windows acceptance report to prioritize fixes; carry renderer-specific gaps into the rendering consolidation milestone only with these gates explicitly open.
