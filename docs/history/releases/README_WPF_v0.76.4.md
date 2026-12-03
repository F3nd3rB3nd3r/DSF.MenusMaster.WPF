# v0.76.4 — Build stabilization

## Confirmed fix

User-reported CS1061 at `Core/AnimatedTransferDependencyAudit.cs:29`. `GraphChain` returns `List<int>` (see `Core/SpriteStructureCompiler.cs`), while `selected` is materialized with `ToArray()`. Replace `members.Length-selected.Length` with `members.Count-selected.Length`. The external member count semantics are unchanged.

## Verification

- Reviewed the collection-size heuristic across 46 C# files changed in the available v0.69.0–v0.76.3 patches, manually distinguishing array uses from list uses.
- Rechecked 87 direct collection-returning helper assignments in Core; no further matches for the narrow `.Length` misuse heuristic remained after the fix.
- Both allowlisted offline research script hashes remain unchanged.
- No new authoring features, journal operations, acceptance groups, or AB changes.
- .NET SDK, PowerShell and Windows native toolchain are unavailable here. A download-host reachability check failed; no managed compilation or runtime acceptance was executed. This is a targeted source fix, not a certified successful build.

## Windows compile gate

From the repository directory, after applying the patch:

```powershell
dotnet build .\Tests\DSF.MenusMaster.Parity.csproj -c Release
dotnet build .\Editor\DSF.MenusMaster.Editor.csproj -c Release
```

Once both pass, run `powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1`. The existing AD acceptance gate remains `Validate-Managed.ps1 -AdOnly -Resources ...` (146 AD groups, 148 aggregate). Please retain any further compiler diagnostics. The patch can be overlaid on exact v0.76.3; use a clean directory for the full repository.
