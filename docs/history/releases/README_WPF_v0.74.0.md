# v0.74.0 — AD dynamic visual reproduction

Source release candidate, based on v0.73.0. Retail PC AD/SDF 173 is primary; AB/SplitScreen remains deferred and preserved.

## Findings and implementation

The independent binary census authenticates all six AD menu packages. Channel 62 is consistent with the object activation byte at +0x20: all 23 constants match the stored value. 328/329 records qualify for the bounded preview profile (23 constants, 305 keyed); the cursor record is excluded. The profile admits activation values 0, 2 and 3. Across 82 pages and 117 scenes, 288 tracks change eligibility under the existing scalar membership policy. Eight eligible tracks have mask-consumer roles; none have mask-producer roles in the historical schedule. Channel 119 is consistent with CObjectText horizontal alignment at +0xC8: all 80 constants match; all 12 keyed records qualify, of which three vary. These occur across 12 pages and 26 scenes. The counts may overlap between channels.

The candidate step evaluator admits observed private literal records or bounded integer step envelopes with authenticated class/shape/link metadata and constant extrapolation. This is not a reconstruction of native channel setters. The stored activation byte is projected only for the selected page, through existing scalar membership; conflicting scene writes are protected by existing scene arbitration. No parent visibility propagation is inferred. Alignment changes only the prepared per-line alignment calculation, not the native text anchor. The three varying alignment witnesses are single-line layouts; a changed alignment sample does not necessarily move glyphs in those layouts.

The WPF scheduled preview adds **Sample activation byte and text alignment (62/119, experimental)**, unchecked by default. Choose a scene and enable scalar membership visibility, or select combined authored timing. It is not offered for action-resource trace workflows. The option participates in cache identity and diagnostics. With this profile, stencil reads without earlier prepared nonempty producers are suppressed; separate page layers use stencil isolation. Native stencil lifetime is not inferred. No FCHUNK write behavior changes. Historical presets and AB preview paths are preserved.

## Coverage and limitations

420/421 records meet the independent structural screen. These 420 tracks were outside the historical numeric baseline. The projected optional profile is 55,934/63,094 (88.65%), versus 55,514/63,094 historically (87.99%). This is a historical combined inventory denominator, not an AD-only denominator or measured rendering accuracy. Other experimental profiles are not added to this figure. Four model-backed camera profiles, seven alternative material passes, and eight partial AD mask schedules are not resolved by this release. Native scene activation, text anchor semantics, material dispatch and full animated transfers remain open.

## Verification

Two independent audits, each repeated byte-identically, contain 18 stock witnesses and 81 step samples. New managed acceptance group: `AD discrete activation and text alignment preview` (141 registered AD groups, 143 aggregate). Tests cover track inventory, guarded samples, scene activation, text alignment and a viewport witness. .NET SDK, PowerShell, WPF, GPU and in-game execution unavailable in this environment; the new C# source and tests have not been compiled or run. The independent scripts do not execute the C# implementation.

Run on Windows from the repository root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -AdOnly -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('AD discrete activation and text alignment preview')"
```

Then run the full `-AdOnly` gate without `-Group`.

Offline verification: extract the separate offline archive outside the source tree. With Python 3 and the original authenticated input files, run both commands (paths are examples):

```text
python audit_v074.py --repo /path/to/repo --resources /path/to/resources --channel 62 --output activation.json
python audit_v074.py --repo /path/to/repo --resources /path/to/resources --channel 119 --output alignment.json
```

Compare with the included reference JSONs. Python is not a build or application dependency. Use a fresh directory for the full source archive, or apply the patch only over exact v0.73.0 source. The offline verification script is not installed inside the source repository.

Next: v0.75.0 AD round-trip and release hardening, with deferred validation and unresolved native behavior explicitly tracked.
