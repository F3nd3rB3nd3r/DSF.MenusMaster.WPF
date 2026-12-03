# WPF completion checkpoint — renderer ABI and editable button proof

Supersedes the button registration checkpoint. Target: retail PC only. The previous rendering/shader paths are retained; this update does not claim complete GPU reproduction or native game execution.

## Windows build / diagnostic outline fix

The reported screenshot showed `Unable to find an entry point named 'mm_set_copy_mode' in DLL 'DSFMenusD3D9.dll'`. The previous C++ source already declares this export, so a mixed/stale DLL is consistent with the symptom; the installed DLL itself was not available for examination.

Extract the complete ZIP into a **fresh directory**, close old editor processes and run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

Launch `build\app\DSF.MenusMaster.Editor.exe`. The native library is now `DSFMenusD3D9_v2.dll`, ABI `0x00020001`. The build removes generated native and managed outputs by default, checks the real x64 PE export table against all 21 required functions before publishing, verifies both copied DLLs, and prints their SHA-256. `-Incremental` is opt-in. The managed resolver loads the adjacent DLL only and validates its exports and ABI marker. If this fails, inspect the exact diagnostic and restart after rebuilding; do not copy old renderer DLLs into the new directory. Requirements and game resource names are in the historical README files.

The PE verifier was executed against synthetic x64 Windows DLLs assembled locally using clang and lld-link: 21/21 accepted and missing `mm_set_copy_mode` rejected. These DLLs are test stubs, NOT a renderer, and are not distributed. The actual Windows WPF and D3D9 build remains untested here.

## Editable offline registered button

In the original FrontEnd Main Menu, use the Button proof tab and **Create editable offline button proof**. The resulting revision becomes the current document. It can be moved (with static scene propagation enabled), relabeled, or redirected; changes compile into a new revision. Save the project journal to replay against the authenticated original FrontEnd. The new journal format `DSF-MM-PC-WPF-PROOF-1` requires the original Settings-derived proof as its first step and checks every output SHA-256 and size. Ordinary `DSF-MM-PC-225` journals retain their existing semantics. Proof root scale edits are blocked because matching reset propagation is not verified. Offline proof export has an explicit warning and cannot overwrite an existing destination file.

Example artifacts (separately supplied): `DSF_MainMenu_Editable_OFFLINE_Proof.fchunk` and its `.project.json`. The two-step journal creates button225, then changes its label to CUSTOM AUDIO OPTIONS, destination to PC_Settings and local position to (0.46, 0.78). The original Settings button remains unchanged. Both private reset positions and both static position tracks match the edited base coordinates. Output SHA-256 `50bb64c45f4ef3767be1cd38bbc816f69838fb0f796d72181bd6d8bbff867c4b`, length 29,409,280. Use Load project journal with the original authenticated source for further editing. The FCHUNK can also be opened for offline inspection. **Do not install this proof into the game yet.** The prototype is restricted to the known Settings profile; generic cloning, arbitrary action insertion, selection order repair and actual runtime activation are not established.

## Bounded action evaluator

Retail PC executable static anchors: ButtonEnable 0x00B1D190 (calls 0x00AED740 at 0x00B1D6D9; writes state byte at button+0xB8 at 0x00AED767); ButtonGetObject 0x00B1E0B0 (resolution at 0x00B1E52C, object reference +0x0C at 0x00B1E552); GetCurrentButtonIndex 0x00B10EF0 (call at 0x00B111C5, index read at 0x006DEAB0, signed 16-bit list+0x5A). The model resolves unique known list/button objects and requires an explicit selected-index fixture, rather than pretending to access live game input. It records enabled states, but does not dispatch native events or repair native selection. With explicit enableDevMenu=0 and the stored remaining inputs, original Main Menu start finishes 42 callback occurrences; the edited proof finishes 43, with the added SceneStop for button225_deselect. This is completion of the bounded trace, not full native initialization.

## Verification on Linux

- Source contract: 57 named XAML controls, 51 event handlers; 21 native exports.
- 2 PE ABI fixture checks (complete accepted, stale rejected).
- 8 editable proof/journal checks, 9 action trace cases, 5 compiler regressions, 20 renderer regressions, 11 material regressions.
- Independent Python verifier: 9 buttons, 71 objects, 20 scenes, 21 wrappers, 16 new-button events; 116 added class registrations, 493 net relocation entries, zero new invalid relocations; unrelated chunks and original classes preserved.
- No updated Windows C# or native DLL compilation, GPU test, or in-game validation was performed. Full historical suite not rerun. Reference Node worker remains required. Original game inputs were not intentionally modified; compiler and renderer tests verify source hashes.

Run relevant headless tests with `node Tests/button-proof-journal.js <original-resource-directory>`, `node Tests/action-trace-update.js <original-resource-directory>`, `node Tests/compiler-update.js <original-resource-directory>`, `node Tests/renderer-update.js <original-resource-directory>`, and `node Tests/material-update.js <original-resource-directory>`. Evidence JSON is in `evidence/`. The prior compositor, animation and structural reports remain relevant.

## Remaining acceptance gates

Latest Windows build and GPU diagnostic results, complete framebuffer composition and resource bindings, independent C# parity/migration, generalized button and hierarchy creation, arbitrary new actions and native game acceptance remain open. No new stage numbers have been introduced.
