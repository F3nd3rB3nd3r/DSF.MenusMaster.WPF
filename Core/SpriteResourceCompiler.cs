using System.Buffers.Binary;
namespace DSF.MenusMaster.Core;

public sealed record SpriteConsumer(int Page,string PageName,int Object,string Name,string Class);
public sealed record SpriteResource(int Resource,string[] Names,string? Texture,float[] UV,SpriteConsumer[] Users,bool Writable);
public sealed partial class Package {
    // Shared resource edit, not an object-level clone. All authored consumers
    // within the SDF are listed; runtime bindings may add others.
    private static bool ValidSpriteUv(float[] uv) {
        if(uv.Length!=8||uv.Any(v=>!float.IsFinite(v)||v<0||v>1))return false;
        double Cross(int i,int j,int k)=>((double)uv[j*2]-uv[i*2])*((double)uv[k*2+1]-uv[i*2+1])-((double)uv[j*2+1]-uv[i*2+1])*((double)uv[k*2]-uv[i*2]);
        double a=Cross(0,1,2),b=Cross(2,1,3);return Math.Abs(a)>1e-8&&Math.Abs(b)>1e-8&&a*b>0;
    }
    private List<SpriteResource> ReadSpriteResources(Page page,AdGraph g,bool all=false) {
        string? Kind(int? a)=>a is int q?g.Classes.GetValueOrDefault(q):null;
        var groups=new Dictionary<int,(List<string> Names,string? Texture,float[] UV,List<SpriteConsumer> Users,bool Writable)>();
        foreach(var p in Pages.Where(x=>x.Sdf==page.Sdf))foreach(var o in p.Objects){
            int field=o.Class switch{"CObjectSprite"=>0xbc,"CObjectSprite3D"=>0x104,_=>-1};if(field<0)continue;
            int? node=g.Ptr(o.Offset+field),rr=Kind(node)=="IResNode"?g.Ptr(node!.Value+0x1c):null;
            if(rr is not int r||Kind(r)!="CResSprite"||r>g.Size-0x60)continue;
            if(!groups.TryGetValue(r,out var row)) {
                float[] uv=Enumerable.Range(0,8).Select(i=>BitConverter.Int32BitsToSingle(unchecked((int)g.Word(r+0x30+4*i)))).ToArray();
                int? imn=g.Ptr(r+0x2c),im=Kind(imn)=="IResNode"?g.Ptr(imn!.Value+0x1c):null,uid=Kind(im)=="CResStillImage"?g.Ptr(im!.Value+0x10):null;
                string? texture=uid is int u&&u<=g.Size-8?Convert.ToHexString(data.AsSpan(g.Start+u,8)).ToLowerInvariant():null;
                bool clear=Enumerable.Range(r+0x30,32).All(a=>!g.Relocations.Contains(a)&&!g.Classes.ContainsKey(a)&&!g.Incoming.ContainsKey(a));
                row=(new List<string>(),texture,uv,new List<SpriteConsumer>(),texture is not null&&clear&&ValidSpriteUv(uv));groups.Add(r,row);
            }
            int name=g.Ptr(node!.Value+4)??throw new InvalidDataException("Missing resource name");string label=g.Name(name);if(!row.Names.Contains(label))row.Names.Add(label);
            row.Users.Add(new(p.Offset,p.Name,o.Offset,o.Name,o.Class));
        }
        return groups.Where(k=>all||k.Value.Users.Any(u=>u.Page==page.Offset)).OrderBy(k=>k.Key).Select(k=>new SpriteResource(k.Key,k.Value.Names.ToArray(),k.Value.Texture,k.Value.UV,k.Value.Users.ToArray(),k.Value.Writable)).ToList();
    }
    public IReadOnlyList<SpriteResource> ReadSpriteResources(int sdf,int page){var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);return ReadSpriteResources(p,new AdGraph(this,sdf));}
    // Read-only inventory of every authored sprite resource in the AD block.
    public IReadOnlyList<SpriteResource> ReadAllSpriteResources(int sdf){var p=Pages.First(t=>t.Sdf==sdf&&t.Version==173);return ReadSpriteResources(p,new AdGraph(this,sdf),true);}
    public byte[] CompileSpriteUv(int sdf,int page,int resource,float[] uv){
        Need(CanCompile,"Authenticated original or replay-verified session required");Need(ValidSpriteUv(uv),"Invalid UV: four nondegenerate corners in [0,1] required");var p=Pages.Single(t=>t.Sdf==sdf&&t.Offset==page&&t.Version==173);var g=new AdGraph(this,sdf);var row=ReadSpriteResources(p,g).Single(t=>t.Resource==resource);Need(row.Writable,"Protected resource");
        var copy=(byte[])data.Clone();for(int i=0;i<8;i++)BinaryPrimitives.WriteInt32LittleEndian(copy.AsSpan(g.Start+resource+0x30+4*i,4),BitConverter.SingleToInt32Bits(uv[i]));Need(!copy.AsSpan().SequenceEqual(data),"No UV changes");
        var check=Parse(copy);var after=check.ReadSpriteResources(sdf,page).Single(t=>t.Resource==resource);Need(after.Writable&&after.Texture==row.Texture&&after.Names.Order().SequenceEqual(row.Names.Order())&&after.Users.OrderBy(u=>u.Page).ThenBy(u=>u.Object).SequenceEqual(row.Users.OrderBy(u=>u.Page).ThenBy(u=>u.Object))&&after.UV.SequenceEqual(uv)&&check.Pages.Count==Pages.Count&&check.Blocks.Count==Blocks.Count,"Resource reparse mismatch");return copy;
    }
}
