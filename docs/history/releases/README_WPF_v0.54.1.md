# v0.54.1 — Guarded private mesh geometry and material state editing

Baseline v0.54.0. This release adds a bounded **fork-and-edit** operation, not unrestricted mesh authoring. The existing independent mesh/resource fork is executed first; that verified private allocation is the ownership proof for fixed-size edits. Existing journal semantics and historical v0.54.0 hashes remain unchanged.

## Supported profile

- Referenced vertex indices only, with up to 1,024 unique vertex edits in a transaction. Each vertex consists of six Float32 words: X, Y, R, G, B, A. Position and color may be edited independently. Color is normalized to [0,1], position is finite and bounded. Model bounds must remain exactly equal to the donor, since native model bounding metadata has not been fully characterized.
- Triangle index lists, topology, winding and original bounds are preserved. Previously nondegenerate triangles must keep their orientation and at least 1% of their original signed-area magnitude; previously degenerate triangles must remain degenerate. Arbitrary reshaping, inserting vertices, index editing and externally imported geometry remain protected.
- Up to 16 unique material state edits. Existing decoded type-11 `MARP` overrides only: `rs_cullmode` (0–2), `rs_alphafunc` (0–7), `rs_alpharef` (0–65535), `rs_alphablendenable` (0–1). Existing ordinary (`0x4E7019C2`) or stencil-test (`0x6814338E`) passes only; stencil-write, missing and unknown parameters are protected. The resulting engine-domain state plan must translate successfully. Values are not D3D9 enums.
- Only the new private `VXDT` payload and the selected private `MARP` value words may change. The new private model's geometry pools and material must have no other known model consumer. The original model and authenticated material set are verified after edits. Shader bytecode, original resource leaves, private index data and serialized SDFs are not modified by the edit stage.
- The operation rejects no-op edits and invalid, duplicate, nonfinite, unreferenced or out-of-range values. A fresh resource name and authenticated donor are required. It does **not** reopen an arbitrary existing fork in place. Subsequent iterative editing of a fork will require explicit journal provenance and ownership validation, or replacing the staged original operation.

## WPF and journal

Objects tab → select a compatible `CObjectMesh2D` → enter a unique private resource name → Load donor vertex → adjust X,Y and/or RGBA → Stage vertex edit. A blank vector leaves the respective components untouched. Stage multiple vertices before applying. For material overrides use **List eligible material states**, enter pass index, parameter and unsigned value, then **Stage material state**. Finish with **Fork and apply staged edits**. All changes form a single journal operation; final validation runs at commit. Use **Clear staged mesh edits** to reset the batch.

Standalone `meshForkEditV541` fields: `sdf`, `page`, `object`, `name`, `resourceName`, `vertices`, `states`. Each vertex row has `index` and optional `position` (two values) and/or `color` (four values); each state row has `pass`, `parameter`, `value`. Named atomic form uses `block`, `page`, `op`, `object`, `resourceName`, `vertices`, `states`. Previous v0.54.0 fork remains available.

The new material is intentionally not authenticated for original GPU execution. Geometry/color are represented in the existing fallback pipeline; native material state changes cannot be claimed to produce the same preview or in-game effect. The UID generation and loader compatibility limitations from v0.54.0 remain. The first state fixtures exercise only `rs_cullmode` on the donor's stencil-test pass; other allowed override types are implemented but not independently demonstrated here.

## Independent evidence

`evidence/v0.54.1-mesh-edit-reference.json` records three independently reconstructed outputs after reproducing both historical v0.54.0 forks (four stage hashes). The second execution produced identical evidence. The edits preserve complete original renderer entries, private indices, model bounds and all serialized SDF bytes relative to the verified forks.

| Fixture | Referenced vertices edited | Material overrides | Changed 32-bit words | SHA-256 |
|---|---:|---:|---:|---|
| Underline, combined | 1 | 1 | 5 | b7e25717e4453242d3e0d4369ff22974be541a026bd2a2bc72fcc88a3766ac44 |
| Underline, material only | 0 | 1 | 1 | 45bdd95e0c1f072ad12cf3b3c2ef6a5f004391bf9470731774a1952ba3c917a6 |
| Selection, geometry only | 2 | 0 | 8 | 7971d7c679f659789c2fea2ed829bed2c878d88fbe5aa866abb874c05171f370 |

All three outputs are 30,212,096 bytes. The editing stage does not increase size beyond the original private resource fork. These are separate fixtures, not three accumulated edits to one package.

## Focused Windows validation

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -Resources 'E:\Games\Driver San Francisco Hook Test' -Group 'Private mesh geometry and material state editing'
```

The new managed acceptance group checks all three independent digests, direct and named atomic journal forms, original source geometry and material parameters, expected private vertex values, unchanged bounds/indices, no GPU authentication expansion, replay, and nine rejection cases. There are now 122 acceptance groups. No .NET SDK or Windows runtime is available in this environment, so managed compilation, managed test execution and native game loading remain unverified. Use the focused group rather than the entire suite.

Next priority: cross-package dependency transfer, then SplitScreen structural authoring. Arbitrary private mesh re-editing, compact pools, general material/shader authoring and native validation remain open.
