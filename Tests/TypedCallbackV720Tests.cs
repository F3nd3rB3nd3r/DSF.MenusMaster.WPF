using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class TypedCallbackV720Tests {
    static void Need(bool ok,string tag){if(!ok)throw new InvalidDataException("v0.72.0: "+tag);}
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}catch(InvalidOperationException){return;}throw new InvalidDataException("Expected callback rejection");}
    static int I(JsonElement r,string k)=>r.GetProperty(k).GetInt32();
    static string S(JsonElement r,string k)=>r.GetProperty(k).GetString()!;
    public static void Run(string resources,string root){
        using var oracle=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.72.0-typed-callback-witnesses.json")));
        foreach(var r in oracle.RootElement.EnumerateArray()){
            string name=S(r,"file"),path=Path.Combine(resources,name);if(!File.Exists(path))path=Path.Combine(resources,Regex.Replace(name,@"\(\d+\)",""));
            var pkg=Package.Open(path);Need(pkg.IsAuthenticatedOriginal&&pkg.Sha256==S(r,"sourceSha"),"stock authentication");
            int sdf=I(r,"sdf"),page=I(r,"page"),button=I(r,"button"),ev=I(r,"event"),eventId=I(r,"eventId");string donor=S(r,"donor"),fn=S(r,"function");var args=r.GetProperty("arguments");var input=args.EnumerateArray().ToArray();
            var data=pkg.ReadWorkspaceLogic(sdf,page);Need(data.Buttons.Single(b=>b.Offset==button).Events.Single(e=>e.Offset==ev).EmptyWritable,"registered empty target");
            pkg.ValidateTypedCallbackArguments(sdf,page,page,donor,input);
            Reject(()=>WorkspaceLogic.TypedEventStep(pkg,data,button,ev,page,donor,args,false));
            var bad=input.ToArray();int ix=fn switch{"GoBackPage"=>2,"PlayMenuScene"=>1,"ButtonSelect"=>4,_=>3};bad[ix]=fn=="GoBackPage"?JsonSerializer.SerializeToElement(2):JsonSerializer.SerializeToElement("__MissingV720Target__");
            Reject(()=>pkg.ValidateTypedCallbackArguments(sdf,page,page,donor,bad));
            Reject(()=>pkg.CompileTypedButtonEvent(sdf,page,button,eventId,page,donor,bad));
            var step=WorkspaceLogic.TypedEventStep(pkg,data,button,ev,page,donor,args,true);var built=pkg.AppendManagedJournal(step);Need(built.Sha256==S(r,"outputSha")&&built.Bytes.Length==I(r,"outputBytes"),"independent binary hash "+fn);
            var after=Package.Parse(built.Bytes);var row=after.ReadLogicExpressions(sdf,page).Single(q=>q.Id==S(r,"newRecord"));Need(row.Private&&row.Pristine&&row.Atoms[^1].Function==fn,"callback reparse "+fn);
            var atoms=row.Atoms.Take(row.Atoms.Count-1).Where(q=>q.Operator!=19).ToArray();Need(atoms.Length==input.Length&&atoms.Select((q,i)=>q.Type==7?q.Text==input[i].GetString():unchecked((int)q.Raw)==input[i].GetInt32()).All(x=>x),"literal identity");
            Need(pkg.ReplayProjectJournal(built.Journal).Bytes.AsSpan().SequenceEqual(built.Bytes),"journal replay "+fn);
            Reject(()=>after.CompileTypedButtonEvent(sdf,page,button,eventId,page,donor,input));
        }
        Console.WriteLine("PASS six AD typed callback seed reference outputs (managed)");
    }
}
