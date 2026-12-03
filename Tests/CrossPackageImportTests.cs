using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

static class CrossPackageImportTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException(tag);}
    static int I(JsonElement x,string k)=>x.GetProperty(k).GetInt32();
    static string S(JsonElement x,string k)=>x.GetProperty(k).GetString()!;
    static string Digest(byte[] b)=>Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant();
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}catch(InvalidOperationException){return;}throw new InvalidDataException("Expected protected import rejection");}
    public static void Run(string resources,string root){
        using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.55.1-cross-package-import-reference.json")));
        string Resource(string name){string p=Path.Combine(resources,name);return Path.GetFullPath(File.Exists(p)?p:Path.Combine(resources,Regex.Replace(name,@"\(\d+\)","")));}
        foreach(var c in doc.RootElement.GetProperty("cases").EnumerateArray()){
            string donorPath=Resource(S(c,"sourceFile")),targetPath=Resource(S(c,"destinationFile"));var donor=Package.Open(donorPath);var target=Package.Open(targetPath);Need(donor.Sha256==S(c,"sourceSha")&&target.Sha256==S(c,"destinationSha"),"original digest");
            int ss=I(c,"sourceSdf"),sp=I(c,"sourcePage"),obj=I(c,"object"),ds=I(c,"destinationSdf"),dp=I(c,"destinationPage");string name=S(c,"name"),newName=S(c,"newName"),uid=S(c,"textureUid");var from=donor.Pages.Single(p=>p.Sdf==ss&&p.Offset==sp).Objects.Single(o=>o.Offset==obj);Need(!target.Textures.Any(t=>t.Uid==uid),"fixture missing texture");Reject(()=>target.InspectCrossPackageTransfer(donor,ss,sp,obj,name,ds,dp));
            var step=JsonSerializer.Serialize(new{crossPackageImportV551=new{donorPath,donorSha=donor.Sha256,sourceSdf=ss,sourcePage=sp,@object=obj,name,destinationSdf=ds,destinationPage=dp,newName}});var result=target.AppendManagedJournal(step);Need(result.Sha256==S(c,"outputSha")&&result.Bytes.Length==I(c,"outputBytes"),"independent digest "+newName+": "+result.Sha256);var final=Package.Parse(result.Bytes);var page=final.Pages.Single(p=>p.Sdf==I(c,"finalSdf")&&p.Offset==dp);var copied=page.Objects.Single(o=>o.Name==newName);Need(copied.Offset==I(c,"newObject")&&copied.Class==from.Class&&copied.TextureUid==uid&&copied.Uid==c.GetProperty("uid").GetUInt32(),"imported object identity");
            var dds=final.ReadTexture(final.Textures.Single(t=>t.Uid==uid));Need(Digest(dds)==S(c,"textureSha")&&dds.SequenceEqual(donor.ReadTexture(donor.Textures.Single(t=>t.Uid==uid)))&&final.Textures.Count==target.Textures.Count+1,"exact stock texture payload");Need(final.ReadStructuralObjectOrder(page.Sdf,dp).Last()==copied.Offset,"root registration");
            var donorUv=donor.ReadSpriteResources(ss,sp).Single(r=>r.Users.Any(u=>u.Object==obj)).UV;var importedUv=final.ReadSpriteResources(page.Sdf,dp).Single(r=>r.Users.Any(u=>u.Object==copied.Offset)).UV;Need(donorUv.SequenceEqual(importedUv),"original sprite UV preserved");
            Need(Package.IsCrossPackageDonorPath(result.Journal,donorPath)&&!Package.IsCrossPackageDonorPath(result.Journal,targetPath),"donor overwrite guard");Need(Digest(File.ReadAllBytes(donorPath))==donor.Sha256&&Digest(File.ReadAllBytes(targetPath))==target.Sha256,"inputs not modified");
            if(newName=="V551_1"){var replay=target.ReplayProjectJournal(result.Journal);Need(replay.Bytes.SequenceEqual(result.Bytes),"journal replay");Reject(()=>target.CompileCrossPackageImportV551(donorPath,target.Sha256,ss,sp,obj,name,ds,dp,newName));Reject(()=>target.CompileCrossPackageImportV551(donorPath+".missing.fchunk",donor.Sha256,ss,sp,obj,name,ds,dp,newName));Reject(()=>target.CompileCrossPackageImportV551(donor,ss,sp,obj,name,ds,dp,""));}
            Console.WriteLine("PASS missing stock sprite import "+name+": "+result.Sha256);
        }
    }
}
