# First Codex task

Start Codex from the repository root in the Visual Studio terminal (`codex.cmd`). Allow it to read the repo and run local builds/tests as appropriate. Do not grant unrestricted filesystem access just to avoid a permission prompt.

Paste this task:

> Continue the Driver: San Francisco MenusMaster WPF editor from v0.94.1.1. Read AGENTS.md, PROJECT_HANDOVER.md, ROADMAP.md and VISUAL_STUDIO.md. Inspect the existing repository rather than rebuilding it from scratch. Verify the local toolchain and compile the existing baseline with Build.ps1; run the AD regression gate using E:\Games\Driver San Francisco Hook Test if accessible. Diagnose and fix any baseline compilation or setup blockers without weakening tests. Report actual results and separate pre-existing failures from new changes. Then proceed with v0.94.2 — bitmap font resource investigation and bounded glyph/atlas authoring, reusing existing parsers and authenticated fixtures. Do not edit the installed game. Keep AD primary, no ASI, no JS/Python runtime dependencies, and preserve all existing journal and ownership safeguards. Work on actual source and tests; update release notes and ROADMAP. Advanced mesh modeling is deferred.

For later sessions, start from the same directory and ask Codex to read the latest roadmap, release notes, and Git diff before continuing. Repository guidance is persistent; previous conversation state is not assumed to be available.
