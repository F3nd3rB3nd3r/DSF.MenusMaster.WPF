# v0.86.0-ui.1 — Animation and logic control refinement (H3)

Incremental base: v0.85.1-ui.1. Common upstream: v0.76.4. AD remains primary.

## Animation
- Compact first/last and frame-step transport buttons with tooltips; previous/next key on current track.
- Established channel names (0 Position X, 1 Position Y, 34 Scale X, 35 Scale Y, 58 Sprite alpha) with IDs; other IDs remain numeric. Search accepts names and old `ch N` syntax.
- Click a marker to select the exact key. Gold authenticated private keys can be dragged horizontally; orange proposed marker; release requests one TimedKeyStep without changing its value. Gray keys are selection-only. Escape, capture loss, size changes, unloaded workspace and stale scene/track cancel a drag. Existing compiler rejects out-of-order or otherwise unsupported edits; no silent reordering. No live native rendering during drag. Compiler may impose additional restrictions. Curve editing and manual fields remain.
- Selected marker outline and visible timeline message near header. No new binary channel semantics.

## Logic
- Clear buttons for four filters, explicit condition/command/all filters, reset to all page expressions, and callback-use search resets expression kind.
- Labeled source/control/destination diagram highlights current page; retarget controls only for authenticated writable outgoing links. Static expression summary displays observed functions/text operands and scope, with full numbered serialized atoms and reference offsets under a collapsible details panel. No inferred execution flow or graph authoring.

## Verification
- 904 non-Editor upstream files hash-identical; original main command source unchanged except title; original animation/logic call sites retained by call-count comparison (one additional timed key path).
- Static script filename and worker audit model, XML parsing, full ZIP and exact patch reconstruction. 4545 independent coordinate model checks, not C# runtime tests.
- No .NET SDK or Windows WPF runtime here: C# build, pointer behavior, actual timeline edits and logic interaction not verified. v0.85.1 resize fallback also pending. Direct key timing can be refused by existing compiler; no compiler changes.

## Next Windows checkpoint
Skip downloading this release; combine with v0.87.0-ui.1 performance checkpoint. Test marker selection, private key time drag, undo/redo, invalid neighboring frame refusal, Esc cancellation, read-only markers, filter reset and navigation. Use a copy of the package; no in-game validation yet.
