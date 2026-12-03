using System.Buffers.Binary;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class AtomicTransactionTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.35.0: "+tag);}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static string Locate(string dir,string name){string p=Path.Combine(dir,name);return File.Exists(p)?p:Path.Combine(dir,Regex.Replace(name,@"\(\d+\)",""));}
    static string Sequence(IEnumerable<JsonElement> steps)=>JsonSerializer.Serialize(new{sequence=steps.ToArray()});
    static JsonElement Element(object value)=>JsonSerializer.SerializeToElement(value);
    static void Reject(Action action,string tag,string? detail=null){
        try{action();}catch(InvalidDataException e){Need(detail==null||e.Message.Contains(detail,StringComparison.Ordinal),"wrong rejection for "+tag+": "+e.Message);return;}
        throw new InvalidDataException("Unexpected acceptance: "+tag);
    }
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.35.0-atomic-reference.json")));
        foreach(var c in doc.RootElement.EnumerateArray()){
            string tag=S(c,"name");var pkg=Package.Open(Locate(resources,S(c,"file")));Need(pkg.IsAuthenticatedOriginal&&pkg.Sha256==S(c,"sourceSha"),tag+" source authentication");
            var rows=c.GetProperty("rows").EnumerateArray().ToArray();var steps=rows.Select(r=>r.GetProperty("step")).ToArray();
            var last=rows[^1];var built=pkg.AppendManagedJournal(Sequence(steps));
            Need(built.Transactions==1&&built.Sha256==S(last,"outputSha")&&built.Bytes.Length==I(last,"outputBytes"),tag+" final reference hash");
            var replay=pkg.ReplayProjectJournal(built.Journal);Need(replay.Transactions==1&&replay.Bytes.AsSpan().SequenceEqual(built.Bytes),tag+" deterministic replay");
            using(var journal=JsonDocument.Parse(built.Journal)){var jr=journal.RootElement.GetProperty("steps");Need(jr.GetArrayLength()==1&&jr[0].GetProperty("step").GetProperty("sequence").GetArrayLength()==steps.Length,tag+" single journal transaction");}
            var after=Package.Parse(built.Bytes);Need(!after.IsAuthenticatedOriginal,tag+" modified package must not authenticate as source");
            if(c.TryGetProperty("finalButton",out _)){
                int block=I(c,"finalBlock");var page=after.Pages.Single(p=>p.Sdf==after.Blocks[block].Sdf&&p.Name==S(c,"finalPage"));var link=after.ReadDirectPageLinks(page.Sdf,page.Offset).Single(b=>b.Name==S(c,"finalButton"));
                Need(link.Destination==S(c,"finalDestination"),tag+" final link");
                if(c.TryGetProperty("retarget",out var ret))Need(link.Button==I(ret,"button")&&BinaryPrimitives.ReadUInt32LittleEndian(built.Bytes.AsSpan(page.Sdf+20+link.Button+0xc8,4))==ret.GetProperty("newPacked").GetUInt32(),tag+" destination packed length");
                if(c.TryGetProperty("clonedText",out _)){
                    var originalPage=pkg.Pages.Single(p=>p.Sdf==pkg.Blocks[block].Sdf&&p.Name==page.Name);var oldText=originalPage.Objects.Single(o=>o.Offset==I(c,"originalTextObject"));
                    Need(page.Objects.Single(o=>o.Offset==oldText.Offset).StoredText==oldText.StoredText&&page.Objects.Single(o=>o.Name==S(c,"clonedText")).StoredText==S(c,"finalText"),"Independent text edit");
                    var position=c.GetProperty("layoutPosition").EnumerateArray().Select(e=>e.GetSingle());Need(page.Objects.Single(o=>o.Name==S(c,"layoutObject")).Pivot!.Skip(6).SequenceEqual(position),"Mixed fixed layout edit");
                }
                if(c.TryGetProperty("oldSdf",out _)){
                    var oldPage=pkg.Pages.Single(p=>p.Sdf==I(c,"oldSdf")&&p.Name==page.Name);Need(page.Sdf==I(c,"newSdf")&&page.Sdf!=oldPage.Sdf&&page.Offset==oldPage.Offset,"Cross-block offset moved");
                    Need(ManagedWorkspaceSelection.FindRevisionPage(pkg,after,oldPage)==page&&ManagedWorkspaceSelection.FindRevisionPage(after,pkg,page)==oldPage,"Workspace selection follows relocated page in both directions");
                    // The stale absolute SDF address cannot be silently reinterpreted.
                    var stale=Element(new{navigationButton=new{sdf=oldPage.Sdf,page=oldPage.Offset,donor=0,visual=0,visualName="bad",name="bad",destination=0}});
                    Reject(()=>pkg.AppendManagedJournal(Sequence(new[]{steps[0],stale})),"stale absolute address","Atomic operation 2/2");
                }
                if(tag=="navigation-events-retarget"){
                    using var ev=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.34.0-event-reference.json")));var expressions=after.ReadLogicExpressions(page.Sdf,page.Offset);
                    foreach(var row in ev.RootElement.EnumerateArray())Need(expressions.Any(x=>x.Id==S(row,"newRecord")&&x.Private&&x.Pristine),"Independent seeded/appended expression");
                    // Draft preview exposes each successful prefix but stores a single journal row.
                    var draft=new ManagedPendingEdits(pkg,null);for(int i=0;i<steps.Length;i++){
                        var candidate=draft.StageAtomic(steps[i].GetRawText());Need(draft.IsAtomic&&candidate.Transactions==1&&candidate.Sha256==S(rows[i],"outputSha"),"Atomic draft prefix "+i);
                    }
                    var before=draft.Candidate;var bad=Element(new{named=new{block,page=page.Name,op="retargetNavigation",button="MissingButton",destination=page.Name}});
                    Reject(()=>draft.StageAtomic(bad.GetRawText()),"bad dependent draft","Atomic operation 6/6");Need(ReferenceEquals(before,draft.Candidate)&&draft.Steps.Count==5,"Rejected stage preserves working draft");
                    Reject(()=>draft.RemoveAt(0),"remove dependency");Need(ReferenceEquals(before,draft.Candidate),"Rejected removal preserves draft");
                    var restored=new ManagedPendingEdits(pkg,null);Need(restored.RestoreJournal(built.Journal).Sha256==built.Sha256&&restored.IsAtomic&&restored.Steps.Count==5,"Atomic draft restore");
                    restored.RemoveAt(4);Need(restored.Candidate!.Transactions==1&&restored.Candidate.Sha256==S(rows[3],"outputSha"),"Atomic last-row undo");restored.StageAtomic(steps[4].GetRawText());Need(restored.Candidate!.Sha256==built.Sha256,"Atomic restage");restored.Clear();Need(!restored.IsAtomic&&restored.Candidate==null&&restored.Steps.Count==0,"Discard isolated atomic draft");
                    var broken=JsonNode.Parse(built.Journal)!.AsObject();broken["steps"]![0]!["outputSha"]=new string('0',64);Reject(()=>pkg.ReplayProjectJournal(broken.ToJsonString()),"tampered output","Replay output mismatch");
                    Reject(()=>after.AppendManagedJournal(Sequence(steps)),"unauthenticated modified source");
                    Reject(()=>pkg.AppendManagedJournal(Sequence(new[]{steps[0],bad})),"bad final step","Atomic operation 2/2");
                    Reject(()=>pkg.AppendManagedJournal(Sequence(Array.Empty<JsonElement>())),"empty sequence");
                    Reject(()=>pkg.AppendManagedJournal(Sequence(Enumerable.Repeat(steps[0],17))),"oversized sequence");
                    Reject(()=>pkg.AppendManagedJournal(Sequence(new[]{Element(new{sequence=new[]{steps[0]}})})),"nested sequence");
                    Reject(()=>pkg.AppendManagedJournal(Sequence(new[]{Element(new{buttonProof=new{name="invalid"}})})),"nested original-only proof");
                    Reject(()=>pkg.AppendManagedJournal(Sequence(new[]{Element(new{named=new{block,page=page.Name,op="arbitraryWrite",offset=0,value=1}})})),"unknown named operation","Atomic operation 1/1");
                    Reject(()=>pkg.AppendManagedJournal(Sequence(new[]{Element(new{named=new{block,page=page.Name.ToLowerInvariant(),op="retargetNavigation",button=link.Name,destination=page.Name}})})),"case mismatch","Atomic operation 1/1");
                    // Raw current-revision commands and named commands may coexist.
                    var first=pkg.AppendManagedJournal(Sequence(new[]{steps[0]}));var mid=Package.Parse(first.Bytes);var midPage=mid.Pages.Single(p=>p.Sdf==mid.Blocks[block].Sdf&&p.Name==page.Name);var target=mid.Pages.Single(p=>p.Sdf==midPage.Sdf&&p.Name=="PC_Settings");
                    var raw=Element(new{retargetNavigation=new{sdf=midPage.Sdf,page=midPage.Offset,button=link.Button,destination=target.Offset}});var rawBuilt=pkg.AppendManagedJournal(Sequence(new[]{steps[0],raw}));var namedBuilt=pkg.AppendManagedJournal(Sequence(new[]{steps[0],steps[4]}));Need(rawBuilt.Sha256==namedBuilt.Sha256,"Mixed raw/named parity");
                }
            }
            if(tag=="legacy-raw-fixed-sequence"){
                var sequential=pkg.AppendManagedJournal(steps[0].GetRawText());sequential=pkg.AppendManagedJournal(steps[1].GetRawText(),sequential.Journal);Need(sequential.Transactions==2&&sequential.Bytes.AsSpan().SequenceEqual(built.Bytes),"Legacy/raw sequence parity");
                var draft=new ManagedPendingEdits(pkg,null);draft.StageAtomic(steps[0].GetRawText());draft.StageAtomic(steps[1].GetRawText());draft.RemoveAt(0);Need(draft.Candidate!.Transactions==1&&draft.Steps.Count==1,"Remove earlier fixed draft row");
            }
            Console.WriteLine($"PASS v0.35.0 {tag} ({steps.Length} operations / 1 transaction): {built.Sha256}");
        }
        using var rt=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.35.0-retarget-reference.json")));
        foreach(var c in rt.RootElement.GetProperty("cases").EnumerateArray()){
            var pkg=Package.Open(Locate(resources,S(c,"file")));int sdf=I(c,"sdf"),page=I(c,"page"),button=I(c,"button"),destination=I(c,"destination");
            var safe=pkg.CompileDirectPageLink(sdf,page,button,S(c,"name"),destination);Need(Package.Parse(safe).Sha256==S(c,"correctedSha"),"Corrected direct public API hash");
            var result=pkg.AppendManagedJournal(JsonSerializer.Serialize(new{retargetNavigation=new{sdf,page,button,destination}}));Need(result.Bytes.AsSpan().SequenceEqual(safe),"Corrected journal hash");
            var legacy=pkg.AppendManagedJournal(JsonSerializer.Serialize(new{navigation=new[]{new object[]{$"{sdf}:{page}:{button}",new{sdf,page,button,destination}}}}));Need(legacy.Sha256==S(c,"legacySha"),"Historical pointer-only journal hash");
            Need(BinaryPrimitives.ReadUInt32LittleEndian(safe.AsSpan(sdf+20+button+0xc8,4))==c.GetProperty("newPacked").GetUInt32(),"Corrected length bytes");
            if(c.GetProperty("changedLength").GetBoolean()){
                // Repair a prior pointer-only retarget even when its destination is unchanged.
                var repaired=pkg.AppendManagedJournal(JsonSerializer.Serialize(new{retargetNavigation=new{sdf,page,button,destination}}),legacy.Journal);Need(repaired.Sha256==result.Sha256,"Repair legacy packed length without altering legacy journal");
            }
        }
    }
}
