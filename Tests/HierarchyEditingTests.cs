using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class HierarchyEditingTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.40.0: "+tag);}
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static int? N(JsonElement e,string k)=>e.GetProperty(k).ValueKind==JsonValueKind.Null?null:I(e,k);
    static int[] A(JsonElement e,string k)=>e.GetProperty(k).EnumerateArray().Select(x=>x.GetInt32()).ToArray();
    static string Locate(string dir,string name){string p=Path.Combine(dir,name);return File.Exists(p)?p:Path.Combine(dir,Regex.Replace(name,@"\(\d+\)",""));}
    static void Reject(Action a,string tag){try{a();}catch(Exception e) when(e is InvalidDataException or InvalidOperationException or ArgumentException or KeyNotFoundException){return;}throw new InvalidDataException("Accepted "+tag);}
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.40.0-hierarchy-edit-reference.json")));
        int moves=0,deletes=0,removed=0,shared=0,ops=0;
        foreach(var c in doc.RootElement.EnumerateArray()){
            var original=Package.Open(Locate(resources,S(c,"file")));Need(original.IsAuthenticatedOriginal&&original.Sha256==S(c,"sourceSha"),"source authentication");int block=I(c,"block");var draft=new ManagedPendingEdits(original,null);var current=original;var steps=c.GetProperty("rows").EnumerateArray().Select(r=>r.GetProperty("step")).ToArray();
            int k=0;foreach(var row in c.GetProperty("rows").EnumerateArray()){
                var st=steps[k];var x=st.GetProperty("named");string op=S(x,"op");int sdf=current.Blocks[block].Sdf;var p=current.Pages.Single(q=>q.Sdf==sdf&&q.Name==S(x,"page"));var prior=draft.Candidate;ops++;
                var edit=op is "moveHierarchy" or "deleteHierarchy";HierarchyEditInfo? info=null;MenuObject? source=null;
                string BadMove(string obj,string? parent,int index)=>JsonSerializer.Serialize(new{named=new{block,page=p.Name,op="moveHierarchy",@object=obj,parent,index}});
                void RejectSuffix(string step,string label){Reject(()=>draft.StageAtomic(step),label);Need(ReferenceEquals(prior,draft.Candidate)&&draft.Steps.Count==k,"rejected suffix changed atomic draft: "+label);}
                if(edit){source=p.Objects.Single(o=>o.Name==S(x,"object"));info=current.InspectHierarchyEdit(sdf,p.Offset,source.Offset,source.Name);Need(info.Members.SequenceEqual(A(row,"members")),"verified subtree membership");
                    if(op=="moveHierarchy"){
                        RejectSuffix(BadMove(source.Name,source.Name,0),"self parent");RejectSuffix(BadMove(source.Name,null,-1),"negative index");
                    }
                    if(S(c,"name")=="button-bound-protection"){
                        RejectSuffix(JsonSerializer.Serialize(new{named=new{block,page=p.Name,op="deleteHierarchy",@object="V039_Panel"}}),"button-bound visual delete");
                        RejectSuffix(BadMove("V039_Panel",null,0),"button-bound visual move");
                    }
                }
                var built=draft.StageAtomic(st.GetRawText());Need(built.Transactions==1&&built.Sha256==S(row,"outputSha")&&built.Bytes.Length==I(row,"outputBytes"),"exact prefix "+S(c,"name")+" / "+(k+1));var next=Package.Parse(built.Bytes);int nsdf=next.Blocks[block].Sdf;
                if(edit){var cp=next.Pages.Single(q=>q.Sdf==nsdf&&q.Offset==p.Offset);var h=next.ReadStructuralHierarchy(nsdf,p.Offset).ToDictionary(v=>v.Object);var order=next.ReadStructuralObjectOrder(nsdf,p.Offset);Need(order.Where(q=>cp.Objects.Single(o=>o.Offset==q).Parent==null).SequenceEqual(A(row,"roots")),"serialized root order");
                    if(op=="moveHierarchy"){
                        moves++;Need(cp.Objects.Count==p.Objects.Count&&cp.Objects.Single(o=>o.Offset==source!.Offset).Parent==N(row,"newParent"),"moved parent");int? target=N(row,"newParent");var list=target.HasValue?h[target.Value].Children:A(row,"roots");Need(list[I(row,"index")]==source!.Offset,"insertion index");
                        foreach(var before in p.Objects){var after=cp.Objects.Single(o=>o.Offset==before.Offset);Need(after.Name==before.Name&&after.Class==before.Class&&after.Uid==before.Uid&&(after.Pivot??Array.Empty<float>()).SequenceEqual(before.Pivot??Array.Empty<float>())&&(after.Scale??Array.Empty<float>()).SequenceEqual(before.Scale??Array.Empty<float>()),"local pose and identity");}
                    }else{deletes++;removed+=info!.Members.Length;shared+=I(row,"preservedSharedHolders");Need(cp.Objects.Count==p.Objects.Count-info.Members.Length&&!cp.Objects.Any(o=>info.Members.Contains(o.Offset)),"deleted subtree inventory");Need(info.ConstantTracks+info.FloatTracks==I(row,"removedTracks")&&info.FloatTracks==I(row,"removedFloatTracks"),"deleted track inventory");}
                    Need(next.ReadDirectPageLinks(nsdf,p.Offset).SequenceEqual(current.ReadDirectPageLinks(sdf,p.Offset)),"navigation preservation");
                    if(cp.Objects.Count==1){var last=cp.Objects[0];Reject(()=>draft.StageAtomic(JsonSerializer.Serialize(new{named=new{block,page=cp.Name,op="deleteHierarchy",@object=last.Name}})),"last page object");Need(ReferenceEquals(built,draft.Candidate)&&draft.Steps.Count==k+1,"last-object rejection changed draft");}
                }
                current=next;k++;
            }
            var candidate=draft.Candidate!;Need(original.ReplayProjectJournal(candidate.Journal).Bytes.AsSpan().SequenceEqual(candidate.Bytes),"journal replay");var oneShot=original.AppendManagedJournal(JsonSerializer.Serialize(new{sequence=steps}));Need(oneShot.Transactions==1&&oneShot.Bytes.AsSpan().SequenceEqual(candidate.Bytes),"one-shot sequence replay");Console.WriteLine("PASS v0.40.0 "+S(c,"name")+": "+candidate.Sha256);
        }
        Need(moves==7&&deletes==9&&removed==107&&shared==3&&ops==45,"reference inventory");
    }
}
