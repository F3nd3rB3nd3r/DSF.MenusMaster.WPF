# v0.54.0 — Independent mesh and material resource forks

Section C continues from v0.53.0. This release adds an experimental native resource fork of a supported existing PC mesh and its material. It is not a general mesh importer or a new shader authoring system. No native renderer changes are required.

## Implementation

`Core/MeshResourceForkCompiler.cs` implements `InspectMeshResourceForkV540` and `CompileMeshResourceForkV540`. The source must be an AD (173) CObjectMesh2D with a uniquely verified type-5 IResNode / CResMesh2D registration, private model UID and path buffers, a supported single-submesh geometry profile, and an authenticated original material. A new named resource forks the 40-byte node, 80-byte CResMesh2D, 16-byte model record and name/path; it updates the selected consumer, typed chain and both sorted indexes. All other object bindings stay unchanged.

The renderer reconstruction authenticates and round-trips the actual donor ancestry (PCKG, MDXN, DRSP, NONR). It creates five candidate identities: model, material, submodel, vertex pool, index pool. New MACO copies every original MARC payload without modification, with a private material header UID and name. New SBMC remaps material and pool IDs. New VXCK and IXCK duplicate the full existing pool buffers and header fields (including unused geometry), and point their dependency lists at the new submodel only. This intentionally uses more storage instead of guessing the meaning of the index header's remaining words. The new model retains its original bounds, submesh geometry offsets and flags. Shaders remain shared, and the new material is NOT whitelisted as an authenticated native shader state profile.

The verified FrontEnd MODL profile has N models, an 80-byte header, N-1 full 96-byte records followed by one 32-byte terminal record, then N 16-byte descriptors, N 8-byte submodel IDs and N 4-byte flags. The operation inserts the new model before the terminal record and rebuilds all affected offsets/counts, preserving existing identities and fields. Four new renderer-side entries are inserted in their corresponding groups and the MDID UID sequence is extended in the same order. Original resource leaves are verified by SHA-256 after reconstruction; the complete original geometry pools, materials, texture and shader payloads are preserved. The renderer repack also preserves the intermediate SDFF bodies byte-for-byte, although their absolute file offsets change.

Candidate UIDs preserve each donor UID's four-byte prefix and use four bytes of SHA-256(resourceName + ':' + kind) for the suffix. This is a deterministic candidate, NOT a proven native UID generation algorithm. New identities are checked against the package. External resource collisions, MDID native loader capacity and game loading are unverified. Only the exact compact model-table, pool-dependency and renderer-container profiles are supported. The first implementation does not edit geometry, import arbitrary vertices, edit material parameters, or generate shaders. A new material uses the existing preview fallback, not the authenticated native material path.

## Editor and journal

Open the page/object inspector, Objects tab, and select a compatible CObjectMesh2D. Enter a new unique name (1–80 ASCII letters, digits or underscores), use **Inspect mesh fork source**, then **Fork mesh and material**. Full validation runs at commit; rejected profiles do not commit. The source inspection alone is not a proof of renderer eligibility. The new standalone/named-atomic operation is `meshResourceForkV540` (sdf,page,object,name,resourceName). Historical operations are unchanged.

## Independent evidence

`evidence/v0.54.0-mesh-fork-reference.json` records two independent reconstructions against the authenticated FrontEnd. Both produce the same stage hashes in two executions. Each adds 1 model (163→164), 4 renderer UIDs (256→260), and independent complete copies of 581,856-byte VXDT and 234,528-byte IXDT buffers (816,384 bytes of geometry data). Final package size: 30,212,096 bytes (+839,680); first SDF moves from 20,029,472 to 20,852,768 (+823,296). Original model and material identities remain present. The two fixtures use the same donor material, not two distinct material families.

| Source object | Draw indices | Output SHA-256 |
|---|---:|---|
| Msh.yellowBarUnderline | 60 | 037950f35475afabe01a5d38a6afa2bd0326076b79f47e1fcc982d06299b0eb4 |
| selected | 30 | ab1327dabfc8985da841bf2a5822cbef40c38729b3fbf4e59df5ace8de672d42 |

The standalone Python verification is supplemental and not part of the editor runtime. It rebuilds and reparses the original and new chunk tables, confirms all previous renderer leaves and both SDFF bodies, checks the resource chain and independent pools and preserves the original material pass bytes. It does not execute the C# implementation or the game.

## Focused Windows validation

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -Resources 'E:\Games\Driver San Francisco Hook Test' -Group 'Independent mesh and material resource fork'
```

The test exercises direct and named atomic journal forms, independent reference digests, source/destination geometry equality, independent pool identities, shared shader authentication restrictions, deterministic replay and invalid/duplicate resource name rejection. The acceptance suite now registers 121 groups. Managed compilation and execution remain unverified in this environment (no .NET SDK or Windows runtime). Do not run the entire suite for this milestone unless needed. In-game verification must precede claims of native resource compatibility.

Next: bounded editing of private mesh/material data and cross-package dependency imports, then SplitScreen structural authoring and broader visual reproduction. Do not equate this first fork profile with general independent material/mesh creation.
