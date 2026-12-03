using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using DSF.MenusMaster.Core;

// Frozen reference-side acceptance gate. No JavaScript or Node runtime needed.
public static class LegacyBatchParityTests {
    static void Need(bool condition,string message){if(!condition)throw new InvalidDataException(message);}
    static void Reject(Action action,string expected){
        try{action();}catch(InvalidDataException ex){Need(ex.Message.Contains(expected,StringComparison.Ordinal),"Unexpected rejection: "+ex.Message);return;}
        throw new InvalidDataException("Expected rejection: "+expected);
    }
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","native-parity-batch-gaps.json")));
        var d=doc.RootElement;string file=d.GetProperty("file").GetString()!;
        string path=Path.Combine(resources,file);
        if(!File.Exists(path))path=Path.Combine(resources,Regex.Replace(file,@"\(\d+\)",""));
        var package=Package.Open(path);var original=File.ReadAllBytes(path);
        Need(package.Sha256==d.GetProperty("sourceSha").GetString(),"Legacy batch parity source hash mismatch");
        var failures=new List<string>();
        foreach(var c in d.GetProperty("cases").EnumerateArray()){
            string kind=c.GetProperty("kind").GetString()!;
            try {
                var result=package.AppendManagedJournal(c.GetProperty("step").GetRawText());
                Need(result.Sha256==c.GetProperty("outputSha").GetString()&&result.Bytes.Length==c.GetProperty("outputBytes").GetInt32(),"Compiled bytes differ from reference");
                var replay=package.ReplayProjectJournal(result.Journal);
                Need(replay.Bytes.AsSpan().SequenceEqual(result.Bytes),"Journal replay differs from compiled bytes");
                Console.WriteLine("PASS legacy batch parity "+kind);
            } catch(Exception ex){failures.Add(kind+": "+ex.Message);Console.Error.WriteLine("FAIL legacy batch parity "+failures[^1]);}
        }
        if(failures.Count>0)throw new InvalidDataException("Legacy batch parity is incomplete: "+string.Join("; ",failures));
        var legacy=d.GetProperty("referenceJournal");var direct=package.ReplayProjectJournal(legacy.GetRawText());
        Need(direct.Transactions==2&&direct.Sha256==d.GetProperty("referenceJournalSha").GetString(),"Reference-authored journal replay mismatch");
        string? journal=null;foreach(var row in legacy.GetProperty("steps").EnumerateArray()){
            var authored=package.AppendManagedJournal(row.GetProperty("step").GetRawText(),journal);
            Need(authored.Sha256==row.GetProperty("outputSha").GetString(),"Legacy journal transaction hash mismatch");journal=authored.Journal;
        }
        Need(package.ReplayProjectJournal(journal!).Bytes.AsSpan().SequenceEqual(direct.Bytes),"Managed-authored and legacy-authored journal results differ");
        JsonObject Step(string kind)=>JsonNode.Parse(d.GetProperty("cases").EnumerateArray().Single(x=>x.GetProperty("kind").GetString()==kind).GetProperty("step").GetRawText())!.AsObject();
        var logic=Step("two-logic-atoms-one-expression");var values=logic["logic"]![0]![1]!["values"]!.AsObject();
        values["0"]=1; // One unchanged numeric field is permitted beside a real edit.
        var noOpMixed=package.AppendManagedJournal(logic.ToJsonString());
        var onlyChanged=Step("two-logic-atoms-one-expression");onlyChanged["logic"]![0]![1]!["values"]!.AsObject().Remove("0");
        Need(noOpMixed.Bytes.AsSpan().SequenceEqual(package.AppendManagedJournal(onlyChanged.ToJsonString()).Bytes),"Unchanged atom altered the output");
        values["3"]=0;Reject(()=>package.AppendManagedJournal(logic.ToJsonString()),"Empty transaction");
        values["0"]=1.5;values["3"]=1;Reject(()=>package.AppendManagedJournal(logic.ToJsonString()),"Signed integer required");
        var duplicate=Step("two-keyframes-one-curve");var keys=duplicate["keyframes"]!.AsArray();keys.Add(keys[0]!.DeepClone());Reject(()=>package.AppendManagedJournal(duplicate.ToJsonString()),"duplicate keyframe edit");
        var ordering=Step("coordinated-frame-move");ordering["keyframes"]![1]!["frame"]=ordering["keyframes"]![0]!["frame"]!.DeepClone();Reject(()=>package.AppendManagedJournal(ordering.ToJsonString()),"strictly ordered");
        var outside=Step("coordinated-frame-move");outside["keyframes"]![0]!["frame"]=1e20;Reject(()=>package.AppendManagedJournal(outside.ToJsonString()),"Frame outside authored scene");
        var tcb=Step("combined-value-and-tcb");tcb["keyframes"]![0]!["tcb"]![0]=2;Reject(()=>package.AppendManagedJournal(tcb.ToJsonString()),"TCB range");
        var tampered=JsonNode.Parse(legacy.GetRawText())!;tampered["steps"]![1]!["outputSha"]=new string('0',64);Reject(()=>package.ReplayProjectJournal(tampered.ToJsonString()),"Replay output mismatch");
        Reject(()=>Package.Parse(direct.Bytes).AppendManagedJournal(onlyChanged.ToJsonString()),"requires the original authenticated package");
        Need(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant()==package.Sha256,"Original file was modified");
        Need(original.AsSpan().SequenceEqual(File.ReadAllBytes(path)),"Original file bytes changed");
        Console.WriteLine("PASS reference journal replay, mixed no-op, and eight rejection cases");
    }
}
