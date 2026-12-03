# Managed rendering preparation checkpoint

This update continues the managed-button checkpoint, concentrating on independent CPU-side rendering preparation. The production viewport and native renderer remain unchanged. The new **Managed 2D preview** is a separate experimental window, available for an unmodified stored pose without dynamic fixtures or pending edits. Its packet preparation does not invoke Node.js; the main editor still requires the reference backend for opening/inspection and normal rendering.

## Implementation

- `Core/RenderGeometry.cs`: pooled 24-byte XY/RGBA mesh and 16-bit index decoding, inherited and frame-relative stored transforms, anchors, pivots, rotation, constraints, scalar color operations, sprite and mesh packets in draw-list order; bounded bitmap text rendering.
- `Core/RenderDependencies.cs`: localization, bitmap font/glyph and kerning decoding, dependency conflicts, local precedence, stored ID text lookup, wrapped/unwrapped layout, alignment, whitespace/fallback glyphs and font scale handling.
- `Editor/ManagedPreview.cs`: submits independently prepared geometry and deterministic DDS assets to the existing native renderer. Reports omissions. Native shaders and offscreen composition are disabled in this experimental profile.
- `Tests/ManagedRenderTests.cs`: complete managed parity checks for raw mesh data, localization and font data, transform arrays, glyph metrics, packet order, UV/color and float32 position hashes. Includes synthetic cases for edge conditions. These C# tests are authored, not executed.

## Build and verification

Use a clean project directory. The project targets .NET 10; the native renderer requires the usual Windows/MSVC setup. Build with:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

Run the CPU-side managed rendering tests without Node.js or GPU initialization:

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-render-only
```

Required resources: GUI_FrontEnd(10).fchunk, GUI_Online(3).fchunk, GUI_SinglePlayer(3).fchunk, GUI_FilmDirector(2).fchunk, GUI_Permanent(3).fchunk, menusmaster(6).sp, Fonts.fchunk, loc(2).sp, global(2).fchunk. The C# runner and JS oracle accept unsuffixed names as well. Use exact original files (hashes in evidence); originals are not included in the source ZIP. The Python raw audit expects the suffixed filenames listed in the oracle.

Reference regeneration from the project directory (replace FIXTURES with the directory):

```text
node Tests/managed-render-oracle.js FIXTURES evidence/managed-render-oracle.json
node Tests/managed-render-oracle.js FIXTURES evidence/managed-render-deps-oracle.json --deps
node Tests/managed-render-scene-check.js FIXTURES
python Tests/verify-managed-render.py FIXTURES . evidence/managed-render-independent.json
node Tests/managed-render-synthetic.js
```

Executed: two reference profiles across 297 AD pages each; independent raw Python mesh hashes for 1,828 meshes across six packages; raw dependency decoding for three packages (6,565 localization records before merge, 1,015 glyphs across three fonts, zero observed kerning pairs, three font DDS atlases); 12 normal reference-worker comparisons covering all six packages; 12 synthetic text, 192 color and 16 matrix reference cases; static XAML control/handler check. The independent Python decoder matches all reference raw mesh hashes; dependency counts match the reference and the complete dependency hashes are stored for managed parity. Reference worker comparison checks bounded packet identity/order, complete UV/ARGB data and float32 vertex positions. The larger oracle contains expected outputs, not executed managed results. See evidence/managed-render-preparation-verification.json for counts and hashes.

## Remaining limitations

No .NET SDK was available in the execution environment; access to the official SDK host failed. C# source was not compiled or executed, and the WPF window was not opened. No new GPU/framebuffer or game validation was performed. The historical regression suite was not rerun. Bounded packets deliberately exclude masks, zone scheduling, camera 3D geometry, page layers, animated or dynamic authored pose, host state and original mesh shader bindings. The normal editor still uses JavaScript; the new modal is not a replacement for its viewport. Counts of omitted draw occurrences are not a visual accuracy metric. The next step is managed masks, zone/layer scheduling, scene sampling and shader/material metadata, followed by native composition and Windows parity. The custom-button label issue is unchanged.
