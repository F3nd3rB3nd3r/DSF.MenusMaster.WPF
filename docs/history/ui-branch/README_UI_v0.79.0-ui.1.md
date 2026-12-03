# v0.79.0-ui.1 — C: viewport interaction

Baseline: exact v0.78.0-ui.1. The user provided a Windows screenshot confirming B builds, launches, page filter `main` returns 5/92, glyphs display, selection properties populate and rendering remains available. Hierarchy filtering itself, Back/Forward, and other paths were not verified in that screenshot.

## Implemented

- Replaced the fixed Viewbox with a clipped WPF Canvas host and a display-only affine transform on the original 1280 × 720 artboard. The image, group outlines, selection, resize handle and pending proposal share the same transform. The renderer still produces the original framebuffer; PNG export is not zoomed or cropped by this camera.
- Mouse wheel zoom about the cursor; +/- buttons zoom about the viewport center. Fit, 100% (one preview pixel per WPF DIP, not physical monitor pixels), focus selection, middle-button pan and Space+left-drag pan. F/G and +/- work with viewport keyboard focus. Fit recomputes when a splitter/window resizes; manual zoom preserves the game-space point at the viewport center where possible. New page/package fits by default; revision-preserving refresh keeps the camera.
- Capture and handle pan events before selection/placement, release on mouse-up, lost capture, disable or Escape. Camera zoom is blocked during an active object drag; resize cancels an active drag proposal. Panning is intentionally unrestricted; Fit restores an offscreen artboard. No edit or journal is produced by camera operations.
- Selection and proposal line widths and uniform-scale handle size compensate for zoom. Hit tolerance for the existing resize operation is 16 WPF DIP, converted to canvas pixels. Existing WPF GetPosition(canvas) automatically inverts the display transform; snapping, move, resize and placement still use game-pixel coordinates. No new direct rotation/axis-specific scaling or unsupported structural operation is introduced.
- Compact preview headline and status messages with incomplete dispatch warning retained. Full render summary/status is still in Preview, heading tooltip and expanded Output. Existing diagnostic export remains unchanged.

## Scope and limitations

Editor-only source changes (ManagedWorkspace, ManagedWorkspaceViewport, new WorkspaceViewportCamera, editor project version). Core, Native, Tests, evidence, tools and Directory.Build.props unchanged. The render invalidation/reset path is intentionally unchanged for H; zoom and pan do not call it. No shader/visual reproduction changes. No persistent zoom settings, optional grid, or rotation handles yet. WPF visual/interaction behavior, mouse capture and DPI handling require Windows testing. No C#/.NET SDK or Windows runtime available in this environment. Independent coordinate examples validate the equations, not compiled editor execution.

## Windows checkpoint C

Extract the full archive in a clean separate folder (or apply the incremental overlay to exact v0.78.0-ui.1). Build using:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

Open a disposable copy of GUI_FrontEnd.fchunk and add the same dependencies as before. Select Main Menu and render a stored pose. Check the following:

1. Fit shows the full 16:9 artboard; resize the window or splitters. 100% shows the artboard at 1 DIP per pixel. Test high-DPI scaling if available.
2. Wheel over a recognizable point on the logo; it should remain under the cursor. Zoom out and in, middle-drag and Space+left-drag. No selection change, new object, draft or transaction should result. Fit restores the artboard.
3. Select a visible object by clicking its displayed pixels at multiple zoom levels, then Focus selection; outline should remain aligned and not become excessively thick. Ctrl+click grouping and hierarchy search should still work.
4. Render stored pose, select an editable object, enable Manipulate selection, and drag to make a proposal at 100% and 200%. The equivalent movement in game pixels should be identical (e.g. 20 DIPs at 200% corresponds to 10 game pixels). Cancel proposals rather than accepting edits unless using a disposable copy. Try uniform resize and snapping, then cancel.
5. Arm a create-object tool, pan using Space+drag and confirm it does not place anything. Escape or right-click cancels placement; ordinary click should open the existing confirmation dialog. Cancel that dialog.
6. Switch page and check Fit; filter the current page and confirm the preview is retained. Open Output and Preview to verify full diagnostics are still present. A preview configured through the options dialog is not necessarily the editable stored pose; use Stored pose for manipulation.

Report compilation errors, blank/clipped preview, mismatched selection/drag locations, capture glitches, or any unexpected transactions. No in-game testing required for this UI milestone. Next D (property inspector) is planned as a non-testing release after this checkpoint.
