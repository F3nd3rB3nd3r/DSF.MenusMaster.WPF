using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class GroupAnimationDuplicationTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.31.0: "+tag);}
    static string Hash(byte[] b)=>Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant();
    static string S(JsonElement e,string k)=>e.GetProperty(k).GetString()!;
    static int I(JsonElement e,string k)=>e.GetProperty(k).GetInt32();
    static string Locate(string resources,string name){string path=Path.Combine(resources,name);return File.Exists(path)?path:Path.Combine(resources,Regex.Replace(name,@"\(\d+\)",""));}
    static void Reject(Action action,string tag){try{action();}catch(InvalidDataException){return;}catch(InvalidOperationException){return;}throw new InvalidDataException("Accepted "+tag);}
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.31.0-animation-duplication-reference.json")));
        foreach(var group in doc.RootElement.EnumerateArray().GroupBy(e=>S(e,"file"))){
            string path=Locate(resources,group.Key);var pkg=Package.Open(path);
            foreach(var e in group){
                Need(pkg.Sha256==S(e,"sourceSha"),"source authentication");int sdf=I(e,"sdf"),page=I(e,"page"),obj=I(e,"root");string name=S(e,"name"),newName=S(e,"newName");float x=e.GetProperty("x").GetSingle(),y=e.GetProperty("y").GetSingle();
                var rows=e.GetProperty("members").EnumerateArray().ToArray();var plan=pkg.InspectGroupDuplication(sdf,page,obj,name);
                Need(plan.Members.SequenceEqual(rows.Select(r=>I(r,"source")))&&plan.PrivateAllocations==I(e,"privateAllocations")&&plan.SceneMemberships==I(e,"sceneMemberships")&&plan.RenderMemberships==I(e,"renderMemberships"),"group plan");
                Need(plan.Animation==new GroupAnimationSummary(I(e,"constantTracks"),I(e,"floatTracks"),I(e,"keyframes"),I(e,"sharedSourceHolders")),"animation plan counts");
                string Step(string nn,int id,string source)=>JsonSerializer.Serialize(new{structural=new{pid=new{sdf,page},@object=id,name=source,options=new{op="cloneGroup",name=nn,x,y}}});
                var built=pkg.AppendManagedJournal(Step(newName,obj,name));Need(built.Sha256==S(e,"outputSha")&&built.Bytes.Length==I(e,"outputBytes"),"reference output byte parity "+name);
                var replay=pkg.ReplayProjectJournal(built.Journal);Need(replay.Bytes.AsSpan().SequenceEqual(built.Bytes),"journal replay");var clone=Package.Parse(built.Bytes);int newRoot=I(rows[0],"clone");
                var clonedPlan=clone.InspectGroupDuplication(sdf,page,newRoot,newName);Need(clonedPlan.Members.SequenceEqual(rows.Select(r=>I(r,"clone")))&&clonedPlan.Animation==(plan.Animation! with {SharedSourceHolders=0}),"independent cloned ownership");
                var edit=e.GetProperty("edit");if(edit.ValueKind!=JsonValueKind.Null){
                    int sourceSlot=sdf+20+I(edit,"sourceSlot"),cloneSlot=sdf+20+I(edit,"cloneSlot");uint Word(byte[] b,int at)=>BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(at,4));
                    Need(Word(built.Bytes,sourceSlot)==edit.GetProperty("originalWord").GetUInt32()&&Word(built.Bytes,cloneSlot)==edit.GetProperty("originalWord").GetUInt32(),"initial copy");
                    var changed=(byte[])built.Bytes.Clone();BinaryPrimitives.WriteUInt32LittleEndian(changed.AsSpan(cloneSlot,4),edit.GetProperty("editedWord").GetUInt32());Need(Hash(changed)==S(edit,"editedSha")&&Word(changed,sourceSlot)==Word(built.Bytes,sourceSlot),"independent scalar mutation reference");
                    if(name is "Null_selected" or "Null_deselected"){
                        string id=$"{I(edit,"scene")}:{I(edit,"object")}:{I(edit,"track")}";var curve=clone.ReadPageAnimationCurves(sdf,page).Single(c=>c.Id==id);Need(curve.Channel==58&&curve.Keys[0].Offset+24==I(edit,"cloneSlot"),"clone alpha inspector");
                        string Key(float value)=>JsonSerializer.Serialize(new{keyframes=new[]{new{sdf,page,id,index=0,value}}});
                        var edited=pkg.AppendManagedJournal(Key(.375f),built.Journal);Need(edited.Bytes.AsSpan().SequenceEqual(changed)&&edited.Sha256==S(edit,"editedSha"),"managed isolated alpha edit");Need(pkg.ReplayProjectJournal(edited.Journal).Bytes.AsSpan().SequenceEqual(edited.Bytes),"edited replay");Reject(()=>pkg.AppendManagedJournal(Key(1.5f),built.Journal),"out-of-range alpha");
                        var twice=pkg.AppendManagedJournal(Step(newName+"_again",newRoot,newName),edited.Journal);Need(twice.Transactions==3&&pkg.ReplayProjectJournal(twice.Journal).Sha256==twice.Sha256,"second animated clone replay");var twicePkg=Package.Parse(twice.Bytes);var twicePage=twicePkg.Pages.Single(p=>p.Sdf==sdf&&p.Offset==page);var second=twicePage.Objects.Single(o=>o.Name==newName+"_again_1");var curves=twicePkg.ReadPageAnimationCurves(sdf,page);var secondCurve=curves.Single(c=>c.Object==second.Offset&&c.Scene==curve.Scene&&c.Channel==58);Need(secondCurve.Keys[0].Value==.375f&&secondCurve.Keys[0].Offset!=curve.Keys[0].Offset&&Word(twice.Bytes,sourceSlot)==edit.GetProperty("originalWord").GetUInt32(),"second clone has independent edited keys");
                    }
                }
                Reject(()=>clone.CompileGroupDuplicate(sdf,page,obj,name,newName+"_unauthenticated",x,y),"unauthenticated clone");Console.WriteLine("PASS v0.31.0 independent group fixture "+name+" "+built.Sha256);
            }
            Need(Hash(File.ReadAllBytes(path))==pkg.Sha256,"original source unchanged");
        }
    }
}
