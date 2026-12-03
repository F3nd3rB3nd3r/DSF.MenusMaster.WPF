namespace DSF.MenusMaster.Core;

// Authored sprite appearance, not an imported texture. Copy a verified existing
// image binding and UV region onto fresh registered metadata for one object.
public sealed record SpriteAppearanceSource(int Page,string PageName,int Object,string ObjectName,int Node,int Resource,string ResourceName,int ImageNode,string Texture,float[] UV);
public sealed partial class Package {
    private static SpriteAppearanceSource SpriteAppearance(AdGraph g,Page p,MenuObject o){
        Need(o.Class=="CObjectSprite"&&o.TextureUid!=null&&g.Ptr(o.Offset+0x10)==p.Offset,"Expected a decoded 2D sprite");
        int menu=RequiredPtr(g,o.Offset+0xc),node=RequiredPtr(g,o.Offset+0xbc),r=RequiredPtr(g,node+0x1c);
        ValidateSharedGroupResource(g,o.Offset+0xbc,"CResSprite",menu);
        Need(g.Word(node+0x14)==1&&g.Word(r+0x28)==1&&RefSlots(g,r,108).SequenceEqual(new[]{r+0xc,r+0x24,r+0x2c}),"Unsupported sprite metadata source");
        int image=RequiredPtr(g,r+0x2c);ValidateSharedGroupResource(g,r+0x2c,"CResStillImage",menu);
        Need(g.Word(image+0x14)==8,"Unsupported still-image resource type");
        float[] uv=Enumerable.Range(0,8).Select(i=>BitConverter.Int32BitsToSingle(unchecked((int)g.Word(r+0x30+4*i)))).ToArray();Need(ValidSpriteUv(uv),"Unsupported source region");
        return new(p.Offset,p.Name,o.Offset,o.Name,node,r,g.Name(RequiredPtr(g,node+4)),image,o.TextureUid!,uv);
    }
    public SpriteAppearanceSource[] ReadSpriteAppearanceSources(int sdf){
        var g=new AdGraph(this,sdf);var result=new List<SpriteAppearanceSource>();
        foreach(var p in Pages.Where(p=>p.Sdf==sdf&&p.Version==173))foreach(var o in p.Objects.Where(o=>o.Class=="CObjectSprite"))try{result.Add(SpriteAppearance(g,p,o));}catch(Exception e) when(e is InvalidDataException or InvalidOperationException or ArgumentException or KeyNotFoundException or OverflowException){}
        return result.GroupBy(s=>s.Node).Select(s=>s.First()).OrderBy(s=>s.ResourceName,StringComparer.Ordinal).ThenBy(s=>s.Node).ToArray();
    }
    public byte[] CompilePrivateSpriteAppearanceV500(int sdf,int page,int obj,string name,string resourceName,int sourcePage,int sourceObject,string sourceName,float[] uv){
        Need(CanCompile,"Authenticated original or replay-verified session required");Need(ValidSpriteUv(uv),"Invalid UV region: four nondegenerate corners in [0,1] required");
        var p=Pages.Single(p=>p.Sdf==sdf&&p.Offset==page&&p.Version==173);var source=Pages.Single(p=>p.Sdf==sdf&&p.Offset==sourcePage&&p.Version==173);
        var o=p.Objects.Single(o=>o.Offset==obj&&o.Name==name&&o.Class=="CObjectSprite");var donor=source.Objects.Single(o=>o.Offset==sourceObject&&o.Name==sourceName&&o.Class=="CObjectSprite");
        var g=new AdGraph(this,sdf);var old=PlanResourceFork(p,g,o);var src=SpriteAppearance(g,source,donor);
        Need(old.Registry.Typed.Rows.Any(r=>r.Value==src.Node)&&old.Registry.Global.Rows.Any(r=>r.Value==src.Node),"Source sprite is not in both resource indexes");
        var imageRegistry=FindForkRegistry(g,8,src.ImageNode);Need(imageRegistry.Typed.Rows.Any(r=>r.Value==src.ImageNode)&&imageRegistry.Global.Rows.Any(r=>r.Value==src.ImageNode),"Source image is not in both resource indexes");
        // Always fork: even a single serialized consumer does not establish that
        // native runtime code never refers to the original resource by name.
        var fork=CompileResourceFork(sdf,page,obj,name,resourceName);var intermediate=Parse(fork);var ip=intermediate.Pages.Single(p=>p.Sdf==sdf&&p.Offset==page);var io=ip.Objects.Single(o=>o.Offset==obj&&o.Name==name);var ig=new AdGraph(intermediate,sdf);var fresh=intermediate.PlanResourceFork(ip,ig,io);
        Need(fresh.Info.AuthoredConsumers==1&&fresh.Info.ResourceName==resourceName&&fresh.Info.Resource>=g.Size&&fresh.Info.Node>=g.Size,"New private sprite identity");
        int r=fresh.Info.Resource;Need(ig.PrivateWord(r+0x2c)&&Enumerable.Range(r+0x30,32).All(a=>!ig.Relocations.Contains(a)&&!ig.Classes.ContainsKey(a)&&!ig.Incoming.ContainsKey(a)),"Protected private appearance fields");
        var output=(byte[])fork.Clone();PutWord(output,ig.Start+r+0x2c,(uint)src.ImageNode);for(int i=0;i<8;i++)PutWord(output,ig.Start+r+0x30+4*i,unchecked((uint)BitConverter.SingleToInt32Bits(uv[i])));
        var check=Parse(output);var cg=new AdGraph(check,sdf);var cp=check.Pages.Single(p=>p.Sdf==sdf&&p.Offset==page);var co=cp.Objects.Single(o=>o.Offset==obj&&o.Name==name);var now=check.PlanResourceFork(cp,cg,co);var appearance=SpriteAppearance(cg,cp,co);
        Need(now.Info==fresh.Info&&appearance.ImageNode==src.ImageNode&&appearance.Texture==src.Texture&&appearance.UV.SequenceEqual(uv)&&cg.Relocations.SetEquals(ig.Relocations)&&cg.Classes.Keys.ToHashSet().SetEquals(ig.Classes.Keys),"Private appearance reparse mismatch");
        Need((co.NativeSize??Array.Empty<float>()).SequenceEqual(o.NativeSize??Array.Empty<float>())&&(co.Pivot??Array.Empty<float>()).SequenceEqual(o.Pivot??Array.Empty<float>())&&(co.Scale??Array.Empty<float>()).SequenceEqual(o.Scale??Array.Empty<float>()),"Appearance changed authored geometry");
        Need(output.Length==fork.Length&&Enumerable.Range(0,ig.Size/4).All(i=>{int a=4*i;return a>=r+0x2c&&a<r+0x50||cg.Word(a)==ig.Word(a);}),"Appearance changed unrelated payload words");
        foreach(var before in Pages.Where(p=>p.Sdf==sdf)){var after=check.Pages.Single(p=>p.Sdf==sdf&&p.Offset==before.Offset);Need(after.Objects.Count==before.Objects.Count,"Appearance changed object inventory");var by=after.Objects.ToDictionary(o=>o.Offset);foreach(var prior in before.Objects){var v=by[prior.Offset];Need(v.Name==prior.Name&&v.Class==prior.Class&&v.Uid==prior.Uid&&v.Parent==prior.Parent&&v.StoredText==prior.StoredText&&(prior.Offset==obj||v.TextureUid==prior.TextureUid),"Appearance changed unrelated object");if(prior.Class is "CObjectSprite" or "CObjectText" or "CObjectMesh2D")Need(cg.Ptr(prior.Offset+0xbc)==(prior.Offset==obj?fresh.Info.Node:g.Ptr(prior.Offset+0xbc)),"Unexpected resource reassignment");}}
        return output;
    }
}
