# v0.88.2-ui.1 — Top-level menu contrast hotfix

Incremental base: v0.88.1-ui.1. Common upstream: v0.76.4.

## Windows evidence
The user's v0.88.1 screenshots show the Fluent dark toolbar, dropdowns and hierarchy now readable, but the main menu titles (File, Edit, View, Object, Animation, Logic, Tools) are invisible while submenus still open and are readable. The user confirms automatic page preview, disabling it, playback and animation editing. Screenshot shows preview 23.6 FPS; no new benchmark was conducted. 

## Changes
The main menu already used a dynamic band background and foreground, but top-level string headers were dependent on the framework template and forced to 27 units high. TopLevelMenu now supplies a TextBlock header with explicit dynamic WorkspaceForeground, also applies the same foreground to the MenuItem, sets an automation name and replaces fixed height with a minimum height. The native menu template, submenu entries, command handlers and grouping remain intact. This is a targeted contrast/layout fix based on the source and screenshot, not a confirmed diagnosis of the internal Fluent template.

Only three Editor source/project files change: ManagedWorkspace.cs, WorkspaceTheme.cs, DSF.MenusMaster.Editor.csproj. No renderer, scheduler, compiler or journal changes. Existing keyframe compilation latency remains unresolved in Core.

## Test
Build with Build.ps1. Check all seven titles in Dark, Light and Classic, switch themes both directions without restarting, open menus with mouse and keyboard (Alt, arrows), and verify disabled menu behavior during operations. Check at the usual Windows DPI and a higher scaling if convenient. No need to repeat the complete playback test. Windows compilation and visual verification have not been performed here.
