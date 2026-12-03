# RC2 — Ordinary mesh viewport material integration

Baseline: RC1 Viewport Material Update (511 files). The next step in rendering consolidation is a deliberately bounded, opt-in capture-backed ordinary 2D mesh state profile. This is not a new game capture or a reconstruction of actual per-material pass selection.

## Implementation

- `Core/GuiViewportMeshMaterial.cs` builds a state vector only if both historical `mesh-ordinary` profiles agree on all 15 active states. The two profiles cover 14 and 289 draws (303 total). Inactive alpha-test and stencil registers are not included. The profile is not inferred from arbitrary material records.
- The profile is applied only to SDF 173 ordinary unmasked `CObjectMesh2D` draw packets with a verified original mesh shader descriptor, unique page/object identities and an authenticated ordinary `Default` pass for the material. Textured, masked, 3D/camera, SDF 171 and unverified materials are excluded. The profile contains pass offsets, effect UIDs and explicit differences between the serialized candidate and capture consensus. Authentication is based on GPU-resource chunk hashes, so it remains usable for supported SDF edits.
- The native renderer adds `mm_draw_mesh_material` (ABI `0x0002000A`). The portable guard accepts precisely one 15-state vector. The original mesh shader, its tint operation, geometry and draw order are preserved. The renderer applies the captured active states and submits the draw. Legacy mesh/fixed-function fallback paths remain available, including unchanged stencil consumers. The main visible policy difference from RC1 is enabling `LESSEQUAL` depth testing with depth writes disabled; the other captured active states largely agree with the existing mesh path. This is not a new shader or a new per-material blend mode.
- The shared recovered material checkbox now enables both RC1 sprite blend and RC2 mesh profiles independently when their corresponding shaders are available. It remains OFF by default. Workspace/preview diagnostics identify eligible and executed mesh packets and fallback counts. The new **Compare captured mesh material** action renders an identical packet twice on the same direct target, removing only the mesh profile in the first render. It checks matching counts and successful profile execution and exports the difference report. The existing **Compare mesh depth** action explicitly suppresses the new material profile to keep that experiment isolated.

## Evidence

The historical capture consensus uses ZENABLE=1, ZWRITEENABLE=0, ZFUNC=LESSEQUAL, alpha test off, cull none, stencil off, all color channels enabled, standard RGB and separate-alpha blending (SrcAlpha/InvSrcAlpha, ADD). These states agree across the two captured variants. No claim is made that every authenticated mesh pass was the source of a captured draw.

Independent raw package parsing verified 27 ordinary pass identities across six authenticated original packages: FilmDirector 4, FrontEnd 5, Online 5, Permanent 5, SinglePlayer 5, MenusMaster 3. It checked the MACO chunk hashes and the selected MARH/MARP pass records against the existing material oracle, and independently translated the active subset of the serialized candidate states. The serialized candidate differs from the capture in depth writes (27/27), culling (27/27), RGB and separate-alpha enable (22/27 each), and alpha test (11/27). These differences are preserved in diagnostics, not silently discarded. The game-side order of material/effect/dynamic updates remains unresolved.

## Verification

Executed: original resource hashes (13); independent CHNK material and effect authentication and 27 ordinary pass translations; both historical capture rows and all 15 active state values; portable C++ guard (one accepted profile, 122 rejected malformed vectors); RC1 portable blend guard (6 accepted, 68 rejected); native ABI export consistency, XML parsing, native-only source contract equivalent static audit, archive integrity and preservation checks.

Added but NOT executed: the C# acceptance group checks all 27 original pass identities and differences, missing/conflicting consensus values, and packet eligibility. Four new GPU readback comparisons check depth rejection/acceptance, no depth write and subsequent legacy mesh state restoration. Windows .NET SDK, native Direct3D renderer compilation, GPU readback, pixel comparison to the game, and all 71 managed acceptance groups remain unverified. The two outstanding legacy mappings from NP5D remain open.

## Windows usage

Extract to a clean directory and rebuild both components:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

Open retail PC FrontEnd. Select MainMenu or another page with authenticated ordinary mesh candidates. Use **Compare captured mesh material** to isolate the new profile, or enable **Recovered 2D sprite / captured mesh material states (experimental)** in normal preview. For depth interactions, enable the bounded 3D camera zones only when the page contains them. Save the comparison and workspace diagnostic JSON. The new profile does not modify camera geometry itself. If no eligible mesh packets exist the comparison refuses to run.

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- 'E:\DSFResources' "$PWD" --managed-gui-mesh-viewport-only
```

Next: RC3 stencil/mask and layer composition, targeting concrete viewport integration gaps. Do not treat the capture-backed mesh experiment as complete native material dispatch or raise the measured visual fidelity estimate without actual output validation.
