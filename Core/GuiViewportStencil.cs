namespace DSF.MenusMaster.Core;

// RC3: packet-order diagnostics and an opt-in editor layer isolation policy.
// A scheduled producer is not proof of stencil coverage at any pixel.
public sealed record GuiLayerSpan(int Page,int Start,int Count);
public sealed record GuiStencilLayerReport(int Page,int Start,int Count,int Writes,int Reads,int WrittenBits,int ReadBits,int MissingProducerPackets,int CrossLayerReuseBits);
public sealed record GuiStencilComposition(int[] ResetBefore,GuiStencilLayerReport[] Layers,int[] MissingProducerIndices);
public static class GuiViewportStencil {
    public static GuiStencilComposition Plan(IReadOnlyList<PreparedDraw> draws,IReadOnlyList<GuiLayerSpan> layers){
        var reports=new List<GuiStencilLayerReport>();var resets=new List<int>();var missing=new List<int>();
        int next=0,previousBits=0,dirty=0;
        foreach(var layer in layers){
            if(layer.Start!=next||layer.Count<=0||layer.Count>draws.Count-next)throw new InvalidDataException("Invalid contiguous preview layer span");
            if(dirty!=0){resets.Add(layer.Start);dirty=0;}
            int writes=0,reads=0,bits=0,readBits=0,miss=0;
            for(int i=next;i<next+layer.Count;i++){
                var d=draws[i];if(d.Page!=layer.Page)throw new InvalidDataException("Layer packet identity mismatch");
                if(d.Vertices.Length==0)continue;
                if(d.Drawing!=0){if(!StencilShaderPolicy.IsBit(d.Drawing)||d.Applied!=0)throw new InvalidDataException("Invalid stencil producer");writes++;bits|=d.Drawing;}
                if(d.Applied!=0){if(!StencilShaderPolicy.IsBit(d.Applied))throw new InvalidDataException("Invalid stencil consumer");reads++;readBits|=d.Applied;if((bits&d.Applied)==0){missing.Add(i);miss++;}}
            }
            reports.Add(new(layer.Page,layer.Start,layer.Count,writes,reads,bits,readBits,miss,previousBits&(bits|readBits)));
            previousBits|=bits;dirty|=bits;next+=layer.Count;
        }
        if(next!=draws.Count)throw new InvalidDataException("Incomplete preview layer spans");
        return new(resets.ToArray(),reports.ToArray(),missing.ToArray());
    }
    public static bool Eligible(PreparedDraw draw,int version,string? objectClass)=>version==173&&objectClass is ("CObjectSprite" or "CObjectText")&&draw.Texture!=null&&draw.Mode is >=0 and <=5&&draw.Flags==0&&draw.Drawing==0&&StencilShaderPolicy.IsBit(draw.Applied)&&draw.SpriteShader==null&&draw.MeshShader==null&&draw.Vertices.Length>0&&draw.Vertices.Length%3==0;
    public static int[] EligibleIndices(Package package,IReadOnlyList<PreparedDraw> draws){
        var pages=package.Pages.GroupBy(p=>p.Offset).Where(g=>g.Count()==1).ToDictionary(g=>g.Key,g=>g.Single());
        var objects=pages.ToDictionary(x=>x.Key,x=>x.Value.Objects.GroupBy(o=>o.Offset).Where(g=>g.Count()==1).ToDictionary(g=>g.Key,g=>g.Single().Class));
        return draws.Select((d,i)=>(d,i)).Where(x=>pages.TryGetValue(x.d.Page,out var p)&&objects[x.d.Page].TryGetValue(x.d.Object,out var c)&&Eligible(x.d,p.Version,c)).Select(x=>x.i).ToArray();
    }
}
