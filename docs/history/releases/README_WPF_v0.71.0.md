# v0.71.0 — AD structural authoring and ownership expansion

Base: v0.70.0. Retail PC AD (SDF 173) only for new work. AB compatibility, all prior AB research and the aggregate acceptance runner are retained. No game assets are shipped or modified. This is a source candidate; managed compilation and native execution have not been performed here.

## Independent stock inventory

Six authenticated AD menu packages, 12 SDF blocks, 297 pages, 20,372 objects. The census independently reads serialized object class/parent pointers, root and render lists, exact node relocation shape, incoming owner slots, terminal tails, saved reset channels and activation fields. The four common classes account for 17,541 objects. Of those, 14,393 are leaves and 1,606 are nonempty Empty2D groups, so the new entry shape covers 15,999 objects (78.53% of all AD objects; 91.21% of the four classes). The old general group entry shape covered 1,606; specialized historical sprite/toolbox/cross-page paths are not included in that old entry count. Non-leaf Sprite, Mesh2D and Text roots are still excluded from this entry point; they can be supported members of an Empty2D subtree, subject to ownership.

| Stock structural fact | Objects |
|---|---:|
| Initial entry shape | 15,999 |
| Entry + activation + root/render list shape and owner checks | 14,734 |
| Same preliminary checks and new leaf entry or terminal list relaxation | 13,204 |
| Terminal root list membership | 283 |
| Terminal render membership | 442 |
| Singleton render membership | 118 |
| Singleton page object | 25 |
| Terminal child leaf without hierarchy pair | 2,824 |
| Text object missing X or Y reset channel | 185 |

Flags overlap. These are screening counts, **not** exact managed planner or compiler eligibility. Many remaining checks involve subtrees, private object extents, resource registry identity, names/UIDs, inbound references, animation allocation ownership, reset values, compile provenance and serialization. A full independent exact mirror of all those checks was not completed; the new managed audit measures actual source-planning outcomes when run. The offline census and graph witnesses were executed twice with byte-identical results. The full row-level census is in the separate offline verification archive, not in the application repo; the small summary and witness fixture are preserved as project evidence.

## Versioned implementation

`cloneGroupV710` is a new journal operation (both offset and named atomic sequence forms). The historical `cloneGroup`, `cloneChild`, `clone`, toolbox paths and exact binary oracles retain their original modes. The new path extends the group compiler with explicit flags; it shares its existing guarded private allocation and animation copying, text registry, UID/name index, scene membership, saved-state and hierarchy verification. It does not duplicate external controls or action references; unknown inbound edges still reject the source.

- Allows an individual leaf of the four common classes (root or child) or an Empty2D group. The maximums remain 128 objects, 32 children per node and depth 8.
- Reuses the existing cross-page source-list validation for singleton/terminal root nodes and render subgroups. The terminal render node has two known owners: previous link/head and subgroup tail. Inserting a clone rewrites the tail pointer only if the donor was the terminal node. The reparse verifies the complete list order and the tail. No tail reference is treated as unknown aliasing or ignored.
- A terminal child with no private hierarchy pair receives a new 8-byte pair on the original donor with its next pointer set to the clone. The new clone retains the same parent and original successor (none in this case). The reparse validates all original child lists and clone hierarchy ownership. Source and clone local transforms remain distinct.
- Reset channels are looked up by ID 0/1 instead of positional indices. When a text axis has no private reset value, the original serialized coordinate must be retained. Changing that axis fails; no other reset channel is overwritten. This new behavior does not change legacy output hashes. Existing animation tracks are copied as authored and may override base/reset positions at playback time.
- Maintains authenticated-original/replay-only compiler entry, pointer/class metadata guards, preservation of existing words outside explicitly changed slots, name/hash collision checks and complete reparse checks. Shared registered visual resources remain shared, not automatically forked.

WPF hierarchy context menu: **Duplicate 2D object / group…**. All four classes can request the new source plan; actual rejection reasons are surfaced by the planner. The structural ownership inspector now includes expanded source plan/blocker alongside old diagnostics. The **Audit duplication eligibility for this AD page** button computes and exports per-object plan/rejection rows; this may be expensive on the Master pages and is intentionally on-demand. Old explicit inspector operations remain available under their old compatibility profile. No AB write paths are changed.

## Verification

Independent graph witnesses use actual authenticated FrontEnd stock `PC_mouse_cursor` singleton root and M/D lists, and `eManualDetails` terminal child `19_screenshot` (409060). The sparse pointer-graph model checks original owner slots, appended list order, terminal tail rewrites, old/new node owners and new private child pair. This is not a full CHNK/SDF rebuild or execution of the C# implementation. Test fixtures also use the historical `360StartScreen` logo copy to an authenticated blank page (for repeated singleton/tail duplication), and `AchievementsTrophies` text `Text.AchievementsUnlockedLabelNumber` (5343956, reset [1,4,5,25]) identified in earlier mixed-subtree eligibility. The new managed suite checks these paths, missing-axis refusal, unchanged-axis acceptance, resource/pose/hierarchy identity, journal replay, unauthenticated input refusal and atomic failed-suffix rollback. It is registered but not executed.

`Validate-Managed.ps1 -AdOnly` now selects 138 of 140 groups. Existing 117 historical all-format passes are not a current AD result. To test just the new group (when Windows testing resumes):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -Command "& .\Validate-Managed.ps1 -AdOnly -Resources 'E:\Games\Driver San Francisco Hook Test' -Group @('AD expanded 2D duplication and terminal ownership','Flat root group duplication','Guarded recursive hierarchy deletion, movement and ordering')"
```

Full stock source-planner census (separate diagnostic, not an acceptance group; may be slow):

```powershell
dotnet run --project .\Tests\DSF.MenusMaster.Parity.csproj -c Release -- 'E:\Games\Driver San Francisco Hook Test' . --ad-structural-eligibility .\ad-structural-eligibility.json
```

Original binary paths use exact upload names or canonical names. The output contains exact first blocker, plan details and historical comparison. It is source planning only, not a proof of all placements, repacking, editing or game behavior. The exact counts remain pending until execution. Independent Python tools remain separate from the source repo and are not dependencies. Extract them outside the repo and run `python -B audit_ad_v071.py --repo PATH --resources PATH --output PATH_TO_CENSUS_JSON` and `python -B verify_ad_v071_graph.py --repo PATH --resources PATH --output PATH_TO_WITNESS_JSON`.

## Remaining structural work

General-purpose reparent/delete eligibility still uses the stricter destination-page planner. Bound controls, native callbacks, action expression references, non-Empty2D non-leaf roots, unsupported 3D/cursor/zone types and additional animation ownership profiles remain protected. The new duplicate operation is not a universal object factory or unconditional approval to delete. Next proposed v0.72.0: logic, controls and callback completion, with particular focus on user-facing authoring and safe native registration; preserve unfinished structural gaps for later validation rather than mislabeling this as complete.
