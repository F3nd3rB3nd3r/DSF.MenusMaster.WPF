using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

internal static class ProjectJournalTests {
    private static void Need(bool b,string why){if(!b)throw new InvalidDataException(why);}
    private static void Reject(Action test,string why){try{test();}catch(InvalidDataException){Console.WriteLine("PASS C# rejection: "+why);return;}catch(NotSupportedException){Console.WriteLine("PASS C# rejection: "+why);return;}throw new Exception("Expected rejection: "+why);}
    public static void Run(string resources,string root){
        string Locate(string name){string p=Path.Combine(resources,name);return File.Exists(p)?p:Path.Combine(resources,Regex.Replace(name,@"\(\d+\)",""));}
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","project-journal-oracle.json")));
        foreach(var c in doc.RootElement.GetProperty("cases").EnumerateArray()){
            var p=Package.Open(Locate(c.GetProperty("file").GetString()!));var j=c.GetProperty("journal");string name=c.GetProperty("name").GetString()!;
            var r=p.ReplayProjectJournal(j.GetRawText());var last=j.GetProperty("steps").EnumerateArray().Last();
            Need(r.Sha256==last.GetProperty("outputSha").GetString()&&r.Bytes.Length==last.GetProperty("outputBytes").GetInt32()&&r.Transactions==j.GetProperty("steps").GetArrayLength(),"Journal parity "+name);
            Need(Convert.ToHexString(SHA256.HashData(r.Bytes)).ToLowerInvariant()==r.Sha256,"Journal result digest");Console.WriteLine("PASS C# project journal "+name+" "+r.Sha256);
            foreach(string field in new[]{"inputSha","outputSha","outputBytes"}){var bad=JsonNode.Parse(j.GetRawText())!.AsObject();var steps=bad["steps"]!.AsArray();if(field=="outputBytes")steps[0]![field]=16;else steps[0]![field]=new string('0',64);Reject(()=>p.ReplayProjectJournal(bad.ToJsonString()),name+" tampered "+field);}
            var untrusted=Package.Parse(r.Bytes);Reject(()=>untrusted.ReplayProjectJournal(j.GetRawText()),"Replay output is not an authenticated original");
            // Compilers also cannot be invoked directly on a freshly parsed output.
            Reject(()=>untrusted.CompileBasePosition(0,0,0,"",0,0),"No public intermediate authentication bypass");
        }
        var first=doc.RootElement.GetProperty("cases")[0];var original=Package.Open(Locate(first.GetProperty("file").GetString()!));var raw=first.GetProperty("journal").GetRawText();
        var badFormat=JsonNode.Parse(raw)!.AsObject();badFormat["format"]="DSF-MM-PC-WPF-PROOF-1";Reject(()=>original.ReplayProjectJournal(badFormat.ToJsonString()),"Proof format without first proof transaction rejected");
        var mixed=JsonNode.Parse(raw)!.AsObject();mixed["steps"]![0]!["step"]!["spriteUv"]=new JsonObject();Reject(()=>original.ReplayProjectJournal(mixed.ToJsonString()),"Mixed standalone edits");
        var unknown=JsonNode.Parse(raw)!.AsObject();unknown["steps"]![0]!["step"]!["rawWrites"]=new JsonArray();Reject(()=>original.ReplayProjectJournal(unknown.ToJsonString()),"Raw write request rejected");
        var duplicate=raw.Insert(raw.IndexOf('{')+1,"\"format\":\"DSF-MM-PC-225\",");Reject(()=>original.ReplayProjectJournal(duplicate),"Duplicate JSON fields");
        RunStructure(resources,root);
    }
    public static void RunStructure(string resources,string root){
        string name="GUI_FrontEnd(10).fchunk",file=Path.Combine(resources,name);if(!File.Exists(file))file=Path.Combine(resources,"GUI_FrontEnd.fchunk");var original=Package.Open(file);
        var legacy=File.ReadAllText(Path.Combine(root,"Tests","fixtures","stage225-project.json"));using var legacyDoc=JsonDocument.Parse(legacy);var legacyLast=legacyDoc.RootElement.GetProperty("steps")[1];var legacyResult=original.ReplayProjectJournal(legacy);Need(legacyResult.Sha256==legacyLast.GetProperty("outputSha").GetString()&&legacyResult.Bytes.Length==legacyLast.GetProperty("outputBytes").GetInt32()&&legacyResult.Transactions==2,"Stage225 combined structural journal parity");Console.WriteLine("PASS C# Stage225 combined journal "+legacyResult.Sha256);
        using var structure=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","sprite-structure-independent.json")));var extended=structure.RootElement.GetProperty("journal");var deleted=original.ReplayProjectJournal(extended.GetRawText());var end=extended.GetProperty("steps")[2];Need(deleted.Sha256==end.GetProperty("outputSha").GetString()&&deleted.Bytes.Length==end.GetProperty("outputBytes").GetInt32()&&deleted.Transactions==3,"Stage225 clone/move/delete parity");Console.WriteLine("PASS C# Stage225 clone/move/delete "+deleted.Sha256);
        var invalid=JsonNode.Parse(extended.GetRawText())!.AsObject();invalid["steps"]![0]!["step"]!["structural"]!["options"]!["name"]="Spr.thumbnail_sprite_large_1";Reject(()=>original.ReplayProjectJournal(invalid.ToJsonString()),"Duplicate sprite name rejected");
        var badDelete=JsonNode.Parse(extended.GetRawText())!.AsObject();badDelete["steps"]![2]!["step"]!["structural"]!["object"]=0;Reject(()=>original.ReplayProjectJournal(badDelete.ToJsonString()),"Wrong structural source identity rejected");
        using var extra=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","layout-structure-extra.json")));foreach(var c in extra.RootElement.GetProperty("cases").EnumerateArray()){
            var j=c.GetProperty("journal");var expected=j.GetProperty("steps")[0];var actual=original.ReplayProjectJournal(j.GetRawText());Need(actual.Sha256==expected.GetProperty("outputSha").GetString()&&actual.Bytes.Length==expected.GetProperty("outputBytes").GetInt32(),"Managed parity "+c.GetProperty("name").GetString());Console.WriteLine("PASS C# "+c.GetProperty("name").GetString()+" "+actual.Sha256);
            if(expected.GetProperty("step").TryGetProperty("structural",out _)){var badResource=JsonNode.Parse(j.GetRawText())!.AsObject();badResource["steps"]![0]!["step"]!["structural"]!["options"]!["resource"]=0;Reject(()=>original.ReplayProjectJournal(badResource.ToJsonString()),"Invalid clone resource rejected");}
        }
    }
}
