# v0.50.9 — Masked mesh acceptance parity

The Windows v0.50.8 report showed 163/163 draws, 1842/1842 vertices, 18/17 mesh shader candidates. The historical material fixture counted only unmasked mesh shaders; the current compiler also emits stencil-aware descriptors. The archived packet evidence contains one masked mesh in the Main Menu (stored pose and frame 37.5), object 4758636 / 0x489C6C, mesh a01f2d258fe4c22a, material 00125a0400f5d228, 84 vertices, stencil bit 1. The original SDF binding and the MACO and GPCH SHA-256 authentication were independently checked; the raw stencil pass at 19143456 / 0x1241B20 uses technique 0x6814338E, effect 3d53b8e264000000, cullmode 0 and stencilfunc 2. See evidence/v0.50.9-main-masked-mesh-reference.json.

The corrected acceptance group preserves the historical 163 draws, 1842 vertices, 17 ordinary mesh descriptors, zero-alpha mesh names and material identities. It now additionally requires exactly one masked mesh with the expected identity, descriptor, mask and authenticated pass. The raw vertex and fallback tint checks cover all 18 descriptors. The historical fixtures remain byte-identical. No Core, Editor or native renderer source changes. The frame-0 split is an evidence-grounded expectation, not a locally executed managed result: the user reported the total, while archived independent packet evidence is from stored pose and frame 37.5. Windows rerun is required.

## Focused Windows validation

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Validate-Managed.ps1 -Resources 'E:\Games\Driver San Francisco KEEP IT ORIGINAL' -Group 'Legacy combined material baseline'
```

Apply the patch only over v0.50.8 after the current run ends. The complete archive can be extracted separately. No .NET SDK or Windows runtime is available in this environment; no managed compilation, GPU or game test was performed here.
