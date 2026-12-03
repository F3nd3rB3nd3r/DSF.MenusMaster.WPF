# v0.94.1 — Resource browser mesh and material editing

Baseline: exact v0.94.0 archive (999 files), verified byte-for-byte before changes. Retail PC AD only. Existing native renderer, localization code, mesh compiler and journal dispatcher remain unchanged.

## Implementation

- Select a supported `CObjectMesh2D` on an AD page; open **Resources** or **Appearance / resource → Browse / edit resources…**, then **Edit target mesh / material…**. The browser starts on the mesh inventory for mesh selections. The action always targets the selected hierarchy object, not an arbitrary material row from a dependency.
- Inspect the registered binding, local model/material identities, vertex and triangle counts, raw pass data and existing decoded overrides. The browser command requires a structurally eligible donor with a material already authenticated by the existing material profile table.
- Geometry tab: select a referenced vertex, inspect X/Y and normalized RGBA, stage or revert changes. A bounded local-coordinate wireframe shows staged positions and the selected vertex for meshes with up to 2,048 triangles. It is not game rendering. The diagram clips extreme staged positions and does not establish their validity.
- Material states tab: edit only existing decoded integer overrides in eligible ordinary/stencil-test passes. Four parameter types are allowed: `rs_cullmode` (0–2), `rs_alphafunc` (0–7), `rs_alpharef` (0–65535), `rs_alphablendenable` (0–1). Values are engine-domain, not D3D9 enums. Unsupported and stencil-writing passes remain read-only. All passes tab shows raw parameter words for inspection.
- Apply staged edits emits one existing `meshForkEditV541` journal step; optional vertex fields are omitted, not encoded as null. Fork-only emits the existing `meshResourceForkV540` step; a confirmation warns about the bounded one-fork path. Staging is local to the dialog; cancel writes nothing. The workspace uses the normal commit path (or existing advanced draft mode when selected). Undo/redo remains the existing verified history system. Final compiler rejection leaves the previous valid revision intact; dialog staging is not retained after the dialog closes.
- Core UI-facing builders validate target identity, names, referenced indices, counts, finite values and allowed state overrides, but grant no compiler trust. The unchanged compiler verifies resource ownership, exact pool/profile layout, identity collisions, bounds, winding, isolation, reparse and original GPU authentication. No arbitrary material writes or bypass flags are introduced.

## Limits

Only the existing experimental 2D private fork/edit compiler is exposed: a fresh authenticated donor is required; repeated editing of an already forked mesh is refused by this path. Original shared resources remain intact. Bounds and winding must be preserved; topology/indices, 3D meshes, new state parameters, shader code, material assignment across packages, and shared/global material replacement are not supported. New materials remain outside original GPU authentication; fallback preview is not evidence of native appearance or game acceptance. No extra dependencies, JS, Python runtime/build steps, ASI or native renderer changes.

## Verification

The original FrontEnd fixture matches SHA-256 `f122dea701d468424bdb07a44262aed5c2da11f34ed1688b97418853be279d28`. An independent external Python check parsed the original CHNK/MODL/SBBH/VXDT/IXDT and MACO/MARC/MARP structures and confirmed the historical combined, material-only and geometry-only reference edits in memory. All three matched their expected vertices and bounds, preserved winding, and matched the donor material digest. It did not rebuild output packages or execute C#. See the separate MESH_EVIDENCE JSON for actual inputs and historical expected output hashes.

New managed regression group: `Resource browser private mesh and material authoring`. It exercises the three existing independent output hash fixtures through the new builders, optional field omission, deterministic full replay, private identity, fork-only output and invalid inputs (including repeated fork and bounds rejection). These tests are written but not executed. The .NET SDK/compiler is absent in this environment. No Windows UI or stock game validation was performed for this release.

## Focused Windows checkpoint

Build with `powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1`.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -AdOnly -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('Resource browser private mesh and material authoring','Private mesh geometry and material state editing','Resource browser private sprite authoring')"
```

Open the authenticated original GUI_FrontEnd. On Main Menu, select `Msh.yellowBarUnderline` (historical combined reference: vertex 0, pass 2 `rs_cullmode`), or `selected` (geometry-only reference). In the new dialog try a color-only edit to avoid bounds changes. Apply and verify one history entry, undo/redo and export/replay. Do not fork first if you intend to edit. For a known exact reference use `evidence/v0.54.1-mesh-edit-reference.json`. Game testing must use backups and remains pending. Recommendation: continue without downloading if combining resource releases; otherwise use this focused checkpoint if mesh editing is needed immediately.

Next: v0.94.2 bitmap font resource investigation and bounded glyph/atlas authoring; preserve stock renderer identity safeguards. Repeated private mesh editing, shared replacement and broader material/geometry authoring remain later work.
