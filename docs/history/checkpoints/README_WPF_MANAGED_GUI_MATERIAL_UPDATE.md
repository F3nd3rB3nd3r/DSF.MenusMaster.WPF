# Managed GUI material state update

Retail PC only. Continues the HDR Resolve Update without changing the normal viewport or HDR graph. Native ABI 0x00020008; rebuild both managed application and DLL.

## Recovered evidence
- Retail Driver.exe SHA256 c79987b0548f7130337c3f295c8fe269e120ceddad55c1159e6f5cbc6aa26616. 26 named render-state registrations at DB4810–DB4B30; 22 initializer calls at BBC420–BBC619 establish 21 distinct integer defaults. BAA1F0 stores the engine-domain value. BAA250/BA6DE0 name hashing yields Default=4E7019C2, Normal=6814338E, Mask=01E64CED; these are hash matches, not proof of technique dispatch.
- D3D9 state conversion at BC2210: 50 exact instruction anchors and five tables (40 entries) checked. Depth-test false maps to ZFUNC ALWAYS; the Z buffer is not disabled by that path. Alpha comparison ALWAYS disables testing without updating reference/function; enabled alpha reference shifts right eight bits. Blend enable also controls separate-alpha enable. Comparison, blend operation, factor, cull and stencil operation enums are mapped by original lookup tables. Actual named-parameter-to-dirty-slot dispatch and override order remain unresolved.
- 122 passes, 686 integer overrides across six authenticated packages. 27 authenticated mesh ordinary candidates; each has two stencil-write-shaped alternatives with identical raw overrides. Four FilmDirector pairs differ in effect UID. Preserve both, do not schedule sequentially or choose arbitrarily.
- Raw capture audit: 748 GUI draws in eight distinct state profiles (303 mesh, 138 ordinary 2D sprite, 278 ordinary 3D sprite, 29 stencil-write 2D sprite). All have ZENABLE=1 and alpha test disabled. All 303 ordinary meshes use LEQUAL and no depth writes. All 29 observed stencil-write draws use ALWAYS, depth writes enabled, stencil reference 0, REPLACE for fail/depth-fail/pass, color writes disabled. These are capture observations, not a reconstruction of authored mask bits.
- 54 ordinary candidate-versus-captured profile comparisons: all differ in depth-write, cull and inactive stencil-function values. Merged defaults are therefore not sufficient for exact native state replay. Candidate snapshots are inspection only; 2336 mapped state entries, not 2336 observed calls.

## Implementation
`Core/GuiMaterialState.cs`: explicit technique candidates, bounded engine-domain state conversion, raw overrides, unresolved guards, embedded observed profiles, candidate/capture comparison. `ReadMeshOrdinaryPasses` requires authenticated resource and unique recognized ordinary shape (11 no overrides, 5 blend-only, 11 alpha-function/reference). Existing stencil policy is retained.

`Inspect materials` exports all of the above. `Compare mesh depth` renders two isolated direct-target frames using the same packets and shaders, with original unmasked mesh depth test disabled versus LEQUAL enabled, both with writes off. It measures RGB differences and verifies requested shader execution counts (including masked sprites); it is not native game parity. Existing viewport default is unchanged. The projected state tables are NOT applied to GPU draws.

## Verification
`python Tests/verify-gui-material-state.py <fixtures> evidence/managed-gui-material-state.json` reconstructs and authenticates material bytes, executable anchors, capture profiles and candidate translations. Fixtures require Driver(6).exe and DSF_MM_Captures(9).zip in addition to original packages. Historical material reference regressions 11/11, SFX 9/9. Portable source checks and original ChapterSelect hashes retained. Managed parity tests authored, not executed; no .NET SDK, Windows native compiler or Direct3D device here. Full historical renderer suite not rerun.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build-ManagedOnly.ps1
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-gui-material-only
```

Next: trace callers of BC2210, named parameter slot assignment, dirty state application, GUI-specific overrides and technique selection; establish actual state ordering before applying a complete native replay policy.
