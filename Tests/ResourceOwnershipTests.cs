using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class ResourceOwnershipTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.33.0: "+tag);}
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string Locate(string resources,string name){string path=Path.Combine(resources,name);return File.Exists(path)?path:Path.Combine(resources,Regex.Replace(name,@"\(\d+\)",""));}
    static void Reject(Action action,string tag){try{action();}catch(InvalidDataException){return;}catch(InvalidOperationException){return;}throw new InvalidDataException("Accepted "+tag);}
    static string GroupStep(JsonElement e)=>JsonSerializer.Serialize(new{structural=new{pid=new{sdf=I(e,"sdf"),page=I(e,"page")},@object=I(e,"root"),name=S(e,"name"),options=new{op="cloneGroup",name=S(e,"newName"),x=e.GetProperty("x").GetSingle(),y=e.GetProperty("y").GetSingle()}}});
    public static void Run(string resources,string root){
        using var md=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.33.0-mixed-subtree-reference.json")));
        foreach(var e in md.RootElement.EnumerateArray()){
            var pkg=Package.Open(Locate(resources,S(e,"file")));int sdf=I(e,"sdf"),page=I(e,"page"),obj=I(e,"root");Need(pkg.Sha256==S(e,"sourceSha"),"source authentication");var rows=e.GetProperty("members").EnumerateArray().ToArray();var original=pkg.Pages.Single(p=>p.Sdf==sdf&&p.Offset==page);
            var plan=pkg.InspectGroupDuplication(sdf,page,obj,S(e,"name"));Need(plan.Members.SequenceEqual(rows.Select(r=>I(r,"source")))&&plan.MaxDepth==I(e,"depth")&&plan.PrivateAllocations==I(e,"privateAllocations")&&plan.SceneMemberships==I(e,"sceneMemberships")&&plan.RenderMemberships==I(e,"renderMemberships"),"mixed plan");Need(plan.Animation==new GroupAnimationSummary(I(e,"constantTracks"),I(e,"floatTracks"),I(e,"keyframes"),I(e,"sharedSourceHolders")),"mixed animation counts");
            var built=pkg.AppendManagedJournal(GroupStep(e));Need(built.Sha256==S(e,"outputSha")&&built.Bytes.Length==I(e,"outputBytes"),"mixed output hash "+S(e,"name"));Need(pkg.ReplayProjectJournal(built.Journal).Bytes.AsSpan().SequenceEqual(built.Bytes),"mixed journal replay");var clone=Package.Parse(built.Bytes);var cp=clone.Pages.Single(p=>p.Sdf==sdf&&p.Offset==page);Need(cp.Objects.Count==original.Objects.Count+rows.Length,"object count");
            var ap=clone.InspectGroupDuplication(sdf,page,I(rows[0],"clone"),S(e,"newName"));Need(ap.Members.SequenceEqual(rows.Select(r=>I(r,"clone")))&&ap.Animation==(plan.Animation! with{SharedSourceHolders=0}),"cloned ownership");
            foreach(var r in e.GetProperty("resourceMappings").EnumerateArray()){var a=original.Objects.Single(o=>o.Offset==I(r,"source"));var b=cp.Objects.Single(o=>o.Offset==I(r,"clone"));Need(a.Class==S(r,"kind")&&a.Class==b.Class&&a.ResourceClass==b.ResourceClass&&a.TextureUid==b.TextureUid&&a.StoredText==b.StoredText&&a.PositionMatrix!=b.PositionMatrix,"shared asset and private pose");}
            Console.WriteLine("PASS v0.33.0 mixed subtree "+S(e,"name")+" "+built.Sha256);
        }
        using var fd=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.33.0-resource-fork-reference.json")));
        foreach(var e in fd.RootElement.EnumerateArray()){
            var pkg=Package.Open(Locate(resources,S(e,"file")));string? prior=null;var input=pkg;
            if(e.TryGetProperty("groupFixture",out var group)){var ge=md.RootElement.EnumerateArray().Single(v=>S(v,"newName")==group.GetString());var g=pkg.AppendManagedJournal(GroupStep(ge));Need(g.Sha256==S(ge,"outputSha"),"combined group hash");prior=g.Journal;input=Package.Parse(g.Bytes);}
            Need(input.Sha256==S(e,"sourceSha"),"fork source hash");int sdf=I(e,"sdf"),page=I(e,"page"),obj=I(e,"object");string name=S(e,"name"),nn=S(e,"newName");var info=input.InspectResourceFork(sdf,page,obj,name);Need(info.Node==I(e,"sourceNode")&&info.Resource==I(e,"sourceResource")&&info.ResourceName==S(e,"resourceName")&&info.AuthoredConsumers==I(e,"consumers")&&info.TypeRegistryCount==I(e,"typeCount")&&info.GlobalRegistryCount==I(e,"globalCount"),"fork plan");
            string Step(string n)=>JsonSerializer.Serialize(new{structural=new{pid=new{sdf,page},@object=obj,name,options=new{op="forkResource",name=n}}});
            var fork=pkg.AppendManagedJournal(Step(nn),prior);Need(fork.Sha256==S(e,"outputSha")&&fork.Bytes.Length==I(e,"outputBytes"),"fork hash");var after=Package.Parse(fork.Bytes);var ai=after.InspectResourceFork(sdf,page,obj,name);Need(ai.Node==I(e,"newNode")&&ai.Resource==I(e,"newResource")&&ai.ResourceName==nn&&ai.AuthoredConsumers==1&&ai.TypeRegistryCount==info.TypeRegistryCount+1&&ai.GlobalRegistryCount==info.GlobalRegistryCount+1,"fork ownership");
            var edit=e.GetProperty("edit");bool text=S(edit,"kind")=="text";string step=text?JsonSerializer.Serialize(new{structural=new{pid=new{sdf,page},@object=obj,name,options=new{op="text",text=S(edit,"text")}}}):JsonSerializer.Serialize(new{spriteUv=new{sdf,page,resource=ai.Resource,uv=edit.GetProperty("uv").EnumerateArray().Select(v=>v.GetSingle()).ToArray()}});
            var edited=pkg.AppendManagedJournal(step,fork.Journal);Need(edited.Sha256==S(e,"editedSha")&&edited.Bytes.Length==I(e,"editedBytes")&&pkg.ReplayProjectJournal(edited.Journal).Bytes.AsSpan().SequenceEqual(edited.Bytes),"independent edit hash/replay");var final=Package.Parse(edited.Bytes);
            if(text){foreach(var p in input.Pages.Where(p=>p.Sdf==sdf)){var q=final.Pages.Single(v=>v.Sdf==sdf&&v.Offset==p.Offset);foreach(var o in p.Objects.Where(v=>v.Class=="CObjectText"))Need(q.Objects.Single(v=>v.Offset==o.Offset).StoredText==(o.Offset==obj?S(edit,"text"):o.StoredText),"text isolation");}}
            else{var old=input.ReadAllSpriteResources(sdf).Single(v=>v.Resource==info.Resource);var now=final.ReadAllSpriteResources(sdf);Need(now.Single(v=>v.Resource==info.Resource).UV.SequenceEqual(old.UV)&&now.Single(v=>v.Resource==ai.Resource).UV.SequenceEqual(edit.GetProperty("uv").EnumerateArray().Select(v=>v.GetSingle())),"sprite UV isolation");}
            Reject(()=>pkg.AppendManagedJournal(Step(info.ResourceName),prior),"duplicate resource name");Reject(()=>after.CompileResourceFork(sdf,page,obj,name,"Unauthenticated"),"unauthenticated fork");Console.WriteLine("PASS v0.33.0 resource fork "+name+" "+edited.Sha256);
        }
    }
}
