using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class CrossSdfTransferTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.52.0: "+tag);}
    static int I(JsonElement x,string k)=>x.GetProperty(k).GetInt32();
    static string S(JsonElement x,string k)=>x.GetProperty(k).GetString()!;
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}catch(InvalidOperationException){return;}throw new InvalidDataException("Expected protected transfer rejection");}
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.52.0-cross-sdf-reference.json")));var reference=doc.RootElement;
        string file=S(reference,"file"),path=Path.Combine(resources,file);var original=Package.Open(File.Exists(path)?path:Path.Combine(resources,Regex.Replace(file,@"\(\d+\)","")));Need(original.IsAuthenticatedOriginal&&original.Sha256==S(reference,"sourceSha"),"original digest");var cases=reference.GetProperty("cases").EnumerateArray().ToArray();
        for(int i=0;i<cases.Length;i++){
            var row=cases[i];var step=row.GetProperty("step");var op=step.GetProperty("crossSdfTransferV520");int ss=I(op,"sourceSdf"),sp=I(op,"sourcePage"),ds=I(op,"destinationSdf"),dp=I(op,"destinationPage"),obj=I(op,"object");string name=S(op,"name"),newName=S(op,"newName");var before=original.Pages.Single(p=>p.Sdf==ds&&p.Offset==dp);var donor=original.Pages.Single(p=>p.Sdf==ss&&p.Offset==sp).Objects.Single(o=>o.Offset==obj&&o.Name==name);var plan=original.InspectCrossSdfTransfer(ss,sp,obj,name,ds,dp);Need(plan.Members==1&&plan.ResourceBindings==(donor.Class=="CObjectSprite"?1:0),"transfer profile");
            // First fixture exercises named atomic resolution; remaining fixtures use explicit journal addresses.
            string json=i==0?JsonSerializer.Serialize(new{sequence=new[]{new{named=new{block=original.Blocks.FindIndex(b=>b.Sdf==ss),page=S(row,"sourceName"),op="crossSdfTransferV520",@object=name,destinationBlock=original.Blocks.FindIndex(b=>b.Sdf==ds),destination=S(row,"destinationName"),name=newName}}}}):step.GetRawText();
            var built=original.AppendManagedJournal(json);Need(built.Sha256==S(row,"outputSha"),"independent digest "+newName+": "+built.Sha256);var final=Package.Parse(built.Bytes);var target=final.Pages.Single(p=>p.Sdf==ds&&p.Offset==dp);var copy=target.Objects.Single(o=>o.Name==newName);Need(target.Objects.Count==before.Objects.Count+1&&copy.Offset==I(row,"newObject")&&copy.Uid==row.GetProperty("uid").GetUInt32()&&copy.Class==donor.Class&&copy.TextureUid==donor.TextureUid&&copy.Parent==null,"copied object and resource");
            int sourceAfter=I(row,"sourceSdfAfter");var kept=final.Pages.Single(p=>p.Sdf==sourceAfter&&p.Offset==sp).Objects.Single(o=>o.Offset==obj);Need(kept.Name==donor.Name&&kept.Uid==donor.Uid&&kept.Class==donor.Class,"source identity");Need(final.ReadStructuralObjectOrder(ds,dp).Last()==copy.Offset,"root appended");
            Console.WriteLine("PASS cross-SDF "+name+" -> "+target.Name+": "+built.Sha256);
        }
        var first=cases[0].GetProperty("step").GetProperty("crossSdfTransferV520");int s=I(first,"sourceSdf"),p0=I(first,"sourcePage"),d=I(first,"destinationSdf"),p1=I(first,"destinationPage");Reject(()=>original.InspectCrossSdfTransfer(s,p0,I(first,"object"),S(first,"name"),s,p0));
        var text=original.Pages.Single(p=>p.Sdf==s&&p.Offset==p0).Objects.First(o=>o.Class=="CObjectText"&&o.Parent==null);Reject(()=>original.InspectCrossSdfTransfer(s,p0,text.Offset,text.Name,d,p1));
        Console.WriteLine("PASS four independent bidirectional class/resource remaps and two protected profiles");
    }
}
