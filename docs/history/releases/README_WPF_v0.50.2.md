# Driver: San Francisco MenusMaster WPF v0.50.2

## C — Animation-preserving populated-page duplication

Baseline v0.50.1. Retail PC, ordinary SDF 173. The editor remains C#/.NET 10/WPF with its existing C++ Direct3D 9Ex renderer. The ADD01–86 handover is retained as research, not a runtime dependency. No executable patches, Lua framework, or changes to the native renderer are introduced.

### New implementation

`Core/AnimatedPageTransferCompiler.cs` implements `InspectPopulatedPageV502` and `CompileDuplicatePageV502`. The new authenticated `duplicatePageV502` journal operation works through the existing atomic compiler, with both named and explicit identities. The WPF Duplicate populated page command automatically selects a compatible empty shell and reports the number of roots, objects, native controls and secondary scenes.

The existing v0.50.1 page/controlled-root transfer code is parameterized internally, with the historical entry points retaining their original checks. A private deferred-secondary mode is permitted only as part of the complete v0.50.2 page transaction: the full source ownership graph is audited first, Main visual membership is copied using the existing structural compiler, and secondary scenes are reconstructed before the final bytes are returned. The old controlled-root transfer operation still refuses secondary scene dependencies.

1. Inspect the complete source hierarchy, scene and wrapper arrays, visual owners, controls, command chains and private animation graph. Require compatible Main and page shell configuration.
2. Reconstruct the independent page, Main objects, static tracks, reset and rendering registration, and native controls using the existing compiler. Preserve original resource bindings and native navigation destinations; self-navigation is remapped to the duplicate as in v0.50.1.
3. Create each secondary scene with its original name and frame bounds, and rebuild its playback wrapper and timing node. The supported native scene/wrapper scalar profile is checked against the existing scene factory's donor before transfer. The number of page wrappers is allowed to grow, not treated as an incompatible shell difference.
4. Copy the original secondary membership, track, animator, holder, envelope and key allocations. Unlike recreating a default linear curve, the new transfer copies source scalar words and remaps internal pointers. Linked membership, track, animator and holder lists are rebuilt in order. Shared registered visual resources remain shared, but animation data does not.
5. Rebuild verified native animation events using the actual original event as donor (not a generic first matching event). The old public `bindButtonAnimationV482` operation retains its previous donor-selection behavior. The original event ID, scene name, speed, end mode and remaining verified scalar values are preserved. Private expression/cache allocations are rebuilt.
6. Reparse and check registration, track identity, pointer mapping, source curve data, playback bindings and scene ordering. Only the complete candidate can be committed by the journal. Unsupported dependencies reject the entire transaction.

### Independent verification

The Python research oracle is separate from application runtime. It authenticated the original `GUI_FrontEnd(10).fchunk` and reconstructed the v0.49.2 animated-page setup, checking all 32 historical stage hashes (excluding the separate group-move result). It then constructed `V502_AnimatedDuplicate` from `V492_AnimatedPage`.

- 4 visual roots and 3 native controls copied; all 3 native control classes represented.
- 5 total scenes, of which 4 secondary scenes are independently copied.
- 4 keyed float tracks and 8 key records copied exactly; source frame bounds, interpolation parameters and scalar data checked.
- 4 native selection/deselection bindings reconstructed using their original event records.
- 9 Main registration-order lists compared, including root, scene, text, saved state and render groups.
- 20 distinct new binary stage hashes.
- Source secondary animation data preserved, except the expected global envelope-manager tail link when registering new holders.
- Output SHA-256: `ae812aa5f399c26ef8ecc5f348ed39f04867319904ecad2672de47b0c2ef5f34`.

The independent reference is `evidence/v0.50.2-animated-page-reference.json`. The offline script also checks the source shell, native secondary-scene scalar and wrapper profiles, animator order and exact visual owner slots.

### Managed verification

`Tests/AnimatedPageTransferTests.cs` is registered in the suite (117 acceptance groups), with a focused switch:

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -- 'E:\DSF Resources' . --animated-page-transfer-only
```

The regression reconstructs the source through named atomic operations, checks the independent final hash, verifies private copied curve data and local scene binding, checks source preservation and journal replay, and checks rejection/rollback for duplicate names. It also checks that the historical v0.50.1 inspect operation rejects the animated source. **Managed compilation and tests were not run**: the environment does not contain a .NET SDK, C# compiler or Windows runtime. WPF and in-game execution remain unverified. The Python reconstruction is not a managed test pass.

### Deliberate restrictions

- Whole-page duplication only, same ordinary SDF 173, compatible static Main and empty shell. The existing per-root transfer still rejects animation dependencies.
- A single verified native input list and ordinary/page/back controls, no secondary visual binding. Source can have empty commands or the previously supported single literal activation sound, but this animated fixture has no sound callback; prior v0.50.1 sound results are separate.
- Up to 64 objects, 64 secondary scenes and 4096 secondary tracks, subject to the existing append allocation budget. Secondary scene names and playback wrappers must fit the current factory profile. The source animator registry must be in scene/member/track order; shared source holders are protected.
- The direct allocation copier uses the existing private float-keyed and constant-track structural profiles, but the new independent complete workflow exercises four two-key linear position curves only. Nonlinear keys, multi-member secondary scenes and other channel types are not independently validated by this release.
- No local-action dependency transfer, arbitrary original populated-page duplication, cross-SDF transfer, or external image/mesh import. Existing resources are intentionally shared; no new asset formats are inferred.
- Game loading and native animation dispatch still require Windows/in-game tests, especially in light of ADD84's independently parseable but runtime-incompatible result.

### Next work

Continue section C with preservation of page-local actions and supported command dependencies. Then prioritize cross-SDF/resource authoring and SplitScreen rather than polishing the same bounded animation case indefinitely. Section D remains rendering accuracy, native composition and performance. Maintain semantic numeric versions.
