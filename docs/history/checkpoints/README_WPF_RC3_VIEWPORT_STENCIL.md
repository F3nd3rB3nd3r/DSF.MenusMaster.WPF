# RC3 — masked sprite materials and page-layer stencil isolation

Baseline: `DSF_MenusMaster_WPF_RC2_Viewport_Mesh_Update.zip`.

## Implementation

- The existing authenticated Normal 2D sprite material path now accepts a single nonzero authored stencil test bit. It compiles the recovered Normal pass, blend template and dynamic test template, validates the translated stencil enable, ref, read mask, EQUAL and KEEP operations, then exports the eight blend states. Eight bits × six modes per source. Only AD (173) textured 2D sprite/text consumers with a single applied bit, no producer role, no camera/depth flags and valid triangle geometry are eligible. Original bytecode authentication and material guards remain in place.
- `mm_draw_masked_sprite2_material` is a new bounded ABI export. It uses the original 2D shader with the recovered blend state, but retains the existing editor per-bit stencil EQUAL/KEEP policy, disabled depth, and fixed-function fallback. Mask producers, untextured masks, masked meshes and camera draws retain their previous rendering paths. SDF 171 remains unchanged. This is not a native stencil-dispatch reconstruction.
- `PrepareScheduledDrawAudit` now records the start and length of each nonempty recursively composed page instance (background, selected page, foreground). No change to draw geometry, sorting, page recursion or packet identity. `GuiViewportStencil.Plan` validates contiguous page spans and reports read/write bits, historical cross-layer bit reuse and consumer packets without a preceding prepared producer in the same layer. It does not infer actual stencil coverage at any pixel, and does not synthesize missing producers.
- Optional editor layer isolation invokes `mm_clear_stencil` before a subsequent nonempty layer when the preceding layer emitted a producer. Clears stencil only, preserving color and depth. It does not reset stencil between zones of one page. No claim that the original engine resets at this point. If stencil is unsupported, the native call returns an error rather than silently ignoring the requested clear.
- Normal Preview and Render workspace options now offer **Recovered masked sprite blends (experimental)** and **Isolate stencil between page layers (editor policy)**, both off by default. The former requires authored scheduling and original sprites; the latter requires authored scheduling and layer inclusion. The GPU profile counts material draws, fallbacks and executed resets; the workspace diagnostics include the prepared layer audit. Existing framebuffer comparison diagnostics now also check masked candidate execution and reset counts. These settings are per-preview, not global authoring defaults.

## Reference results

The archived compiled-base oracle contains 96 matching 2D Normal + blend + test cases (two authenticated sources × eight bits × six modes with explicit scissor reset). Independent integer translation of the archived expected engine values matches every blend row and stencil reference/read-mask/compare/operation tuple. The 13 existing masked packet cases include 17,340 textured sprite/text consumers, all standard alpha; the expanded modes primarily cover edited/future content. Of the 17,439 total masked packets, the other 99 are 46 producers and 53 mesh consumers. No new GPU output was generated here.

The `GUI_Online(3).fchunk` `vehicle_select` reference composition contains three foreground mesh consumers of bit 128 (page offset 3886684; object offsets 3440976, 3440764, 3440552) with no preceding prepared producer for that bit in their layer. The earlier selected-page producers use bit 2. This is evidence of missing prepared producer packets, not proof of a game rendering bug; no geometry or stencil bits are fabricated. Across 154 original AD pages with resolved layer chains, the archived supported schedules show zero reuse of a written mask bit between composed page instances. The isolation control is therefore a defensive option for edited packages, not an asserted fix for all original menus.

## Tests

- New C# acceptance group: 96 source-derived material profiles, synthetic repeated-page isolation and malformed-span rejection, 13 authenticated reference page cases, expected missing-producer identities and eligible counts. Not executed here.
- Portable C++ guard compiled and executed: 48 valid bit/mode combinations, 2030 malformed combinations rejected. Existing RC1/RC2 guards re-run.
- New Windows GPU tests: six masked blend modes (accepted/rejected regions, outside geometry and subsequent unmasked draw), stencil-only clear preserves prior color/depth, clears two old bits, accepts newly authored bit, rejects clear outside a frame. Not executed here.
- ABI changed to `0x0002000B`; rebuild DLL and app together. No game code execution, no injected DLL, no JS or Node dependency.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1

dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- 'E:\DSFResources' "$PWD" --managed-gui-stencil-viewport-only
```

Full suite: 72 independently reported groups. The environment has no .NET SDK, Windows D3D9 SDK, or GPU; C# and native Windows compilation/execution are not certified. Previous partial legacy mappings remain open. Next: RC4 camera/depth and viewport consistency; investigate missing producer preparation only when a specific page demonstrates a visible discrepancy. Native producer alpha/depth behavior and reset boundaries are unresolved.
