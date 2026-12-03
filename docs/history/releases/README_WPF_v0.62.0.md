# v0.62.0 — Camera order recovery and packed 3D model diagnostics

Baseline v0.61.0. Retail PC only. Windows compilation and managed acceptance remain deferred at the user's request; native GPU and game execution are not claimed.

## Camera profile investigation
All 13 historical SDF 173 camera-bearing pages were independently audited from authenticated original binaries. All eight previously accepted zone order lists and their raw stored world matrices match the frozen camera oracle (1,976 world records). The five rejected pages have two different causes:

- FrontEnd / ChallengeBrowser_OLD: one camera, one zone, existing perspective parameters, 511 typed objects. Its zone contains 508 members (418 sprites, 60 texts, 30 containers). Two registered sprites, Spr.Uplay28 (5223728) and Spr.Movie28 (5223996), are absent from both the camera zone order and page D-list. This is a conservative static authored-order recovery, not a reconstruction of dynamic membership. Both remain excluded; their object identities and ancestry are retained.
- FilmDirector / Master, Online / Master and Online, SinglePlayer / Master: one CObject3D each (Dummy_Vehicle), referencing CResMesh3D box_ref, model UID 001221b8dbb3c428. Their camera field at +0x9c is 2.4434609413146973 rather than 0.785398006439209. These are model-backed zones, not ordinary 3D sprite/text profiles. Do not equate that serialized field directly with a final FOV.

## Implementation
`Core/CameraOrderRecovery.cs` authenticates the exact stock FrontEnd SHA, SDF, page, zone, camera, typed object count, two excluded identities and complete zone-order hash. `RenderCamera.cs` and `RenderGeometry.cs` carry an optional recovery flag through direct and scheduled preparation. The default strict profile is unchanged. Existing projection, clipping, shader preparation, depth and material policies are unchanged. The new path continues to require the bounded 16:9 viewport and existing typed object/resource checks. Edited files cannot opt into this stock-only recovery.

Preview options: enable authored scheduling, bounded 3D camera zones, then **Recover stock ChallengeBrowser_OLD camera order (experimental)**. Default off. The path is not a native visibility or lifecycle guarantee.

Independent reconstruction: 511 stored world matrices; 268 nonempty stored sprite packets, 1,788 vertices, using the existing identical camera projection reference at 1280x720. This geometry fixture excludes font dependencies, so it is not a total page draw count or a full rendered reference. The reference contains normalized Float32 world and packet hashes and three packet samples. Both runs reproduced byte-identical JSON. Managed regression tests check strict counts, recovered order, stored matrices, projected sprite geometry, scheduled integration and protection guards.

## Model-backed diagnostic path
`Core/CameraModelEvidence.cs` exposes read-only authenticated packed geometry for the four rejected model-backed pages. Export workspace diagnostics from a camera-enabled preview includes `cameraModelEvidence` for the selected page. No geometry is dispatched for these unsupported model-backed zones.

The four references share identical model UID, submodel UID 001221b9dbb3c428, material UID 0012218fd8b2c428, raw referenced vertex bytes, raw index bytes, declaration and two material pass payloads. Pooled buffer UIDs differ across packages. The model has 20 referenced vertices, 36 UInt16 indices (12 triangles), and 8 distinct position corners; local bounds [-1,0,-1] to [1,2,1]. Observed packed stride 16: four binary16 position components (w=1), a raw 32-bit color word (channel interpretation not asserted), two binary16 UV components. No new vertex declaration is submitted to the GPU.

Both material passes use effect 4af6eaab64000000; techniques 0x4E7019C2 and 0x81A34B93 (first value as serialized). The latter is the unresolved boxmap technique from v0.59.0. The destination_marker family remains outstanding. This investigation establishes a concrete packed mesh dependency but does not establish pass execution, native camera pose/visibility, model substitution or depth behavior. The four profiles remain protected.

## Validation
Original resources authenticated: 13/13. Historical camera zone orders and stored matrix references: 8/8. New bounded recovery: one page. Four independently decoded model references, three original packages, identical raw geometry and pass hashes. Managed acceptance group added: `Stock camera order recovery and packed 3D model diagnostics`. Historical cumulative managed passes 117; total groups 132 (15 newer groups pending; modified historical paths also require regression). No native C++ changes, no game asset modifications, no Windows or GPU execution.

## Next
v0.63.0: rendering performance and caching. Keep unresolved CObject3D/boxmap, destination_marker and dynamic camera membership on the outstanding list. Do not confuse camera profile availability with pixel fidelity.
