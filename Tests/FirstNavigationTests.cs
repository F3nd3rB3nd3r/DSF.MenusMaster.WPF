using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class FirstNavigationTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.39.0: "+tag);}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static string Locate(string dir,string name){string p=Path.Combine(dir,name);return File.Exists(p)?p:Path.Combine(dir,Regex.Replace(name,@"\(\d+\)",""));}
    static void Reject(Action a,string tag){try{a();}catch(Exception e) when(e is InvalidDataException or InvalidOperationException or ArgumentException){return;}throw new InvalidDataException("Accepted "+tag);}
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.39.0-first-navigation-reference.json")));
        int firstCount=0,moreCount=0,soundCount=0,operations=0;
        foreach(var c in doc.RootElement.EnumerateArray()){
            var original=Package.Open(Locate(resources,S(c,"file")));Need(original.IsAuthenticatedOriginal&&original.Sha256==S(c,"sourceSha"),"source authentication");int block=I(c,"block");var rows=c.GetProperty("rows").EnumerateArray().ToArray();var steps=rows.Select(r=>r.GetProperty("step")).ToArray();var draft=new ManagedPendingEdits(original,null);var current=original;
            for(int i=0;i<rows.Length;i++){
                var row=rows[i];var x=steps[i].GetProperty("named");string op=S(x,"op");int sdf=current.Blocks[block].Sdf;var p=current.Pages.Single(q=>q.Sdf==sdf&&q.Name==S(x,"page"));var links=current.ReadDirectPageLinks(sdf,p.Offset);operations++;
                if(op=="firstNavigationButton"){
                    var donor=current.Pages.Single(q=>q.Sdf==sdf&&q.Name==S(x,"donorPage"));var plan=current.InspectFirstNavigationButton(sdf,p.Offset,donor.Offset,I(row,"donor"));
                    Need(links.Count==0&&plan.AvailableVisuals.Contains(I(row,"visual"))&&plan.DonorName==S(row,"donorName")&&plan.ListName==S(row,"listName")&&plan.ZoneCategory==I(row,"zoneCategory")&&plan.VisualClass==S(row,"visualClass")&&plan.Auxiliary==row.GetProperty("auxiliary").GetBoolean(),"first-navigation plan");firstCount++;
                }
                var built=draft.StageAtomic(steps[i].GetRawText());Need(built.Transactions==1&&built.Sha256==S(row,"outputSha")&&built.Bytes.Length==I(row,"outputBytes"),"exact prefix "+S(c,"name")+" / "+(i+1));var next=Package.Parse(built.Bytes);int nsdf=next.Blocks[block].Sdf;
                if(op is "firstNavigationButton" or "navigationButton"){
                    int a=I(row,"button");var after=next.ReadDirectPageLinks(nsdf,p.Offset);var newLink=after.Single(q=>q.Button==a);Need(newLink.Name==S(x,"name")&&newLink.Destination==S(x,"destination")&&newLink.Writable&&after.Where(q=>q.Button!=a).SequenceEqual(links),"registered navigation");Need(next.ReadEmptyButtonEvents(nsdf,p.Offset).Where(q=>q.Button==a).Select(q=>q.EventId).Order().SequenceEqual(Enumerable.Range(0,14)),"fresh events");
                    if(op=="firstNavigationButton"){
                        int dp=I(row,"donorPage");Need(next.ReadDirectPageLinks(nsdf,dp).SequenceEqual(current.ReadDirectPageLinks(sdf,dp)),"original template preservation");Need(next.InspectNavigationButton(nsdf,p.Offset,a).ButtonCount==1,"reusable first button");
                        Reject(()=>draft.StageAtomic(steps[i].GetRawText()),"already initialized input");Need(ReferenceEquals(built,draft.Candidate)&&draft.Steps.Count==i+1,"failed first-button suffix altered draft");
                    }else moreCount++;
                }else if(op=="seedPageSoundEvent"){
                    int dp=current.Pages.Single(q=>q.Sdf==sdf&&q.Name==S(x,"donorPage")).Offset;var donor=current.ReadLogicExpressions(sdf,dp).Single(q=>q.Id==S(x,"donor"));var prior=current.ReadLogicExpressions(sdf,p.Offset);var after=next.ReadLogicExpressions(nsdf,p.Offset);var added=after.Single(q=>q.Id==S(row,"newRecord"));Need(added.Private&&added.Pristine&&!added.Condition&&added.Atoms.Last().Function=="PlaySoundEvent"&&added.Atoms.Select(a=>a.Raw).SequenceEqual(donor.Atoms.Select(a=>a.Raw))&&after.Count==prior.Count+1,"sound expression isolation");Need(next.ReadLogicExpressions(nsdf,dp).Single(q=>q.Id==donor.Id).Atoms.SequenceEqual(donor.Atoms)&&!next.ReadEmptyButtonEvents(nsdf,p.Offset).Any(q=>q.Button==I(row,"button")&&q.EventId==I(row,"eventId")),"donor and event state");soundCount++;
                    Reject(()=>draft.StageAtomic(steps[i].GetRawText()),"occupied sound event");Need(ReferenceEquals(built,draft.Candidate)&&draft.Steps.Count==i+1,"failed sound suffix altered draft");
                }else if(op=="copyToPage"){
                    var dst=current.Pages.Single(q=>q.Sdf==sdf&&q.Name==S(x,"destination"));var ndst=next.Pages.Single(q=>q.Sdf==nsdf&&q.Offset==dst.Offset);Need(ndst.Objects.Count==dst.Objects.Count+I(row,"members"),"copied destination size");Need(next.ReadDirectPageLinks(nsdf,ndst.Offset).SequenceEqual(current.ReadDirectPageLinks(sdf,dst.Offset)),"copy preserved destination navigation");
                }else if(op=="retargetNavigation")Need(next.ReadDirectPageLinks(nsdf,p.Offset).Single(q=>q.Button==I(row,"button")).Destination==S(x,"destination"),"original entry navigation");
                current=next;
            }
            var candidate=draft.Candidate!;Need(original.ReplayProjectJournal(candidate.Journal).Bytes.AsSpan().SequenceEqual(candidate.Bytes),"journal replay");var oneShot=original.AppendManagedJournal(JsonSerializer.Serialize(new{sequence=steps}));Need(oneShot.Transactions==1&&oneShot.Bytes.AsSpan().SequenceEqual(candidate.Bytes),"one-shot sequence replay");Console.WriteLine("PASS v0.39.0 "+S(c,"name")+": "+candidate.Sha256);
        }
        Need(firstCount==6&&moreCount==2&&soundCount==1&&operations==19,"reference inventory");
    }
}
