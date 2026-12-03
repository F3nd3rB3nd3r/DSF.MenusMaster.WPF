# Managed shader pass and constant reconstruction

This is a full cumulative source checkpoint after Managed Material and Composition. It retains the previous X8/A8 composition modes and native ABI 0x00020002. No game files are modified. Runtime paths remain Node-free in the managed-only configuration; JavaScript and Python are retained for offline evidence.

## FilmDirector and resource authentication

The normal mesh effect `3d53b8e264000000` and FilmDirector alternate `ae7b78d364000000` contain identical PS3 and VS3 programs (1692 and 1004 bytes respectively), identical GPVD and GPPM records, but GPTS words 1 and 2 differ. This is evidence for an equivalent shader **candidate**, not identical native technique dispatch. `Core/VerifiedMeshProfiles.json` contains 3 exact GPCH fingerprints and 12 exact MACO fingerprints. `RenderMaterials.cs` validates unique resource UIDs, chunk lengths, full hashes and exact shader program hashes before accepting the bounded unmasked mesh profile. Modified SDF contents no longer invalidate unchanged shader/material resources. The two existing ChapterSelect experiment binaries were independently authenticated with the same five eligible material UIDs as stock FrontEnd. No fix to their game lifecycle is implied. Unknown or duplicate resource UIDs or altered chunk bytes fail closed for original shader eligibility.

In the stock stored-pose audit of 297 pages, 3943/3978 mesh draw packets (773172 index-expanded vertices) qualify, versus 3228 previously. FilmDirector contributes 715 newly eligible packets and 146181 vertices. 35 Online draws still fail eligibility. The production legacy JS reference remains unchanged; the bounded reference oracle's eligibility rules were extended for this checkpoint.

## Material pass metadata

`Core/ShaderPassMetadata.cs` decodes GPVD, GPPM and GPTS, scans aligned SM3 streams within GPUS, parses CTAB constants including register sets, types and default words, and retains comment/definition metadata. Inspect materials now exports this information and a conservative material-to-register binding catalog. The independently audited original six GUI packages plus SfxSprite and SfxMisc contain 152 effects, 304 programs, 665 named CTAB constants, 2905 GPPM records, 1801 GPTS records and 477 embedded definitions. Across 122 material passes, 14 direct float4 bindings and 14 texture-to-sampler bindings can be resolved by exact names/links; 876 remaining parameter records are unmapped. These are inspection bindings, **not automatically applied to native draws**.

The 27 eligible materials each contain four passes. Raw serialized shapes (not native dispatch schedules):

| Technique | Shape | Count |
|---|---|---:|
| `0x4e7019c2` | ordinary-shaped | 27 |
| `0x01e64ced` | stencil-write-shaped | 27 |
| `0x6814338e` | stencil-test-shaped | 27 |
| `0xf252e434` | stencil-write-shaped | 27 |

Do not interpret the serialized render-state enum values as D3D9 enums or schedule all four as consecutive draws. Native dispatch has not been recovered.

## Mesh preshader

The authenticated PS has a PRES payload SHA-256 `909d9a395b2c623d5d2fd388f13c7945e7ff05afbc7a4c4f8388ad29bd6f0ac6`. `Core/MeshPreshader.cs` decodes its 12 double literals and 7 ADD/CMP instructions. For the candidate integer selector m (0..5), its outputs are b0=(m<0.5), b1=(m<1.5), c2.x=m-4.5, c3.x=m-3.5, c4.x=m-2.5. Native renderer now supplies these values instead of arbitrary sign-only branch constants. The actual host input binding for the selector is still unverified; integer modes retain their previous branch selection. Shader arithmetic is evaluated separately from the clamped CPU fallback; 178 of 576 independent test colors produce an out-of-range raw channel. SM3 destination modifier is partial precision, not explicit saturation. GPU precision, target conversion, alpha blending and native state dispatch require validation.

## Executed offline checks

- Independent GPCH/CTAB audit across 8 authenticated original packages, 122 pass bindings and 4 hash/duplicate policy rejection cases; 2 actual modified files retained their authenticated profiles.
- Independent bounded SM3 and PRES interpreter: 19 threshold cases, 576 pixel cases and 15 vertex projection cases. No GPU execution.
- Updated stock mesh packet oracle plus Python independent binary check: 3943 packets and 773172 vertices across 297 pages. Existing six synthetic alpha metric checks retained.
- Historical material reference regressions 11/11, SFX regressions 9/9, 11 static checks, XAML 73 named controls and 62 handlers, 22 required native exports.

New managed parity suite (authored, not executed):

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-shader-pass-only
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-material-only
```

The shader-pass suite needs all six original GUI packages and the original SfxSprite/SfxMisc dependencies, named as in the evidence or using plain names. It includes metadata, register links, preshader thresholds/colors, modified journal outputs, and rejection tests. The managed-only build with `-Resources` runs the focused suite. Build as usual with `Build-ManagedOnly.ps1`. No C# compiler, Windows SDK or Direct3D GPU execution was available here. Full historical renderer suite not rerun. No in-game testing performed. Remaining work: native technique dispatch, mapped render states, mask pass execution, HDR/postprocessing and real framebuffer validation. No new percentage estimate is asserted.
