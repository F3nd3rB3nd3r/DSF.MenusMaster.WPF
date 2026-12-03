# WPF animation and action authoring checkpoint — stages 226–271

This source checkpoint extends the ABI and editable-button update. The original Studio screenshots informed the animation controls and terminology; this is not a reconstruction of its original XML schema. Localization switching remains secondary. No original PC resource was modified.

## Build and use

Extract the complete archive to a fresh directory. On Windows, run `powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1` and launch `build\app\DSF.MenusMaster.Editor.exe`. The default build cleans both native and managed output and verifies the versioned native DLL ABI. Optional `-Resources "E:\Path\To\Original\Fixtures"` runs the managed parity tests and reference regression tests against authenticated PC fixtures. The existing Node.js dependency is still required. This checkpoint has not been compiled or run under Windows.

In the Animation tab, select an eligible curve and a key. The graph samples the decoded envelope, and displays the committed revision (not pending edits). Existing key time/value and eligible TCB parameters can be queued; the normal preview path reflects queued fixed-size changes. Structural insert/remove operations are standalone transactions: compile one, reselect the curve, then continue editing. Only privately owned interior keys can be inserted or deleted; endpoints remain protected. Insertion copies the following donor key's interpolation type and parameters; it does not promise to preserve the entire original curve shape. Garage streamed containers remain protected against structural insertion/removal.

In the Logic tab, choose an eligible private linear command sequence and a literal donor call from the same page. Queue the append, compile that transaction and inspect its action trace. The supported donor function names are PlaySoundEvent, SceneStart, SceneStop and SetObjectVisible, subject to ownership, argument, cache and reference checks. This is not arbitrary scripting: no arbitrary function descriptors, argument strings, branching, cross-page calls or new action containers are created. Structural appends are standalone transactions. Original command order is preserved and any required private caches are independently allocated.

## Binary details

- `Reference/src/menu_key_structure_wpf.js`: inserts a 44-byte CKeyFloat record; registers its class, adds two pointer relocations, updates predecessor/successor links and envelope count. Removal unregisters the record and its relocations, leaving unregistered storage rather than compacting the entire payload. Supported envelopes have 2–128 keys after editing, strict time order and private ownership. Ordinary PCKG/SDFF containers are rebuilt; streamed SPOI/SSIC layouts are not.
- `Reference/src/menu_keyframes_wpf.js`: sampled curve presentation and shape-0 TCB edit at record offsets +28/+32/+36. Each value must be finite and in [-1,1]. Other shapes and the fourth parameter are preserved.
- `Reference/src/menu_action_insert_wpf.js`: append to existing private linear action/event chains. Reuses authenticated descriptors and existing strings, allocates a new command and any private cache nodes, validates the rebuilt chain and original order.
- `Core/AnimationKeyStructureCompiler.cs` and `Core/AnimationKeyframeCompiler.cs`: independent managed implementations of bounded structural key edits and TCB edits. Nine expected-output oracle cases are included in the Windows parity test. The production compiler remains the reference worker until managed parity is executed.
- Existing project journals are supported; new structural transaction kinds are replayable by the updated worker.

## Verification

68 completed case records: 12 structural key tests, 9 TCB tests, 10 action insertion tests, 14 independent Python binary hash checks, 10 existing keyframe regressions, 5 compiler regressions, 8 editable button regressions. All passed. These counts include negative tests and independent cross-checks, not 68 distinct native features. XAML source contract: 66 named controls and 56 event handlers. No Windows build, GPU test, managed runtime parity or new game test executed. Full historical renderer suite not rerun this checkpoint.

Representative FrontEnd tests: append `PlaySoundEvent(1,"Menu_move")` to `newsDetailsPlaySound` (2 to 3 commands; 1 new class, 6 relocations); append `SceneStop(1,"button1_deselect","")` to existing button2 event 11 (1 to 2 commands; 1 new class, 11 relocations, 2 private caches). Both traces completed in the bounded evaluator and journal replay reproduced the output byte-for-byte. The new action insertion is not yet a managed C# compiler operation. Exact binary hashes and case details are under `evidence/`.

## Outstanding completion gates

- Stages 226–230: existing WPF foundation and versioned DLL build; this revision needs Windows build verification.
- 231–235 / 256–260: additional managed compiler port and runtime parity; JavaScript/Node removal is incomplete.
- 236–245: actual GPU diagnostic results, shader/material parity and native framebuffer composition remain open; unchanged in this pass.
- 246–250: new curve authoring is implemented for private 2D curves, but Windows interaction and native behavior need testing. Shared envelope cloning, general 3D channels and complete authoring remain open.
- 251–255: bounded insertion adds real authored calls, not arbitrary new scripts or general action construction.
- 261–270 / 271: earlier ninth-button test established actual in-game page navigation; persistent label visibility still needs the A/B/C diagnostic results, generalized cloning and in-game acceptance. The new editing operations have not been tested inside the game.

Keep the original game resources backed up. No changes were made to the earlier offline button proof or the label diagnostic variants. Do not treat successful offline parsing or headless traces as native execution proof.
