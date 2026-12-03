using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using DSF.MenusMaster.Core;

public static class NativeControlFactoryTests {
    static void Need(bool b,string tag){if(!b)throw new InvalidDataException("v0.47.6: "+tag);}
    static void Reject(Action a){try{a();}catch(InvalidDataException){return;}throw new InvalidDataException("Expected native factory rejection");}
    static int I(JsonElement x,string k)=>x.GetProperty(k).GetInt32();
    static string S(JsonElement x,string k)=>x.GetProperty(k).GetString()!;
    static JsonElement Read(string root,string name){using var d=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"evidence",name+".json")));return d.RootElement.Clone();}
    static Package Open(string dir,JsonElement row){string name=S(row,"file"),path=Path.Combine(dir,name);var p=Package.Open(File.Exists(path)?path:Path.Combine(dir,Regex.Replace(name,@"\(\d+\)","")));Need(p.Sha256==S(row,"sourceSha"),"original digest");return p;}
    static string Digest(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    static uint Word(byte[] bytes,int sdf,int a)=>BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(sdf+20+a,4));
    static string NativeClass(string kind)=>kind switch{"button"=>"CButton","page"=>"CbuttonPage","back"=>"CbuttonBackPage",_=>throw new InvalidDataException("Unknown kind")};
    static void CheckControl(Package p,byte[] bytes,JsonElement op,int addr,int index,bool sound){
        int sdf=I(op,"sdf"),page=I(op,"page");string kind=S(op,"kind");var logic=p.ReadWorkspaceLogic(sdf,page);var b=logic.Buttons.Single(x=>x.Offset==addr);
        Need(b.Name==S(op,"name")&&b.Class==NativeClass(kind)&&b.Visual==I(op,"visual"),"native class/visual identity");Need(logic.Buttons.Where(x=>x.List==b.List).ToList().FindIndex(x=>x.Offset==addr)==index&&Word(bytes,sdf,addr+0xbc)==(uint)index,"stored index matches registration");
        Need(b.Events.Select(e=>e.EventId).Order().SequenceEqual(Enumerable.Range(0,14)),"fresh event inventory");
        if(kind=="page")Need(logic.Edges.Count(e=>e.Source==page&&e.Button==addr&&e.Destination==I(op,"destination")&&e.Writable)==1,"native destination link");
        else Need(logic.Edges.All(e=>e.Button!=addr||e.Source!=page),"no invented direct link");
        if(kind=="back")Need(Word(bytes,sdf,addr+0xc4)==1,"observed native back tail");
        if(sound){var e=b.Events.Single(x=>x.EventId==2);Need(e.Expressions.Count==1&&e.Expressions[0].Atoms.Last().Function=="PlaySoundEvent"&&b.Events.Where(x=>x.EventId!=2).All(x=>x.EmptyWritable&&x.Expressions.Count==0),"only observed sound event seeded");Need(e.Expressions[0].Atoms.All(a=>a.Function!="GoBackPage"&&a.Function!="ChangePage"),"no duplicate navigation callback");}
        else Need(b.Events.All(e=>e.EmptyWritable&&e.Expressions.Count==0),"plain native control has no borrowed callbacks");
    }
    public static void RunRegistration(string resources,string root){
        foreach(string file in new[]{"native-control-reference","first-navigation-reference","native-sound-reference"})foreach(var r in Read(root,"v0.47.6-"+file).EnumerateArray()){
            var original=Open(resources,r);var step=r.GetProperty("step");var op=step.GetProperty("nativeControlV476");int sdf=I(op,"sdf"),page=I(op,"page"),visual=I(op,"visual"),dst=I(op,"destination"),list=I(op,"list");string kind=S(op,"kind"),name=S(op,"name");bool sound=op.TryGetProperty("sound",out var sn)&&sn.GetBoolean();
            var before=original.ReadWorkspaceLogic(sdf,page);var profile=original.ResolveNativeControl(sdf,page,kind,visual,list);
            if(!sound)Need(profile.Donor==I(r,"donor")&&profile.DonorPage==I(r,"donorPage")&&profile.List==I(r,"targetList")&&profile.Category==I(r,"category")&&profile.TargetRepresentative==I(r,"representative")&&profile.Auxiliary==r.GetProperty("auxiliary").GetBoolean(),"deterministic template resolution");
            else {var preset=original.ReadNativeControlSoundPreset(sdf,kind);Need(preset!=null&&preset.DonorPage==I(r,"donorPage")&&preset.Donor==S(r,"donor")&&preset.EventId==2&&preset.Sound==S(r,"sound"),"sound preset resolution");}
            string ui=WorkspaceLogic.NativeControlStep(original,before,kind,visual,name,dst,list,true,sound);var draft=new ManagedPendingEdits(original,null);var result=draft.StageAtomic(ui);Need(result.Sha256==S(r,"outputSha")&&result.Bytes.Length==I(r,"outputBytes"),"independent reference output");var final=Package.Parse(result.Bytes);CheckControl(final,result.Bytes,op,I(r,"button"),I(r,"index"),sound);
            var after=final.ReadWorkspaceLogic(sdf,page);Need(after.Buttons.Count==before.Buttons.Count+1&&after.Buttons.Where(b=>b.Offset!=I(r,"button")).Select(b=>(b.Offset,b.Name,b.Class,b.List,b.Visual)).SequenceEqual(before.Buttons.Select(b=>(b.Offset,b.Name,b.Class,b.List,b.Visual))),"original control inventory");Need(original.ReplayProjectJournal(result.Journal).Bytes.AsSpan().SequenceEqual(result.Bytes),"journal replay");
            if(sound)Need(after.Buttons.Single(b=>b.Offset==I(r,"button")).Events.Single(e=>e.EventId==2).Expressions.Single().Atoms.Any(a=>a.Text==S(r,"sound")),"observed sound literal");
            Reject(()=>WorkspaceLogic.NativeControlStep(original,before with{Sha="stale"},kind,visual,name,dst,list,true,sound));Reject(()=>WorkspaceLogic.NativeControlStep(original,before,kind,visual,name,dst,list,false,sound));Reject(()=>WorkspaceLogic.NativeControlStep(original,before,"unsupported",visual,name,dst,list,true));Reject(()=>WorkspaceLogic.NativeControlStep(original,before,kind,visual,name,kind=="page"?-1:page,list,true));
            Reject(()=>draft.StageAtomic(JsonSerializer.Serialize(new{nativeControlV476=new{sdf,page,kind,visual,visualName=S(op,"visualName"),name="V476_DuplicateVisual",destination=dst,list=-1}})));Need(ReferenceEquals(draft.Candidate,result)&&draft.Steps.Count==1,"duplicate visual failure rolls back");
            var pg=original.Pages.Single(x=>x.Sdf==sdf&&x.Offset==page);if(!sound&&list==-1&&pg.Objects.Count(x=>string.Equals(x.Name,S(op,"visualName"),StringComparison.OrdinalIgnoreCase))==1&&original.Pages.Count(x=>x.Sdf==sdf&&string.Equals(x.Name,pg.Name,StringComparison.OrdinalIgnoreCase))==1){
                var named=new Dictionary<string,object>{{"block",original.Blocks.FindIndex(b=>b.Sdf==sdf)},{"page",pg.Name},{"op","nativeControlV476"},{"kind",kind},{"visual",S(op,"visualName")},{"name",name}};if(dst>=0)named.Add("destination",original.Pages.Single(x=>x.Sdf==sdf&&x.Offset==dst).Name);Need(original.AppendManagedJournal(JsonSerializer.Serialize(new{sequence=new[]{new{named}}})).Sha256==result.Sha256,"donor-free named journal replay");
            }
        }
        Console.WriteLine("PASS native factory profiles, indices, optional sound and replay (managed)");
    }
    public static void RunMixedAndLegacy(string resources,string root){
        foreach(string file in new[]{"mixed-control-reference","mixed-navigation-reference"})foreach(var r in Read(root,"v0.47.6-"+file).EnumerateArray()){
            var original=Open(resources,r);var steps=r.GetProperty("steps").EnumerateArray().ToArray();var draft=new ManagedPendingEdits(original,null);ManagedJournalBuildResult? result=null;
            for(int i=0;i<steps.Length;i++){result=draft.StageAtomic(steps[i].GetRawText());Need(result.Sha256==r.GetProperty("hashes")[i].GetString(),"mixed workflow reference hash");}
            var final=Package.Parse(result!.Bytes);for(int i=0;i<steps.Length;i++)CheckControl(final,result.Bytes,steps[i].GetProperty("nativeControlV476"),r.GetProperty("buttons")[i].GetInt32(),i,false);
            var op=steps[0].GetProperty("nativeControlV476");var bs=final.ReadWorkspaceLogic(I(op,"sdf"),I(op,"page")).Buttons;Need(bs.Count==2&&bs.Select(b=>b.Class).Distinct().Count()==2&&bs.Select(b=>b.List).Distinct().Count()==1&&bs.SelectMany(b=>b.Events).Select(e=>e.Offset).Distinct().Count()==28,"mixed list has independent events");
            Need(original.ReplayProjectJournal(result.Journal).Bytes.AsSpan().SequenceEqual(result.Bytes),"mixed replay");var atomic=original.AppendManagedJournal(JsonSerializer.Serialize(new{sequence=steps}));Need(atomic.Sha256==result.Sha256,"mixed atomic sequence");
        }
        var legacy=Read(root,"v0.34.0-navigation-reference").EnumerateArray().ToArray();foreach(var r in Read(root,"v0.47.6-legacy-index-reference").EnumerateArray()){
            var old=legacy.Single(x=>S(x,"file")==S(r,"file")&&I(x,"sdf")==I(r,"sdf")&&I(x,"page")==I(r,"page"));var original=Open(resources,r);int sdf=I(old,"sdf"),page=I(old,"page"),donor=I(old,"donor"),visual=I(old,"visual"),dest=I(old,"destination"),addr=I(r,"button");
            byte[] prior=original.CompileNavigationButton(sdf,page,donor,visual,S(old,"visualName"),S(old,"name"),dest);byte[] corrected=original.CompileNavigationButton(sdf,page,donor,visual,S(old,"visualName"),S(old,"name"),dest,true);
            Need(Digest(prior)==S(old,"outputSha")&&Digest(prior)==S(r,"legacySha")&&Word(prior,sdf,addr+0xbc)==(uint)I(r,"oldIndex"),"historical bytes unchanged");Need(Digest(corrected)==S(r,"correctedSha")&&Word(corrected,sdf,addr+0xbc)==(uint)I(r,"newIndex"),"corrected index bytes");
            var historical=original.AppendManagedJournal(JsonSerializer.Serialize(new{navigationButton=new{sdf,page,donor,visual,visualName=S(old,"visualName"),name=S(old,"name"),destination=dest}}));Need(historical.Sha256==S(r,"legacySha"),"historical operation mapping unchanged");
        }
        Console.WriteLine("PASS mixed control registration and historical navigation bytes (managed)");
    }
}
