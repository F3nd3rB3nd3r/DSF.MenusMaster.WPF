using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class TypedAnimationValueV730Tests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.73.0: "+tag);}
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}catch(InvalidOperationException){return;}throw new InvalidDataException("Expected typed value rejection");}
    static int I(JsonElement r,string k)=>r.GetProperty(k).GetInt32();
    static string S(JsonElement r,string k)=>r.GetProperty(k).GetString()!;
    static string Locate(string resources,string name){string path=Path.Combine(resources,name);return File.Exists(path)?path:Path.Combine(resources,Regex.Replace(name,@"\(\d+\)",""));}
    public static void Run(string resources,string root){
        using var oracle=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.73.0-ad-animation-reference.json")));
        var cache=new Dictionary<string,Package>();Package Open(string name){if(!cache.TryGetValue(name,out var p)){p=Package.Open(Locate(resources,name));cache[name]=p;}return p;}
        var reference=oracle.RootElement;int count=0;
        foreach(var f in reference.GetProperty("packages").EnumerateArray()){
            var p=Open(S(f,"file"));Need(p.IsAuthenticatedOriginal&&p.Sha256==S(f,"sha"),"stock authentication");
            // Per-page eligibility must reproduce the independent track and value counts.
            var rows=p.Pages.Where(x=>x.Version==173).SelectMany(x=>p.InspectTypedAnimationValuesV730(x.Sdf,x.Offset).Select(r=>(x.Sdf,x.Offset,Row:r))).ToArray();
            foreach(var kind in f.GetProperty("tracks").EnumerateObject()){
                var group=rows.Where(x=>x.Row.Kind==kind.Name).ToArray();Need(group.Select(x=>(x.Sdf,x.Offset,x.Row.Scene,x.Row.Object,x.Row.Track)).Distinct().Count()==kind.Value.GetInt32(),"typed track census "+S(f,"file")+" "+kind.Name);
                int Expected(string key)=>f.GetProperty(key).TryGetProperty(kind.Name,out var v)?v.GetInt32():0;
                Need(group.Where(x=>x.Row.Writable).Select(x=>(x.Sdf,x.Offset,x.Row.Scene,x.Row.Object,x.Row.Track)).Distinct().Count()==Expected("eligibleTracks")&&group.Count(x=>x.Row.Writable)==Expected("eligibleValues"),"typed value eligibility "+S(f,"file")+" "+kind.Name);
            }
        }
        foreach(var r in reference.GetProperty("witnesses").EnumerateArray()){
            var pkg=Open(S(r,"file"));int sdf=I(r,"sdf"),page=I(r,"page"),scene=I(r,"scene"),obj=I(r,"object"),track=I(r,"track"),index=I(r,"index");string kind=S(r,"kind"),expected=S(r,"expected"),value=S(r,"value");
            var row=pkg.InspectTypedAnimationValuesV730(sdf,page).Single(x=>x.Scene==scene&&x.Object==obj&&x.Track==track&&x.Index==index);Need(row.Writable&&row.Kind==kind&&row.Value==expected,"witness eligibility");
            string step=JsonSerializer.Serialize(new{typedAnimationValueV730=new{sdf,page,scene,@object=obj,track,index,kind,expected,value}});
            var result=pkg.AppendManagedJournal(step);Need(result.Sha256==S(r,"outputSha")&&result.Bytes.Length==I(r,"outputBytes"),"independent output digest "+kind);
            var after=Package.Parse(result.Bytes);var updated=after.InspectTypedAnimationValuesV730(sdf,page).Single(x=>x.Scene==scene&&x.Object==obj&&x.Track==track&&x.Index==index);Need(updated.Value==value&&updated.Writable,"reparse");
            Need(pkg.ReplayProjectJournal(result.Journal).Bytes.SequenceEqual(result.Bytes),"journal replay");
            Reject(()=>pkg.CompileTypedAnimationValueV730(sdf,page,scene,obj,track,index,kind,"stale",value));
            Reject(()=>pkg.CompileTypedAnimationValueV730(sdf,page,scene,obj,track,index,kind,expected,expected));
            Reject(()=>pkg.CompileTypedAnimationValueV730(sdf,page,scene,obj,track,index,kind,expected,kind.StartsWith("Int")?"2147483648":expected+"X"));
            Reject(()=>after.CompileTypedAnimationValueV730(sdf,page,scene,obj,track,index,kind,value,expected));
            count++;
        }
        Need(count==4,"all four witness types");
        using var transfers=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.55.0-cross-package-reference.json")));
        foreach(var c in transfers.RootElement.GetProperty("cases").EnumerateArray()){
            var donor=Open(S(c,"sourceFile"));var target=Open(S(c,"destinationFile"));int ss=I(c,"sourceSdf"),sp=I(c,"sourcePage"),obj=I(c,"object"),ds=I(c,"destinationSdf"),dp=I(c,"destinationPage");
            var d=target.InspectAnimatedTransferDependenciesV730(donor,ss,sp,obj,ds,dp);var plan=target.InspectCrossPackageTransfer(donor,ss,sp,obj,S(c,"name"),ds,dp);
            Need(d.Members==plan.Members&&d.Controls==0&&d.KeyedTracks==0&&d.OutsideConstantMainProfile==0&&d.Scenes.Sum(s=>s.Constants)==plan.Constants&&d.Textures.All(t=>t.DestinationPayloads==1),"existing static transfer profile");
        }
        using var animated=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence","v0.73.0-transfer-dependency-witness.json")));
        var w=animated.RootElement;var from=Open(S(w,"sourceFile"));var to=Open(S(w,"destinationFile"));
        Need(from.Sha256==S(w,"sourceSha")&&to.Sha256==S(w,"destinationSha"),"animated fixture authentication");
        var dep=to.InspectAnimatedTransferDependenciesV730(from,I(w,"sourceSdf"),I(w,"sourcePage"),I(w,"root"),I(w,"destinationSdf"),I(w,"destinationPage"));
        var scenes=w.GetProperty("scenes").EnumerateArray().Select(s=>new AnimationTransferScene(I(s,"offset"),S(s,"name"),I(s,"selectedMembers"),I(s,"externalMembers"),I(s,"constants"),I(s,"keyed"),I(s,"sharedHolderTracks"),I(s,"stringTracks"),I(s,"integerTracks"),I(s,"outsideConstantMainProfile"))).ToArray();
        Need(dep.Members==I(w,"members")&&dep.Controls==I(w,"controls")&&dep.Scenes.SequenceEqual(scenes)&&dep.KeyedTracks>0&&dep.SharedHolderTracks>0&&dep.ExternalSceneMembers>0,"independent animated transfer dependency witness");
        Reject(()=>to.InspectCrossPackageTransfer(from,I(w,"sourceSdf"),I(w,"sourcePage"),I(w,"root"),S(w,"rootName"),I(w,"destinationSdf"),I(w,"destinationPage")));
        Console.WriteLine("PASS AD typed value census, four exact value edits, journal guards and static transfer dependency audit (managed)");
    }
}
