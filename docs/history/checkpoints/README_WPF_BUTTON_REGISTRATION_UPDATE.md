# WPF button registration update — Stages 261–270

This checkpoint extends the Animation/Logic Update with a narrowly guarded structural registration proof for the original retail PC FrontEnd. It is not a game-ready exporter. No native Windows build, GPU validation, or game execution was performed for this update.

## Implementation

`Reference/src/menu_button_register_wpf.js` integrates the previous detached button, visual and animation clones into the original SDF. It registers independent names, label resource and resource lookup indexes, button/event and auxiliary arrays, six visual objects, two render lists, 36 reset values, shared scene memberships, two independent selection scenes/wrappers, and eight animator/envelope registry links. Position is synchronized across six base/reset/Main-scene fields. The original `start` action receives one additional privately cloned `SceneStop(1, "button225_deselect", "")` command; the original 40 entries are preserved. This is bounded command insertion, not arbitrary action authoring.

Only the exact original FrontEnd SHA-256 `f122dea701d468424bdb07a44262aed5c2da11f34ed1688b97418853be279d28` is accepted. Original Settings remains untouched in name, geometry, label, events and destination. The output is deterministic and separately saved. Rebuilt inputs are not trusted as new editable originals. No ordinary compiler integration or new independent C# compiler operation is included in this update.

## Default proof

- Main Menu: 8 -> 9 serialized buttons, 65 -> 71 objects, 18 -> 20 scenes, 19 -> 21 wrappers.
- `button225`, `Text.button225`, label `CUSTOM SETTINGS`, destination `PC_Settings_Audio`, local X/Y 0.428/0.743.
- 16 events, four command chains, 12 render-list nodes, 36 reset values, six shared scene items, four independent scene items, eight registry links.
- 116 net added class registrations, 493 net added relocation entries, 62 changed original payload words; old index-array relocation slots retired. No new invalid relocation, one pre-existing anomalous relocation retained. Unrelated chunks byte-identical.
- Source 29,372,416 bytes; output 29,409,280 bytes. SHA-256 `3270c869617501ca93c9d7244b09141b833749bc045b56e76d8d7f81c942df70`.
- All 92 pages reparse in JS and all original object geometry is preserved. Independent Python verification checks the 86 pages in the modified SDF and unchanged other container entries. The Main scene frame 75 generates 180 draw packets / 1,992 vertices, with four omitted sprite records. The new authored area quad does not intersect the six existing authored area quads. This is not a native hit-testing test.

## Windows usage

Extract the complete source ZIP into a fresh directory. Run `powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1` (same dependencies as the previous checkpoint: .NET 10 SDK, CMake, Node, Visual Studio native toolchain). Load original `GUI_FrontEnd.fchunk`, choose Main Menu, then open **Button proof**. Enter a unique name, printable independent label, existing same-segment page destination, position. Use **Generate offline registration proof** to save a new FCHUNK and JSON sidecar. The C# handler is designed to independently reopen and verify the proof before saving and refuses overwriting existing output; its execution requires Windows validation. Pending edits or a compiled journal must be cleared by opening the original package first.

Open the resulting proof separately for read-only inspection. Load Fonts.fchunk, loc.sp, global.fchunk, select Main Menu and the individual authored Main scene at frame 75. Do not install the sample in the game yet. The combined pose and native interaction behavior are not established for generated packages.

## Verification

- `Tests/button-registration.js`: round-trip structural registration plus three rejection cases.
- `Tests/button-registration-preview.js`: eight headless checks, including deterministic output, independent custom configuration, rendered geometry, non-overlap, selection wrapper and existing-file rejection.
- `Tests/verify-button-registration.py`: independent binary verification including 40->41 start commands and private expression caches.
- Previous detached button graph test, five compiler regression cases and seven action trace regression cases passed. Stage 225 journal remains byte-identical. `Tests/source-contract.js` passed (57 named controls, 51 handlers). No full historical renderer rerun in this batch.
- `Build.ps1 -Resources <path>` includes registration tests and new C# reader parity for generated proof. C# runtime parity and updated Windows build have not been run here.

## Remaining completion gates

Full generalized cloning across pages and button classes, native scene opaque initialization words and resource registry lifecycle, native input/selection order and hit testing, arbitrary action insertion, production compiler/journal integration, C# migration (Node worker still required), complete native framebuffer composition and GPU validation, and game execution. The original `start` evaluator still stops at unsupported `ButtonEnable`; parsing the new command is not proof of execution. This proof is deliberately not exposed as a production export or as an authenticated editable source. Do not interpret the ninth serialized button as an additional verified functional game button.
