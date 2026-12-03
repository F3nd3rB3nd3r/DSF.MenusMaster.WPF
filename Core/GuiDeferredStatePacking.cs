namespace DSF.MenusMaster.Core;

// State-only group 1 of BC6CD0/BC6FA0/BC72D0. Both destination bytes are
// the low byte of the native state slot (BC2A39..42). The two destinations
// therefore alias; the descriptor-7 comparison mask ignores the high nibble
// of both significant payload words. Other descriptor types are not modeled.
public sealed record GuiPackedStateRow(int Slot,uint Hash,uint Descriptor,uint Value);
public sealed record GuiDeferredStateResult(GuiPackedStateRow[] PackedRows,GuiStateWrite[] Emitted,int DuplicateVisits,int Suppressed,int OverlayMisses,bool Invalidated,bool EffectChanged,uint InvalidationMask);
public sealed class GuiDeferredStatePacking {
    public const uint DescriptorMask=0x0fffffffu;
    public const int Group=1,Capacity=34,RecordBytes=32,CachedOffset=0x102c0,DesiredOffset=0x10700;
    static readonly GuiStateSlot[] Slots=GuiStateReplay.Slots();
    static readonly Dictionary<string,GuiStateSlot> ByName=Slots.ToDictionary(x=>x.Name,StringComparer.Ordinal);
    static readonly Dictionary<int,GuiStateSlot> BySlot=Slots.ToDictionary(x=>x.Slot);
    readonly GuiPackedStateRow?[] cache=new GuiPackedStateRow?[Capacity];
    string? identity;
    uint nextInvalidationMask=7;
    // BC7770 initializes the mask to 7 once per worker invocation. After
    // the first changed effect, BC786D changes it to 1 (group 0 only).
    public void BeginBatch()=>nextInvalidationMask=7;
    public GuiDeferredStateResult Prepare(GuiCompiledEffectBase effect,IReadOnlyList<GuiStateWrite[]> layers,bool forceInvalidate=false,string? instanceIdentity=null){
        if(effect.StateRows.Length is <1 or >256||layers.Count>9||layers.Any(l=>l.Length>4096))throw new InvalidDataException("Deferred state profile budget");
        var desired=new GuiPackedStateRow?[Capacity];var index=new Dictionary<uint,int>();var visits=new List<int>();
        foreach(var r in effect.StateRows){if(r.Descriptor!=7||!BySlot.TryGetValue(r.Slot,out var s)||s.Name!=r.Name||s.Hash!=r.Hash)throw new InvalidDataException("Invalid group-1 base row");
            // BC6FA0 copies base rows in list order to indexed destinations.
            desired[r.Slot]=new(r.Slot,r.Hash,7,r.Value);index[r.Hash]=r.Slot;visits.Add(r.Slot);}
        int misses=0;foreach(var layer in layers)foreach(var w in layer){if(!ByName.TryGetValue(w.Name,out var s))throw new InvalidDataException("Unknown state: "+w.Name);if(!index.TryGetValue(s.Hash,out int at)){misses++;continue;}desired[at]=new(at,s.Hash,7,w.Value);}
        // Identity is a caller-side proxy for the native effect pointer; a
        // caller can supply a distinct instanceIdentity for another instance with the same UID/SHA.
        string next=instanceIdentity??(effect.Uid+":"+effect.Sha);bool changed=identity!=next;uint mask=changed?nextInvalidationMask:0u;
        if(changed)nextInvalidationMask=1;
        // Explicit forced invalidation is a diagnostic control, not a native effect switch.
        bool invalidate=forceInvalidate||(mask&2)!=0;
        if(invalidate)Array.Clear(cache,0,cache.Length);identity=next;
        var emitted=new List<GuiStateWrite>();int duplicate=0,suppressed=0;var seen=new HashSet<int>();
        foreach(int slot in visits){if(!seen.Add(slot))duplicate++;var row=desired[slot]!;var prior=cache[slot];
            // BC72D0 compares both indexed cache rows, with descriptor==0
            // forcing an update. For group 1 the indices are identical.
            if(prior!=null&&((prior.Value^row.Value)&DescriptorMask)==0){suppressed++;continue;}
            cache[slot]=row;emitted.Add(new(BySlot[slot].Name,row.Value));}
        return new(desired.Where(x=>x!=null).Select(x=>x!).ToArray(),emitted.ToArray(),duplicate,suppressed,misses,invalidate,changed,mask);
    }
}
public sealed partial class Package {
    public object[] InspectGuiDeferredStateExamples(){
        var bases=ReadGuiCompiledEffectBases().ToDictionary(x=>x.Uid);var passes=ReadGuiCompiledPassStates();var result=new List<object>();
        foreach(var m in ReadVerifiedNativeSpriteMaterials()){
            var worker=new GuiDeferredStatePacking();var engine=GuiStateReplay.ExtendedSeed();IReadOnlyDictionary<string,uint> device=new Dictionary<string,uint>();
            foreach(int wi in new[]{0,0,1,1,2,0}){
                var draw=GuiNativeDrawPlan.Sprite(m.Uid==GuiNativeDrawPlan.Sprite3D,wi,0,2);var p=passes.Single(p=>p.MaterialUid==m.Uid&&p.Technique==draw.Technique);
                var packed=worker.Prepare(bases[p.Effect],new[]{p.Retained}.Concat(draw.DynamicLayers.Select(x=>x.Updates)).ToArray());
                var replay=GuiStateReplay.ReplayExtended(engine,device,packed.Emitted,new GuiScissorViewport(0,0,1280,720));engine=replay.Replay.EngineValues;device=replay.Replay.DeviceValues;
                result.Add(new{m.Uid,WriteIndex=wi,Packed=packed,Replay=replay});
            }
        }return result.ToArray();
    }
}
