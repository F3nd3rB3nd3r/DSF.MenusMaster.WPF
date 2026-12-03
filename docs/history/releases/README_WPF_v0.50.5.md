# v0.50.5 — WPF build stabilization

Maintenance release based on v0.50.4. The user’s build log confirms Core compilation and the package static-initialization and source dependency checks passed. The WPF project then reported six errors and two warnings. The full acceptance suite has not been run.

## Source corrections

| Reported location | Correction |
|---|---|
| WorkspaceAnimationPane.cs:59, CS1061 | Qualify `System.Windows.Input.Key.Enter`; the pane's `Key` property resolves to a selected KeyItem, not the keyboard enum. |
| ManagedWorkspaceViewport.cs:54,72, CS0246/CS0103 | Import `System.IO` for the two InvalidDataException references. |
| ManagedWorkspace.cs:104–106, CS0103 | Use named constructor argument `TimingLabel:` instead of assignment `TimingLabel=` for DynamicBrowser, ChapterLabels and MissionPose. Keep record `with { TimingLabel=... }` assignments unchanged. |
| WorkspaceLogicPane.cs:24, CS0108 | Rename the custom data-load predicate to `IsLogicLoaded` and update both ManagedWorkspace callers. Preserve its original `data!=null` meaning. |
| ManagedInspectorWindow.cs:65, CS0108 | Rename the sprite-resource tab factory to `SpriteResourcesTab` and update its caller, avoiding FrameworkElement.Resources. |

## Validation and limitations

The working tree matched all 777 baseline archive entries before modification. All edits to application source are confined to five Editor files. A targeted scan of 22 top-level Editor C# files found no additional unqualified InvalidDataException references missing System.IO, and no further obvious PreviewOptions named-argument assignment mistakes in the scanned constructor patterns. This is a limited textual check, not C# semantic analysis. No Core, Tests, Native, or historical binary fixture changes were made. There is no .NET SDK or Windows runtime available here; the actual v0.50.5 build, WPF startup, acceptance suite and native renderer execution are unverified.

## Apply

Extract the patch over an unchanged v0.50.4 tree, or extract the full archive into a clean directory. First run the focused compilation check:

```powershell
dotnet build .\Editor\DSF.MenusMaster.Editor.csproj -c Release
```

If successful, run `Build.ps1` normally. No new feature development until the complete build and subsequent validation are stable.
