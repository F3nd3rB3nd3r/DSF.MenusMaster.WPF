# Visual Studio 2026 + Codex setup

## 1. Prerequisites

Windows x64, Visual Studio 2026 (18.x), .NET 10 SDK and Windows Desktop Runtime, Desktop development with .NET, Desktop development with C++, Windows SDK, CMake with a Visual Studio generator, PowerShell and optional Git. Import `.vsconfig` in Visual Studio Installer if workloads are missing; verify the .NET 10 SDK and runtime separately with `dotnet --list-sdks` and `dotnet --list-runtimes`. `cmake --version` must work in the Visual Studio terminal or Developer PowerShell. Codex CLI installation/sign-in is separate; this repository does not install it or alter its permissions.

## 2. Open and debug

1. Use the existing source directory, or extract a full release into a new directory. Version-specific patches apply to the baseline named in their release notes.
2. Open `DSF.MenusMaster.sln` in Visual Studio. Set `DSF.MenusMaster.Editor` as startup project if the included solution launch profile is not selected/recognized. Select Debug (Any CPU in the solution; Editor explicitly targets x64).
3. Build Solution (Ctrl+Shift+B) and press F5. The editor project invokes CMake for the x64 renderer and copies `DSFMenusD3D9_v2.dll` alongside the managed editor. A matching PDB is copied if produced. The `MenusMaster WPF (managed + native)` project launch profile enables mixed debugging; select the profile in the editor launch dropdown. Ordinary managed-only debugging is also available.
4. Open the GUI package from the editor, e.g. `E:\Games\Driver San Francisco Hook Test\media\GUI_FrontEnd.fchunk`. Verify the original dependency discovery still works.

The solution contains Core, Editor and Parity managed projects. The Native renderer solution folder contains source items, **not an independent VC++ project**. The CMake-generated `.sln` and `.vcxproj` under `build/native-vs` can be opened separately for full C++ project navigation, or use mixed-mode debugging from the managed solution. Do not edit generated projects; change Native/CMakeLists.txt or source instead. The parity project is a console acceptance harness, not a Test Explorer unit test suite.

## 3. Development build details

`Native/VisualStudioRenderer.targets` opts in automatically for ordinary Visual Studio builds. Design-time builds skip native compilation. The CMake cache lives in `build/native-vs`, separate from `Build.ps1`'s `build/native-managed`. It uses the default installed Visual Studio generator (or `DsfNativeGenerator` override), x64, the matching Debug/Release configuration, and the original CMake target. The target disables the managed fast up-to-date check so C++ changes are not silently skipped; CMake itself builds incrementally. Native compilation or missing DLL causes the build to fail. The existing managed-only CLI solution build remains managed-only by default.

Explicit CLI opt-in (Developer PowerShell):

```powershell
dotnet build .\DSF.MenusMaster.sln -c Debug -p:DsfBuildNativeRenderer=true
```

Optional generator override: `-p:DsfNativeGenerator="Visual Studio 18 2026"` if supported by your installed CMake. If the generator/toolset changes, remove only `build/native-vs` after closing running editor/debug sessions, then reconfigure. `DsfCMakeExe` can specify an absolute path to cmake.exe. For local managed-only work, pass `-p:DsfBuildNativeRenderer=false` on CLI; do not launch the editor until the native DLL is available. If Visual Studio cannot find CMake, launch Visual Studio from Developer PowerShell or add CMake to PATH and restart it. Avoid running simultaneous builds into the same native cache or editor output directory.

## 4. Authoritative build and acceptance

The Visual Studio F5 path is a development convenience, not a substitute for source/ABI/publish validation. Run from the repository root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1 -Incremental
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -AdOnly -Resources 'E:\Games\Driver San Francisco Hook Test'
```

The first command builds and validates the published editor at `build/app/DSF.MenusMaster.Editor.exe`; the second runs the existing managed AD gate. The resolver requires original hash-matching resources; modded installs may need a separate original fixture directory. Inspect `build/validation` for logs and reports. List groups using `-List -AdOnly` or run selected groups with `-Group` (see handover). Close the editor before rebuilding a loaded DLL. If CMake cache or output is stale, use the existing clean Build.ps1 (without -Incremental) or reset the separate VS native cache as appropriate.

If CMake reports that no C++ compiler could be found, check `build/native-managed/CMakeFiles/CMakeConfigureLog.yaml` before reinstalling tools. For an `MSB4018` access-denied failure in `Microsoft.Build.Utilities.FileTracker` inside a restricted session, retry in that shell with a writable temporary directory:

```powershell
$nativeTemp = (New-Item -ItemType Directory -Force -Path .\build\native-temp).FullName
$env:TEMP = $nativeTemp
$env:TMP = $nativeTemp
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1 -Incremental
```

These settings are process-local. The release script runs the normal MSVC compile, ABI audit and publish checks.

## 5. Codex and Git

In Visual Studio, open **View → Terminal**, switch to the repository root, and run `codex.cmd` or `codex`. In a new session, read the repository instructions, current handover, and roadmap before changing source. [Repository instructions](AGENTS.md) · [Current handover](PROJECT_HANDOVER.md) · [Roadmap](ROADMAP.md)

## 6. Windows smoke check

- Build/launch managed + native Debug in Visual Studio; inspect the Modules window for the versioned DLL and loaded symbols if using mixed debugging.
- Run the authoritative release build and the focused AD groups for the changed workflow. Record missing inputs, exact errors, and any failed groups.
- Open an original AD menu, check dependency discovery, and try the changed workflow interactively. Record GPU and stock-game acceptance separately.
