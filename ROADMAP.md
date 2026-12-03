# Current roadmap — v0.101.0

The AD timeline shows serialized object membership and supports bounded secondary-scene edits. Numeric position and scale can be keyed at the selected playhead through Auto Key. [Current release notes](docs/releases/v0.101.0.md) · [Studio research audit and priorities](docs/studio-research-differential.md)

| Version | Milestone | Status |
|---|---|---|
| v0.94.0 | Texture management | Implemented |
| v0.94.1 | Bounded material / mesh editing | Implemented |
| v0.94.1.1 | Visual Studio / Codex integration | Release build verified, F5 pending |
| v0.94.2 | Bitmap font investigation and bounded authoring | Agency FB insertion and replacement implemented, managed font regression passed |
| v0.94.3 | Guided AD menu page creation | Focused managed checks passed, in-game entry and Esc return observed |
| v0.95.0 | Button sprite highlights | One-shot focus fades and editable sprite opacity keys |
| v0.95.1 | Pulsing sprite highlights | Create a pulse or enable one on an existing compatible highlight. Stock-game playback remains open. |
| Deferred from v0.94.4 | Measured creation compiler optimization | Measure current latency before choosing scope |
| Deferred from v0.94.5 | Resource integration, ownership and dependency diagnostics | Planned |
| v0.96.0 | Native logic and functional menus | Guided multi-choice pages with native Back and an optional entry button. Stock-game acceptance remains open. |
| v0.97.0 | Cross-package transfers and dependency closure | Reviewed batch import for supported static sprite and container roots. Cross-package text, mesh, animation, and native logic remain open. |
| v0.98.0 | Remaining visual and structural fidelity | Draw ordering for eligible 2D sprite and text peers. Masked and 3D ordering remain open. |
| v0.99.0 | Integration, persistence and release hardening | Saved projects reopen through the regular Open command. Interactive reopening and release acceptance remain open. |
| v0.100.0 | Retail AD channel names and binary provenance | Per-payload catalog, read-only field inspection, static and animated track provenance, direct resource usage and export regression. |
| v0.101.0 | AD scene membership and position/scale Auto Key | Journaled registration, trackless removal and numeric Auto Key in compatible secondary scenes. Stock-game playback remains open. |
| Upcoming | Resource dependency and export provenance | Extend typed consumer paths across pages and package dependencies. Map journal operations to allocations, field writes and registrations using compiler plans and independent reparsing. |
| Upcoming | Broader scene and native control authoring | Verify native activation and reset behavior for absent, trackless and keyed members. Then evaluate scene-pose canvas gestures, rotation, and broader events and transfers. |
| v1.0.0 | Validated stock-game retail PC AD editor | Stock-game and release acceptance for the supported authoring workflows |

Agency FB edits use the authenticated single-mip atlas and a fixed package allocation. The vehicle and digital-number fonts have inspection support. In-game verification of appended glyphs, wider font support, and advanced mesh modeling remain deferred. See `PROJECT_HANDOVER.md` for technical findings and acceptance details.

Further animation work includes bounded transfers of existing stock focus setups. The Main Menu meshes depend on their parent hierarchy, native command events, and scene playback together.
