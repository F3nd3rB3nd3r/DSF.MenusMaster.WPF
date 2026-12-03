# v0.83.0-ui.1 — G: Logic and callback workspace

Incremental base: v0.82.0-ui.1; common upstream: v0.76.4.

## Implementation
- Logic toolbar/menu opens a collapsible horizontal workspace under the viewport; right Properties remains accessible. Timeline and logic panels are mutually exclusive when expanded, preserving the existing pause-on-collapse behavior. Right-hand Logic tab remains a launcher.
- Three columns: current-page incoming/outgoing direct links and retargeting; registered controls, numeric command events, expression inspection and event authoring; searchable callback catalog and grouped native-control/local-action/named-integer authoring.
- Direct navigation filter searches source, button and destination; selected link draws a source → registered button → destination diagram. Incoming, unresolved, protected and authenticated outgoing links are distinguished. The diagram is adjacency evidence, not execution or a reconstructed conditional control-flow graph.
- Expression filter searches ID, scope, callback, text literal and operator. Conditions and commands are separately labelled. Callback catalog shows observed names, addresses, arities, usage counts and expression references; Find callback uses moves inspection to the page-wide expression filter, without selecting an event for editing.
- Typed event callback template search is limited to existing compiler-approved templates from the selected same-SDF page. Preserves argument text while the same template remains selected. Argument validation and actual compiler calls are unchanged. Existing JSON argument input retained.
- Ordinary history labels added for existing logic journal steps; each existing guarded edit remains one undoable operation. No new journal fields or operation semantics. Dialog buttons describe applying edits rather than staging in normal mode. Advanced queue remains available.
- No new native callback semantics, graph authoring, binary reconstruction or AB changes. Conditions/branches use the existing bounded dialogs, not an inferred graph.

## Verification
Static archive comparison against v0.76.4 protects Core, Native, Tests, evidence, tools, build scripts and shared project metadata. All 59 original Add registrations and 12 WorkspaceLogic call-pattern occurrences matched the preceding release. Existing UpdateButtons, selection and event binding lines, shell compiler event wiring and revision identity check retained. Source dependency file/worker audit model and frozen offline hashes passed; XAML/project XML parse passed. Eight independent navigation-filter examples passed (Python external to repository, not C# execution). No .NET SDK or Windows WPF runtime in this environment. No Windows compilation, runtime behavior or game export validation claimed.

## Windows checkpoint G — download now
Extract full repository to a clean directory, run `powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1`.
1. Open AD FrontEnd and dependencies. Render Main Menu. Open Logic; select a direct link and inspect source/button/target, then filter links, follow and return. Test a protected link without editing.
2. Select a registered button and its numeric event. Filter expressions; inspect a condition/command. Search callback catalog, select an observed callback and Find callback uses. Verify event authoring is disabled when there is no event selected. Open typed callback editor and filter approved templates, cancel without applying. Optionally retarget a supported link in a disposable copy, verify history, Undo and Redo; do not save over original game file.
3. Open Timeline; verify Logic collapses and Properties stays accessible. Load a scene, filter tracks, zoom timeline, scrub and play/pause. Test key editing only on a supported private curve and undo.
4. Create text normally with queue disabled; verify history, Undo/Redo, and new edit after Undo. Verify RGB thumbnail (e013068fcf05d72c if available). Advanced atomic editing remains optional.

Milestone H next: responsiveness measurements, render invalidation/cache lifecycle, automatic validated viewport mouse-release editing, contextual controls and remaining polish. Keep reverse-engineering tasks on main branch.
