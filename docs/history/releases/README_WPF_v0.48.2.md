# v0.48.2 — Native animation bindings and timeline editing

## Scope

Continue A (independent animation authoring) on the exact v0.48.1 source baseline. Numeric versions only. No ADD runtime workarounds, renderer changes, or new application scripting dependencies.

## Native animation authoring

Original SDF 173 scan found 591 `CbuttonParamAnimList` records across the ordinary GUI packages, including 588 records with the recurring private literal/cache profile (238 action 0, 276 action 1, 33 action 6, 41 action 7). Other profiles are not automatically cloned. These counts are structural inventory, not eligible donor counts. The strict compiler requires one local type-5 scene wrapper, one native command event of the requested ID, and a private compatible donor immediately after a command event with the same ID. It refuses to overwrite an existing animation binding. Selection and deselection labels follow observed named scenes; IDs 6 and 7 remain numeric, not asserted input mappings. There is no new direct activation-specific animation record; the existing typed callback editor can explicitly author SceneStart for a supported command event.

`Core/ButtonAnimationCompiler.cs` implements `bindButtonAnimationV482` and the named atomic resolver. It constructs the 200-byte native event, independent name, 28-byte private record and 16-byte atom, retaining only the observed same-menu reference at record +0x10. The event is inserted immediately after the matching command anchor, preserving the original command and subsequent order. All relocation/class entries are reconstructed; the compiler reparses and requires the new binding to appear in the existing authored timing reader. The unknown fields are retained from an eligible donor rather than interpreted as new flags.

The Logic workspace exposes **Bind native scene animation…** for selected registered controls. It offers local scenes and supported event IDs; the compiler is the final authority on eligibility. No donor selection is exposed. Sound/navigation behavior remains native and separate.

## Timeline editing

`Core/TimedAnimationKeyCompiler.cs` adds `timedAnimationKeyV482`. Value-only/interior edits use the existing private key path. For a moved first or last key, it proves ownership with the group-scene profile and requires original holder +0x10/+0x14 to match duration/first time. Then it writes the new duration and first time alongside the key data and reparses. Unrecognized or previously inconsistent endpoint timing is protected. The old `keyframes` and `WorkspaceAnimation.KeyStep` paths remain unchanged for historical replay; the WPF editor now uses `TimedKeyStep` for new edits. Existing insert/remove and TCB behavior is retained.

The WPF timeline adds user-selected preview frame rate (1–120), play/pause, loop and optional viewport refresh requests capped at five per second. The frame clock advances using elapsed time and the existing asynchronous workspace render path can skip requests while busy. This is diagnostic preview playback, not verified real-time native rendering. The curve canvas accepts a drag starting near a private key, updates proposed frame/value and scrub position, and stages one edit on release; the compiler rejects out-of-range or unordered keys. The curve shape itself is redrawn from committed data; this is not yet a full live curve manipulator. Playback stops when pages/scenes change or the pane unloads.

## Independent evidence

- `evidence/v0.48.2-button-animation-reference.json`: seven independently reconstructed bindings, four packages, IDs 0/1/6/7. Each case creates a new local scene first; these seven cases have empty scenes.
- `evidence/v0.48.2-generated-feedback-reference.json`: Main Menu native navigation control -> named scene -> three-key position channel on the bound text object -> both select and deselect bindings. Both bind to the same scene for structural verification, not a finished visual feedback preset. The historical control creation hash matches v0.47.6.
- `evidence/v0.48.2-timed-key-reference.json`: ten endpoint edits across five GUI packages. Each begins with an independently reproduced v0.48.0 scene and v0.48.1 channel. First key moves from 0 to 2; last key moves from 30 to 28. After both changes holder start=2, duration=26. All other payload words and existing relocation/class metadata are checked unchanged for the fixed-size edits.
- `Tests/AnimationBindingTests.cs`: two managed acceptance groups (111 registered in total). Tests cover reference hashes, reparse, event preservation, duplicate binding rejection and rollback, and authenticated replay. They have not been executed.

Focused acceptance on Windows or portable .NET 10 SDK:

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --animation-binding-only
```

Independent Python scripts are packaged separately. They do not execute the C# source. The current environment lacks the SDK and Windows/D3D runtime. Managed compilation, managed acceptance, WPF playback/drag, and native game execution remain outstanding. No claim is made that offline success guarantees game loading.

## Roadmap

A now includes the essential scene/channel/key/binding construction path. Remaining animation gaps include direct activation-specific semantics, richer initial interpolation, live curve dragging and native playback fidelity; these need validation or can be improved during integration. Next focus: B, integrated visual authoring (v0.49.0), where one authoring action creates visual objects, registers native controls and optionally binds feedback. C (generalized structural/resource authoring) and D (visual reproduction) remain outstanding. Do not spend additional milestones on historical trial-and-error Back button workarounds. Managed/runtime validation remains a quality gate before release.
