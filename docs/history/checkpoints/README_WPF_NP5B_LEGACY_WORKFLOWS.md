# NP5B — Legacy workflow and rejection parity

## Scope
Continues from NP5 (486 files). The native-only architecture remains intact. General rendering consolidation is deferred. This update adds six acceptance groups (60 total), two C# test files, two frozen JSON/crosswalk files, and a selected-page authored quad diagnostic. No native renderer, shader, material, binary compiler or dependency changes. The quad diagnostic is optional and is recorded by the scheduled WPF preview export; it does not change hit selection or draw data. It is not game-native hit testing and does not restore all legacy invisible interaction bounds.

## New acceptance groups

| Group | Coverage |
|---|---|
| Legacy action append sequence | Two authenticated transactions, independent author/replay hashes, original and post-append local calls, event call/request, protected target/donor and mixed standalone rejection |
| Legacy animation and mixed editing | Historic logo keyframe edit and mixed layout/navigation/key transaction exact hashes, four invalid key/curve inputs, invalid navigation, prepared packet hashes before/after/restoration |
| Legacy structural key round trips | All five ordinary PC packages, insert/remove output hashes and replay, original key records, four invalid structural key inputs plus standalone restriction, streamed garage container rejection |
| Legacy resource rejection and journals | UV and sprite rebinding journal replay, degenerate/out-of-range/folded UV, unknown resource, same/unknown binding, wrong object identity, two mixed standalone guards |
| Legacy SFX dependency packet invariance | Four historical pages, original fallback packet hashes and unchanged common fields with both SFX packages loaded |
| Legacy registered button preview geometry | Frame 75 prepared draw counts, new/original root and cloned area quads, six non-overlap checks, independent selection members, optional collection leaves draw stream unchanged |

Tests use exact original hashes and known eligible positive controls before negative mutations. Legacy standalone guard scenarios are tested with a distinct competing standalone operation because the C# journal schema permits just one property of each name, not repeated worker edit-list entries. Unknown identity lookups in the current core throw LINQ InvalidOperationException; the acceptance helper permits its standard no-match diagnostic only for designated lookup cases. This can require adaptation if a localized .NET runtime supplies a translated exception message. No generic exception catch is counted as a pass.

## Executed reference-side checks

The retired worker was run outside the active tree. Node.js is not needed to build, test or run this release. The following reference checks completed:

- Regenerated the historic logo edit; exact SHA `ff96743590ed22deed0e2e7a42000c61c21fa50b8103ef48e9d7d6214fca5645`. Independently applied the two archived binary word changes to the authenticated original and reproduced the SHA.
- Compared original, projected edit, compiled edit and restored original common packet hashes. Preview projection matches compiled geometry in this reference case. 163 packets / 1,842 vertices before and after, positions change and UV/color hash remains unchanged.
- Reproduced combined layout/navigation/keyframe journal SHA `77e965447a2be36650edda48562caba20996118837acbea838eabbf16c75f5f0`.
- Reproduced two action append journal intermediate hashes `192b4077cee53b413042fec38bff730afb0cf11cc9b953209466b547d9cd19ef` and `3fcf75913d600d814ffad3cd94a827f8525c2a6ba088575f428485c3dbbe637a`. Verified reference local action calls grow from 2 to 3 with appended `PlaySoundEvent(1,"Menu_move")`; event calls include `SceneStop(1,"button1_deselect", "")`.
- Recovered exact protected shared-envelope and streamed garage curve identities from original data.
- Reproduced unchanged reference fallback packet streams with and without SfxMisc and SfxSprite (excluding the added sprite shader descriptor):

| Page | Draw packets | Vertices | Original 2D candidates |
|---|---:|---:|---:|
| Main Menu | 163 | 1842 | 138 |
| ChallengeBrowser | 891 | 6789 | 161 |
| MediaSelect | 212 | 2385 | 58 |
| PC_Settings | 115 | 1944 | 88 |
| Total | 1381 | 12960 | 445 |

- Reran legacy registered button preview script; all eight report records exactly matched archived JSON, including 180 draws / 1992 vertices and six non-overlapping original area quads. C# comparison uses a 0.05 pixel corner tolerance, with separate no-overlap checks.
- Authenticated FrontEnd and all six additional inputs used by the new sequence reference fixture. The remaining packages for the structural test use the existing NP5 resource manifest and NP5 archived per-package hash fixtures; their C# round trips have not been executed.

## Crosswalk

`evidence/np5b-test-crosswalk.json` extends the prior crosswalk. Seven partial scripts now have directly mapped checks (46 direct, 7 partial, 2 build, 2 superseded). This is source-level classification, not a count of passing tests or exhaustive assertion-for-assertion equivalence. The registered button preview stays partial because native hit testing and existing-output file behavior are not fully tested. The remaining gaps include old report schema, end-to-end worker orchestration, stored-scene cross-check, combined material and renderer smoke sequences, and shader/GPU validation. The general rendering milestone remains deferred.

## Run

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- 'E:\DSFResources' "$PWD" --legacy-sequences-only
```

This runs the six new groups independently and returns a failing exit code if any fail. Use the complete suite for the machine-readable 60-group acceptance report:

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- 'E:\DSFResources' "$PWD" --acceptance-report "$PWD\np5b-acceptance.json"
```

Or build as usual with `Build.ps1 -Resources 'E:\DSFResources'` (the build's existing report path is `build/np5-acceptance.json`). Original resource names and SHA requirements are unchanged. Extract into a fresh directory.

## Limits
No .NET SDK, C# compiler, WPF or Direct3D runtime is available in this container; an attempt to reach the SDK distribution host failed DNS resolution. The new C# tests, diagnostic code, and earlier managed migration are not certified to compile or pass. Actual verification is confined to the reference worker results, independent binary hash checks and archive/source comparisons. The C++ renderer is unchanged. The prepared-quad feature does not replace live game input testing. Full shader descriptor comparison is not part of the common-field checks. Remaining native failures must be investigated when managed execution is possible; the source crosswalk should not be used to infer 100% functional parity.
