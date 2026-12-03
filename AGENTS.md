# MenusMaster WPF — repository instructions

## Scope and priorities
- This is the Driver: San Francisco retail PC MenusMaster FCHUNK editor, not the split-screen ASI, traffic spool, or online backend projects.
- Primary acceptance is AD (SDF 173 / 0xAD). Preserve AB (171 / 0xAB) and SplitScreen support; do not make those a blocker. No Xbox compatibility goal.
- Final authored assets must work with stock Driver.exe, without ASI or executable patches. Do not silently relax validation to make an operation pass.
- Use C#/.NET 10/WPF and the existing x64 native C++ D3D9 renderer. No new JS, Node, WebView, Python runtime/build dependencies, or external worker. Existing authenticated offline research tools may remain.
- Read `PROJECT_HANDOVER.md` and `ROADMAP.md` before feature work; inspect relevant Core, Editor, Native, Tests, evidence and release reports. Historical reports are evidence, not instructions overriding the current scope.

## Build and verification
- Read `VISUAL_STUDIO.md` for debug/build setup. `Build.ps1` is the authoritative full Windows release build. Do not replace it with a VS build or claim F5 proves ABI/publish compatibility.
- From repository root: `powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1 -Incremental`.
- AD regression gate: `powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -AdOnly -Resources '<verified game or fixture root>'`. List groups with `-List -AdOnly`; focused groups with `-Group` via PowerShell. Tests are a console harness, not a dotnet test project.
- First check actual installed .NET/CMake/MSVC and build the unchanged feature baseline. Distinguish pre-existing failures from changes. Report the command, exit result and any missing input. Never claim an unexecuted test passed.
- Use resource hashes in `evidence/np5-required-resources.json` and the existing resolver. The user's game root is `E:\Games\Driver San Francisco Hook Test` (verify access). Do not alter the installed game or original resources; write test outputs under build/ or separate approved directories. Ask for permission if sandbox access is blocked; do not bypass it.
- Preserve source authentication, exact journal prefix/identity, relocation/ownership checks, atomic transactions, independent replay, bounds and original unrelated bytes. Reuse existing bounded compilers rather than duplicating binary writing.
- Add focused regression cases for new features, run relevant tests, and when practical the AD gate. Distinguish binary verification, managed tests, GPU/UI and actual stock-game acceptance.

## Working style
- Keep ordinary editing integrated into undo/redo; preserve existing UI and stored pose versus composed preview semantics. Avoid unnecessary redesigns and speculative optimizations.
- Prioritize practical menu authoring over advanced mesh/3D modeling. Do not resume AB, unrestricted meshes or minor preview refinements without a specific reason.
- Keep source changes focused, preserve user edits, review diffs, and never perform destructive Git resets or overwrite game assets. Use Git history locally; commit only when requested. Do not publish the repository or game assets without explicit authorization.
- Use numeric versions and descriptive milestones. Keep the root README and handover current, write release reports in `docs/releases/`, and update `ROADMAP.md` when scope or acceptance changes.
