# v0.81.0-ui.1 — E: Object creation and resource browsing

Incremental base: exact v0.80.0-ui.1. Common upstream: v0.76.4. Primary target: retail PC AD/SDF 173. This is a UI-only release; no binary class, ownership, relocation or renderer expansion.

## Creation workflow

- Use Object > Create Text/Sprite/Container/Mesh/Button/Page link/Back button to enter authored coordinates directly. The existing Create object expander also retains click-to-place and numeric modes.
- The dialog now shows a searchable same-SDF page library, a list of compatible source styles and a separate object properties/control configuration pane. It shows the source identity, pivot, texture UID or stored text and eligible counts. Choose a page from the filtered list; pages containing candidate roots can still have no compiler-eligible styles.
- For a texture-backed style, Preview style texture loads a raw top-mip thumbnail when its DDS is resolved. It is not a UV-cropped, shader-composited sprite preview. Clicked placement coordinates remain unchanged unless explicitly replaced by Use selected style position.
- Page-link destinations are searchable. Existing input list, optional sound/feedback and label fields remain. Generic button creation does not guarantee application-specific action behavior. The final compiler and journal calls are unchanged; the compiler can reject an eligible style at final inspection/registration. Existing cross-page container behavior is root-shell only.
- Creation is limited to authenticated AD pages, as in the original toolbox. No additional AB editing or arbitrary resource binding is enabled.

## Resource browser

Open from Resources toolbar, View/Object menus, Create object expander, or a selected object's Appearance/resource inspector. Search textures by UID, working-package consumer name/page or origin; inspect resolved fonts, localization strings and mesh-object references. When launched with a selected texture-bearing object, the browser filters to its UID. Switch categories or Clear to browse the whole catalog.

Texture rows report missing and conflicting identities, original dimensions and formats, source files and working-package consumers. Select a current-page consumer to return to its hierarchy entry. Export original DDS uses the existing strict `ReadReferencedDds` validation (all UID occurrences must be byte-identical). It does not import, replace or rebind assets. Font entries are resolved single-atlas fonts and conflicts, not an exhaustive unsupported font inventory; mesh rows are object references, not decoded geometry/material catalog. Dependency parse failures are reported through the existing workspace error path.

Thumbnails: UI-only software preview of legacy 2D DXT1/3/5, max source dimensions 4096, max read 32 MiB, max output 512 × 512, nearest sample; unsupported DDS formats remain listed with an explanatory error. A short debounce and generation checks suppress stale preview updates. No Direct3D or package changes. Raw alpha/atlas appearance is not game reproduction.

## Verification

- Exact original 59 main command registrations retained. New commands supplement, not replace, the old ones.
- Context menu and existing viewport mouse handlers unchanged. Original `InspectVisualPlacement` and `WorkspaceVisualToolbox.Step` -> `Commit` routes retained. Existing property builders unchanged.
- Protected directories Core, Native, Tests, evidence, tools, shared Directory.Build.props unchanged against exact v0.76.4 archive.
- Independent Python translation of thumbnail equations matched Pillow DDS decoder on 120 synthetic fixtures (40 each DXT1, DXT3, DXT5; 59,496 sampled pixels). This is not a test of the compiled C# implementation. Optional model script is external verification only, never called by the editor.
- WPF/.NET compilation, Windows launch, managed acceptance and actual game export tests NOT performed here. User confirmed previous C navigation, but not drag/resize. D has not been Windows tested yet.

## Windows checkpoint E (download and test now)

Extract full repository to a new folder. Run `powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1`.

1. Open a stock authenticated retail AD GUI_FrontEnd.fchunk and add the same dependencies as before. Render Stored pose (not a custom Preview). Select a visible object, e.g. logo. Verify the categorized inspector, Edit selection, Move, Uniform resize and Apply/Cancel. Cancel first; no export needed.
2. Open Resources, clear the initial UID filter, search for logo, select a texture and inspect the thumbnail and consumer list. Check Fonts, Localization and Mesh objects. Select a consumer on the current page; verify hierarchy navigation. Missing dependency or unsupported format should produce a readable explanation.
3. Expand Create object; choose Text or Sprite, click a position, filter library pages/styles and inspect the style. Cancel once to verify unchanged journal. Repeat using Queue edits (atomic draft preview) and try a compatible style, then discard the draft. If no compatible style is listed for the chosen page, choose another same-SDF source page. Try Page link destination filtering if desired. Do not overwrite original game assets.
4. Check resizing the creation/resource dialog; send screenshot(s) or first build error if any. Full managed acceptance/in-game export tests can wait.

Next: F — Animation workspace (after checkpoint, no additional immediate download needed). Deferred: editor-only object visibility, axis-specific visual handles, direct rotation, dark theme and full resource authoring integration.
