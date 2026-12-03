# Managed transform authoring update

## Scope
This update is based on the complete Managed Visual Layout Update. Adds bounded 2D local rotation and normalized anchor translation authoring to the Node-free workspace. No changes to native renderer, existing ChapterSelect experiments, or legacy reference compiler. The previous managed visual move, resize, alignment, framebuffer comparison, browser and lifecycle features remain present.

## Binary findings
The retail AD object stores authored local rotation as float32 at object +0x98. A second angle at +0x9C is not edited. The serialized CMatrix2D referenced by object +0x7C is a separated-axis identity basis (first six floats 1,0,1,0,1,1) for the investigated private profile, even in 5,939 objects with nonzero local angle. The existing renderer reconstructs rotation during preparation. Baking sin/cos into that stored matrix is not justified and is deliberately avoided.

The anchor matrix at object +0x80 is editable only when the authored pivot/anchor flag at +0x77 is set and matrix ownership, identity basis, and flags are proven. Its normalized translation fields are at matrix +0x1C and +0x20, and flags at +0x24. Flag bit 1 (value 2) is updated to match zero translation; other bits remain intact. Anchor values are not viewport pixels: preparation uses object size, scale and supported constraints.

## Bounded compiler
`Core/TransformAuthoringCompiler.cs`: `ReadEditableTransforms2D`, `ReadAllEditableTransforms2D`, `CompileTransform2D`.
- Exact original hash or replay-authenticated intermediate only; AD (173) only.
- Requires private pivot matrix, identity basis, normal profile bytes and no relative/target/bypass transform. Inline rotation slot and anchor fields checked for relocation/class/inbound aliases. Finite values bounded to ±32 radians or normalized units.
- Base-only mode writes authored fields. An animated scene or reset may subsequently overwrite them.
- Propagation mode changes only private static float32 tracks for changed channels (25 rotation, 4/5 anchor) by the same local delta. It requires one saved object record and a matching private reset value per changed channel. Rejects animated/shared tracks, missing or divergent reset channels, overlapping writes and out-of-profile fields. Does not modify animated keys.
- Reparse checks changed words, object identity, base values, matrix preservation and document counts.
- No arbitrary affine/shear matrix writing; no 3D Euler authoring, anchor rotation, or live rotation drag.

`transform2D` is a new managed standalone transaction, used with the existing managed journal hash chain. It cannot be combined with unrelated operations in one transaction. Example step:

```json
{"transform2D":{"sdf":123,"page":456,"object":789,"name":"Example","rotation":0.25,"anchor":[0.5,0.5],"propagate":true}}
```
The numbers above are illustrative, not actual target offsets. Replay this new transaction using the managed workspace; the legacy JS compiler does not understand the new operation. Existing journals retain their previous semantics.

## UI
`Rotation / anchor` in the managed workspace opens a bounded numeric tool. It displays the stored pivot matrix, provides a local angle in degrees (serialized as radians) and normalized anchor X/Y, and optionally propagates static tracks and matching reset values. A compiled candidate is reparsed and prepared for a separate preview before commit. Failed/rejected preview leaves the package and history unchanged. If an animated target rejects propagation, inspect it and deliberately choose base-only editing if appropriate. Existing `Visual layout` still provides move, uniform resize and alignment. No new screen-space drag rotation, generalized affine matrix manipulation or GPU rendering claims.

## Executed verification
- New experimental JS raw-binary oracle uses original reference reader and world-transform evaluator, not a preexisting rotation exporter. Six exact original packages, 24 new successful cases (six each base rotation, propagated rotation, base anchor, propagated anchor).
- 9,886 rotation and 8,612 anchor base-profile candidates in the reference sweep; these are overlapping object populations, not a guarantee of propagation eligibility.
- Independent Python reconstruction matched all 24 output hashes, 67 changed 32-bit words, 14 scene-track updates, 14 reset updates and unchanged original pivot matrices. Reference world matrices changed in 24/24 cases. Three actual animated channel-25 track rejection targets independently authenticated.
- 12 previous scale and 16 previous alignment binary reconstructions passed. 73 named XAML controls, 62 event handlers and 11 static/reference checks passed. Both earlier ChapterSelect package hashes unchanged.
- C# tests authored but not executed: package-wide profile counts, binary journal hash/replay, before/after reference matrix checks, invalid and unauthenticated edits, three animated-track propagation rejections and base-only cases.
- .NET SDK not available in this environment. Windows WPF build, C# execution, native GPU validation, and game tests remain outstanding. Historical full regression suite not rerun. No percentage increase claimed from unexecuted C#.

## Build and test
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build-ManagedOnly.ps1
.\build\app-managed\DSF.MenusMaster.Editor.exe
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-transform-only
```
The new test needs all six original retail menu packages, no external fonts, Node.js or GPU. It is also included in `Build-ManagedOnly.ps1 -Resources ...` and the full parity runner. The reference/independent evidence generator scripts are kept for reproducibility, not used by the published application.
