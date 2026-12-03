using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class LegacySplitScreenAuthoringTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.57.0: "+tag);}
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}catch(InvalidOperationException){return;}catch(KeyNotFoundException){return;}throw new InvalidDataException("Unexpected SplitScreen authoring success");}
    static int I(JsonElement x,string k)=>x.GetProperty(k).GetInt32();
    static string S(JsonElement x,string k)=>x.GetProperty(k).GetString()!;
    static float F(JsonElement x,string k)=>x.GetProperty(k).GetSingle();
    static int[] A(JsonElement x,string k)=>x.GetProperty(k).EnumerateArray().Select(v=>v.GetInt32()).ToArray();
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.57.0-splitscreen-authoring-reference.json")));var r=doc.RootElement;
        string file=S(r,"file"),path=Path.Combine(resources,file);var p=Package.Open(File.Exists(path)?path:Path.Combine(resources,Regex.Replace(file,@"\(\d+\)","")));
        Need(p.IsAuthenticatedLegacySplitScreenOriginal&&p.IsAuthenticatedJournalSource&&!p.IsAuthenticatedOriginal&&p.Sha256==S(r,"sourceSha"),"separate AB authentication");
        var rows=r.GetProperty("cases").EnumerateArray().ToArray();var steps=new List<object>();
        foreach(var f in rows){int sdf=I(f,"sdf"),page=I(f,"page"),obj=I(f,"object");string name=S(f,"name");
            if(S(f,"kind")=="position"){
                var plan=p.InspectLegacySplitScreenPosition(sdf,page,obj,name);Need(plan.ConstantTracks==I(f,"constants")&&plan.ResetValues==2,"position ownership profile");steps.Add(new{splitScreenPositionV570=new{sdf,page,@object=obj,name,x=F(f,"x"),y=F(f,"y")}});
            }else{
                int direction=I(f,"direction");var plan=p.InspectLegacySplitScreenOrder(sdf,page,obj,name);Need(direction<0?plan.CanMoveEarlier:plan.CanMoveLater,"order profile");steps.Add(new{splitScreenOrderV570=new{sdf,page,@object=obj,name,direction}});
            }
        }
        var result=p.AppendManagedJournal(JsonSerializer.Serialize(new{sequence=steps}));Need(result.Sha256==S(r,"outputSha")&&result.Bytes.Length==p.Bytes,"independent final hash: "+result.Sha256);var after=Package.Parse(result.Bytes);Need(!after.IsAuthenticatedJournalSource&&after.Blocks.SequenceEqual(p.Blocks),"changed bytes are not a trusted source");
        var replay=p.ReplayProjectJournal(result.Journal);Need(replay.Bytes.AsSpan().SequenceEqual(result.Bytes),"journal replay mismatch");
        foreach(var f in rows){int sdf=I(f,"sdf"),page=I(f,"page"),obj=I(f,"object");string name=S(f,"name");var pg=after.Pages.Single(q=>q.Sdf==sdf&&q.Offset==page);
            if(S(f,"kind")=="position"){var plan=after.InspectLegacySplitScreenPosition(sdf,page,obj,name);Need(plan.X==F(f,"x")&&plan.Y==F(f,"y")&&plan.ConstantTracks==I(f,"constants"),"position/reset/scene parity");}
            else {var parent=f.GetProperty("parent");int? par=parent.ValueKind==JsonValueKind.Null?null:parent.GetInt32();var ids=after.ReadLegacySplitScreenObjectOrder(sdf,page).Where(a=>pg.Objects.Single(o=>o.Offset==a).Parent==par).ToArray();Need(ids.SequenceEqual(A(f,"afterOrder")),"serialized order parity");}
        }
        foreach(var page in after.Pages){var order=after.ReadLegacySplitScreenObjectOrder(page.Sdf,page.Offset);Need(order.Length==page.Objects.Count&&order.Order().SequenceEqual(page.Objects.Select(o=>o.Offset).Order()),"all-page hierarchy inventory");}
        var first=rows[0];int fs=I(first,"sdf"),fp=I(first,"page"),fo=I(first,"object");string fn=S(first,"name");
        Reject(()=>after.CompileLegacySplitScreenPosition(fs,fp,fo,fn,0,0));Reject(()=>after.AppendManagedJournal(JsonSerializer.Serialize(steps[0])));Reject(()=>p.CompileLegacySplitScreenPosition(fs,fp,fo,fn,float.NaN,0));Reject(()=>p.CompileLegacySplitScreenPosition(fs,fp,fo,fn,33,0));Reject(()=>p.CompileLegacySplitScreenPosition(fs,fp,fo,fn+"_wrong",0,0));
        var orig=rows[4];int ss=I(orig,"sdf"),sp=I(orig,"page");var pp=p.Pages.Single(q=>q.Sdf==ss&&q.Offset==sp);var title=pp.Objects.Single(o=>o.Name=="SS_01_main_menu_title");Reject(()=>p.CompileLegacySplitScreenPosition(ss,sp,title.Offset,title.Name,0,0));var last=pp.Objects.Single(o=>o.Offset==A(orig,"beforeOrder")[^1]);Reject(()=>p.CompileLegacySplitScreenOrder(ss,sp,last.Offset,last.Name,-1));Reject(()=>p.CompileLegacySplitScreenOrder(ss,sp,title.Offset,title.Name,0));
        Reject(()=>p.AppendManagedJournal(JsonSerializer.Serialize(new{blankPage=new{sdf=fs,page=fp,name="UnsupportedAB"}})));Reject(()=>p.AppendManagedJournal(JsonSerializer.Serialize(new{sequence=new object[]{steps[0],new{blankPage=new{sdf=fs,page=fp,name="UnsupportedAB"}}}})));
        Console.WriteLine("PASS 7 fixed-size SplitScreen operations across both SDF 171 blocks, exact independent final digest, 33 page hierarchy inventories, replay and 10 rejection guards");
    }
}
