Half done project. It was made public so if someone wants to pick it up, then the choice is here. Just download the entire repo, and the .sln file will help you build the project and if you are using AI, then the .md files can be a good base to gather context.

# Driver: San Francisco MenusMaster WPF

Windows editor for retail PC MenusMaster FCHUNK packages. Open a stock menu package to inspect pages and resources, preview stored and composed states, and use the bounded authoring tools. GUI edits use verified journal transactions with undo and redo.

**Current candidate v0.101.0.** The AD timeline shows the selected object's scene membership. In supported secondary scenes, register the object or use **Auto Key in Properties** to key numeric position and scale at the playhead. Retail PC AD (SDF 173) is the primary target. [Release notes and walkthrough](docs/releases/v0.101.0.md) · [Studio research audit](docs/studio-research-differential.md)

Open **Object → Inspect page / selected object** to inspect the original AD channel definitions, scene tracks and backing bytes. [Channel and provenance walkthrough](docs/releases/v0.100.0.md)

Use **File → Open package** on a package exported by **Save project** to resume editing. Keep its matching `.project.json` beside it so MenusMaster can locate and verify the exact original. [Save and reopen walkthrough](docs/releases/v0.99.0.md)

## Build and open

Requires Windows x64, the .NET 10 SDK and Windows Desktop Runtime, Visual Studio's C++ desktop workload with a Windows SDK, and CMake.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1 -Incremental
```

Open `build/app/DSF.MenusMaster.Editor.exe` and select a menu package such as `media/GUI_FrontEnd.fchunk`. Opening from an installation can discover shared assets and complete localization pairs. For a copied menu package, use **File → Choose game installation** to direct discovery.

For example, to reopen `GUI_FrontEnd_managed.fchunk`, keep `GUI_FrontEnd_managed.fchunk.project.json` in the same folder and open the `.fchunk`. The app checks remembered originals, nearby packages, and the configured installation. It prompts for the exact original when needed. A modified package whose saved revision cannot be verified opens for read-only inspection.

For F5 debugging, the native renderer setup, and build troubleshooting, see the [Visual Studio guide](VISUAL_STUDIO.md).

## Verify a change

From the repository root in PowerShell, list the AD groups and run the ones relevant to the change.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -List -AdOnly
powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -AdOnly -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('Saved AD project reopening')"
```

For the full managed AD gate, omit `-Group`. Omit `-AdOnly` to include the separate SDF 171 and SplitScreen groups. The resource resolver authenticates inputs and runs tests against staged copies. Each run writes its logs and per-group status under `build/validation/`. [Retail resource hash manifest](evidence/np5-required-resources.json)

Managed coverage includes package validation, compiler and journal parity, and preview diagnostics. Interactive WPF, GPU rendering, and stock-game behavior have their own acceptance checks.

## Project references

- [Current development handover](PROJECT_HANDOVER.md) for design constraints, source entry points, and the next milestone.
- [Roadmap](ROADMAP.md) for planned features and acceptance status.
- [Menus Master Studio research](Research/MenusMasterStudio/README.md) for the retail AD channel datasets, binary traces, and offline reproduction steps.
- [Historical archive](docs/history/README.md) for older release reports, the integrated UI branch, technical checkpoints, and sample journals.

