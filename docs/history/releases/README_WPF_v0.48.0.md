# v0.48.0 — Independent scenes and initial float-channel authoring

Baseline: v0.47.6, 719 files. Retail PC only. The A–D roadmap is unchanged: A animation, B integrated visual authoring, C generalized structure/resources, D visual reproduction. This release advances A; B–D are not implemented by this update. Numeric versioning is used; v0.47.7 was deferred intentionally.

## Implementation

- `Core/SceneCreationCompiler.cs`: creates a non-Main named scene, independent name storage, private type-5 playback wrapper and timing node, and expands the page wrapper array. The scene uses the page's existing object container and animator registry. New scenes use the next serialized index at +0x120. Original wrapper-array relocations are retired; incoming references are checked. The automatic donor resolver searches the same SDF, validates the exact observed empty-scene scalar profile and preserves the existing scenes. Scene record 304 bytes, wrapper 28, timing node 36. Name 1–80 ASCII letters/digits/underscore; finite frame range 0 <= first < last <= 100000. Existing callback target validation can resolve the new name; runtime playback has not been demonstrated.
- `Core/SceneFloatChannelCompiler.cs`: first two-key linear float channel profile on a selected existing object. Automatically locates a compatible same-object donor in another scene on that page. It creates private track, animator, holder, holder value, envelope and two keys. Appends missing scene membership and new track/registry links. Reconstructs holder timing from the observed duration/start profile and verifies the new curve using the existing reader. Key times use the scene boundaries. Position 0/1, scale 34/35 and sprite alpha 58 are supported when an observed donor exists. The previous reader/compilers are retained unchanged. Existing channels cannot be overwritten by this operation.
- New journal operations `createSceneV480` and `createFloatChannelV480`, including named atomic resolution. Historical operations unchanged.
- Timeline UI: scene name/start/end, create scene, selected scene and hierarchy object, channel type, first/last values and create linear channel. This is source integration, not a validated WPF interaction. No donor selection exposed.
- Two registered acceptance groups, focused flag `--scene-creation-only`. Tests cover reference hashes, scene and channel identity, sampling, duplicate rejection, atomic rollback, named scene sequence and replay. Managed execution remains untested.

## Independent binary evidence

11 ordinary SDF 173 blocks, 278 target-page registration shapes, 14 strict scene donors across 7 blocks. The 231 pages in the donor-containing blocks are potential targets under the registration profile (not individually reconstructed). Four other blocks lack a strict same-SDF donor. 67 non-Main empty scene occurrences were seen in the initial inventory. SplitScreen SDF 171 and streamed menusmaster.sp remain excluded.

10 scene outputs: two sequential creations per package (FilmDirector, FrontEnd, Online, Permanent, SinglePlayer). Seven additional channel outputs on FrontEnd 360StartScreen, two objects (mesh underline and sprite logo); all five listed channel IDs represented. Existing memberships/registrations are preserved, repeated channel insertion and private envelope ownership verified offline. These are Python-generated reference outputs and not results from the C# implementation. No game execution or GPU rendering performed.

Reproduce using the separate offline verification archive, with `DSF_RESOURCES` and `DSF_EVIDENCE` set. `verify_scene_creation.py` and `verify_scene_channels.py` output the reference JSON; `audit.py`, `verify_conditions.py`, and `verify_variables.py` are helper dependencies, not runtime dependencies of the editor. `scene_audit.py` is an optional verbose inventory script.

Windows acceptance:

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --scene-creation-only
```

## ADD research integration

The supplied handover is archived verbatim as `evidence/GUI_Addons_ADD01-86_Research_Handover.md`. It is supplemental user-provided evidence, not newly reproduced research. Visibility and input eligibility remain distinct; native eManual controller semantics are not equivalent to cloned data. ADD84's startup failure despite offline parsing reinforces the runtime validation gate. ADD79's background discrepancy may be native composition, not a material issue. No experimental Lua framework, timeout workaround, or namespace changes are included. No native renderer change.

## Remaining A–D work

A: broaden donor-free channel creation using established structural profiles, support arbitrary initial key lists, constant-to-keyed conversion, independently authored event playback binding, continuous timeline playback, and graphical editing. The current operation requires a compatible existing channel on the same object and is not sufficient for arbitrary new objects. B: integrated canvas toolbox and native control/visual placement. C: generalized page/registration and resource authoring, cross-SDF, SplitScreen and streamed wrapper. D: measured game capture comparison, composition classification, rendering corrections and performance. Managed compilation and full native execution are outstanding across the project; reference hashes alone do not prove compatibility. Next numeric release: v0.48.1.
