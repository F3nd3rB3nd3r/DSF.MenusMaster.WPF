using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class CrossPackageTransferTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.55.0: "+tag);}
    static int I(JsonElement x,string k)=>x.GetProperty(k).GetInt32();
    static string S(JsonElement x,string k)=>x.GetProperty(k).GetString()!;
    static string Digest(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}catch(InvalidOperationException){return;}throw new InvalidDataException("Expected protected cross-package rejection");}
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.55.0-cross-package-reference.json")));var cases=doc.RootElement.GetProperty("cases").EnumerateArray().ToArray();
        string Resource(string name){string p=Path.Combine(resources,name);return Path.GetFullPath(File.Exists(p)?p:Path.Combine(resources,Regex.Replace(name,@"\(\d+\)","")));}
        var originals=new Dictionary<string,Package>();Package Get(string path){if(!originals.TryGetValue(path,out var result)){result=Package.Open(path);originals.Add(path,result);}return result;}
        for(int i=0;i<cases.Length;i++){
            var c=cases[i];string donorPath=Resource(S(c,"sourceFile")),targetPath=Resource(S(c,"destinationFile"));var donor=Get(donorPath);var target=Get(targetPath);Need(donor.IsAuthenticatedOriginal&&target.IsAuthenticatedOriginal&&donor.Sha256==S(c,"sourceSha")&&target.Sha256==S(c,"destinationSha"),"original digests");
            int ss=I(c,"sourceSdf"),sp=I(c,"sourcePage"),obj=I(c,"object"),ds=I(c,"destinationSdf"),dp=I(c,"destinationPage");string name=S(c,"name"),newName=S(c,"newName");var from=donor.Pages.Single(p=>p.Sdf==ss&&p.Offset==sp).Objects.Single(o=>o.Offset==obj&&o.Name==name);var before=target.Pages.Single(p=>p.Sdf==ds&&p.Offset==dp);var plan=target.InspectCrossPackageTransfer(donor,ss,sp,obj,name,ds,dp);Need(plan.Members==1&&plan.ResourceBindings==(from.Class=="CObjectSprite"?1:0),"profile");
            var row=new{crossPackageTransferV550=new{donorPath,donorSha=donor.Sha256,sourceSdf=ss,sourcePage=sp,@object=obj,name,destinationSdf=ds,destinationPage=dp,newName}};
            string step=i==0?JsonSerializer.Serialize(new{sequence=new[]{row}}):JsonSerializer.Serialize(row);var result=target.AppendManagedJournal(step);Need(result.Sha256==S(c,"outputSha")&&result.Bytes.Length==I(c,"outputBytes"),"independent digest "+newName+": "+result.Sha256);var final=Package.Parse(result.Bytes);var dest=final.Pages.Single(p=>p.Sdf==ds&&p.Offset==dp);var copy=dest.Objects.Single(o=>o.Name==newName);Need(dest.Objects.Count==before.Objects.Count+1&&copy.Offset==I(c,"newObject")&&copy.Uid==c.GetProperty("uid").GetUInt32()&&copy.Class==from.Class&&copy.TextureUid==from.TextureUid&&copy.Parent==null,"copied object and resource");Need(final.ReadStructuralObjectOrder(ds,dp).Last()==copy.Offset,"root registration");
            if(c.TryGetProperty("textureSha",out var textureSha)){var srcTexture=donor.Textures.Single(t=>t.Uid==from.TextureUid);var dstTexture=final.Textures.Single(t=>t.Uid==copy.TextureUid);Need(Digest(donor.ReadTexture(srcTexture))==textureSha.GetString()&&donor.ReadTexture(srcTexture).SequenceEqual(final.ReadTexture(dstTexture)),"texture payload parity");}
            Need(Package.IsCrossPackageDonorPath(result.Journal,donorPath)&&!Package.IsCrossPackageDonorPath(result.Journal,targetPath),"donor overwrite guard");Need(Digest(File.ReadAllBytes(donorPath))==donor.Sha256&&Digest(File.ReadAllBytes(targetPath))==target.Sha256,"inputs not modified");
            if(i==0){IncrementalJournalTests.CheckDonor(donorPath,targetPath,JsonSerializer.SerializeToElement(row));var replay=target.ReplayProjectJournal(result.Journal);Need(replay.Sha256==result.Sha256&&replay.Bytes.SequenceEqual(result.Bytes),"journal replay");Reject(()=>target.CompileCrossPackageTransfer(donorPath,target.Sha256,ss,sp,obj,name,ds,dp,newName));Reject(()=>target.CompileCrossPackageTransfer(donorPath+".missing.fchunk",donor.Sha256,ss,sp,obj,name,ds,dp,newName));Reject(()=>target.InspectCrossPackageTransfer(target,ss,sp,obj,name,ds,dp));Reject(()=>target.CompileCrossPackageTransfer(donor,ss,sp,obj,name,ds,dp,""));}
            Console.WriteLine("PASS cross-package "+S(c,"sourceFile")+"/"+name+" -> "+S(c,"destinationFile")+"/"+dest.Name+": "+result.Sha256);
        }
        // Missing resource is not silently synthesized, even if the donor is authenticated.
        var first=cases[0];var front=Get(Resource(S(first,"sourceFile")));var online=Get(Resource("GUI_Online(3).fchunk"));var last=cases[^1];Reject(()=>online.InspectCrossPackageTransfer(front,I(first,"sourceSdf"),I(first,"sourcePage"),I(first,"object"),S(first,"name"),I(last,"destinationSdf"),I(last,"destinationPage")));
        Console.WriteLine("PASS authenticated external donor, exact payload reuse, deterministic replay and five protected profiles");
    }
}
