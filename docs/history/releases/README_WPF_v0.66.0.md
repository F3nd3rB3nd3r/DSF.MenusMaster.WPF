# v0.66.0 — Remaining unresolved material passes

Baseline v0.65.0. PC retail WPF editor. New read-only inspection and bounded static technique-selector models; no change to rendering ABI, material eligibility, draw ordering, authoring, camera acceptance or native execution.

## Findings: seven alternate pass records

The four original packages (FilmDirector, FrontEnd, Online, SinglePlayer) match the historical material oracle SHA-256 values. The seven formerly unclassified pass instances are four boxmap and three destination_marker instances, all with technique `0x81A34B93`. Their respective Default (`0x4E7019C2`) MARC payloads match byte for byte after clearing the two technique-ID words at MARH+0 and +24. This compares the entire serialized pass including parameters, header and padding; it does not prove equivalence of runtime effects.

All seven GPCH chunks are individually authenticated against the frozen shader-pass oracle. Both families share the same 52-byte vertex declaration and exact PS3 (892 bytes) and VS3 (1100 bytes) program hashes. CTAB binds sampler 0, tint PS c0, and object-to-screen VS c0–c3. Within the same package the GPTS words after the first triplet match between the two families. GPTS words remain raw; this is not a technique-to-program dispatch reconstruction.

| Property | boxmap | destination_marker |
|---|---|---|
| Material UID | 0012218fd8b2c428 | 60127cb3d6eb482d |
| Effect UID | 4af6eaab64000000 | 0bbbc3a464000000 |
| Texture UID | 0012218e51b2c428 | 60127cb26cea482d |
| Texture format and dimensions | DXT5 4×4 | DXT5 32×4 |
| DDS mip count field | 0 | 6 |
| Stored DXT5 blocks | 1 | 17 |
| Alpha | all stored blocks opaque | all stored blocks opaque |
| Explicit render-state override | none | rs_alphablendenable=1 |
| SortMode raw value | 0 | 1 |
| ss_minfilter engine value | 3 | 1 |
| ss_maxanisotropy engine value | 8 | 1 (default) |

Both tint values are white. Sampler values above are engine-domain values, not D3D enum guesses. The material default-merge candidate gives alpha blend disabled for boxmap, enabled for destination_marker, with the latter retaining its explicit blend override. Actual draw state and sort behavior remain unverified.

## New retail executable evidence

Driver(6).exe authenticated as C79987B0548F7130337C3F295C8FE269E120CEDDAD55C1159E6F5CBC6AA26616, the same retail executable as the historical state research. PE preferred image base 00400000. Twelve exact instruction spans plus five static global words retained in the reference.

- 0049C24C initializes a local technique to Default; 0049C2A7 conditionally replaces it from [00F40004] (initial word 81A34B93), before a call to 005AAC70. The observed condition includes several flags and a floating-point threshold; their semantic names are not assigned.
- 005218F0 compares against 81A34B93 and F59DDF6D, both loading [00F3FFB4] (initial word 4E7019C2).
- 006A64B0 and 006C1C60 substitute the caller-supplied context word for 81A34B93; the 370B0F1F path also enters the same substitution block. Other branches depend on additional arguments.
- 006BB0A8: when byte [EBP+88] is nonzero, both Default and 81A34B93 replace the local word from [00F4069C] (initial F59DDF6D). The false branch is not modeled.
- 008A85F4, 008A89F5, 008AA515 and 008AADA3: four native epilogues map Default and 81A34B93 to [00F40008] (initial 529FB1C6). AF357C52 maps to [00F4000C] (initial 57937537). Other input values are unchanged.

These demonstrate a context-dependent selector rather than an unexplained additional pass. The original technique name, native caller context for each MenusMaster object, current global contents and actual render-state/draw-time behavior remain unknown. Do not equate any of these static branches with a proven MenusMaster submission. The managed `TexturedTechniqueRemap` exposes only the proven branches and receives global/context values explicitly.

## Destination marker geometry

The three packages containing destination_marker share model 0012e9d8780dd128 and submodel 70127cc2f5fd4a2d. Exact referenced payload: 144 packed 16-byte vertices and 612 UInt16 indices (204 triangles). X −718..718, Y −136..133.75, Z 0, W 1. UV ranges 0.56591796875..0.56787109375 and 0.5244140625..0.5263671875. 72 packed colors 00FFFFFF and 72 FFFFFFFF. Texture alpha is opaque, so under the recovered shader arithmetic the alpha distinction comes from the vertex attributes. Geometry and index hashes agree across all three instances. The original boxmap model remains unchanged (20 vertices, 36 indices). Raw SDF scan across the four packages found no matching CResMesh3D reference to this destination-marker model, whereas boxmap has four authored object references and additional unused resource nodes in FrontEnd. No runtime resource substitution or placement inferred.

## Managed inspection and tests

`Package.ReadTexturedTechniqueEvidence` is restricted to the four exact stock package digests. It verifies unique material/effect/texture/model identities and their complete hashes and declaration, compares normalized MARC payloads, compiles existing candidate state/sampler descriptions, retains both raw pass records and decodes packed model vertices and indices. Explicit `SelectSerializedPass` selects at most one matching declaration; no automatic draw is generated. The WPF material inspector includes this record in its JSON export. Existing ordinary/stencil execution classification and all rendering paths are unchanged. Modified packages deliberately return no authenticated evidence from this new stock-only API.

New managed acceptance group: `Authenticated textured technique alternatives and remapping`. It checks static selector examples, all seven pairs against the independent reference, shader and texture metadata, compiled samplers, packed colors, legacy execution exclusions and edited package rejection. No .NET SDK, Windows WPF or GPU execution available in this environment. Historical acceptance 117/136; 19 newer groups pending, plus changed-path regression testing. Independent Python audit executed twice and reproduced identical JSON. See offline verification zip for exact rerun instructions. No new runtime or FPS claim.

Coverage: 122/122 historical serialized material instances have a documented classification or contextual alternate characterization (115 legacy + 7 newly characterized). Strict historical classification remains 115/122 (94.3%) and actual native dispatch for the seven is 0/7 validated. Camera acceptance remains 9/13. Do not report 100% rendering reproduction.

Optional later test from project root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('Authenticated textured technique alternatives and remapping')"
```

Next v0.67.0: extended animation channel reproduction. Investigate omitted numerical tracks by exact owner class, channel, value type, envelope/key structure and consumer. Prioritize safely reproducible high-frequency channels. Preserve existing sampling and all unsupported channels until their semantics are established.
