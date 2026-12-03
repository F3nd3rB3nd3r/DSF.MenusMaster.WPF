# v0.50.6 — Resource preflight and acceptance fixes

The user's v0.50.5 Windows managed build succeeded with zero warnings and zero errors; the application also launched. The next acceptance run passed 5 of 117 groups. Of the 112 failures, 110 were missing-resource failures (108 FileNotFoundException, two missing-resource InvalidDataException). Two independent failures were exposed before opening a package.

## Changes

- `Validate-Managed.ps1` and `Build.ps1 -Resources` now resolve the original 13 resources recursively by manifest filename (canonical or numbered alias), length and SHA-256. Different `loc.sp` and `global.fchunk` variants cannot be substituted by filename alone. Identical authenticated copies are equivalent; the lexically sorted first path is used and all candidates are recorded. Directory reparse points are skipped. The reference copies are staged under a unique build directory, rehashed after copying, and removed after validation. The game files are not changed. The temporary resource set needs 195,860,480 bytes of free space. If an exact resource is missing, validation is blocked and no misleading aggregate test result is produced. `resources-resolved.json` or `build/np5-resources-resolved.json` records selections and candidate hashes (only size-matched files are hashed).
- `WorkspaceCanvasPlacement.FromPixels` preserves exact right/bottom viewport edges even when the snap grid does not divide the extent. Interior points still use existing rounding and clamping. The canvas test now includes a true overshoot clamp case and an interior snap case.
- `evidence/v0.50.1-native-transfer-reference.json`: corrected `file` from numeric 188 to `GUI_FrontEnd(10).fchunk`. The historical binary SHA-256 values are unchanged. The independent generator accidentally reused its filename variable as a loop index; its source outside the WPF repository has also been corrected.

## Run

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -Resources 'E:\Games\Driver San Francisco KEEP IT ORIGINAL'
```

Upload `resources-resolved.json` and `run.json` if blocked; otherwise upload `acceptance.json` and `acceptance.log` (or the entire small run folder). For rendering, the normal editor still does not select ambiguous localization packages automatically: use Project > Add assets to select the intended language's `loc.sp` and `global.fchunk` and render again. Exact reference hashes are a regression-suite requirement, not a requirement for using a different language in the editor.

## Verification limits

The Linux environment has neither PowerShell nor the .NET SDK, so the new scripts and managed changes have not been executed. Independent Python checks verify the available thirteen reference files and model resource selection, boundary math, and the fixture metadata correction. Windows validation is still required. No new authoring feature or native renderer change is included.
