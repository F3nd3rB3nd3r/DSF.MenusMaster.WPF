namespace DSF.MenusMaster.Core;

// State-only reconstruction of effect +0x194, not a byte-for-byte native table.
// D3DX reflection, texture handles and the worker's destination packing are not
// reproduced. Keep the duplicate default row: BA9E90 searches from the front,
// whereas the later BC6CD0 hash bucket construction inserts at its head.
public sealed record GuiBaseStateRow(string Name,uint Hash,int Slot,uint Value,uint Descriptor,string Origin);
public sealed record GuiBaseSamplerRow(string Name,uint Hash,uint TextureHash,uint Key,int Register,uint Value,uint Descriptor,string Origin);
public sealed record GuiEffectRowRoute(string Name,uint Hash,uint Type,string Route,uint[] Words);
public sealed record GuiCompiledEffectBase(string Uid,string Sha,GuiBaseStateRow[] StateRows,GuiBaseSamplerRow[] SamplerRows,GuiEffectRowRoute[] Routes,string[] Unresolved);
public sealed record GuiMaterialStateDecision(string Name,uint Value,int FirstBaseIndex,bool Elided,string Reason);
public sealed record GuiCompiledPassState(string MaterialUid,int PassOffset,uint Technique,string Effect,GuiMaterialStateDecision[] Decisions,GuiStateWrite[] Retained,string[] Unresolved);
public sealed record GuiCompiledOverlay(GuiBaseStateRow[] Rows,GuiParameterOverlayWrite[] Writes,GuiParameterOverlayMiss[] Ignored,IReadOnlyDictionary<string,uint> EffectiveValues);
public static class GuiCompiledBase {
    // BBC420..BBC6B8: 27 append calls, including a duplicate ztestenable.
    public static GuiBaseStateRow[] DefaultRows(){
        var slots=GuiStateReplay.Slots().ToDictionary(x=>x.Name,StringComparer.Ordinal);
        var rows=new (string Name,uint Value)[]{
            ("rs_zwriteenable",1),("rs_alphablendenable",0),("rs_blendfunction",0),("rs_srcblend",4),("rs_destblend",5),
            ("rs_blendfunctionalpha",0),("rs_srcblendalpha",4),("rs_destblendalpha",5),("rs_cullmode",2),("rs_alphafunc",7),
            ("rs_stencilfunc",7),("rs_ztestenable",1),("rs_colorwriteenable",15),("rs_ztestfunc",3),("rs_alpharef",0),
            ("rs_stencilenable",0),("rs_ztestenable",1),("rs_stencilfail",0),("rs_stencilzfail",0),("rs_stencilpass",0),("rs_stencilref",0),("rs_stencilmask",255),
            ("rs_scissor_x",0xff7fffff),("rs_scissor_y",0xff7fffff),("rs_scissor_width",0x7f7fffff),("rs_scissor_height",0x7f7fffff),("rs_srgbwrite",0)};
        return rows.Select(r=>new GuiBaseStateRow(r.Name,slots[r.Name].Hash,slots[r.Name].Slot,r.Value,7,"native-default")).ToArray();
    }
    // Native table E97C20 is CRC32 of each single byte, not the ordinary
    // raw CRC32 lookup table. Initial accumulator is all ones; no final XOR.
    static uint[] BuildNameTable()=>Enumerable.Range(0,256).Select(i=>{uint h=0xffffffffu^(uint)i;for(int j=0;j<8;j++)h=(h>>1)^((h&1)!=0?0xedb88320u:0u);return ~h;}).ToArray();
    static readonly uint[] NameTable=BuildNameTable();
    public static uint NameHash(string name){uint h=0xffffffff;foreach(char c in name){if(c>127)throw new InvalidDataException("Non-ASCII native parameter name");h=(h>>8)^NameTable[(h^(byte)c)&255];}return h;}
    public static (string Name,uint Value)[] SamplerDefaults()=>new (string,uint)[]{("ss_addressu",0),("ss_addressv",0),("ss_addressw",0),("ss_minfilter",1),("ss_magfilter",1),("ss_mipfilter",1),("ss_maxanisotropy",1),("ss_mipmaplodbias",0)};
    static string Route(uint type)=>type switch{>=1 and <=7=>"reflection",8 or 11=>"no-direct-update",9=>"render-state-first-match",10=>"sampler-state-first-match",12=>"texture-and-sampler-expansion",_=>"outside-dispatch"};
    public static GuiCompiledEffectBase Compile(ShaderEffectMetadata effect){
        var states=DefaultRows();var slots=GuiStateReplay.Slots().ToDictionary(x=>x.Name,StringComparer.Ordinal);var samplers=new List<GuiBaseSamplerRow>();var routes=new List<GuiEffectRowRoute>();var unresolved=new List<string>();
        foreach(var p in effect.Parameters){if(p.Words.Length!=9||NameHash(p.Name)!=p.Words[8])throw new InvalidDataException("Effect name hash mismatch: "+p.Name);routes.Add(new(p.Name,p.Words[8],p.Words[4],Route(p.Words[4]),p.Words.ToArray()));}
        // BC29F0 first copies global render-state defaults and expands sampler
        // defaults for reflected texture parameters. This profile requires one
        // unambiguous pixel sampler, not a guessed D3DX handle.
        foreach(var p in effect.Parameters.Where(x=>x.Words[4]==12)){
            var matching=effect.Parameters.Where(x=>x.Words[4]==8&&x.Words[8]==p.Words[0]).ToArray();
            if(matching.Length!=1){unresolved.Add(p.Name+": sampler identity");continue;}
            var reflected=effect.Programs.Where(x=>x.Stage=="PS").SelectMany(x=>x.Constants).Where(c=>c.Name==matching[0].Name&&c.RegisterSet==3&&c.Count==1).ToArray();
            if(reflected.Length!=1){unresolved.Add(p.Name+": reflected sampler");continue;}
            foreach(var d in SamplerDefaults()){uint hash=NameHash(d.Name);samplers.Add(new(d.Name,hash,p.Words[8],hash^p.Words[8],reflected[0].Register,d.Value,6,"native-sampler-default"));}
        }
        // BC33B0 type 9/10, BC3330/BC2DF0 use BA9E90: update first match only.
        foreach(var p in effect.Parameters){uint type=p.Words[4];if(type==9){int i=Array.FindIndex(states,x=>x.Hash==p.Words[8]);if(i<0){unresolved.Add(p.Name+": absent state default");continue;}
                if(!slots.TryGetValue(p.Name,out var slot)||p.Words[0]!=(uint)slot.Slot)throw new InvalidDataException("Effect state slot mismatch: "+p.Name);
                states[i]=states[i] with{Value=p.Words[1],Origin="GPPM"};
            }else if(type==10){uint key=p.Words[8]^p.Words[1];int i=samplers.FindIndex(x=>x.Key==key);if(i<0){unresolved.Add(p.Name+": absent sampler default");continue;}if(samplers[i].Hash!=p.Words[8]||samplers[i].TextureHash!=p.Words[1]){unresolved.Add(p.Name+": XOR collision");continue;}samplers[i]=samplers[i] with{Value=p.Words[2],Origin="GPPM"};}
        }
        return new(effect.Uid,effect.Sha,states,samplers.ToArray(),routes.ToArray(),unresolved.ToArray());
    }
    // BBA333 -> BB9DB0 skips equal MARP values using first matching hash.
    // Restrict to type 11 render-state parameters; shader/texture/sort data
    // is not being compiled here. Retained rows preserve serialized order.
    public static GuiCompiledPassState Inspect(string materialUid,MaterialPass pass,GuiCompiledEffectBase effect){
        if(pass.Effect!=effect.Uid)throw new InvalidDataException("Pass/effect identity mismatch");var decisions=new List<GuiMaterialStateDecision>();var retained=new List<GuiStateWrite>();var unresolved=new List<string>();
        foreach(var p in pass.Parameters.Where(x=>x.Name.StartsWith("rs_",StringComparison.Ordinal))){if(p.Type!=11||p.Words.Length!=4||p.Words[0]!=0||p.Words[2]!=0||p.Words[3]!=0){unresolved.Add(p.Name);continue;}
            int i=Array.FindIndex(effect.StateRows,x=>x.Hash==NameHash(p.Name));bool elided=i>=0&&effect.StateRows[i].Value==p.Words[1];decisions.Add(new(p.Name,p.Words[1],i,elided,elided?"equal-first-base-row":i<0?"absent-base-row":"different-first-base-row"));if(!elided)retained.Add(new(p.Name,p.Words[1]));}
        return new(materialUid,pass.Offset,pass.Technique,pass.Effect,decisions.ToArray(),retained.ToArray(),unresolved.ToArray());
    }
    // Logical state-only projection of the deferred worker. Padding is not
    // recovered. No claim that all native destination descriptors/order match.
    public static GuiCompiledOverlay Overlay(GuiCompiledEffectBase effect,IReadOnlyList<GuiStateWrite[]> layers){
        var slots=GuiStateReplay.Slots().ToDictionary(x=>x.Name,StringComparer.Ordinal);GuiParameterWords Row(GuiBaseStateRow r)=>new(r.Hash,r.Descriptor,new uint[]{(uint)r.Slot,r.Value,0,0});
        GuiParameterWords Convert(GuiStateWrite w){if(!slots.TryGetValue(w.Name,out var s))throw new InvalidDataException("Unknown state: "+w.Name);return new(s.Hash,7,new uint[]{(uint)s.Slot,w.Value,0,0});}
        var result=GuiParameterMerge.Overlay(effect.StateRows.Select(Row).ToArray(),layers.Select(l=>l.Select(Convert).ToArray()).ToArray());
        var rows=effect.StateRows.Select((r,i)=>r with{Value=result.Output[i].Words[1],Origin=result.Writes.Any(w=>w.BaseIndex==i)?"deferred-overlay":r.Origin}).ToArray();
        return new(rows,result.Writes,result.Ignored,rows.GroupBy(x=>x.Name,StringComparer.Ordinal).ToDictionary(g=>g.Key,g=>g.Last().Value,StringComparer.Ordinal));
    }
}
public sealed partial class Package {
    // Authenticate individual effect resources, rather than assuming a UID is sufficient.
    public GuiCompiledEffectBase[] ReadGuiCompiledEffectBases(){var ids=ReadAuthenticatedMeshEffectUids().Concat(ReadVerifiedSpriteObjectBindings().Select(x=>x.Uid)).ToHashSet(StringComparer.Ordinal);return ReadShaderEffectCatalog().Where(e=>ids.Contains(e.Uid)).Select(GuiCompiledBase.Compile).ToArray();}
    public GuiCompiledPassState[] ReadGuiCompiledPassStates(){var bases=ReadGuiCompiledEffectBases().ToDictionary(x=>x.Uid,StringComparer.Ordinal);var ids=ReadMeshMaterialCandidates().Concat(ReadVerifiedNativeSpriteMaterials().Select(x=>x.Uid)).ToHashSet(StringComparer.Ordinal);return ReadMaterialCatalog().Where(m=>ids.Contains(m.Uid)).SelectMany(m=>m.Passes.Where(p=>bases.ContainsKey(p.Effect)).Select(p=>GuiCompiledBase.Inspect(m.Uid,p,bases[p.Effect]))).ToArray();}
    public object[] InspectGuiCompiledSpriteExamples(){var bases=ReadGuiCompiledEffectBases().ToDictionary(x=>x.Uid,StringComparer.Ordinal);var passes=ReadGuiCompiledPassStates();var result=new List<object>();foreach(var m in ReadVerifiedNativeSpriteMaterials())foreach(var draw in new[]{GuiNativeDrawPlan.Sprite(m.Uid==GuiNativeDrawPlan.Sprite3D,0,0,0,GuiNativeDrawPlan.ScissorReset()),GuiNativeDrawPlan.Sprite(m.Uid==GuiNativeDrawPlan.Sprite3D,0,3,2),GuiNativeDrawPlan.Sprite(m.Uid==GuiNativeDrawPlan.Sprite3D,3,0,0)}){var p=passes.Single(p=>p.MaterialUid==m.Uid&&p.Technique==draw.Technique);var o=GuiCompiledBase.Overlay(bases[p.Effect],new[]{p.Retained}.Concat(draw.DynamicLayers.Select(x=>x.Updates)).ToArray());result.Add(new{m.Uid,Draw=draw,Pass=p,Overlay=o,CandidateReplay=GuiStateReplay.ReplayExtended(GuiStateReplay.ExtendedSeed(),new Dictionary<string,uint>(),o.Rows.Select(x=>new GuiStateWrite(x.Name,x.Value)),new(0,0,1280,720))});}return result.ToArray();}
}
