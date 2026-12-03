using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class ResourceBrowserAuthoringTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("Resource browser: "+tag);}
    static int I(JsonElement x,string k)=>x.GetProperty(k).GetInt32();
    static string S(JsonElement x,string k)=>x.GetProperty(k).GetString()!;
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}catch(InvalidOperationException){return;}throw new InvalidDataException("Resource browser accepted invalid input");}
    public static void Run(string resources,string root){
        using var import=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.53.0-texture-import-reference.json")));
        var r=import.RootElement[0];var filename=S(r,"file");var path=Path.Combine(resources,filename);
        var original=Package.Open(File.Exists(path)?path:Path.Combine(resources,Regex.Replace(filename,@"\(\d+\)","")));
        Need(original.IsAuthenticatedOriginal&&original.Sha256==S(r,"sourceSha"),"fixture identity");
        var op=r.GetProperty("step").GetProperty("textureImportV530");int sdf=I(op,"sdf"),page=I(op,"page"),obj=I(op,"object");string name=S(op,"name"),resource=S(op,"resourceName");var bytes=Convert.FromBase64String(S(op,"ddsBase64"));
        var step=original.BuildResourceBrowserImportStep(sdf,page,obj,name,resource,bytes);
        using(var actual=JsonDocument.Parse(step))Need(actual.RootElement.GetProperty("textureImportV530").GetProperty("ddsBase64").GetString()==S(op,"ddsBase64"),"embedded bytes");
        var built=original.AppendManagedJournal(step);Need(built.Sha256==S(r,"outputSha")&&original.ReplayProjectJournal(built.Journal).Bytes.SequenceEqual(built.Bytes),"import reference and replay");
        Reject(()=>original.BuildResourceBrowserImportStep(sdf,page,obj,name,resource,bytes[..^1]));
        Reject(()=>original.BuildResourceBrowserImportStep(sdf,page,obj,name,"invalid name",bytes));
        Reject(()=>original.BuildResourceBrowserImportStep(sdf,page,obj,"wrong name",resource,bytes));
        using var shared=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.50.0-shared-appearance-reference.json")));
        var a=shared.RootElement.EnumerateArray().Single(x=>S(x,"file")==filename);
        int asdf=I(a,"sdf"),apage=I(a,"page"),aobj=I(a,"object"),sp=I(a,"sourcePageOffset"),so=I(a,"sourceObjectOffset");string an=S(a,"name"),arn=S(a,"resourceName"),sn=S(a,"sourceObject"),uid=S(a,"texture");
        Need(original.ReadSpriteAppearanceSources(asdf).Any(x=>x.Texture==uid),"registered region inventory");
        var assign=original.BuildResourceBrowserAppearanceStep(asdf,apage,aobj,an,arn,sp,so,sn,uid);
        var result=original.AppendManagedJournal(assign);Need(result.Sha256==S(a,"outputSha")&&original.ReplayProjectJournal(result.Journal).Bytes.SequenceEqual(result.Bytes),"appearance reference and replay");
        Reject(()=>original.BuildResourceBrowserAppearanceStep(asdf,apage,aobj,an,arn,sp,so,sn,"0000000000000000"));
        var after=Package.Parse(result.Bytes);var info=after.InspectResourceFork(asdf,apage,aobj,an);Need(info.AuthoredConsumers==1&&info.ResourceName==arn,"private consumer isolation");
        Need(original.Sha256==S(r,"sourceSha"),"source retained");
        Console.WriteLine("PASS resource browser import/appearance step builders, reference hashes, replay, and rejection cases");
    }
}
