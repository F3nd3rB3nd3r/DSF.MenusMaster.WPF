# WPF managed registered-button proof update

Scope: retail PC AD FrontEnd only. Builds on Managed Structure Update. The previous JavaScript implementation remains the production path until the managed tests have run. Native button label visibility and in-game acceptance are still unresolved.

## Managed compiler

`Core/RegisteredButtonProofCompiler.cs` implements an authenticated parameterized **donor recipe**, not a general-purpose hierarchy serializer. The recipe (`Core/SettingsDonorRecipe.json`, embedded in the core assembly) was extracted from the existing reference serializer's successful Settings donor output and traced indexes. It contains the canonical appended payload, the original-word write plan, ordered metadata deltas, variable string spans, string-length fields and dynamic index entries. It is not a full prebuilt FCHUNK or a lookup table of allowed outputs. The managed code computes new variable-size allocations, addresses, pointers, name hashes, index order, destination references, position fields and CHNK/SDF tables for the requested parameters. It does not invoke Node.js or load a reference output during compilation. It strictly requires the original FrontEnd SHA-256 and exact donor SDF SHA-256. It checks bounds, names, original anomaly preservation, package reparse, all original object identities, geometry, cloned label, scene/event counts, and navigation.

The supported clone includes all six visual objects, button header and 16 events, private expression/cache records, two selection scenes and wrappers, resource node and text resource, M/D render memberships, reset records and initialization SceneStop command. Reference donor graph analysis is still necessary when expanding to other profiles. The managed code only supports the known original Settings donor; no arbitrary source button, multiple clones, altered-source cloning, or generic hierarchy compiler is claimed. Name 2–25 printable ASCII identifier characters; label 1–64 printable ASCII characters excluding ID: prefix; unique same-SDF destination; finite coordinates within +/-2. The managed compiler deliberately rejects the zero/zero position because the existing donor reference preserves a nonzero-translation flag. No game code was changed.

## Project journal

`DSF-MM-PC-WPF-PROOF-1` now has a managed source implementation. The proof must be a standalone first transaction, never allowed in an ordinary project journal. Every intermediate hash and size is verified before the next operation. `LayoutPropagationCompiler` adds the authenticated text-root reset profile: verify original base/reset equality, private reset storage, exactly two static position channels, correct button binding, scene propagation required, no unverified scale or deletion of the proof root. Fixed position, navigation and stored text operations then use the existing managed compiler paths. The original Stage 225 ordinary journal path remains unchanged in scope.

## Evidence executed here

Four JavaScript references generated, then a Python reconstruction matched each complete FCHUNK byte-for-byte; each passed the existing independent wire/graph audit (86 first-SDF pages and all unrelated chunks, 6 added objects, 16 events, 20 scenes, 21 wrappers, 2 render lists, 2 resource indexes, 41 start commands, 116 added class registrations, net 493 relocations, 62 changed original words). One original anomalous relocation was preserved; no new invalid relocation. The historical two-transaction proof's final SHA-256 was also reproduced independently, using the existing donor proof followed by separately reconstructed position/scene/reset, navigation and label edits. XAML source contract passes (73 named controls, 61 handlers). This is not an executed C# test or native test.

| Case | Expected output SHA-256 |
|---|---|
| Default | `3270c869617501ca93c9d7244b09141b833749bc045b56e76d8d7f81c942df70` |
| Longer custom name and label/destination/position changes | `f4413cfe5bb20031286e33c186d75f0168f2cd64c15065cdc672b9462164f82f` |
| Minimum name and label length | `fb9cc65d375e47c8f6bfa35a1b9a65acd85d7f8b8c03a5395ddbb282f1d30cc9` |
| Maximum name and label length | `f9b6a14ff21b1920989e7f420f1ecacc0d8e0af8b548ecbb377c2e0eb6497874` |
| Historical proof plus edit transaction | `50bb64c45f4ef3767be1cd38bbc816f69838fb0f796d72181bd6d8bbff867c4b` |

## Managed tests (authored, not executed)

Five positive parity cases and 16 rejection cases in `Tests/RegisteredButtonTests.cs`. The dedicated command requires only the exact original FrontEnd fixture and the .NET SDK; no GPU or Node.js runtime is needed for this command.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --button-proof-only
```

The full parity runner also invokes the new tests. Reference extraction can be reproduced with `Tests/trace-registered-button.js <original-file> <output-prefix> [options-json]`, generating default/long/short/max outputs with the options from the verification JSON, then `python Tests/verify-registered-button-recipe.py <original-file> <trace-directory>` (use `--regenerate` to intentionally regenerate the recipe). Reference trace instrumentation operates on an in-memory copy of the source module, not the production reference code.

## Remaining work

- Execute the managed C# tests, fix any compiler/runtime parity failures; native Windows rendering/game validation remains separate.
- Generic donor discovery and dynamic cloning of different button/visual/scene profiles, multiple button clones, broader resource creation and generalized logic compilation remain unsupported.
- Rendering preparation still uses Node.js; independent rendering preparation and framebuffer composition are the next large areas. Production export unchanged. Persistent custom-button label visibility unresolved.
