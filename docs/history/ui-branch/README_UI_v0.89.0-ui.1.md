# v0.89.0-ui.1 — final UI refinement and integration candidate

Based on v0.88.2-ui.1; common ancestor v0.76.4. Only four Editor files changed in this final release: App.xaml, WorkspaceTheme.cs, ManagedWorkspace.cs (version only), DSF.MenusMaster.Editor.csproj (version only). The seven top-level menu headers use an opt-in compact template (28 DIP minimum border plus margin, natural text sizing), with explicit theme foreground and native MenuItem/Popup behavior. Submenu templates remain framework-provided; no global style override. Classic retains its other framework controls but shares the compact header.

The upstream Fluent header template has hard-coded outer and inner margins; merely shrinking Height can clip labels. Reference inspected: https://raw.githubusercontent.com/dotnet/wpf/main/src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Fluent/Styles/MenuItem.xaml (main branch; installed Windows SDK template may differ).

## Windows acceptance (final candidate)
Extract full archive to a clean directory, use copies of game resources, build with `powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1`.

- [ ] Build passes all dependency and published ABI checks; launch.
- [ ] Dark, Light, Classic: menu text, hover/open states, compact height, all seven menus, nested Advanced editing, keyboard arrows / Escape / Alt or F10, and 100/125/150% DPI. No clipping; verify popup scrolling on small windows.
- [ ] Select pages rapidly: auto preview and auto timeline identify current page; disable auto preview and confirm manual preview. Advanced render options remain available under Tools.
- [ ] Zoom/pan/focus, one-click Edit selection, drag position, resize a supported object, protected scales refused, Escape cancels. Undo/redo one history entry per successful edit.
- [ ] Create text and save project to a new file, reopen or replay the journal from pristine source, compare compiled package digest; no original overwrite. Verify existing journal fixtures.
- [ ] Timeline play/pause/stop, speed/cap, edit and undo a private keyframe. Switch pages during playback and close safely.
- [ ] Inspect resources and logic/navigation; check no old page data appears; try a bounded native link edit on a copy and undo.
- [ ] Restart and verify preferences. Compare warm/cold exports for identical profile/scene/frame and dependency list; use `DSF_MM_DISABLE_GPU_REUSE=1` for the cold process. Minimize/restore and verify rendering.

For managed AD tests, run `powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -Resources '<game resource directory>' -AdOnly`. The actual Windows test logs and game runtime validation are still required; none were run in this environment. Full AD suite may take significant time.

## Status and boundaries
The A–H UI implementation and audit deliverables are complete to the current branch scope; final Windows acceptance and merge into a newer main branch remain pending. Initial Windows verification history: hierarchy/navigation, rendering, text creation, history, viewport movement, supported resize, resource browsing, logic navigation, 10/10 playback checkpoint and auto preview confirmed; theme menu contrast corrected in v0.88.2. Not all authoring paths, DDS formats, scaling cases or runtime parity have been tested. Editing latency remains about 5 s for the measured fourth keyframe edit. No Core or Native changes; no new script dependencies. See merge notes for priorities.
