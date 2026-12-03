namespace DSF.MenusMaster.Core;

// RC4: editor scheduling diagnostics, not a reconstruction of native depth clears.
public sealed record GuiCameraDepthRun(int Page,int Start,int Count,int ShaderCandidates,int Untextured,int NearOverlayPackets,double MinDepth,double MaxDepth,bool HasEntryClear);
public sealed record GuiDepthComposition(int[] EntryResetBefore,int[] ExitResetBefore,GuiCameraDepthRun[] Runs);
public static class GuiViewportDepth {
    public static GuiDepthComposition Plan(IReadOnlyList<PreparedDraw> draws){
        var entries=new List<int>();var exits=new List<int>();var runs=new List<GuiCameraDepthRun>();
        int start=-1,count=0,page=0,candidates=0,untextured=0,near=0;double min=1,max=0;bool entry=false;
        void Close(){if(start<0)return;runs.Add(new(page,start,count,candidates,untextured,near,min,max,entry));start=-1;}
        for(int i=0;i<draws.Count;i++){
            var d=draws[i];bool camera=(d.Flags&3)==3,reset=(d.Flags&4)!=0;
            if(reset)entries.Add(i);
            if(!camera){if(start>=0){Close();exits.Add(i);}continue;}
            if(start<0||reset||page!=d.Page){Close();start=i;page=d.Page;count=candidates=untextured=near=0;min=1;max=0;entry=reset;}
            count++;if(d.SpriteShader!=null)candidates++;if(d.Texture==null)untextured++;
            bool nearer=false;foreach(var v in d.Vertices){if(!double.IsFinite(v.Z)||v.Z<-.00001||v.Z>1.00001)throw new InvalidDataException("Invalid camera depth");double z=Math.Clamp(v.Z,0,1);min=Math.Min(min,z);max=Math.Max(max,z);nearer|=z<.5;}
            if(nearer)near++;
        }
        Close();return new(entries.ToArray(),exits.ToArray(),runs.ToArray());
    }
}
