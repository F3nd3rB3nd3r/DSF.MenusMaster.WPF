# v0.50.3 — Build stabilization (maintenance)

Baseline: v0.50.2. No new authoring milestone, binary format changes, native renderer changes or new runtime dependencies. The A–D roadmap is paused until managed compilation and the Windows build are confirmed.

## Reported build failures

| Original location | Diagnostic | Correction |
|---|---|---|
| Core/ActionAppendCompiler.cs:38 | CS0136 `slot` | Rename the typed argument destination local to `argumentSlot`; footer cursor remains `slot`. |
| Core/GroupDuplicationCompiler.cs:88 | CS0136 `slot` | Rename the per-animation relocation iteration variable to `animationSlot`; footer cursor remains `slot`. |
| Core/ProjectJournalCompiler.cs:110 | CS0136 `keys` | Rename the authored curve array to `authoredKeys`; outer fixed-transaction key array remains `keys`. |
| Core/RegisteredNavigationCompiler.cs:53 | CS0136 `a` | Rename the auxiliary record pattern variable to `auxiliaryRecord`; relocation-table loop remains unchanged. |

All four corrections are identifier-only in their affected blocks. No serialized values, allocation order or journal identifiers are changed by these fixes.

## Nullable diagnostics

- BasePositionCompiler: cache the pivot after the existing private-matrix/length validation.
- DirectNavigationCompiler: obtain the required nonnullable name pointer with an explicit throwing guard.
- RegisteredNavigationCompiler: obtain a nonnullable auxiliary-array address once in the positive-count branch.
- RenderDependencies: explicitly reject missing localization entries before dereferencing them; the existing size checks and error messages remain.
- ChildSpriteCompiler: move `ChildSpritePrivate` immediately after `SpritePrivate` in SpriteStructureCompiler.cs. Field initialization order across partial declarations is not guaranteed. This removes a real potential startup `ArgumentNullException` (from `Concat`) wrapped in a `TypeInitializationException`, not merely a nullable warning.
- Package.Need is annotated with `DoesNotReturnIf(false)` to express the existing throwing-guard contract to nullable flow analysis.

## Additional fixes and build checks

- The visual toolbox's final dialog preflight now uses the same container-shell profile as style discovery and journal compilation (`true,true,true`). Previously populated container shells could be displayed as available but rejected by the dialog. No change to the underlying binary compiler.
- Build.ps1 builds the WPF project before CMake/native compilation, so later managed errors are surfaced earlier. Native compilation, publication and existing resource-dependent acceptance behavior are retained.
- The existing source-contract test now explicitly runs `Package`'s static initializer with RuntimeHelpers.RunClassConstructor. This does not require game assets or a GPU. Its actual execution remains outstanding.

## Quick validation on Windows

From the extracted repository root, with the .NET 10 SDK:

```powershell
dotnet build .\DSF.MenusMaster.sln -c Release
```

This compiles Core, Tests and WPF without invoking CMake. If this succeeds, run the usual full build:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

Then use the existing portable managed acceptance runner with the actual resource directory:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -Resources 'E:\DSF Resources'
```

The full Windows build also accepts `-Resources` to run the acceptance suite after publication. If any step fails, retain the first complete compiler or test output. The maintenance version does not claim that subsequent build errors are absent.

## Verification limits

The four reported conflicting declarations were inspected directly in the v0.50.2 source and renamed in the actual repository. The six reported nullable sites were addressed by explicit guards, stable locals or correcting field initialization order. Source changes, archive integrity and preservation of historical evidence were independently checked. No managed build or tests could execute here: `dotnet build DSF.MenusMaster.sln -c Release` returned `dotnet: command not found`. A direct SDK retrieval attempt failed DNS resolution. Windows/WPF/native execution and all 117 managed acceptance groups remain unverified in this environment. No claim is made of zero compiler warnings or successful compilation.

## Next step

Do not start further page-transfer or feature work until the managed solution builds and the full Build.ps1 succeeds. Run the existing acceptance tests and resolve actual failures before resuming section C. v0.50.3 is a maintenance release, not the previously planned local-action-transfer milestone.
