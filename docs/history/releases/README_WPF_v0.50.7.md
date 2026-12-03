# v0.50.7 — Online fixture block ordinal correction

Maintenance only. User's partial v0.50.6 run passed seven named binary reference cases in three groups, then failed on a page lookup. All three groups have a subsequent Online fixture targeting SDF 0xDCD020 but declaring block 0. The independent reader confirms GUI_Online contains SDF 173 blocks at 0x80D020 (ordinal 0), 0xDCD020 (ordinal 1), and 0x13BF020 (ordinal 2), in CHNK directory traversal order, matching the C# Package parser's order. The target page names and stored offsets belong to ordinal 1.

Audited 25 scenarios and 102 named steps across four historical reference files against authenticated original resources, tracking generated blank pages by name and offset. Corrected four scenario block values and ten named step block values in the v0.37.0, v0.38.0, v0.39.0 and v0.40.0 reference JSON. The fourth correction is preventive for hierarchy editing. All other fixture data, including expected binary hashes, is unchanged. No C# compiler, test assertion, renderer, or validation script changes.

Do not apply while an acceptance run is active. Finish the v0.50.6 run first, then apply this patch over v0.50.6. A full rebuild of the native renderer is unnecessary for this data-only fix. Select the affected four groups with Validate-Managed.ps1 -Group or rerun the complete suite after other failures are addressed.

The corrected metadata was independently verified; the .NET SDK is unavailable here, so managed execution of the corrected cases remains pending. Further failures may be exposed after lookup succeeds. No acceptance gate has been weakened.
