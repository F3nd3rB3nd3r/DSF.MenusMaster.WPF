# v0.93.4 — Installation-aware dependencies and language previews

Baseline: exact v0.93.3 repository. Primary scope: retail PC AD editing and rendering. No changes to the native renderer, localization binary compiler, GUI journal compiler or ASI policy.

## Open a game package

Opening `Game\media\GUI_FrontEnd.fchunk` now discovers an installation by walking at most five directory levels, looking for `Locale` and `media` (or `Driver.exe`). Common dependencies are sought in the package directory, installation media directory and installation root. Missing shared roles can be searched under the bounded media tree. Discovery does not scan entire drives or recursively scan all languages for a single flat set of dependencies. A root chosen explicitly takes priority over a copied package directory. The explicit root is remembered locally for standalone packages when no root or local pair was discovered.

Automatically selected roles:

- Fonts.fchunk (a unique candidate with a readable font catalog).
- SfxSprite.fchunk and SfxMisc.fchunk (the pre-existing audited size and SHA-256 requirements).
- gui.sp (the pre-existing audited retail artwork identity).
- loc.sp and global.fchunk, selected together from one language folder.

The existing File > Add assets and Discover assets commands remain. Explicit shared-asset overrides take precedence over auto-selection; an explicit installation refresh replaces previously auto-selected shared roles but keeps manual shared overrides. The open package is not itself added as a dependency. Ambiguous or incomplete selections are not guessed. Search bounds: 5 ancestor levels, 64 language directories, 4096 entries per directory, 65536 entries overall per legacy scan, existing recursive directory/depth bounds. Reparse-point entries are skipped. These are known roles, not a fully recovered arbitrary native dependency graph; other GUI packages, menusmaster.sp, EBoard.sp and modded resource variants remain manually selected where appropriate. Optional artwork may add substantial memory use.

Use **File > Choose game installation…** for a GUI package copied outside the original installation. Select the directory containing Locale, rather than a language subdirectory. Output / details and diagnostic JSON include selected paths, inferred root, language and discovery notes. Preferences do not alter the journal or game files.

## Language profiles

Each immediate subdirectory of Locale with one canonical loc.sp and one canonical global.fchunk becomes a named candidate. A single flat pair is supported for standalone fixtures. Profiles are discovered by paths; the selected pair is validated before activation (package parsing, localization roles, nonempty string catalogs, no conflicting or overlapping IDs across the pair). The same numeric ID in different languages is not a conflict. An invalid pair is not published. Selection prefers the saved language, then English, then a single available profile; otherwise no language is guessed. Switching replaces the two localization roles together, leaves the current page/journal unchanged and refreshes the normal preview when auto-preview is enabled. Manual variant selection clears the installed-language label. Switching back to a named installed profile uses that profile's original file paths, so keep custom localization exports separately.

The toolbar also has **Raw IDs**, a view-only resolver projection for composed page previews and explicit button-state previews. It shows stored ID references, including unresolved ones, without modifying packages, font resources or the normal resolver. It does not change stored-pose editing, timeline rendering or advanced diagnostic views. Text geometry still depends on the available fonts and existing scene visibility. Translated mode retains the previous strict resolver behavior; missing IDs are not silently replaced by English.

**Tools > Localization workspace… > Compare languages…** displays an ID across the active dependencies and each discovered profile, with missing IDs and unreadable profiles shown explicitly. This is read-only. Creating/editing IDs remains available through the existing per-pair workspace. Batch multi-language writes, fallback preview policy, persistent project-level localization manifests, and font atlas authoring are not implemented in this release.

## Validation

Added `InstalledGameDependenciesTests.Run` to the managed acceptance group **Installed dependency and language profiles**. It builds a temporary installation with authentic English fixtures and a synthetic translated copy, exercises root detection, media subdirectory discovery, duplicate/incomplete pairs, optional shader identity, preference selection, swapped role rejection, cross-language resolver isolation, raw ID behavior, and explicit root / flat fixture support. The independent Python fixture check validated the actual stock catalogs (2028 + 4537 unique IDs, no overlap) and reconstructed a synthetic variant where ID:236686 maps to TEST EXIT rather than EXIT. This is not a genuine German/French package or proof of native runtime compatibility. See `evidence/localization-v0934-language-fixture.json`.

No .NET SDK or C# compiler was available in the execution environment. Managed compilation and tests were not run; WPF rendering and stock-game validation are pending. Full and patch archive contents are checked against the baseline. No new runtime or build dependencies.

## Windows acceptance

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -AdOnly -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('Installed dependency and language profiles','ManagedDiscoveryTests.Run','Localization workspace and font coverage')"
```

Open a GUI package under the game's media folder. Confirm the toolbar lists installed language directories, English or the remembered language is selected, and Output / details lists Fonts and authenticated shader/artwork packages when present. Switch German/French, inspect the same menu page, toggle Raw IDs, and compare ID:236686 in the localization manager. Confirm the journal count does not change. Try opening a copied GUI outside the game and choose the installation root once. Manual Add assets can override shared resources. Use a genuine second language pair for validation; only English and a synthetic variant were available for the independent investigation here.
