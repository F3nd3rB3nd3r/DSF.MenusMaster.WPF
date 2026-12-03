# Driver: San Francisco — GUI Add-ons Research Findings (ADD01–86)

I conducted a separate investigation into extending Driver: San Francisco's native GUI architecture alongside the MenusMaster WPF project.

This message is a research handover only. It documents discoveries and experimental results that may be relevant to MenusMaster WPF. It does not introduce new development objectives or replace the existing WPF roadmap.

## 1. Research scope

The GUI Add-ons investigation explored:

- ASI-free GUI extensions.
- Native Lua initialization.
- Additional script package loading.
- Independent SDF registration.
- GUI namespace allocation.
- Cross-namespace navigation.
- Native controller behavior.
- Input ownership.
- Additional GUI lifecycle management.
- Runtime compatibility of modified SDF structures.

The investigation used the retail PC version of Driver: San Francisco.

The reference Driver.exe SHA256 is:

`C79987B0548F7130337C3F295C8FE269E120CEDDAD55C1159E6F5CBC6AA26616`

## 2. ASI-free Lua initialization

The stock game can load a loose Lua file from:

`Common\LuaScripts\configSettings.lua`

This was demonstrated through the MissionSelector restoration investigation.

The file can initialize additional Lua functionality and register callbacks through the stock game's Lua scheduler.

The following capabilities were demonstrated without an ASI or executable modification:

- Custom Lua initialization during game startup.
- Persistent scheduler callbacks.
- Custom GUI diagnostics.
- GUI variable manipulation.
- Menu visibility changes.
- MissionSelector functionality.
- Additional GUI activation.
- Loading additional script packages.

The MS35 MissionSelector package became a working baseline for subsequent GUI Add-ons experiments.

## 3. Additional SDF registration

ADD53–73 investigated the registration of additional MenusMaster SDFs alongside the original FrontEnd namespaces.

An important breakthrough was achieved in ADD70–73 using the existing `PS3Install` namespace.

The game successfully registered three SDFs:

- `Main`
- `eManual`
- `PS3Install`

The third SDF was an independently registered GUI derived from the existing eManual structures.

The original Main and eManual SDFs were preserved.

Successful registration was confirmed in-game through:

`ADD67 START OK 3/3`

This establishes that the retail PC game can register an additional GUI SDF under at least one recognized namespace without executable modifications.

It does not establish that arbitrary namespace names or an unlimited number of SDFs are supported.

Earlier ADD68–69 third-SDF experiments were unsuccessful. The successful PS3Install registration superseded those approaches.

## 4. Independent GUI rendering

ADD74–76 demonstrated that the independently registered PS3Install GUI could:

- Become visible.
- Display its own GUI objects.
- Render text and existing visual elements.
- Receive custom title content through Lua.
- Display a selectable list of topics.
- Open topic content overlays.
- Hide the original Main namespace.
- Return visibility to Main.

The additional GUI was activated experimentally by highlighting Chapter 5 in MissionSelector.

This was a development trigger, not a required component of the GUI architecture.

Independent rendering and cross-namespace visibility transitions were demonstrated in-game.

## 5. Native visibility and input ownership are separate

ADD86 established through static analysis that GUI visibility and native input eligibility are separate mechanisms.

Relevant fields:

| Structure | Offset | Recovered purpose |
|---|---|---|
| Namespace controller | `+0x1D` | Visibility-related state |
| SDF | `+0x288` | Eligibility for certain native input queries |
| SDF | `+0x1D8` | Additional state cleared during special registration initialization |

The native visibility function is located at:

`006C4350`

The observed `Menu.ShowMenu` path changes namespace visibility but does not directly update the SDF input eligibility field at `+0x288`.

Consequently, a GUI being visible does not necessarily mean that it has full native input ownership.

This distinction is important when interpreting runtime behavior of independently registered GUIs.

## 6. Native registration-time input restriction

ADD86 discovered a special condition in the native SDF registration routine.

At `006C82C0`, the game checks a counter associated with successful SDF registration.

When the counter equals two, it executes a special initialization branch:

```asm
006C82C0  cmp dword ptr [ecx+12778h], 2
006C82C7  jne 006C82E0
006C82C9  mov edx, [ebx+8]
006C82CC  mov ecx, [edx+8]
006C82CF  push 0
006C82D1  mov dword ptr [ecx+1D8h], 0
006C82DB  call 00AB4EC0
```

The function at `00AB4EC0` subsequently writes zero to:

`SDF + 0x288`

Several native input-query functions check this field before returning input states.

The instruction sequence and field accesses were statically verified against the retail executable.

The hypothesis is that this registration-time state reset may affect the third independently registered SDF, potentially explaining why PS3Install can render while some native input operations remain unavailable.

The actual branch execution for PS3Install and its responsibility for the observed navigation failure have not been verified at runtime.

## 7. Additional recovered native functions

| Address | Recovered functionality |
|---|---|
| `006C4350` | Namespace visibility handling |
| `006C84F0` | Reference-counted namespace priority mask |
| `006CC080` | Effective controller enable-state calculation |
| `006C82C0` | Special registration-counter condition |
| `006C82D1` | Registration-time state reset |
| `00AB4EC0` | SDF input-related field setter |
| `007194C0` | Input-state query with eligibility check |
| `006CB2C0` | Controller input-state sampling |
| `006D3290` | Specialized eManual update branch |
| `007DAFB0` | Stores a performance-counter timestamp |
| `007DBA00` | Calculates elapsed time |

The native namespace priority-mask system can affect the enable state of lower-indexed namespace controllers.

The original eManual also uses a specialized native update branch that differs from the PS3Install controller path.

Therefore, cloning the serialized eManual object graph does not necessarily reproduce all of its native controller behavior.

## 8. Back navigation experiments — ADD77–78

The original eManual contains an authored `back` action equivalent to:

```text
PlaySoundEvent(1, "Menu_back");
SetVariableValue("exitManual", 1);
```

The original eManual's native controller handles the resulting return request.

ADD78 attempted to reproduce this behavior using a Lua controller that:

1. Observed the `exitManual` variable.
2. Restored Main visibility.
3. Hid PS3Install.
4. Cleared the return request.
5. Allowed subsequent reopening.

A timeout-based recovery mechanism was retained.

Runtime results:

- GUI opening worked.
- Topic navigation and content overlays worked in the earlier trials.
- Lua-controlled visibility transitions worked.
- Timeout-based return worked.
- Pressing ESC did not return to Main.
- Clicking the Back button did not return to Main.
- No successful authored return request was observed.

The failure did not establish whether the authored command was never dispatched, executed in a different context, or was not observable through the Lua interface.

The native input ownership findings in ADD86 provide a possible architectural explanation.

## 9. Back button and ordinary button differences

The original eManual uses different native classes for ordinary topic buttons and the special Back button.

| Property | Topic button | Back button |
|---|---|---|
| Native class | `CButton` | `CbuttonBackPage` |
| Action-2 event | Present | Present |
| Original authored command count | 2 | 0 |

The Back button's action-2 command list was empty in the examined structure.

Ordinary topic buttons contained explicit authored commands, including navigation and sound playback.

This suggests that some Back behavior may depend on specialized native class or controller semantics rather than exclusively on serialized authored commands.

That interpretation remains a hypothesis.

## 10. ADD84 — Expanded command authoring experiment

ADD84 attempted to attach explicit diagnostic commands to existing buttons.

Three diagnostic values were used:

- `81`: Existing page Back action.
- `82`: Ordinary topic button positive control.
- `84`: Explicit Back button command.

The authored commands used `SetVariableValue` to modify `exitManual`.

The generator produced:

- Two new typed command objects.
- Independent expression storage.
- Twelve additional relocation entries.
- 168 bytes of additional SDF payload.
- Class table extensions.
- Updated event command lists.

The original Main, eManual and PCKG chunks remained byte-identical.

The independently implemented parser successfully recovered the new command structures.

Offline verification reported:

- 23/23 Lua state-machine tests passed.
- 22/22 installation and rollback tests passed.
- 3/3 diagnostic command mappings independently parsed.

However, the game entered an infinite loading condition before reaching the Main menu.

Therefore, ADD84's expanded command serialization was not runtime validated.

The precise cause of the startup failure remains unresolved.

This is an important example of an independently parseable SDF not necessarily being compatible with the native runtime.

## 11. ADD85 — Fixed-size serialization isolation

ADD85 introduced three variants using the same ADD84 Lua controller.

### Control

The known-good GUI remained unchanged.

SHA256:

`bcea3fb6abda1ffdd68578a529708816b6513a573b1449c579e9796d3fc76049`

Active probe:

`ScriptsGUIAddon_ADD84Dispatch.fchunk`

Runtime results:

- Game startup succeeded.
- Main menu loaded.
- Additional GUI registered.
- Additional GUI opened.
- Lua diagnostics worked.
- Timeout recovery worked.
- ESC and clickable Back remained nonfunctional.

This isolates the original ADD84 startup failure away from the Lua module itself, provided the other installation conditions remain equivalent.

### Marker

The Marker variant changed a single byte in the PS3Install SDF.

| Property | Value |
|---|---|
| Absolute file offset | `0x0222B278` |
| SDF payload offset | `0x0001E244` |
| Original byte | `0x01` |
| Modified byte | `0x51` |
| Intended new integer value | 81 |

The generated file was verified to differ from Control by exactly one byte.

No new objects, class entries or relocation entries were introduced.

The user reported that the Marker variant did not work. Whether this meant a startup failure or a callback failure was not established.

### Topic

The Topic variant attempted to replace an existing three-atom expression:

```text
PlaySoundEvent(1, "Menu_select")
```

with:

```text
SetVariableValue("exitManual", 82)
```

The original topic navigation command was retained.

This reused existing expression storage without expanding the object graph.

A later binary comparison revealed an experimental flaw: the Topic variant also contained the Marker modification.

It therefore differed from Control by 12 bytes and was not a fully independent test.

The user reported that the Topic variant did not work either. The exact failure category was not established.

Neither variant provides sufficient evidence to conclude that fixed-size expression modification is universally incompatible with the game.

## 12. ADD80 — Custom menu content prototype

ADD80 created an offline custom menu prototype using the existing eManual-derived SDF object graph.

Changes included:

- Eight custom selectable entries.
- A reduced selectable topic list.
- Custom title and description definitions.
- Lua content definitions.
- Modified serialized data lists.

| Property | Original clone | ADD80 |
|---|---:|---:|
| Complete topic list | 21 | 21 |
| Selectable topic list | 16 | 8 |
| Custom selectable entries | 0 | 8 |

The original Main and eManual SDFs, relocation table and class table remained unchanged.

The independent parser recovered all eight custom entries and their corresponding topic indexes.

This prototype was not integrated into a runtime trial.

It demonstrates offline modification of existing data-list structures, not fully validated arbitrary GUI creation.

## 13. ADD79 — Animated background composition

The original eManual retained the animated cityscape background when Main was disabled.

The independently activated PS3Install GUI did not.

| Behavior | Original eManual | PS3Install |
|---|---|---|
| Main namespace disabled | Yes | Yes |
| Menu content visible | Yes | Yes |
| Animated background visible | Yes | No |

Two native calls associated with the original eManual transition were identified as timing functions:

- `007DAFB0`
- `007DBA00`

Neither was identified as a background activation function.

The `backgroundMain` page inside Main contained one scene but no decoded visual objects in the examined representation.

The eManual's `Cityscape_Play` action contained no authored commands.

The findings suggest that animated background composition may depend on native rendering or controller behavior outside the ordinary authored object graph.

No background modifications were introduced, and the exact mechanism remains unresolved.

## 14. Runtime lifecycle and add-on architecture

The earlier ADD01–67 stages developed experimental infrastructure for:

- Add-on manifests.
- Package loading.
- Native Lua startup.
- Add-on registration.
- Activation and deactivation.
- Visible diagnostics.
- Namespace merging.
- Additional script modules.
- Installation and rollback.
- Managed binary codecs and research tooling.

The successful later runtime experiments demonstrated that an additional GUI can be registered and displayed without modifying the executable.

However, the investigation did not establish:

- Unlimited namespace allocation.
- Arbitrary namespace registration.
- Fully automatic add-on discovery.
- Reliable coexistence of multiple independent custom GUI add-ons.
- Complete independent input ownership.
- Complete native controller equivalence.
- Fully validated dependency and conflict management.
- Production-ready add-on distribution.

The existing framework is experimental.

## 15. Relevant research archives

The principal archives containing the research are:

- `DSF_GUIAddons_ADD19_Archive_Only_MultiPackage.zip`
- `DSF_GUIAddons_ADD24_Startup_Framework.zip`
- `DSF_GUIAddons_ADD30_Lifecycle_Framework_Trial.zip`
- `DSF_GUIAddons_ADD36_Native_Dispatch_Research.zip`
- `DSF_GUIAddons_ADD40_Managed_Codec_Native_Research.zip`
- `DSF_GUIAddons_ADD46_Managed_Workbench.zip`
- `DSF_GUIAddons_ADD46_Clean_Runtime.zip`
- `DSF_GUIAddons_ADD47-49_Expanded_Script_Research.zip`
- `DSF_GUIAddons_ADD50-52_AD_Bindings_and_Authoring.zip`
- `DSF_GUIAddons_ADD53-54_SDF_Registration_Research.zip`
- `DSF_GUIAddons_ADD55_eManual_Composition_Research.zip`
- `DSF_GUIAddons_ADD56-60_Namespace_and_Merge_Research.zip`
- `DSF_GUIAddons_ADD61-66_Registration_Probe_and_Merge.zip`
- `DSF_GUIAddons_ADD67_Visible_Registration_Probe.zip`
- `DSF_GUIAddons_ADD68-69_Third_SDF_Trial.zip`
- `DSF_GUIAddons_ADD70-73_PS3Install_Registration_Trial.zip`
- `DSF_GUIAddons_ADD74-76_Visibility_and_Transition_Trial.zip`
- `DSF_GUIAddons_ADD77-80_Return_and_Custom_Menu_Trial.zip`
- `DSF_GUIAddons_ADD84_Explicit_Button_Dispatch_Trial.zip`
- `DSF_GUIAddons_ADD85_Startup_Isolation_Trial.zip`
- `DSF_GUIAddons_ADD86_Runtime_Ownership_Research.zip`

ADD86 contains the latest native ownership research report, ten disassembly extracts and a read-only x32dbg verification procedure.

## 16. Consolidated research conclusions

The most significant established findings are:

1. The retail PC game supports ASI-free Lua initialization through its stock startup mechanism.
2. An additional SDF can be registered alongside Main and eManual under the recognized PS3Install namespace.
3. That additional SDF can render independently.
4. Native Lua can control cross-namespace visibility transitions.
5. Namespace visibility and native input eligibility are separate mechanisms.
6. Native registration contains special initialization behavior associated with a registration counter.
7. Native namespace priority masks influence controller enable states.
8. The original eManual has specialized native controller behavior that is not necessarily inherited by a cloned SDF.
9. Serialized GUI objects may depend on native behavior beyond their authored commands.
10. Successful offline serialization and parsing do not guarantee native runtime compatibility.

The primary distinction throughout this research is between:

- Offline structural correctness.
- Static native-code verification.
- Actual in-game runtime validation.
- Unverified hypotheses.

These findings are provided as supplemental evidence for the existing MenusMaster WPF project. No additional roadmap, implementation request or development milestone is implied by this handover.