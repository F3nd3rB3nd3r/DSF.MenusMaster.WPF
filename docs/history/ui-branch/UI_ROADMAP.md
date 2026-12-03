# UI improvement roadmap

A — shell and visual design: user-reported Windows build, launch and rendering passed on v0.77.0-ui.1. Theme/presets polish remains.
B — hierarchy and page navigation: v0.78.0-ui.1 user screenshot confirms build/launch, page filter, glyphs, selection properties and rendering. Other paths still need checks.
C — viewport interactions: user confirmed v0.79.0-ui.1 build/launch/render, wheel zoom, both pan gestures, selection, focus and fit. Move proposal confirmed in v0.81.0-ui.1; resize and applied move not independently confirmed. Direct rotation and optional grid deferred.
D — property inspector: v0.80.0-ui.1 source implementation; categorized properties and contextual edit-mode feedback. Windows inspector/edit-mode check passed in v0.81.0-ui.1. Multi-object inspector, independent visual scale handles and editor-only object visibility remain follow-up items.
E — creation and resources: v0.81.2-ui.1 feedback hotfix; Windows confirmed text creation and texture/font/mesh browsing, with some DDS thumbnails unsupported and no staged edits in reported draft issue. Focused draft and RGB thumbnail tests pending. Integrated arbitrary asset authoring deferred.
F — animation: v0.82.0-ui.1 implements horizontal timeline and ordinary history; User confirmed timeline and history in v0.83.0-ui.1. Automatic viewport apply and refinement remain H.
G — logic and callbacks: v0.83.0-ui.1 horizontal workspace, direct-link diagram, callback and expression filters, history labels; User confirmed logic and navigation in v0.83.0-ui.1. Conditional graph authoring deferred.
H — performance and refinement: H1 workspace sizing implemented in v0.84.0-ui.1; Windows verification pending. H2 manipulation/auto-apply implemented in v0.85.0-ui.1; combined H1/H2 Windows checkpoint pending, followed by animation/logic controls, performance, themes and merge audit.

No Windows validation is implied by source completion. Prioritize AD/SDF 173; keep existing AB functionality unchanged.

H2 feedback v0.85.1-ui.1: 8/12 Windows checks confirmed on v0.85.0-ui.1; one-click edit preparation and explicit scale propagation refusal feedback implemented, Windows retest pending. H3 follows.

H3 v0.86.0-ui.1: timeline and logic control refinement implemented; Windows validation deferred to H4 v0.87.0-ui.1.

H4 v0.87.0-ui.1: compatible-device retention, texture cache admission correction, timings and curve playhead optimization implemented. Windows checkpoint: cold/warm parity, performance, v0.85.1 resize and v0.86.0 timeline retiming. H5 themes follows.

H4 feedback v0.87.1-ui.1: device reuse confirmed by user counters; playback defaults and retained-image refresh hotfix implemented. Protected scale preflight and operation timings added. Windows retest pending; H5 themes next.

H4 latency follow-up v0.87.2-ui.1: user reports 3–5 s keyframe edits; profile append/rebuild/refresh and skip hidden pane reloads. Core incremental journal compiler handoff documented. H5 themes next; Windows measurements outstanding.

H4 playback follow-up v0.87.3-ui.1: remove fixed 5 FPS throttle and global Run lock for live preview; single-flight preparation with guarded presentation and drain before commands; measured-rate diagnostics. Focused Windows playback test recommended, then H5 themes and simplified preview presets. Core latency handoff remains outstanding.

H5 v0.88.0-ui.1: appearance and workflow implementation; Windows checkpoint for themes, preview options, preferences and auto timeline. Next H6 regression audit and merge. Core journal performance and original scene timebase unresolved.

H5 feedback v0.88.1-ui.1: remove conflicting theme styles, compact toolbar/transport and automatic composed page preview. Windows contrast/scheduling retest pending. Core journal latency remains outstanding.

H5 feedback v0.88.2-ui.1: automatic page preview and opt-out, animation playback/editing confirmed by user. Top-level menu header contrast hotfix; Windows retest pending. H6 regression audit next. Core journal latency and native scene timebase remain outstanding.

H6 v0.89.0-ui.1: compact menu headers and cumulative integration audit complete at source level. Final Windows acceptance and actual integration into current main branch pending. User verified v0.88.2-ui.1 menu contrast. Journal latency, transaction cap, native timebase and runtime parity remain main-branch tasks.
