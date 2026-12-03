namespace DSF.MenusMaster.Core;

public sealed record SpriteBindingChoice(int Page,string PageName,int Object,string Name,int Node,int Resource,string ResourceName,string Texture);
public sealed record SpriteBinding(SpriteBindingChoice Source,IReadOnlyList<SpriteBindingChoice> Choices);
public sealed partial class Package {
    private List<SpriteBinding> SpriteBindings(Page page,AdGraph g){
        var all=new List<(SpriteBindingChoice Row,string Profile,bool Writable)>();
        foreach(var p in Pages.Where(p=>p.Sdf==page.Sdf))foreach(var o in p.Objects){
            var native=o.NativeSize;
            if(o.Class!="CObjectSprite"||o.ResourceClass!="CResSprite"||o.TextureUid is null||native is null||native.Length!=2||native.Any(x=>!float.IsFinite(x)||x<=0)||g.Word(o.Offset+0xac)!=0)continue;
            int a=o.Offset;if(g.Ptr(a+0xbc) is not int node||g.Classes.GetValueOrDefault(node)!="IResNode"||g.Ptr(node+0x1c) is not int res||g.Classes.GetValueOrDefault(res)!="CResSprite"||res>g.Size-0x60||g.Ptr(a+0xc) is not int menu||g.Classes.GetValueOrDefault(menu)!="CMenu"||g.Ptr(a+0x10)!=p.Offset)continue;
            if(Enumerable.Range(0,8).Any(i=>!float.IsFinite(BitConverter.Int32BitsToSingle(unchecked((int)g.Word(res+0x30+4*i))))))continue;
            int name=g.Ptr(node+4)??throw new InvalidDataException("Resource name");
            // Compare native sizes and UV/tint words exactly. Normalizing signed zero
            // is not needed for the byte-exact bounded profile, and is conservative.
            string profile=string.Join(":",native.Select(v=>v==0?0:BitConverter.SingleToInt32Bits(v)))+":"+string.Join(":",Enumerable.Range(0,12).Select(i=>{uint raw=g.Word(res+0x30+4*i);return i<8&&(raw&0x7fffffff)==0?0u:raw;}));
            all.Add((new(p.Offset,p.Name,a,o.Name,node,res,g.Name(name),o.TextureUid),profile,g.PrivateWord(a+0xbc)));
        }
        var groups=all.GroupBy(x=>x.Profile).ToDictionary(x=>x.Key,x=>x.GroupBy(y=>y.Row.Node).Select(y=>y.Last().Row).ToArray());
        return all.Where(x=>x.Row.Page==page.Offset&&x.Writable).Select(x=>new SpriteBinding(x.Row,groups[x.Profile].Where(y=>y.Node!=x.Row.Node&&y.Texture!=x.Row.Texture).OrderBy(y=>y.Node).ToArray())).Where(x=>x.Choices.Count>0).ToList();
    }
    public IReadOnlyList<SpriteBinding> ReadSpriteBindings(int sdf,int page){var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);return SpriteBindings(p,new AdGraph(this,sdf));}
    public byte[] CompileSpriteBinding(int sdf,int page,int obj,string name,int node){Need(CanCompile,"Authenticated original or replay-verified session required");var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);var row=SpriteBindings(p,g).Single(x=>x.Source.Object==obj&&x.Source.Name==name);var dst=row.Choices.Single(x=>x.Node==node);var copy=PatchLogicWord(g,obj+0xbc,(uint)node);var check=Parse(copy);var cg=new AdGraph(check,sdf);Need(cg.Ptr(obj+0xbc)==node&&cg.Classes.Count==g.Classes.Count&&cg.Relocations.Count==g.Relocations.Count&&check.Pages.Count==Pages.Count&&check.Blocks.Count==Blocks.Count,"Resource binding reparse mismatch");var updated=check.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page).Objects.Single(x=>x.Offset==obj&&x.Name==name);Need(updated.TextureUid==dst.Texture&&updated.ResourceClass=="CResSprite","Resource identity mismatch");return copy;}
}
