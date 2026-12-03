# WPF checkpoint — managed sprite structure and scene propagation

Baseline: `DSF_MenusMaster_WPF_Managed_Journal_Update.zip`. Retail PC only. The previous checkpoint's six original game fixtures were available and were not altered or redistributed. All new executed binary cases use the exact authenticated PC FrontEnd package (SHA-256 `f122dea701d468424bdb07a44262aed5c2da11f34ed1688b97418853be279d28`).

## Implementation (source only, managed runtime not executed)

- `Core/SpriteStructureCompiler.cs`: independent managed port of the bounded Stage 215 root-leaf sprite transaction. Implements validated private matrix/size/name/reset records, name hashing, UID allocation, append-only allocation, original class/relocation order preservation, root list, page-name index, Main scene membership, M/D render memberships and UID indexes, saved-object membership, deletion/retirement and compatible alternate resource donor. Reuses the existing ordinary CHNK/SDF repacker. Checks list order, name and render index membership, unchanged objects and identity after reparsing. This is not arbitrary hierarchy creation: terminal nodes, shared allocations, additional inbound references, unsupported scenes/masks, streamed SP and incompatible resources remain protected.
- `Core/LayoutPropagationCompiler.cs`: position/scale edit combined with private static scene transform offsets and scale ratios. Rejects animated/shared tracks when propagation would change those channels. Implements Stage 225 saved/reset X/Y propagation only when the complete bounded sprite plan is eligible. Other reset profiles are not inferred. Scene calculations use double intermediates and float32 outputs to match reference arithmetic.
- `Core/ProjectJournalCompiler.cs`: accepts mixed fixed plus bounded structural transactions. The private locally compiled intermediate is authenticated by provenance, not a public trust flag. Fixed edits are checked again by SDF-relative address after repacking; each journal step still must match its declared hash and size before replay continues. Original-source authentication and unknown-field rejection remain intact. Production WPF export remains on the existing JavaScript backend; no native ABI or GPU paths changed.
- `Tests/ProjectJournalTests.cs`: adds positive managed parity cases for the historical two-step Stage 225 journal, its extended deletion, static scene position/scale, compatible resource clone, and three negative cases (duplicate name, incorrect structural object identity, invalid resource donor). Adds `--structure-only` to execute just the new suite. The previous `--journal-only` and full suite also include it. These managed tests are authored, not executed here.

## Executed evidence

Independent Python (`Tests/verify-sprite-structure.py`) reconstructs both historical Stage 225 transactions from the original wire records and validates each exact expected SHA-256. It also independently reconstructs the deletion and two new reference cases. No JavaScript or C# is imported by this checker. The reference deletion additionally compared the entire 29,376,512-byte output to the independently generated output. All five independently reconstructed transaction outputs match their reference evidence.

| Test | Output SHA-256 | Bytes |
| --- | --- | ---: |
| Stage225 combined clone/layout/logic/navigation | `f40853b05392ed956e94fa6b1f3a4f9ad50880a6cbac3ca4f3fce9a4a7bbe55f` | 29376512 |
| Stage225 reposition and reset | `34ec84009bc20d8e5a4c82dc9b3d9fac2026513c1b91dfece880c150189f381a` | 29376512 |
| Extended delete clone | `5abf75cd58125601deec2d198cdbd7130ee28ce68265a499c379a8d479e419f3` | 29376512 |
| Static position/scale scene propagation | `b2ee73354d03243c72a866d6de63741acdb8bd5612b2c0bcc78a73145eb97a35` | 29372416 |
| Alternate sprite resource clone | `2abab6c9cc71879f1dbee95734a78b014634d9b01b04c90c982fa2fdafab078e` | 29376512 |

- Historical clone offset: 6913124; fixed words: 4 in first transaction and 4 in second (including two saved/reset words).
- Deletion: net -40 relocations, -13 registered classes, 78 retired relocations, 16 original words written, 896 bytes of appended replacement indexes. Object storage is retired logically rather than physically compacted; file size remains unchanged because of alignment.
- Alternate resource clone: +40 relocations, +13 classes, 1588 payload bytes, UID 4464, donor node 6802884 (texture `10125ae11cd2e829`).
- Static scene propagation: six changed words, verified against the reference write list.
- `Tests/compiler-update.js`: 5/5 executed regression checks, including original Stage225 replay, base-position reference hash, tampered journal, untrusted source and invalid destination rejection.
- `Tests/sprite-structure-oracle.js`: 1/1 executed reference deletion byte comparison.
- `Tests/layout-structure-extra.js`: 2/2 executed new reference cases.
- `Tests/verify-sprite-structure.py`: 5/5 independent output hash checks.
- `Tests/source-contract.js`: passed (73 named controls and 61 handlers). JS/Python syntax checks passed for the new verifier scripts. This is not a C# syntax/build test.

No .NET SDK, Windows WPF runtime or D3D9 GPU is available here, so C# compilation, execution and byte-for-byte managed parity remain outstanding. The full historical rendering suite was not rerun. No game installation or native validation occurred. No claim is made that the new C# path already produces the reference hashes; they are test targets independently verified from the original bytes.

## Test on Windows

Extract the full new source archive into a fresh directory, rather than overlaying files onto a prior build. Build as usual:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

Run only the new managed structural suite (no Node.js or GPU required for this suite):

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --structure-only
```

The fixture can be named `GUI_FrontEnd.fchunk` or `GUI_FrontEnd(10).fchunk`. The existing `--journal-only` command includes previous journal tests, while `Build.ps1 -Resources ...` runs the full existing parity suite. Optional independent verification (Python, Node):

```powershell
node Tests/layout-structure-extra.js "E:\Path\To\Original\Fixtures"
python Tests/verify-sprite-structure.py "E:\Path\To\Original\Fixtures" "$env:TEMP\DSF-Structural-Test"
node Tests/sprite-structure-oracle.js "$env:TEMP\DSF-Structural-Test"
node Tests/compiler-update.js "E:\Path\To\Original\Fixtures" evidence/compiler-regression-structural.json
```

## Remaining work

Next port the registered offline button proof (`menu_button_register_wpf.js` and detached button/visual/scene serializers), including associated hierarchies, expression caches, resource names and page button registration. Do not equate root-leaf sprite support with full hierarchy duplication. Multi-atom logic rows, multiple edits on one curve per transaction, registered proof reset propagation, other structural/3D profiles, rendering preparation migration and native framebuffer/material work still require development. Keep the existing reference backend as the production export path until managed tests actually pass. Persistent custom-button label visibility and in-game acceptance are still open.
