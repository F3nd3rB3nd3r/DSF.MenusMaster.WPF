using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using DSF.MenusMaster.Core;

internal static class RegisteredButtonTests {
    private static void Need(bool b,string why){if(!b)throw new InvalidDataException(why);}
    private static void Reject(Action action,string why){try{action();}catch(InvalidDataException){Console.WriteLine("PASS C# rejection: "+why);return;}catch(NotSupportedException){Console.WriteLine("PASS C# rejection: "+why);return;}throw new Exception("Expected rejection: "+why);}
    private static string Sha(byte[] b)=>Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant();
    public static void Run(string resources,string root){
        string file=Path.Combine(resources,"GUI_FrontEnd(10).fchunk");if(!File.Exists(file))file=Path.Combine(resources,"GUI_FrontEnd.fchunk");var p=Package.Open(file);
        using var oracle=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","registered-button-recipe-verification.json")));
        foreach(var c in oracle.RootElement.GetProperty("cases").EnumerateArray()){
            var o=c.GetProperty("options");var pos=o.GetProperty("position");var b=p.CompileRegisteredButtonProof(o.GetProperty("name").GetString()!,o.GetProperty("label").GetString()!,o.GetProperty("destination").GetString()!,pos[0].GetSingle(),pos[1].GetSingle());
            Need(Sha(b)==c.GetProperty("sha").GetString()&&b.Length==c.GetProperty("bytes").GetInt32(),"Registered proof parity "+c.GetProperty("name").GetString());Console.WriteLine("PASS C# registered proof "+c.GetProperty("name").GetString()+" "+Sha(b));
        }
        string journal=File.ReadAllText(Path.Combine(root,"Tests","fixtures","registered-button-project.json"));var r=p.ReplayProjectJournal(journal);var expected=oracle.RootElement.GetProperty("historicalProofJournal");Need(r.Transactions==2&&r.Sha256==expected.GetProperty("sha").GetString()&&r.Bytes.Length==expected.GetProperty("bytes").GetInt32(),"Historical proof journal parity");Console.WriteLine("PASS C# historical two-transaction proof "+r.Sha256);
        Reject(()=>p.CompileRegisteredButtonProof("button5"),"Existing button name");
        Reject(()=>p.CompileRegisteredButtonProof("BUTTON5"),"Case-insensitive existing button name");
        Reject(()=>p.CompileRegisteredButtonProof("x"),"Too short button name");
        Reject(()=>p.CompileRegisteredButtonProof(new string('A',26)),"Too long button name");
        Reject(()=>p.CompileRegisteredButtonProof("Clone","ID:menu"),"Unsupported localized label");
        Reject(()=>p.CompileRegisteredButtonProof("Clone",new string('A',65)),"Overlong label");
        Reject(()=>p.CompileRegisteredButtonProof("Clone","X","missing_page"),"Missing destination");
        Reject(()=>p.CompileRegisteredButtonProof("Clone","X","PC_Settings",float.NaN,0),"Invalid position");
        Reject(()=>p.CompileRegisteredButtonProof("Clone","X","PC_Settings",0,0),"Unverified zero-position matrix flags");
        Reject(()=>Package.Parse(r.Bytes).CompileRegisteredButtonProof(),"Modified source cannot create proof");
        Reject(()=>Package.Parse(r.Bytes).ReplayProjectJournal(journal),"Modified source cannot authenticate proof replay");
        void Mutate(Action<JsonObject> edit,string why){var j=JsonNode.Parse(journal)!.AsObject();edit(j);Reject(()=>p.ReplayProjectJournal(j.ToJsonString()),why);}
        Mutate(j=>j["format"]="DSF-MM-PC-225","Proof disguised as ordinary project");
        Mutate(j=>j["steps"]![1]!["step"]!["buttonProof"]=new JsonObject(),"Second proof transaction");
        Mutate(j=>j["steps"]![1]!["outputSha"]=new string('0',64),"Tampered proof output hash");
        Mutate(j=>j["steps"]![1]!["step"]!["layout"]![0]![1]!["scene185"]=false,"Proof root position without scene propagation");
        Mutate(j=>j["steps"]![1]!["step"]!["layout"]![0]![1]!["scale"]=new JsonArray(JsonValue.Create(1),JsonValue.Create(1)),"Unverified proof root scale");
    }
}
