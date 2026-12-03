# WPF checkpoint — managed logic and resource bindings

Scope: retail PC Menus Master, existing stages 231–235, 251–255 and 256–260. Baseline: Resource Compiler Update. No game assets are bundled. The previous renderer and production Node reference backend remain in place.

## New functionality

- `Core/LogicCompiler.cs`: independent authenticated AD logic traversal, numeric and comparison changes, cached conditional page destinations. The reference audit covers 297 pages, 108,521 page-scoped expression occurrences (including repeated global actions), 75 writable conditional branch rows. 22 actual reference exports cover six integer, six float, six comparison and four conditional destination changes. A byte-literal path exists but no eligible real byte example was found.
- `Core/NativeLogicCatalog.cs`, `Core/LogicReferenceCompiler.cs`: 213 distinct callback names, existing string and named-variable reference edits, private cached DoAction redirection, compatible function and whole-call substitutions. Five reference cases include Menu_select to Menu_move and SceneStop to SceneStart.
- `Core/ActionAppendCompiler.cs`: bounded managed port for appending an existing same-page literal donor to a private linear local action or button event. Supported donor names: PlaySoundEvent, SceneStart, SceneStop, SetObjectVisible. The two reference tests add six or eleven relocations, respectively, and one class registration each. Ordinary CHNK/FCHUNK only, not streamed SP. The implementation is not an arbitrary expression assembler.
- `Core/SpriteRebindCompiler.cs`, `Reference/src/menu_sprite_rebind_wpf.js`: compatible existing 2D resource reassignment at CObjectSprite+0xBC. Requires matching native size, UVs and vertex colors; no unsupported constraints, cross-segment nodes or new texture allocations. 45 eligible objects across six AD packages (21 FrontEnd, 10 Online, 14 SinglePlayer). The three actual binary exports changed two bytes each inside the four-byte pointer and preserved all other parsed objects. New Resources tab controls queue this standalone operation; the existing journal verifies/replays it.
- Reference worker/compiler rejects mixed standalone structural operations. No arbitrary new resource creation, 3D rebinding, new function descriptors, or conditional-branch authoring is claimed.

## Verification

85 counted completed cases: 22 logic reference, 6 sprite rebind, 5 reference/call substitutions, 2 command append reference, 32 independent Python hash checks, 5 compiler regression, 10 action-insertion regression, 3 preview comparisons. These are tests of the reference implementation and independent Python reconstruction, NOT executed C# parity. All three preview comparisons preserve vertex counts, draw counts and bounds. FrontEnd changed 11 packets (texture and authentication-dependent meshShader metadata); Online and SinglePlayer each changed one texture packet. No new Windows GPU test. The complete historical renderer suite was not rerun. Source contract: 73 named controls and 61 handlers. The original Stage 225 journal replays byte-identically.

## Build and parity

Extract into a fresh directory. On Windows run `powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1`. For the managed parity suite use `powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1 -Resources "E:\Path\To\Original\Fixtures"`. Original game files may use the names in the evidence or their standard names without upload suffixes. The C# parity program includes 32 new expected output hashes from the reference compiler. This environment has no .NET SDK, so Windows compilation and C# execution remain outstanding. Do not remove Node.js yet.

New reference scripts: Tests/logic-parity-oracle.js, Tests/logic-reference-oracle.js, Tests/action-append-parity-oracle.js, Tests/sprite-rebind-update.js, Tests/sprite-rebind-preview.js (each takes resource directory and output JSON). Independent checks: Tests/verify-logic-rebind.py, Tests/verify-logic-references.py, Tests/verify-action-append.py (resource directory; bundled evidence as input). Actual evidence is included under evidence/. Run `node Tests/source-contract.js` for XAML contract verification.

## Remaining acceptance gates

Full managed structural sprite creation/removal, button duplication and project replay still use the reference backend. Rendering preparation and full native framebuffer composition also remain incomplete. Latest Windows build, C# parity, shader GPU diagnostics, custom button persistent visibility, generalized creation and in-game acceptance are still required. The custom button label issue was not changed by this update. Do not install unverified exports into the game without a backup and explicit testing. No new stage numbers or claims of 100% completion.
