# Managed GUI compiled effect base update

## Scope
This update reconstructs the state-only portion of the effect parameter base, using authenticated retail PC GPCH resources and the exact retail Driver.exe. It extends the existing material inspector and explicit-base merge diagnostics. It does not activate a new rendering policy in the ordinary viewport.

## Native evidence
- GPCH/GPPM load: `00BBA14A -> 00BC3640 -> 00BC33B0`. GPPM uses 64-byte records. The dispatch table at `00BC362C` routes types 1–7 to the reflection path, 8 and 11 to no direct update, 9 to render-state updates, 10 to sampler-state updates, 12 to texture/sampler expansion.
- `00BC29F0` copies global render-state defaults into the effect table at +0x194, then expands sampler defaults for texture parameters. `00BBC420` initializes 27 ordered state rows (26 unique names, duplicate `rs_ztestenable` preserved). `00BBC6DD` allocates an eight-entry sampler-default list. `00BAA1F0` appends state records with descriptor 7 and `00BAA0A0` appends sampler records with descriptor 6.
- `00BC3330` and `00BC2DF0` use first-match lookup `00BA9E90` to update state and sampler values; sampler identity combines the state-name hash and texture-name hash by XOR.
- Material loader `00BBA333 -> 00BB9DB0`: matching type-11 state values are compared to the first base row (`00BB9EC5`). Equality skips the material parameter append; differing values retain the serialized order. This implementation bounds the reconstruction to state parameters only.
- Queued effect pointer is stored at `00BB5AEC`, forwarded by `00BC782D`, and the worker reads +0x194 at `00BC76A4`, resolves the table and constructs the hash buckets at `00BC7764`. The deferred worker's last-match overlay rule is preserved separately from loader first-match lookup.
- Native name hashing uses the original table at `00E97C20`: each entry is the ordinary CRC32 of a single byte. This is not the standard raw CRC lookup table. Initial accumulator all ones; no final XOR. The independent audit authenticates all 256 table words against that construction.

## Implementation
`Core/GuiCompiledBase.cs` implements ordered state default rows, per-effect state changes, bounded single-pixel-sampler expansion, typed GPPM route inventory, material state elision, and state-only deferred overlay. It retains unresolved rows, rejects unexpected hashes/slot values and requires authenticated resource identities. The inspector includes compiled defaults/effect bases/pass decisions and three explicit sprite examples per authenticated material. `Tests/ManagedGuiCompiledBaseTests.cs` includes exact independent expected base rows, effect routes, pass decisions and per-combination overlay dictionaries. Build and test as below.

## Independent verification
Executed `Tests/verify-gui-compiled-base.py` twice on the original six menu packages and two SFX packages, plus the authenticated executable. Output byte-identical. 96 native call anchors and 17 additional instruction anchors; 27 default state rows and eight sampler defaults; 11 effect instances, 297 state rows, 32 sampler rows, 57 GPPM records, 122 authenticated passes, 748 material-state records (120 elided, 628 retained), 3,888 sprite combinations (3,456 mask selections, includes inactive selector repetitions), 42,768 logical overlay writes, zero missing state names. The earlier reference material suite (11 cases), SFX suite (9 cases) and source checks (11 plus XAML source contract) passed. Two previous ChapterSelect output hashes unchanged. The C# parity suite is authored, not executed.

## Important interpretation
Every dynamic sprite state assignment in this bounded reconstructed profile has a matching base row. All 3,456 mask selections retain the dynamic nonzero stencil reference, alpha comparison selector 6 and depth-write disable. These do not match the final captured 29 stencil-writing draws (reference 0, alpha test disabled, depth-write enabled). The absence of these names in the state-only base is no longer a viable explanation within this reconstruction. The next target is the later deferred worker's destination packing, dirty flags and parameter application, as well as native mesh submission. Do not equate this logical model with a full native compiled parameter list, and do not infer actual runtime values of reflection or texture handles. Complete D3DX reflection, dynamic parameter destination packing, actual shader matrix values, GPU execution and Windows compilation remain unresolved. No in-game testing performed. Native ABI stays 0x00020008. No JS runtime dependency added.

## Build and tests
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build-ManagedOnly.ps1
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-gui-compiled-base-only
```
Independent offline audit: `python Tests/verify-gui-compiled-base.py <fixtures> <output.json>`; the oracle is stored in `evidence/managed-gui-compiled-base.json`. `Build-ManagedOnly.ps1 -Resources <fixtures>` includes the new managed suite. The archive is a full replacement source tree, not a patch.
