using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class VisualResourceAuthoringTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.50.0: "+tag);}
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}catch(InvalidOperationException){return;}throw new InvalidDataException("Accepted invalid private appearance or shell");}
    static int I(JsonElement x,string k)=>x.GetProperty(k).GetInt32();
    static string S(JsonElement x,string k)=>x.GetProperty(k).GetString()!;
    static float F(JsonElement x,string k)=>x.GetProperty(k).GetSingle();
    static float[] Uv(JsonElement x)=>x.GetProperty("uv").EnumerateArray().Select(v=>v.GetSingle()).ToArray();
    static Package Original(string resources,JsonElement row){string name=S(row,"file"),path=Path.Combine(resources,name);var p=Package.Open(File.Exists(path)?path:Path.Combine(resources,Regex.Replace(name,@"\(\d+\)","")));Need(p.IsAuthenticatedOriginal&&p.Sha256==S(row,"sourceSha"),"original digest");return p;}
    static string AppearanceStep(int block,string page,JsonElement row,float[]? uv=null)=>JsonSerializer.Serialize(new{named=new{block,page,op="privateSpriteAppearanceV500",@object=S(row,"name"),resourceName=S(row,"resourceName"),sourcePage=S(row,"sourcePage"),sourceObject=S(row,"sourceObject"),uv=uv??Uv(row)}});
    static void CheckAppearance(Package before,Package after,int sdf,int page,JsonElement row){
        int obj=I(row,"object");string name=S(row,"name");var old=before.InspectResourceFork(sdf,page,obj,name);var now=after.InspectResourceFork(sdf,page,obj,name);
        Need(old.Resource==I(row,"oldResource")&&old.AuthoredConsumers==I(row,"oldConsumers")&&now.Resource==I(row,"newResource")&&now.Node==I(row,"newNode")&&now.ResourceName==S(row,"resourceName")&&now.AuthoredConsumers==1&&now.TypeRegistryCount==old.TypeRegistryCount+1&&now.GlobalRegistryCount==old.GlobalRegistryCount+1,"private resource identity");
        var b=before.Pages.Single(p=>p.Sdf==sdf&&p.Offset==page).Objects.Single(o=>o.Offset==obj);var a=after.Pages.Single(p=>p.Sdf==sdf&&p.Offset==page).Objects.Single(o=>o.Offset==obj);Need(b.TextureUid==S(row,"oldTexture")&&a.TextureUid==S(row,"texture")&&(a.NativeSize??Array.Empty<float>()).SequenceEqual(b.NativeSize??Array.Empty<float>())&&(a.Pivot??Array.Empty<float>()).SequenceEqual(b.Pivot??Array.Empty<float>())&&(a.Scale??Array.Empty<float>()).SequenceEqual(b.Scale??Array.Empty<float>()),"image and unchanged geometry");
        var resources=after.ReadAllSpriteResources(sdf);var fresh=resources.Single(r=>r.Resource==now.Resource);Need(fresh.UV.SequenceEqual(Uv(row))&&fresh.Users.Length==1&&fresh.Users[0].Object==obj,"private UV and consumer");
        if(old.AuthoredConsumers>1){var oldRow=before.ReadAllSpriteResources(sdf).Single(r=>r.Resource==old.Resource);var kept=resources.Single(r=>r.Resource==old.Resource);Need(kept.Texture==oldRow.Texture&&kept.UV.SequenceEqual(oldRow.UV)&&kept.Users.SequenceEqual(oldRow.Users.Where(u=>u.Object!=obj)),"shared metadata isolation");}
    }
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.50.0-visual-resource-reference.json")));var r=doc.RootElement;var original=Original(resources,r);int sdf=I(r,"sdf"),page=I(r,"page"),block=original.Blocks.FindIndex(b=>b.Sdf==sdf);string name=S(r,"pageName");var draft=new ManagedPendingEdits(original,null);
        var result=draft.StageAtomic(JsonSerializer.Serialize(new{named=new{block,page="PC_Reset",op="blankPage",name}}));Need(result.Sha256==S(r,"blankSha"),"blank page reference");int n=0;
        foreach(var row in r.GetProperty("placements").EnumerateArray()){
            var before=Package.Parse(result.Bytes);var src=before.Pages.Single(p=>p.Sdf==sdf&&p.Offset==I(row,"sourcePageOffset"));string kind=S(row,"kind"),sourceName=S(row,"sourceObject");int sourceObject=I(row,"sourceObjectOffset");var source=src.Objects.Single(o=>o.Offset==sourceObject&&o.Name==sourceName);var children=before.ReadStructuralHierarchy(sdf,src.Offset).Single(h=>h.Object==sourceObject).Children;Need(children.Length==I(row,"sourceChildren"),"source hierarchy");
            Need(before.ReadVisualToolboxStyles(sdf,page,src.Offset,kind,true,true,true).Any(s=>s.Object==sourceObject),"eligible non-text style");if(kind=="container")Need(children.Length>0&&!before.ReadVisualToolboxStyles(sdf,page,src.Offset,kind,true,true).Any(s=>s.Object==sourceObject),"legacy leaf guard retained");
            result=draft.StageAtomic(JsonSerializer.Serialize(new{named=new{block,page=name,op="placeVisualV500",kind,sourcePage=src.Name,sourceObject=sourceName,name=S(row,"name"),x=F(row,"x"),y=F(row,"y")}}));Need(result.Sha256==S(row,"outputSha"),"placement reference "+kind);
            var after=Package.Parse(result.Bytes);var target=after.Pages.Single(p=>p.Sdf==sdf&&p.Offset==page);var added=target.Objects.Single(o=>o.Name==S(row,"name"));Need(added.Offset==I(row,"object")&&added.Class==source.Class&&added.Parent==null&&target.Objects.Count==++n&&added.Pivot!.Skip(6).SequenceEqual(new[]{F(row,"x"),F(row,"y")}),"placed object identity");
            Need(after.ReadStructuralHierarchy(sdf,page).Single(h=>h.Object==added.Offset).Children.Length==0&&after.ReadStructuralHierarchy(sdf,src.Offset).Single(h=>h.Object==sourceObject).Children.SequenceEqual(children),"independent shell and original hierarchy");
            if(kind=="sprite")Need(after.InspectResourceFork(sdf,page,added.Offset,added.Name).Resource==I(row,"resource"),"private sprite style");
        }
        Need(n==3,"non-text class coverage");foreach(var row in r.GetProperty("appearance").EnumerateArray()){
            var before=Package.Parse(result.Bytes);var next=draft.StageAtomic(AppearanceStep(block,name,row));Need(next.Sha256==S(row,"outputSha"),"dependent appearance hash");CheckAppearance(before,Package.Parse(next.Bytes),sdf,page,row);result=next;
        }
        Need(original.ReplayProjectJournal(result.Journal).Bytes.AsSpan().SequenceEqual(result.Bytes),"journal replay");var last=r.GetProperty("appearance").EnumerateArray().Last();Reject(()=>draft.StageAtomic(AppearanceStep(block,name,last,new float[8])));Need(ReferenceEquals(result,draft.Candidate)&&draft.Steps.Count==6,"invalid region rollback");
        using var shared=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.50.0-shared-appearance-reference.json")));int count=0;foreach(var row in shared.RootElement.EnumerateArray()){
            var p=Original(resources,row);int ss=I(row,"sdf"),pg=I(row,"page"),bi=p.Blocks.FindIndex(b=>b.Sdf==ss);var next=new ManagedPendingEdits(p,null).StageAtomic(AppearanceStep(bi,S(row,"pageName"),row));Need(next.Sha256==S(row,"outputSha"),"shared original appearance hash");CheckAppearance(p,Package.Parse(next.Bytes),ss,pg,row);Need(p.ReplayProjectJournal(next.Journal).Bytes.AsSpan().SequenceEqual(next.Bytes),"shared replay");count++;
        }
        Need(count==2,"shared resource fixtures");Console.WriteLine("PASS non-text placements, container shell and isolated sprite appearance references (managed)");
    }
}
