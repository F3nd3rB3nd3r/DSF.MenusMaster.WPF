namespace DSF.MenusMaster.Core;

public sealed record GuiStateSlot(string Name,int Slot,uint Hash);
public sealed record GuiStateWrite(string Name,uint Value);
public sealed record GuiD3DWrite(int Slot,string State,uint Value);
public sealed record GuiStateReplayResult(GuiD3DWrite[] Writes,IReadOnlyDictionary<string,uint> EngineValues,IReadOnlyDictionary<string,uint> DeviceValues);
public sealed record GuiScissorViewport(int X,int Y,int Width,int Height);
public sealed record GuiScissorWrite(int Slot,int AfterStateWrite,int Left,int Top,int Right,int Bottom);
public sealed record GuiExtendedStateReplayResult(GuiStateReplayResult Replay,GuiScissorWrite[] Rectangles);
public sealed record GuiStateReplayPlan(int PassOffset,GuiStateReplayResult Replay);
// Bounded diagnostic model of the integer slots in Driver.exe BC2200.
// Seed state is explicit, never inferred from an inactive device register.
// Original integer-only API remains strict; extended replay requires an explicit viewport.
public static class GuiStateReplay {
    public static GuiStateSlot[] Slots()=>new GuiStateSlot[]{
        new GuiStateSlot("rs_ztestenable",0,0x306ebd84),new("rs_zwriteenable",1,0x413f391e),new("rs_alphafunc",2,0x1b225efe),new("rs_alpharef",3,0x73a764df),
        new("rs_blendfunction",4,0xc2deffe2),new("rs_srcblend",5,0x53d30841),new("rs_destblend",6,0xa1597480),new("rs_cullmode",8,0x9c6a31ff),
        new("rs_stencilfail",9,0x98dc5ca1),new("rs_stencilzfail",10,0x7cec6a1b),new("rs_stencilpass",11,0xd08ba3cc),new("rs_stencilfunc",12,0x5c0ddc5b),
        new("rs_stencilref",13,0xeeeabe31),new("rs_stencilmask",14,0x6194b4d8),new("rs_stencilwritemask",15,0x9e46397a),new("rs_colorwriteenable",16,0x7b88dfd2),
        new("rs_zbias",20,0xe17354af),new("rs_zslopebias",21,0x76096fd4),new("rs_alphablendenable",22,0xec19084c),new("rs_stencilenable",23,0xab664bb2),
        new("rs_ztestfunc",24,0x6e1ef10f),new("rs_blendfunctionalpha",25,0x222a06d2),new("rs_srcblendalpha",26,0x6e9ee582),new("rs_destblendalpha",27,0x512a26a4),
        new("rs_fillmode",28,0x74f4c921),new("rs_scissor_x",29,0xf53c5e53),new("rs_scissor_y",30,0x823b6ec5),new("rs_scissor_width",31,0xa3601aba),new("rs_scissor_height",32,0x7507f89b),new("rs_srgbwrite",33,0x8f6e3126)};
    static readonly uint[] Compare={1,2,3,4,5,6,7,8},Op={1,2,3,4,5,1},Factor={1,2,3,4,5,6,9,10,7,8,11,14,14,15,15},Cull={1,3,2},Stencil={1,2,3,4,5,7,8,6},Fill={3,2,1};
    public static GuiStateWrite[] ResetWrites()=>new GuiStateWrite[]{new GuiStateWrite("rs_ztestenable",1),new("rs_zwriteenable",1),new("rs_alphablendenable",0),new("rs_blendfunction",0),new("rs_srcblend",4),new("rs_destblend",5),new("rs_blendfunctionalpha",0),new("rs_srcblendalpha",4),new("rs_destblendalpha",5),new("rs_cullmode",0),new("rs_alphafunc",7),new("rs_stencilfunc",7),new("rs_colorwriteenable",15),new("rs_stencilenable",0),new("rs_ztestfunc",3)};
    public static GuiStateReplayResult Replay(IReadOnlyDictionary<string,uint> seed,IReadOnlyDictionary<string,uint> device,IEnumerable<GuiStateWrite> updates)=>ReplayCore(seed,device,updates,null).Replay;
    public static GuiExtendedStateReplayResult ReplayExtended(IReadOnlyDictionary<string,uint> seed,IReadOnlyDictionary<string,uint> device,IEnumerable<GuiStateWrite> updates,GuiScissorViewport viewport){
        if(viewport.X<0||viewport.Y<0||viewport.Width<1||viewport.Height<1||viewport.Width>65535||viewport.Height>65535||(long)viewport.X+viewport.Width>int.MaxValue||(long)viewport.Y+viewport.Height>int.MaxValue)throw new InvalidDataException("Invalid bounded scissor viewport");
        return ReplayCore(seed,device,updates,viewport);
    }
    public static IReadOnlyDictionary<string,uint> ExtendedSeed(){var s=GuiMaterialState.Defaults().ToDictionary(x=>x.Key,x=>x.Value,StringComparer.Ordinal);s["rs_scissor_x"]=s["rs_scissor_y"]=0xff7fffff;s["rs_scissor_width"]=s["rs_scissor_height"]=0x7f7fffff;s["rs_srgbwrite"]=0;return s;}
    static GuiExtendedStateReplayResult ReplayCore(IReadOnlyDictionary<string,uint> seed,IReadOnlyDictionary<string,uint> device,IEnumerable<GuiStateWrite> updates,GuiScissorViewport? viewport){
        var names=Slots().ToDictionary(x=>x.Name,x=>x.Slot,StringComparer.Ordinal);var reverse=names.ToDictionary(x=>x.Value,x=>x.Key);var values=seed.ToDictionary(x=>x.Key,x=>x.Value,StringComparer.Ordinal);var state=device.ToDictionary(x=>x.Key,x=>x.Value,StringComparer.Ordinal);var dirty=new bool[34];var log=new List<GuiD3DWrite>();var rects=new List<GuiScissorWrite>();
        foreach(var update in updates){if(!names.TryGetValue(update.Name,out int slot)||(viewport==null&&slot is (20 or 21 or 29 or 30 or 31 or 32)))throw new InvalidDataException("Unsupported integer slot "+update.Name);values[update.Name]=update.Value;dirty[slot]=true;}
        uint V(int slot){if(!reverse.TryGetValue(slot,out var name)||!values.TryGetValue(name,out uint v))throw new InvalidDataException("Missing explicit engine slot "+slot);return v;}
        uint L(int slot,uint[] lut){uint v=V(slot);if(v>=(uint)lut.Length)throw new InvalidDataException("Invalid engine enum at slot "+slot);return lut[(int)v];}
        uint Bool(int slot){uint v=V(slot);if(v>1)throw new InvalidDataException("Invalid boolean slot "+slot);return v;}
        uint Bound(int slot,uint max){uint v=V(slot);if(v>max)throw new InvalidDataException("Out of bounded range at slot "+slot);return v;}
        void W(int slot,string name,uint value){log.Add(new(slot,name,value));state[name]=value;}
        float F(int slot){float f=BitConverter.UInt32BitsToSingle(V(slot));if(!float.IsFinite(f))throw new InvalidDataException("Nonfinite float slot "+slot);return f;}
        uint Bits(float f){if(!float.IsFinite(f))throw new InvalidDataException("Nonfinite converted float");return BitConverter.SingleToUInt32Bits(f);}
        // Force binary32 rounding at each native MULSS boundary.
        float Mul(float a,float b)=>BitConverter.UInt32BitsToSingle(BitConverter.SingleToUInt32Bits(a*b));
        void Scissor(int i){
            // BC25EC..BC2652 short-circuit on any of four exact sentinel values.
            if(V(29)==0xff7fffff||V(30)==0xff7fffff||V(31)==0x7f7fffff||V(32)==0x7f7fffff){W(i,"SCISSORTESTENABLE",0);}
            else{
                float x=F(29),y=F(30),w=F(31),h=F(32);var vp=viewport??throw new InvalidDataException("Explicit viewport required");
                // Restrict to finite, nonnegative, contained rectangles. Native left/top use
                // truncated float32 products and low WORD; right/bottom use x87 extended sums/products.
                if(x<0||y<0||w<0||h<0||(double)x+w>1||(double)y+h>1)throw new InvalidDataException("Out of bounded normalized scissor profile");
                int left=vp.X+(int)Mul(x,vp.Width),top=vp.Y+(int)Mul(y,vp.Height);
                int right=vp.X+(int)(((double)x+w)*vp.Width),bottom=vp.Y+(int)(((double)y+h)*vp.Height);
                W(i,"SCISSORTESTENABLE",1);rects.Add(new(i,log.Count,left,top,right,bottom));
            }
            for(int j=29;j<=32;j++)dirty[j]=false;
        }
        for(int i=0;i<34;i++){if(!dirty[i])continue;switch(i){
            case 0:case 24:W(i,"ZFUNC",Bool(0)!=0?L(24,Compare):8);break;
            case 1:W(i,"ZWRITEENABLE",Bool(1));break;
            case 2:case 3:var alpha=L(2,Compare);if(alpha!=8){W(i,"ALPHAFUNC",alpha);W(i,"ALPHAREF",Bound(3,65535)>>8);}W(i,"ALPHATESTENABLE",alpha==8?0u:1u);dirty[2]=dirty[3]=false;break;
            case 4:W(i,"BLENDOP",L(i,Op));break;case 5:W(i,"SRCBLEND",L(i,Factor));break;case 6:W(i,"DESTBLEND",L(i,Factor));break;
            case 8:W(i,"CULLMODE",L(i,Cull));break;
            case 9:W(i,"STENCILFAIL",L(i,Stencil));break;case 10:W(i,"STENCILZFAIL",L(i,Stencil));break;case 11:W(i,"STENCILPASS",L(i,Stencil));break;case 12:W(i,"STENCILFUNC",L(i,Compare));break;
            case 13:W(i,"STENCILREF",Bound(i,255));break;case 14:W(i,"STENCILMASK",V(i));break;case 15:W(i,"STENCILWRITEMASK",V(i));break;case 16:W(i,"COLORWRITEENABLE",Bound(i,15));break;
            case 20:W(i,"DEPTHBIAS",Bits(Mul(Mul(F(i),BitConverter.UInt32BitsToSingle(0x33800001)),64f)));break;
            case 21:W(i,"SLOPESCALEDEPTHBIAS",Bits(Mul(F(i),8f)));break;
            case 29:case 30:case 31:case 32:Scissor(i);break;
            case 22:var blend=Bool(i);W(i,"ALPHABLENDENABLE",blend);W(i,"SEPARATEALPHABLENDENABLE",blend);if(blend!=0){W(i,"BLENDOP",L(4,Op));W(i,"BLENDOPALPHA",L(25,Op));}break;
            case 23:W(i,"STENCILENABLE",Bool(i));break;case 25:W(i,"BLENDOPALPHA",L(i,Op));break;case 26:W(i,"SRCBLENDALPHA",L(i,Factor));break;case 27:W(i,"DESTBLENDALPHA",L(i,Factor));break;
            case 28:W(i,"FILLMODE",L(i,Fill));break;case 33:W(i,"SRGBWRITEENABLE",V(i)==0?0u:1u);break;
            default:throw new InvalidDataException("Unsupported dirty slot "+i);
        }dirty[i]=false;}
        return new(new(log.ToArray(),values,state),rects.ToArray());
    }
    // Candidate independent pass experiment only. Does not claim the game starts
    // each draw at the material-default state or uses this initial device state.
    public static GuiStateReplayPlan[] Inspect(GuiMaterialPlan material)=>material.Passes.Where(p=>p.Unresolved.Length==0&&p.CandidateD3DStates!=null).Select(p=>new GuiStateReplayPlan(p.Offset,Replay(GuiMaterialState.Defaults(),new Dictionary<string,uint>(),p.Overrides.Select(x=>new GuiStateWrite(x.Key,x.Value))))).ToArray();
}
