# NP5C — Final offline parity consolidation

Continues from NP5B. Four new C# acceptance groups (64 total), four new frozen reference files, a revised 57-script crosswalk and no changes to Core, Editor, Native or the build dependencies. This is a regression-only checkpoint, not a rendering fix or a passed native build.

## New acceptance groups

- **Stored scene crosscheck**: fresh legacy worker execution verified 12 eligible layer-free, mask-free reference pages across six AD packages, totaling 4,049 ordered packets and 84,324 vertices per path. The native test checks the ordinary stored and scheduled paths independently against the existing detailed oracle, including ordered object identity, texture, mode, count, UV/color and float32 position hashes. This can reveal discrepancies between the two native paths rather than hide them.
- **Action trace sequence**: fresh legacy script completed nine cases (pageIn, showArrows, retail start, explicit index behavior, edited event sound, original file protection and invalid scope/identity). Native checks compare the historical behavioral assertions with the C# interpreter and compatible-reference compiler. The retired worker transport envelope is intentionally not restored; unknown action uses the native bounded failure result instead of a worker rejection. No native game callbacks are dispatched.
- **Combined material baseline**: legacy material script completed ten cases. New native checks cover the raw Main Menu at frame 0 (163 draws, 1,842 vertices, 17 original mesh shader candidates), five zero-alpha object names, two material identities and all eligible fallback colors and geometry, plus authenticated shader pair. Combined authored Main end/selection and host overlay remain untested by this new group; these are not claimed as restored.
- **Sprite shader descriptors**: a separate focused legacy worker run with the authenticated SfxSprite dependency produced exact float32 descriptor hashes for 2,369 candidates across five pages (3,345 draws, 23,658 vertices). Each hash covers 16 constants and six local vertices with index, UV, and ARGB. Native test checks each descriptor's hash, identity, texture availability and the invariance of fallback draws when SfxSprite is added. Unlike the worker, the native preparation may expose descriptors before shader dependency resolution; GPU availability is not inferred from that. Dynamic browser fixture and interaction diagnostics remain partial.

| Sprite page | Reference candidates |
|---|---:|
| ChallengeBrowser (Main, frame 80) | 568 |
| CategorySelect_Background | 568 |
| MediaSelect | 89 |
| ChapterSelect | 112 |
| ChallengeSelect_OLD | 1,032 |

## Remaining crosswalk

48 direct behavioral/fixture mappings, 5 partial, 2 build, 2 superseded. No managed group executed here. The five partial mappings are registered button preview (file-output/interaction behavior), headless orchestration, material update (combined authored selection and host overlay), renderer smoke sequence, sprite shader update (dynamic fixture and diagnostics/GPU). The fresh full legacy headless run reached the combined edit and structural clone with hashes matching the archived report (`7b440b1f5605f6fef803269cade5f0410f704391404643de18c53fe9a61b1a91`, `90816dd8015e789ab774f8edaf45533d5e571d376fcdc57bc8850c54d48801fd`) but exceeded the execution limit during replay; that run is not counted as passed. Existing archived evidence is retained.

## Run

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- 'E:\DSFResources' "$PWD" --legacy-final-parity-only
```

Full report:

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- 'E:\DSFResources' "$PWD" --acceptance-report "$PWD\np5c-acceptance.json"
```

The original resource manifest is unchanged (13 inputs). No JavaScript, Python, or Node dependency is introduced. .NET SDK, Windows WPF and Direct3D execution remain unavailable in this container; tests have not been compiled or run. The reference checks alone do not prove native functional parity. Prefer a Windows acceptance run before expanding the migration; the remaining material/renderer/sprite integration issues can then be tackled alongside the rendering consolidation milestone, with missing parity tracked explicitly.
