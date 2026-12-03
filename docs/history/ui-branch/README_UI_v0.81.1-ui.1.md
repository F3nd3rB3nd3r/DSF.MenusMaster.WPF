# v0.81.1-ui.1 — Managed-only packaging hotfix

Incremental base: exact v0.81.0-ui.1. Common upstream: v0.76.4.

## Root cause

`UI_Verify_Dds_Model.py` was inadvertently included in the repository. `Tests/ManagedBuildContract.cs` rejects all Python scripts except the two frozen path-and-hash allowlisted research tools. The user-reported failure occurs before editor/native compilation. Earlier successful builds in the pasted log do not establish that v0.81.0-ui.1 compiled.

## Fix

- Remove `UI_Verify_Dds_Model.py` from the repository. Its original bytes are preserved in a separate external offline verification archive, to be extracted **outside** the repository if needed.
- Advance the editor project version and workspace title to 0.81.1-ui.1. No functional source changes, no change to the build contract or any allowlist.
- Keep all E features intact. Checkpoint E still requires Windows compilation and editing/resource/creation testing.

## Apply incremental patch

Overlay the patch on exact v0.81.0-ui.1, then explicitly delete the old script (ZIP overlays cannot delete existing files):

```powershell
if (Test-Path -LiteralPath .\UI_Verify_Dds_Model.py) { Remove-Item -LiteralPath .\UI_Verify_Dds_Model.py -Force }
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

Alternatively extract the complete repository into a clean directory, not over the old tree. For a minimal local fix, delete the script and rebuild without downloading either archive.

## Verification

Independent static reproduction of the source file audit, frozen research tool hashes, startup/project guards and external-worker regex passed on the corrected archive. Original contract, Core, Native, Tests, evidence, tools, build scripts and shared version file remain unchanged. Full archive and deletion-aware incremental reconstruction verified. This is not execution of the C# build contract; Windows compilation and runtime are not performed here.
