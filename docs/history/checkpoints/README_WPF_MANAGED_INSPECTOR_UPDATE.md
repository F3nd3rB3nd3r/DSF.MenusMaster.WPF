# Managed Inspector Update — WPF development checkpoint

Baseline: `DSF_MenusMaster_WPF_Managed_Workspace_Update.zip`.
Scope: retail PC AD packages only. No changes to the legacy production viewport, native renderer, reference JavaScript, or the two ChapterSelect test FCHUNKs. This is source implementation and reference/independent evidence, not a compiled Windows build or actual in-game validation.

## New managed workspace functionality

* **Inspect page** opens a searchable tabbed inspector. Objects expose name/class/UID/parent, flags, mask, resource/texture, dimensions, and private layout ownership. Editable object operations: position/scale, compatible propagation, shared stored literal text, bounded sprite cloning/deletion.
* **Editable curves** exposes the compiler's private curves for channels 0/1/34/35. Key value/frame, TCB, interior insert/remove transactions use existing compiler and journal contracts. The **Authored scenes** tab separately inspects supported read-only numeric tracks and samples their values at a specified authored frame. It is not a native lifecycle simulation.
* **Sprite resources** lists every authored consumer of a shared sprite resource; shared UV changes require confirmation. Compatible individual sprite resource reassignment uses exact existing binding choices.
* **Logic expressions** shows authored scopes/atoms, private/pristine status, numeric and comparison write candidates, and compatible whole-call replacements. **Conditional links** exposes validated destination candidates. **Append command** presents same-page supported literal donor candidates and existing scopes; the compiler is the final authority for target-chain, cache, storage and callback ownership. Nonlinear/unverified candidates can be rejected. Individual string/variable/function reference editing still needs an independent UI; general dynamic action execution remains unported.
* **Visual move** opens a separate stored 2D preview using managed packet preparation and Direct3D. Choose a rendered privately movable object from a list or by its draw-packet AABB. Drag the outline; optional 1/4/8/16 pixel snapping; commit to a managed layout transaction. The original geometry does not move live until compilation and reopening the preview. The solver samples the actual stored transform, inverts the 2x2 translation Jacobian, checks finite bounds and a 0.25 pixel residual. Protected, relative, singular, camera/zone and constraint-derived stock geometries are rejected. AABBs are not native game hit regions. No rotation/3D manipulation or visual resize gesture is introduced here. Scale can be edited numerically.
* **Undo/Redo** stores journal text only. Each restoration replays the authenticated source and verifies every intermediate output hash. The cursor advances only after successful reconstruction. New edits discard the redo branch; opening another package resets history. Importing a journal is one history checkpoint; its internal steps are not individually expanded into undo entries. Undo to original restores the clean package. Journals retain their existing twelve-transaction cap.

New files: `Core/ManagedInspector.cs`, `Editor/ManagedInspectorWindow.cs`, `Editor/ManagedVisualMove.cs`, `Tests/ManagedInspectorTests.cs`. Changed: `Editor/ManagedWorkspace.cs`, `Editor/ManagedPreview.cs`, `Tests/Program.cs`, `Tests/ManagedBuildContract.cs`, `Build-ManagedOnly.ps1`. Existing managed compiler authentication and reference backend are retained. The compiled publish audit now expects the inspector and visual move types.

## Verification actually executed here

* `Tests/managed-inspector-oracle.js`: 16 real reference drag cases on all six original retail AD packages (6 roots, 6 ordinary children, 4 rotated children). Centered finite differences were compared against the earlier JS forward-difference Jacobian. Every case met the normalized coordinate tolerance; maximum observed difference 5.960464477539063e-8. Maximum world-origin residual 0.0001220703125 pixels in these selected cases.
* `Tests/verify-managed-inspector.py`: all 16 centered inverse-translation calculations independently reproduced from the recorded perturbations; each final position and matrix flag was independently written into the authenticated original binary and matched the reference SHA-256. These are **base-position** hashes, not a claim that managed scene/reset propagation for these 16 moves has been executed.
* Re-executed independent Python regressions: 6/6 keyframe hashes, 5/5 logic reference and call hashes, 2/2 action append hashes.
* 11 static source/publish configuration and reference hash checks, including lexical delimiters (not compilation), no process/worker calls in managed runtime, no Node command in managed build, and the unchanged ChapterSelect clone/control files. Legacy XAML contract: 73 named controls and 62 handlers.
* New managed parity test suite authored (not executed): 16 drag math/base-position hashes; 12 journal authoring/replay cases based on previously verified binary hashes; history branching, singular/nonfinite translation rejection, page-scoped draw bounds, and inspector candidate checks. The new journal cases cover integer/float, comparison, conditional link, whole call, keyframe, insertion, UV, rebind, stored text, append and TCB.

The .NET SDK, Windows WPF and Direct3D runtime are unavailable in this container. No C# compile or runtime parity is claimed. No full historical renderer regression suite was rerun. The native game label visibility issue remains unresolved.

## Build and test

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build-ManagedOnly.ps1
.\build\app-managed\DSF.MenusMaster.Editor.exe
```

Open the original GUI_FrontEnd.fchunk, select a page, then choose Inspect page or Visual move. Compile one transaction at a time; reopen the preview to see its rebuilt revision. Undo/Redo restores journal checkpoints. Save project writes a separate FCHUNK and replayable JSON. Never replace the original game file without a backup.

```powershell
dotnet run --project Tests/DSF.MenusMaster.Parity.csproj -c Release -- "E:\Path\To\Original\Fixtures" . --managed-inspector-only
```

The test command does not launch Node.js or initialize GPU. The normal `Build.ps1` still supports the full legacy editor. `Build-ManagedOnly.ps1 -Resources ...` now includes the new test suite along with earlier managed parity suites. The source archive retains JS for offline historical comparison and the full legacy build, while the managed-only publish remains designed to exclude it.

## Next priorities

1. Verify actual managed compilation and run the complete managed-only test set on Windows, fixing errors before default backend replacement.
2. Port the bounded dynamic action interpreter/variable model and host fixtures into C#, including callback trace support and safe scene/object activation. This remains a significant reference dependency.
3. Expand independent UI to individual reference substitutions, native function selection and richer resource/property editing, live visual manipulation, rotation and depth.
4. Improve native framebuffer/material reproduction, arbitrary hierarchy duplication, and the custom button label lifecycle. No increase to the previous ~94% overall subjective estimate is claimed until managed runtime parity is established.
