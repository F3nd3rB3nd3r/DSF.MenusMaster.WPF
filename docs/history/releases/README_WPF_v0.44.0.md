# v0.44.0 — Visual transformation controls

## Implementation

- Persistent stored-pose viewport now supports Move and Uniform resize modes. The lower-right handle projects the mouse displacement onto the center-to-corner vector. The blue proposed outline is an approximation, not an assertion about the actual authored pivot. The existing ManagedResizeScale compiler verifies the private scale profile and signed authored scales.
- The persistent Properties pane can explicitly inspect authored rotation (radians) and anchor X/Y for the current object. The new single-object query reuses TransformInfo. Read-only fields remain protected; changed fields are submitted using the existing transform2D operation. Position and scale remain separate from rotation and anchor operations, which can be grouped using the existing atomic queue.
- Arrange objects provides an extended-selection list of up to 16 drawn objects. Align left/center/right, top/center/bottom, equal-gap horizontal/vertical distribution, and alignment of the whole selection to the viewport are supported. Distribution retains outer boundaries and rejects negative gaps or unsupported boundary ordering. Ancestor/descendant pairs, cycles, duplicate/missing bounds and stale identities are rejected. The selection is local to the arrangement dialog, not a persistent multiselection in the hierarchy.
- Each proposed screen-space translation goes through the existing ManagedDragPosition inverse transform solver, including ancestor and constraint checks. The local authored fields are compiled as one existing fixed-layout row array; overlapping writes are rejected by the existing journal compiler. There is no new binary layout or speculative native behavior.
- Preview candidate is enabled by default for the inline property and viewport move/resize proposals; it can be disabled for GPU-independent numeric authoring. Batch arrangement always previews. Candidate compilation is isolated; an existing atomic draft is recreated in a scratch instance rather than appending a new outer transaction to the pending journal. A complete candidate GPU preview and explicit acceptance are required when preview is enabled. Rejection, failed preview and cancellation leave the working revision unchanged. The actual draft is rebuilt using the existing Stage path on acceptance.

## Independent evidence and verification

Six original SDF 173 packages were parsed externally and a three-object fixed-layout output was independently rebuilt for each: 18 selected original root mesh/text objects, private position/scale storage, 60 permissible payload bytes per package. Each output preserves page inventory, relocation and class tables, object identity, and every byte outside the selected position/flag and scale fields. These are base-only layout reference transactions, not actual GPU alignment measurements. See `evidence/v0.44.0-batch-layout-reference.json`.

Independent synthetic AABB math checks cover six selection alignment directions, two equal-gap distributions and two collective viewport translations. These fixtures are geometry arithmetic rather than runtime-rendered game data. See `evidence/v0.44.0-arrangement-math.json`.

Reapplied the recorded historical before/after word mutations to the authenticated originals: 24 rotation/anchor, 12 uniform scale and 16 alignment references matched their historical SHA-256 exactly. This is replay of recorded writes, not a fresh independent derivation of the propagation or geometry compiler. See `evidence/v0.44.0-historical-transform-replay.json`.

The new managed acceptance group checks arrangement math, guards, six three-object batch output hashes, rollback/replay and 24 historical authored transform outputs through the new proposal helpers. The group is registered in the complete suite (93 groups) but was not executed. Eight modified/new C# files passed a lexical delimiter-balance check only. No C# compilation, Windows WPF execution, GPU rendering, or in-game testing was possible. .NET SDK, C# compiler, Windows and D3D runtime are unavailable in this environment. Native renderer files and ABI 0x0002000C are unchanged. Existing serialization compilers are unchanged except for the additional read-only single-object transform query in TransformAuthoringCompiler.

## Build and verification

Extract to a clean directory. Build on Windows with .NET 10 SDK and the existing Visual Studio/Windows SDK requirements:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --workspace-transforms-only
```

For full acceptance: `powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1 -Resources 'E:\DSF Resources'`.

## Limits and next step

Direct scaling is uniform and local, not arbitrary width/height manipulation in world space. Rotation and anchor are numeric authored controls, not on-canvas handles. Batch alignment uses stored-pose draw AABBs and existing inverse translation, not native input hit regions, animated poses, or a full world-space transformation compiler. Batch selection is dialog-based and not a persistent viewport or hierarchy multi-select. Parent/child pairs are deliberately rejected. Rendering or animation state may alter appearance after an otherwise valid base edit. No new runtime or binary format coverage is claimed.

Next: perform a project-wide maturity audit (including implementation vs. independent reconstruction vs. managed execution and actual game validation). Prioritize managed build/test debt, critical runtime validations, general logic/channel authoring, unresolved structural profiles and concrete rendering discrepancies over further UI expansion without feedback.
