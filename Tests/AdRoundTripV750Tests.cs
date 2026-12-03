using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class AdRoundTripV750Tests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.75.0: "+tag);}
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static void Reject(Action action,string tag){try{action();}catch(InvalidDataException){return;}catch(IOException){return;}catch(UnauthorizedAccessException){return;}throw new InvalidDataException("Expected rejection: "+tag);}
    static JsonElement Position(JsonElement r,string field){int sdf=I(r,"sdf"),page=I(r,"page"),obj=I(r,"object");return JsonSerializer.SerializeToElement(new{layout=new[]{new object[]{$"{sdf}:{page}:{obj}",new{sdf,page,@object=obj,name=S(r,"name"),position=r.GetProperty(field)}}}});}
    static string Sequence(IEnumerable<JsonElement> steps)=>JsonSerializer.Serialize(new{sequence=steps.ToArray()});
    static string Locate(string dir,string name){string p=Path.Combine(dir,name);return File.Exists(p)?p:Path.Combine(dir,Regex.Replace(name,@"\(\d+\)",""));}
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.75.0-ad-roundtrip-reference.json")));
        int packages=0,blocks=0,edits=0,ordinary=0,nested=0;
        foreach(var c in doc.RootElement.GetProperty("cases").EnumerateArray()){
            string name=S(c,"file");string path=Locate(resources,name);var original=Package.Open(path);var bytes=File.ReadAllBytes(path);
            Need(original.Sha256==S(c,"originalSha")&&original.Bytes==I(c,"bytes")&&original.Blocks.Count==I(c,"blocks"),"Original inventory "+name);
            if(c.GetProperty("ordinaryOuterRepack").GetBoolean()){int n=original.VerifyAdOrdinaryRepack();Need(n==I(c,"nestedNoOpRepacks"),"Nested no-op count");ordinary++;nested+=n;}
            else Reject(()=>original.VerifyAdOrdinaryRepack(),"Streamed repack must remain protected");
            var rows=c.GetProperty("steps").EnumerateArray().ToArray();var steps=rows.Select(r=>Position(r,"position")).ToArray();var reverse=rows.Reverse().Select(r=>Position(r,"oldPosition")).ToArray();
            ManagedJournalBuildResult? sequential=null;
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];Need((sequential?.Sha256??original.Sha256)==S(r,"inputSha"),"Sequential input hash");
                var o=original.Pages.Single(p=>p.Sdf==I(r,"sdf")&&p.Offset==I(r,"page")).Objects.Single(o=>o.Offset==I(r,"object")&&o.Name==S(r,"name"));
                Need(o.PrivatePosition&&o.Class==S(r,"cls")&&o.PositionMatrix==I(r,"matrix"),"Original matrix ownership");
                sequential=original.AppendManagedJournal(steps[i].GetRawText(),sequential?.Journal);
                Need(sequential.Sha256==S(r,"outputSha")&&sequential.Transactions==i+1,"Independent prefix hash "+name);
            }
            var final=sequential!;var atomic=original.AppendManagedJournal(Sequence(steps));
            Need(final.Sha256==S(c,"outputSha")&&atomic.Bytes.AsSpan().SequenceEqual(final.Bytes)&&atomic.Transactions==1,"Sequential versus atomic parity "+name);
            Need(original.ReplayProjectJournal(final.Journal).Bytes.AsSpan().SequenceEqual(final.Bytes),"Sequential replay");
            Need(original.ReplayProjectJournal(atomic.Journal).Bytes.AsSpan().SequenceEqual(final.Bytes),"Atomic replay");
            var restored=original.AppendManagedJournal(Sequence(reverse),atomic.Journal);
            Need(restored.Sha256==S(c,"reverseSha")&&restored.Bytes.AsSpan().SequenceEqual(bytes)&&restored.Transactions==2,"Reverse restores original");
            Need(original.ReplayProjectJournal(restored.Journal).Bytes.AsSpan().SequenceEqual(bytes),"Reverse replay");
            int cursor=0;foreach(int at in rows.Select(r=>I(r,"absoluteWrite")).Order()){
                Need(at>=cursor&&final.Bytes.AsSpan(cursor,at-cursor).SequenceEqual(bytes.AsSpan(cursor,at-cursor)),"Unexpected changed bytes");cursor=at+12;
            }
            Need(final.Bytes.AsSpan(cursor).SequenceEqual(bytes.AsSpan(cursor)),"Unexpected changed tail");
            if(packages==0){
                var draft=new ManagedPendingEdits(original,null);foreach(var step in steps)draft.StageAtomic(step.GetRawText());
                Need(draft.Candidate!.Sha256==atomic.Sha256,"Draft parity");var previous=draft.Candidate;
                Reject(()=>draft.StageAtomic(steps[0].GetRawText()),"Duplicate no-change draft edit");Need(ReferenceEquals(previous,draft.Candidate),"Rejected draft mutated candidate");
                var reopened=new ManagedPendingEdits(original,null);Need(reopened.RestoreJournal(atomic.Journal).Sha256==atomic.Sha256&&reopened.IsAtomic,"Draft restore");
                var history=new ManagedJournalHistory();history.Push(atomic.Journal);history.Push(restored.Journal);Need(history.Target(-1)==atomic.Journal,"History undo target");history.Advance(-1);Need(history.Target(1)==restored.Journal,"History redo target");
                var tampered=JsonNode.Parse(atomic.Journal)!.AsObject();tampered["steps"]![0]!["outputSha"]=new string('0',64);Reject(()=>original.ReplayProjectJournal(tampered.ToJsonString()),"Tampered atomic hash");
                Publication(original,atomic,restored);
            }
            packages++;blocks+=original.Blocks.Count;edits+=steps.Length;Console.WriteLine("PASS AD cumulative fixed-edit roundtrip "+name);
        }
        Need(packages==6&&blocks==12&&edits==13&&ordinary==5&&nested==11,"Full AD oracle inventory");
    }
    static void Publication(Package original,ManagedJournalBuildResult first,ManagedJournalBuildResult second){
        string dir=Path.Combine(Path.GetTempPath(),"dsf-publication-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
        string package=Path.Combine(dir,"menu.fchunk"),journal=package+".project.json";
        void Check(ManagedJournalBuildResult r){Need(File.ReadAllBytes(package).AsSpan().SequenceEqual(r.Bytes)&&File.ReadAllText(journal)==r.Journal,"Published pair mismatch");}
        try{
            VerifiedProjectPublication.Publish(original,first.Journal,first.Bytes,package,journal);Check(first);
            Reject(()=>VerifiedProjectPublication.Publish(original,second.Journal,first.Bytes,package,journal),"Mismatched bytes");Check(first);
            string bad=Path.Combine(dir,"missing","bad.json");Reject(()=>VerifiedProjectPublication.Publish(original,second.Journal,second.Bytes,package,bad),"Invalid second destination");Check(first);
            if(OperatingSystem.IsWindows()){
                using(var locked=new FileStream(journal,FileMode.Open,FileAccess.Read,FileShare.None)){
                    Reject(()=>VerifiedProjectPublication.Publish(original,second.Journal,second.Bytes,package,journal),"Locked journal publication");
                }
                Check(first);
            }
            VerifiedProjectPublication.Publish(original,second.Journal,second.Bytes,package,journal);Check(second);
            string single=Path.Combine(dir,"single.fchunk"),singleJournal=Path.Combine(dir,"single.json");
            VerifiedProjectPublication.Publish(original,first.Journal,first.Bytes,single,null);VerifiedProjectPublication.Publish(original,first.Journal,first.Bytes,null,singleJournal);
            Need(File.ReadAllBytes(single).AsSpan().SequenceEqual(first.Bytes)&&File.ReadAllText(singleJournal)==first.Journal,"Independent output parity");
            Need(!Directory.EnumerateFiles(dir,".dsf-publish-*").Any()&&!Directory.EnumerateFiles(dir,".dsf-backup-*").Any(),"Temporary output leakage");
        }finally{Directory.Delete(dir,true);}
    }
}
