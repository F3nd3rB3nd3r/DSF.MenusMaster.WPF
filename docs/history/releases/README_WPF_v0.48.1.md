# v0.48.1 — Generalized float channel authoring

Baseline: v0.48.0. This release continues roadmap A (independent animation authoring). No GUI add-on runtime implementation or new runtime dependency is introduced. Numeric versioning remains unchanged.

## Implementation

`Core/GeneralFloatChannelCompiler.cs` implements `CompileAuthorFloatChannelV481`. It searches the authenticated target SDF's page/scene/member order for a matching object class and channel, without requiring the destination object to already have a compatible keyed curve. The donor still must match the v0.48.0 two-key linear holder/envelope/key profile and pass the existing full `PlanGroupScene` allocation and ownership checks. Donor references stay inside the same menu/SDF. All new holder, animator, envelope, key and track allocations are private. The destination object is selected explicitly by its address and name; the user need not choose a donor.

The supported channel IDs remain 0 (position X), 1 (position Y), 34 (scale X), 35 (scale Y), and 58 (sprite alpha). The supported 2D object classes are sprite, text, mesh and empty; alpha remains sprite-only. This is profile-level support, not a proof of every channel/class combination.

### New authoring operation

`authorFloatChannelV481` accepts an ordered array of 2–128 explicit Float32 frame/value pairs, plus `convertConstant` (false for creation, true for conversion). It requires a unique non-Main target scene with compatible flags, nonnegative ordered frame bounds and all keys within those bounds. Alpha values must be 0–1, and other supported values retain the existing +/-32 guard. Nonfinite, unordered, duplicate-frame and out-of-range keys are rejected. All new keys use the observed linear shape 2 and zero parameter profile. Pre/post behavior retains the observed hold profile (1/1). Holder timing fields are derived from the first/last keys rather than assuming scene endpoints. The compiler allocates linked 44-byte key records, updates envelope count and endpoints, registers the new animator and holder, and verifies the reconstructed graph and preview values.

Conversion is opt-in. It replaces exactly one existing private constant float track (type 6) in its existing list position. The old 24-byte track and four-byte value allocation are retired (no compaction); their relocation slots are removed. A retired-allocation check ensures no live metadata or pointer targets those spans. Neighbor tracks and scene membership remain in place. Shared/unknown or already-keyed tracks cannot be converted.

Both address-based and named atomic journal forms are supported. The prior `createFloatChannelV480` implementation and its original key/scene fixtures are retained byte-for-byte, with shared dispatcher changes restricted to recognizing the new operation. Historical journals are not migrated.

### WPF integration

The Animation pane now uses the new authoring operation. It retains endpoint value inputs for a simple two-key curve, adds an optional multiline `frame,value` input (one pair per line), and an explicit conversion checkbox. Blank explicit-key input uses the selected scene's endpoints. The checkbox is reset when changing page context. There is no donor selector. The existing timeline and key editing tools are unchanged. Continuous playback, direct key dragging, generalized scene profiles, and native button animation binding remain outstanding. The historical endpoint-edit operation does not recalculate holder timing; this release ensures timing only at initial authoring/conversion and does not change historical key-edit journal behavior.

## Independent verification

Five input packages were authenticated against their existing v0.48.0 source hashes. The Python reference reconstruction (not the managed compiler) produced:

| Package | New channels | Constant conversions |
|---|---:|---:|
| GUI_FilmDirector | 2 | 1 |
| GUI_FrontEnd | 3 | 1 |
| GUI_Online | 2 | 1 |
| GUI_Permanent | 2 | 1 |
| GUI_SinglePlayer | 2 | 1 |
| Total | 11 | 5 |

Ten new four-key curves were reconstructed on objects without a matching same-object donor, with donors on other pages. These cover positions and scales on sprites and meshes. The additional FrontEnd sprite-alpha stress fixture contains 128 explicit keys over frames 1–28 within a 0–30 scene. Five conversions contain three keys each, including text position and sprite alpha. The independent reparser checked the track/envelope/key chain, holder and animator registration, preserved original words outside explicit writes, exact Float32 frame/value sequence and absence of live references into retired allocations. Five historical scene-creation setup hashes were reproduced. An additional strict original donor/target audit verified all 16 cases against the relevant allocation shapes and owners. This is not a proof of runtime animation playback.

Reference files:

- `evidence/v0.48.1-general-channel-reference.json`
- `evidence/v0.48.1-conversion-reference.json`
- `Tests/GeneralFloatChannelTests.cs`

The managed regression groups check reference hashes, key interpolation, curve exposure to the editor, historical scene setup, preservation of track counts, duplicate/invalid edit rollback and authenticated journal replay (including named replay where identities are unique). These groups are registered but have not been executed. The environment has no .NET SDK, Windows WPF runtime or Direct3D execution capability. No claim is made that the C# source compiles or that the game loads the generated output.

Focused managed acceptance command:

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --general-float-channel-only
```

## Scope and next steps

Same-SDF donor search removes the same-object restriction. It still requires a matching observed class/channel profile and ordinary SDF 173 container. The independent cases use existing original target objects without a compatible donor; a full generated-object-to-animation workflow remains to be validated. Main-scene conversion, arbitrary channel types, non-linear initial keys, integer/string authoring and streamed/SDF 171 reconstruction remain protected. The next roadmap A work should focus on native button animation bindings and integrated animation preview/editing, then advance to B (visual toolbox), C (general structural/resource authoring) and D (visual reproduction). Preserve the ADD01–86 handover as evidence, not runtime workarounds. Managed execution and game validation remain cross-cutting quality gates.
