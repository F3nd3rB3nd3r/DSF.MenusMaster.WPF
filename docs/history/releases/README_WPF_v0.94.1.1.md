# v0.94.1.1 — Visual Studio and Codex development integration

Exact v0.94.1 source baseline. No feature or binary compiler changes. Assembly/package versions are updated; Editor imports an optional MSBuild/CMake development target, activated by Visual Studio or explicit CLI opt-in. The original CMake renderer source, C# source, test harness, Build.ps1 and Validate-Managed.ps1 remain unchanged. The existing managed solution gains development and native source solution items, a shared launch profile and workload recommendations. See VISUAL_STUDIO.md for setup and CODEX_START.md for the first task. AGENTS.md, PROJECT_HANDOVER.md and ROADMAP.md preserve context across sessions.

Native CMake build cache is isolated under build/native-vs; F5 stages the versioned x64 DLL and optional PDB in the editor output. Native sources are solution items, not a hand-maintained vcxproj. Full release/ABI validation remains with existing scripts. No game assets bundled, no plugin installation, no ASI, no new runtime dependencies.

Verification: static project/launch/solution checks and exact archive/patch equivalence; no Windows build or managed test execution in this environment. Latest user-tested feature baseline v0.93.4. v0.94.0–v0.94.1 still require acceptance. Next: baseline build + AD gate, then v0.94.2 font authoring.
