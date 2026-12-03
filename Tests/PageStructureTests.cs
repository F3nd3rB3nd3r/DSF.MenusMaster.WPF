using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class PageStructureTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.36.0: "+tag);}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static string Locate(string dir,string name){string p=Path.Combine(dir,name);return File.Exists(p)?p:Path.Combine(dir,Regex.Replace(name,@"\(\d+\)",""));}
    static JsonElement E(object value)=>JsonSerializer.SerializeToElement(value);
    static string Seq(IEnumerable<JsonElement> steps)=>JsonSerializer.Serialize(new{sequence=steps.ToArray()});
    static void Reject(Action f,string tag){try{f();}catch(Exception e) when(e is InvalidDataException or InvalidOperationException or ArgumentException){return;}throw new InvalidDataException("Unexpected acceptance: "+tag);}
    static Package Check(Package pkg,ManagedJournalBuildResult result,JsonElement row,string tag){Need(result.Sha256==S(row,"outputSha")&&result.Bytes.Length==I(row,"outputBytes")&&result.Transactions==1,tag+" reference bytes");var replay=pkg.ReplayProjectJournal(result.Journal);Need(replay.Bytes.AsSpan().SequenceEqual(result.Bytes),tag+" replay");return Package.Parse(result.Bytes);}
    public static void Run(string resources,string root){
        JsonDocument Evidence(string file)=>JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence",file)));
        using var blanks=Evidence("v0.36.0-blank-page-reference.json");
        foreach(var row in blanks.RootElement.GetProperty("fixtures").EnumerateArray()){
            var pkg=Package.Open(Locate(resources,S(row,"file")));int sdf=I(row,"sdf"),page=I(row,"page");string name=S(row,"name");Need(pkg.IsAuthenticatedOriginal&&pkg.Sha256==S(row,"sourceSha"),"blank source authentication");var plan=pkg.InspectBlankPageCreation(sdf,page);Need(plan.Allocations==41&&plan.Bytes==I(row,"privateBytes"),"blank closure extent");
            var step=E(new{blankPage=new{sdf,page,name}});var result=pkg.AppendManagedJournal(step.GetRawText());var after=Check(pkg,result,row,name);var newPage=after.Pages.Single(p=>p.Sdf==sdf&&p.Offset==I(row,"newPage"));Need(newPage.Name==name&&newPage.Objects.Count==0&&after.Pages.Count==pkg.Pages.Count+1&&after.InspectBlankPageCreation(sdf,newPage.Offset).Allocations==41,"new private shell");var donor=pkg.Pages.Single(p=>p.Sdf==sdf&&p.Offset==page);Need(ManagedWorkspaceSelection.FindRevisionPage(pkg,after,donor)?.Name==donor.Name&&ManagedWorkspaceSelection.FindRevisionPage(after,pkg,newPage)==null,"revision page selection");
            Reject(()=>pkg.AppendManagedJournal(JsonSerializer.Serialize(new{blankPage=new{sdf,page,name=donor.Name.ToUpperInvariant()}})),"duplicate name");Reject(()=>pkg.AppendManagedJournal(JsonSerializer.Serialize(new{blankPage=new{sdf,page,name="invalid/name"}})),"invalid name");
            Console.WriteLine("PASS v0.36.0 blank page "+name+": "+result.Sha256);
        }
        foreach(var row in blanks.RootElement.GetProperty("rejected").EnumerateArray()){var pkg=Package.Open(Locate(resources,S(row,"file")));Reject(()=>pkg.InspectBlankPageCreation(I(row,"sdf"),I(row,"page")),"unsupported empty page");}
        using var copies=Evidence("v0.36.0-cross-page-copy-reference.json");foreach(var row in copies.RootElement.EnumerateArray()){
            var pkg=Package.Open(Locate(resources,S(row,"file")));int sdf=I(row,"sdf"),page=I(row,"page"),obj=I(row,"object"),dst=I(row,"destination");string name=S(row,"objectName"),newName=S(row,"name");Need(pkg.IsAuthenticatedOriginal&&pkg.Sha256==S(row,"sourceSha"),"copy source authentication");var plan=pkg.InspectCrossPageCopy(sdf,page,obj,name,dst);Need(plan.Members==I(row,"members")&&plan.ConstantTracks==I(row,"constantTracks")&&plan.SceneMemberships==I(row,"sceneMemberships")&&plan.RenderMemberships==I(row,"renderMemberships"),"copy plan inventory");var step=E(new{copyToPage=new{sdf,page,@object=obj,name,destination=dst,newName}});var result=pkg.AppendManagedJournal(step.GetRawText());var after=Check(pkg,result,row,newName);var target=after.Pages.Single(p=>p.Sdf==sdf&&p.Offset==dst);Need(target.Objects.Count==plan.Members&&target.Objects.Single(o=>o.Parent==null).Offset==I(row,"newObject")&&target.Objects.Single(o=>o.Parent==null).Name==newName,"destination hierarchy");var src=pkg.Pages.Single(p=>p.Sdf==sdf&&p.Offset==page);var unchanged=after.Pages.Single(p=>p.Sdf==sdf&&p.Offset==page);Need(src.Objects.Select(o=>(o.Offset,o.Name,o.Uid,o.Parent)).SequenceEqual(unchanged.Objects.Select(o=>(o.Offset,o.Name,o.Uid,o.Parent))),"source identity");Reject(()=>pkg.AppendManagedJournal(step.GetRawText(),result.Journal),"duplicate copied name");Reject(()=>pkg.InspectCrossPageCopy(sdf,page,obj,name,page),"same page copy");Console.WriteLine("PASS v0.36.0 copy "+newName+": "+result.Sha256);
        }
        using var sequences=Evidence("v0.36.0-page-sequence-reference.json");foreach(var c in sequences.RootElement.EnumerateArray()){
            var pkg=Package.Open(Locate(resources,S(c,"file")));Need(pkg.IsAuthenticatedOriginal&&pkg.Sha256==S(c,"sourceSha"),"sequence authentication");var rows=c.GetProperty("rows").EnumerateArray().ToArray();var steps=rows.Select(r=>r.GetProperty("step")).ToArray();var result=pkg.AppendManagedJournal(Seq(steps));var after=Check(pkg,result,rows[^1],S(c,"name"));int block=I(c,"block");var target=after.Pages.Single(p=>p.Sdf==after.Blocks[block].Sdf&&p.Name==S(c,"newPage"));Need(target.Objects.Count==I(c,"newObjects"),"named final page");if(c.TryGetProperty("button",out _)){var bp=after.Pages.Single(p=>p.Sdf==target.Sdf&&p.Name==S(c,"buttonPage"));Need(after.ReadDirectPageLinks(bp.Sdf,bp.Offset).Single(b=>b.Name==S(c,"button")).Destination==target.Name,"navigation to new page");}
            var draft=new ManagedPendingEdits(pkg,null);for(int i=0;i<steps.Length;i++)Need(draft.StageAtomic(steps[i].GetRawText()).Sha256==S(rows[i],"outputSha"),"draft prefix "+i);var before=draft.Candidate;Reject(()=>draft.StageAtomic(steps[0].GetRawText()),"duplicate page rollback");Need(ReferenceEquals(before,draft.Candidate)&&draft.Steps.Count==steps.Length,"rollback retained draft");Console.WriteLine("PASS v0.36.0 sequence "+S(c,"name")+": "+result.Sha256);
        }
    }
}
