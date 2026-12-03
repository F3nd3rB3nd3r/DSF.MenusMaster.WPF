# v0.14.0 — Menus Master Studio-to-AD semantic mapping

**Purpose:** supplement the retail WPF editor with evidence about original authoring concepts and their generated binary counterparts. Cut-content restoration is explicitly out of scope. The WPF v0.94.1.1 archive is read-only; no editor or game file was modified.

## Evidence levels
- Video: visible UI terminology and authoring workflow; not a controlled export experiment.
- Historical: original A5/AB metadata and material XML; do not assume all IDs and layouts match AD.
- AD source: actual archived WPF C# readers/compilers; some paths are bounded candidates, not general support.
- AD fixture: independent read-only traversal of three earlier uploaded files, using their exact hashes. This is not a new export from the original Studio or current WPF.

## Video index
The supplied 640×480 clip lasts approximately 459 seconds. The local archive stores extracted reference frames under `frames/`. The matching points in the source clip are listed in seconds.
- 80: Studio XML output, Data Generator, relocatable SDF.
- 175: object layer/scene/zone tabs, resource browser, UV editor, W/H/Pos/Anchor, static channel.
- 225: four 3D views, 3D zone, local/world/camera controls, resource Mesh3D viewer.
- 270: selected rotation channel, curve editor, TCB Spline, Constant pre/post selectors.
- 345: language selector and localized text resources.
- 375: platform drivers and SDK architecture.
The video describes CSV-based multilingual authoring; the game stores localization separately. No audio transcription was performed. The demo is not established to be the exact Studio version used on Driver: San Francisco.

## AD mapping
`studio_to_ad_map.csv` contains 28 concept-to-record paths, source anchors and qualifications. AD pointer slots are recognized using relocation tables; scalar values must not be interpreted as pointers just because they look like addresses. AD payload offsets are relative to the byte after the 20-byte SDF header. On the primary fixture SDF starts at 0x131A020, payload starts at 0x131A034; add the payload offset to the latter for absolute file offsets. Historical Xbox files are big-endian and revision-specific. Do not copy raw A5/AB field layouts into AD.

## Actual exported-file trace
`ad_trace.json` and `generated_button_fields.csv` document a previous experimental `GUI_FrontEnd_ChapterSelect_NewButton.fchunk`, compared with authenticated original `GUI_FrontEnd(10).fchunk` and previous `GUI_FrontEnd_ChapterSelect_Control.fchunk`. Main Menu visual object count increases from 65 to 71; class slots 80062 → 80178 and relocation slots 347207 → 347700 in the first SDF. New CbuttonPage at 0x698080, visual root CObjectText at 0x6986A4, text buffer at 0x699BDC; new button is index 8 in a nine-button list. Root object has 14 Main tracks, 5 OUT tracks and 1 in_start track. Button has 16 parameter records (14 command parameters, 2 animation-list parameters), four command owners non-null. The extra class/relocation records are compiler machinery, not extra visual objects.

**Important finding:** this older output contains destination string `ChapterSelect` but packed word `0x000C0001` instead of `0x000E0001` (13 characters plus terminator). The control fixture changes just two bytes of the destination pointer at absolute offsets 0x19386C8–0x19386C9, leaving old length metadata `0x00100001`. The archived later WPF code `CompileSafeDirectPageLink` and `CompileRegisteredNavigation` path recompute the metadata; this is a useful historical negative test, NOT evidence of a current defect. Do not install or export these fixtures as validated working mods.

Reproduce with Python 3 (stdlib only):
```
python trace_ad.py <folder containing the three exact fixture files> --out ad_trace.json
```
The script intentionally validates exact hashes and is not a general parser or compiler. It uses no game executables or Windows runtime. It reports the stale metadata rather than treating it as valid. No game assets are bundled.

## WPF integration priorities
1. Read-only semantic binary provenance inspector: property → typed record → relative and absolute offset → raw bytes → relocation/class ownership → inbound consumers. Label records as base, scene override, reset, resource, native input/event, expression, or generated infrastructure. Do not turn unknown records into editable fields.
2. Revision-scoped original channel registry and method labels: compare actual AD observations with the AB registry, preserve numeric ID, distinguish original names from convenient labels. TCB Spline is directly observed in video; existing evaluator remains bounded, not proven native. Do not infer shape IDs from the video alone.
3. Export provenance manifest: track semantic journal operations, allocations, retirements, pointer changes, class/relocation metadata, CHNK rebuild and relocated addresses. Generate from compiler/reparse, not a naïve absolute-byte diff. Reuse existing journal/authentication/ownership safeguards. A moved or edited object may require base, scene and reset changes.
4. Resource usage inspector: all consumers of a sprite, text, texture, material or animation envelope; shared vs private. Distinguish resource edits from object edits. Read-only first.
5. Authoring-style sidecar model: human-readable XML or JSON and separate multilingual text table if useful; do not call it the original Studio XML format until schema evidence exists. Use controlled single-change AD exports and round-trip tests before enabling writes.

Retain source names and hashes with every mapping. For AD tests, run existing build/managed gate in Windows using the authenticated game installation, then exercise controlled edits and stock-game checks when appropriate. Keep AD primary, no ASI requirement, no JS/Python runtime dependency; this Python tool is offline evidence only.

## Supplemental data
The v0.13.0 channel terminology differential, native signature differential, material-method name hashes, retail method matches, and shader-effect comparisons are preserved in this research directory. The six original material XML documents are kept in the local archive under `historical_material_xml/`. The retail comparisons preserve the observed method and effect relationships. The historical shader pairs differ from retail; use name evidence without transplanting historical shader behavior.

## Limitations
No original Studio source or original full project XML has been recovered. No native runtime validation, Windows WPF build, or new exports were performed. The current Codex checkout may differ from the archived WPF baseline. Six July compressed packages remain undecoded but are not required to proceed with AD authoring provenance. The frame samples and existing source inspection do not authenticate every field or exact visual unit conversion.
