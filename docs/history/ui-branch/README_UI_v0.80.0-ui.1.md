# v0.80.0-ui.1 — D: Property inspector and contextual editing

Incremental base: v0.79.0-ui.1. Common upstream: v0.76.4.

## Windows feedback on C
The user confirmed build/launch, stored-pose rendering, wheel zoom, middle/Space-drag pan, selection while zoomed, focus and fit. Movement and resizing were not tested. The screenshot heading reads `Main Menu · Preview · Preview rendered` (custom preview); no object is selected there. Neither is sufficient for direct dragging. Direct drag still requires authenticated AD, a complete stored pose, a supported object/operation and drawn bounds. The user requested explicit edit mode, discoverable XY movement/scaling and less simultaneous UI clutter.

## Changes
- Property inspector groups Position and scale, Rotation and anchor, Appearance/resource and Technical identifiers. Empty selection hides the empty editors. Each axis is labelled; private/protected field availability is explicit. Stored values, proposed values and numeric validation messages remain distinct.
- Opening Rotation and anchor performs the existing guarded inspection on demand, with manual re-inspection available. Selection changes collapse this section and discard the old ownership result. No graph inspection on every hierarchy selection. Unsupported fields are read-only; there is no new authoring coverage.
- Replace Manipulate selection checkbox with a toggle labelled Edit selection / Editing — exit. A contextual hint explains disabled states and how to move or scale. Render editable pose invokes the existing stored-pose command. Numeric position and independent X/Y scale fields remain accessible when their ownership checks allow them, even without a complete stored pose.
- Snap/propagation controls appear in editing or placement as appropriate. Apply/Cancel are only visible during a proposal. While editing the row is measured but hidden until needed; the fixed-height drag note prevents changing the viewport extent when a proposal starts. Preview edits remains available because it also controls the inspector candidate preview path. Arrange remains available for a complete authenticated stored pose.
- No changes to drag geometry, ownership checks, native renderer, existing journal encoding or compiler routing. Direct independent axis resize handles, rotation gizmos, authored/editor-only object visibility and persistent edit mode across renders are not implemented. Re-enter edit mode after a render invalidates it.

## How to edit
1. Open a supported authenticated AD package and dependencies. Render editable pose (or Stored pose in the toolbar).
2. Select a visible object, e.g. logo. Choose Move or Uniform resize (or form a supported group for Move group).
3. Click Edit selection. Drag inside the gold selection bounds for X/Y translation, or drag the gold lower-right handle for uniform scaling.
4. Apply the proposal to compile and preview/confirm, or cancel to leave the package unchanged. For exact local X/Y position or independent X/Y scale, type finite values in Properties and use Apply position / scale. Rotation and anchor are separately guarded. Do not bypass a read-only field; some shared/animated records are unsupported by the existing compiler.

## Verification
Static checks and ZIP reconstruction only. No .NET SDK or Windows WPF runtime here; this is not a certified compile or runtime pass. C user testing did not cover dragging or resizing. Next recommended checkpoint: after E (creation/resources); optionally test D sooner if desired. Core/Native/Tests/evidence/tools and shared version file remain byte-identical to v0.76.4.
