# v0.59.0 — Material and shader reproduction

Baseline: v0.58.0. PC retail WPF editor; no new native ABI or script runtime. This release extends managed shader eligibility, not measured framebuffer parity.

## Stock mesh alpha

The historical stored-packet material oracle rejected 35 Online-page voice-chat meshes. Independent raw model decoding identifies three exact model payloads with two referenced alpha words above 1.0 per model (1.00046706199646 and 1.0000067949295044). Their material and both original shader stages match existing authenticated profiles. The new MeshPreviewColors policy requires matching model and material identities, complete Float32 vertex / UInt16 index payload hashes, finite coordinates, and narrowly bounded overshoot for these three exceptions. Other out-of-range data remains rejected. Original values are passed through to the shader rather than clamped before interpolation. Ordinary in-range eligibility and existing shader authentication remain unchanged.

Historical stored-profile coverage: 3,943 / 3,978 candidates. The 35 newly eligible candidates account for 27,990 expanded vertices. Projected coverage is 3,978 / 3,978 for that specific historical reference set (Online 1,660 / 1,660), not all possible meshes, all frames, or measured GPU accuracy. The reference join and raw data are independently verified; managed dispatch remains unexecuted here.

## Private material equivalence

The private resource-fork compiler assigns new material UIDs. Previously such materials were excluded by the stock candidate whitelist even when only their name and UID changed. A separate preview-only alias policy now derives the expected private UID and reconstructs the complete MACO container from the authenticated stock donor, requiring exact equality including pass headers, parameters, layout and padding. It requires unique material identities in the same renderer parent. It does not extend the authoring whitelist, authorize new shader bytecode or treat edited render states as equivalent. Unchanged forks and geometry-only edits can qualify; state-edited materials stay on fallback. Diagnostics expose recognized aliases.

Five independently reconstructed historical outputs: two unchanged forks, one geometry-only edit (eligible), one combined geometry/material edit and one material-only edit (rejected). All five reproduce their original output hashes. No export/compiler binary behavior is changed.

## Unresolved material passes

Raw MARH headers match the frozen material oracle. The seven unclassified pass instances all use technique 0x81a34b93: four boxmap material instances (effect 4af6eaab64000000) and three destination_marker instances (effect 0bbbc3a464000000). These are textured families, not ordinary 2D mesh passes. Their execution semantics are not assigned speculatively; all seven remain unresolved pending camera/composition evidence.

## Validation

Independent Python oracle `verify_material_reproduction.py` reconstructed the stock profiles and five private outputs twice, with identical reference JSON. The enhanced check also authenticates the Online material chunk and original pixel/vertex shader bytes and checks the raw material pass headers. Regression group `Stock mesh alpha and private material preview` and the existing `ManagedMaterialTests.Run` now contain the new expected descriptors and guards. Historical material reference retained unchanged. Managed build, regression execution, WPF, GPU and in-game validation are deferred; no performance measurement. Historical acceptance coverage: 117 groups previously passed across earlier runs; 129 total now, 12 newer groups pending, and changed historical material regression needs rerun. No claim of fresh full-suite success.

Optional later PowerShell test (run from project directory):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('Stock mesh alpha and private material preview','ManagedMaterialTests.Run')"
```

Next: v0.60.0 layer composition and blending; investigate nine historical schedule fallback pages and preserve explicit mask ordering and target policy. The textured material families also remain on the camera/3D workstream.
